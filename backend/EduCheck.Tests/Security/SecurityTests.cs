using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Reflection;
using System.Text.Json;
using System.Text.Json.Serialization;
using EduCheck.Application.DTOs.Audit;
using EduCheck.Application.DTOs.Auth;
using EduCheck.Application.DTOs.Users;
using EduCheck.Tests.Auth;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Routing;

namespace EduCheck.Tests.Security;

/// <summary>10-hafta: API ruxsatlari, xavfsizlik sarlavhalari, so'rov hajmi, bloklash va audit jurnali.</summary>
public sealed class SecurityTests(AuthApiFactory factory) : IClassFixture<AuthApiFactory>
{
    private static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web) { Converters = { new JsonStringEnumConverter() } };
    private readonly HttpClient _client = factory.CreateClient();

    /// <summary>Faqat shu endpointlar tizimga kirmasdan ochiq bo'lishi mumkin.</summary>
    private static readonly HashSet<string> PublicEndpoints = ["AuthController.Register", "AuthController.Login", "AuthController.Refresh", "HealthController.Get"];

    [Fact]
    public void EveryEndpoint_DeclaresAuthorization_AndOnlyWhitelistedArePublic()
    {
        var controllers = typeof(Program).Assembly.GetTypes()
            .Where(t => typeof(ControllerBase).IsAssignableFrom(t) && !t.IsAbstract);
        var problems = new List<string>();

        foreach (var controller in controllers)
        {
            var classAuthorized = controller.GetCustomAttribute<AuthorizeAttribute>() is not null;
            var classAnonymous = controller.GetCustomAttribute<AllowAnonymousAttribute>() is not null;
            foreach (var action in controller.GetMethods(BindingFlags.Public | BindingFlags.Instance | BindingFlags.DeclaredOnly)
                         .Where(m => m.GetCustomAttributes<HttpMethodAttribute>().Any()))
            {
                var name = $"{controller.Name}.{action.Name}";
                var anonymous = classAnonymous || action.GetCustomAttribute<AllowAnonymousAttribute>() is not null;
                var authorized = classAuthorized || action.GetCustomAttribute<AuthorizeAttribute>() is not null;

                if (anonymous && !PublicEndpoints.Contains(name))
                {
                    problems.Add($"{name}: kutilmagan ochiq endpoint");
                }
                else if (!anonymous && !authorized)
                {
                    problems.Add($"{name}: [Authorize] yoki [AllowAnonymous] ko'rsatilmagan");
                }
            }
        }

        Assert.Empty(problems);
    }

    [Theory]
    [InlineData("GET", "/api/v1/auth/me")]
    [InlineData("GET", "/api/v1/users")]
    [InlineData("GET", "/api/v1/subjects")]
    [InlineData("GET", "/api/v1/groups")]
    [InlineData("GET", "/api/v1/assignments")]
    [InlineData("GET", "/api/v1/student/assignments")]
    [InlineData("GET", "/api/v1/notifications")]
    [InlineData("GET", "/api/v1/statistics/overview")]
    [InlineData("GET", "/api/v1/audit-logs")]
    [InlineData("POST", "/api/v1/submissions/00000000-0000-0000-0000-000000000001/ai-feedback")]
    public async Task ProtectedEndpoints_RequireToken(string method, string url)
    {
        var response = await _client.SendAsync(new HttpRequestMessage(new HttpMethod(method), url));
        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task InvalidOrTamperedToken_IsRejected()
    {
        var token = await LoginAsync(AuthApiFactory.AdminEmail, AuthApiFactory.AdminPassword);
        var parts = token.Split('.');
        // Payload'ni o'zgartirish imzoni buzadi.
        var tampered = $"{parts[0]}.{parts[1].Replace('A', 'B')}x.{parts[2]}";
        foreach (var bad in new[] { tampered, "not-a-jwt", token + "x" })
        {
            var request = new HttpRequestMessage(HttpMethod.Get, "/api/v1/auth/me");
            request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", bad);
            Assert.Equal(HttpStatusCode.Unauthorized, (await _client.SendAsync(request)).StatusCode);
        }
    }

    [Fact]
    public async Task Responses_HaveSecurityHeaders_AndNoCaching()
    {
        var response = await _client.GetAsync("/api/v1/health");
        Assert.Equal("nosniff", response.Headers.GetValues("X-Content-Type-Options").Single());
        Assert.Equal("DENY", response.Headers.GetValues("X-Frame-Options").Single());
        Assert.Equal("no-referrer", response.Headers.GetValues("Referrer-Policy").Single());
        Assert.Contains("default-src 'none'", response.Headers.GetValues("Content-Security-Policy").Single());
        Assert.True(response.Headers.CacheControl?.NoStore);
        Assert.False(response.Headers.Contains("Server"));
    }

    [Fact]
    public async Task OversizedBody_IsRejectedWith413()
    {
        var huge = new string('a', 1100 * 1024);
        var response = await _client.PostAsJsonAsync("/api/v1/auth/login", new { email = "a@b.c", password = huge });
        Assert.Equal(HttpStatusCode.RequestEntityTooLarge, response.StatusCode);
    }

    [Fact]
    public async Task DeactivatedUser_LosesAccessImmediately()
    {
        var admin = await LoginAsync(AuthApiFactory.AdminEmail, AuthApiFactory.AdminPassword);
        var email = $"blocked-{Guid.NewGuid():N}@test.local";
        var created = await SendAsync(HttpMethod.Post, "/api/v1/users", admin,
            new { email, password = "Password123", firstName = "B", lastName = "L", role = "Student" });
        var user = (await created.Content.ReadFromJsonAsync<UserDto>(Json))!;
        var token = await LoginAsync(email, "Password123");
        Assert.Equal(HttpStatusCode.OK, (await SendAsync(HttpMethod.Get, "/api/v1/auth/me", token)).StatusCode);

        var block = await SendAsync(HttpMethod.Put, $"/api/v1/users/{user.Id}/status", admin, new ChangeStatusRequest(false));
        Assert.Equal(HttpStatusCode.OK, block.StatusCode);

        // Access token hali muddati tugamagan bo'lsa ham rad etiladi.
        Assert.Equal(HttpStatusCode.Unauthorized, (await SendAsync(HttpMethod.Get, "/api/v1/auth/me", token)).StatusCode);
        var login = await _client.PostAsJsonAsync("/api/v1/auth/login", new LoginRequest(email, "Password123"));
        Assert.NotEqual(HttpStatusCode.OK, login.StatusCode);
    }

    [Fact]
    public async Task AuditLog_IsAdminOnly_AndRecordsLogins()
    {
        var admin = await LoginAsync(AuthApiFactory.AdminEmail, AuthApiFactory.AdminPassword);
        var response = await SendAsync(HttpMethod.Get, "/api/v1/audit-logs?action=auth.&pageSize=10", admin);
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var page = (await response.Content.ReadFromJsonAsync<PagedResult<AuditLogDto>>(Json))!;
        Assert.NotEmpty(page.Items);
        Assert.All(page.Items, l => Assert.StartsWith("auth.", l.Action));
        Assert.Contains(page.Items, l => l.Action == "auth.login" && l.UserEmail == AuthApiFactory.AdminEmail);

        var email = $"teacher-{Guid.NewGuid():N}@test.local";
        await SendAsync(HttpMethod.Post, "/api/v1/users", admin, new { email, password = "Password123", firstName = "T", lastName = "T", role = "Teacher" });
        var teacher = await LoginAsync(email, "Password123");
        Assert.Equal(HttpStatusCode.Forbidden, (await SendAsync(HttpMethod.Get, "/api/v1/audit-logs", teacher)).StatusCode);
    }

    private async Task<string> LoginAsync(string email, string password)
    {
        var response = await _client.PostAsJsonAsync("/api/v1/auth/login", new LoginRequest(email, password));
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        return (await response.Content.ReadFromJsonAsync<AuthResponse>(Json))!.AccessToken;
    }

    private Task<HttpResponseMessage> SendAsync(HttpMethod method, string url, string token, object? body = null)
    {
        var request = new HttpRequestMessage(method, url);
        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);
        if (body is not null)
        {
            request.Content = JsonContent.Create(body, options: Json);
        }

        return _client.SendAsync(request);
    }
}

/// <summary>Past limitli alohida ilova: brute force himoyasi haqiqatan ishlashini tekshirish uchun.</summary>
public sealed class LowRateLimitFactory : AuthApiFactory
{
    protected override IEnumerable<(string Key, string Value)> ExtraSettings =>
    [
        ("RateLimiting:AuthPermitPerMinute", "3")
    ];
}

public sealed class RateLimitTests(LowRateLimitFactory factory) : IClassFixture<LowRateLimitFactory>
{
    [Fact]
    public async Task Login_IsRateLimitedPerIp_WithRetryAfter()
    {
        var client = factory.CreateClient();
        var statuses = new List<HttpStatusCode>();
        HttpResponseMessage? last = null;
        for (var i = 0; i < 4; i++)
        {
            last = await client.PostAsJsonAsync("/api/v1/auth/login", new LoginRequest("nobody@test.local", "WrongPass123"));
            statuses.Add(last.StatusCode);
        }

        Assert.Equal([HttpStatusCode.Unauthorized, HttpStatusCode.Unauthorized, HttpStatusCode.Unauthorized, HttpStatusCode.TooManyRequests], statuses);
        Assert.True(last!.Headers.Contains("Retry-After"));
    }
}
