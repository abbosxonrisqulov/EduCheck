using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using System.Text.Json.Serialization;
using EduCheck.Application.DTOs.Auth;
using EduCheck.Application.DTOs.Users;

namespace EduCheck.Tests.Auth;

public sealed class AuthEndpointsTests(AuthApiFactory factory) : IClassFixture<AuthApiFactory>
{
    private static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web)
    {
        Converters = { new JsonStringEnumConverter() }
    };

    private static string NewEmail() => $"student-{Guid.NewGuid():N}@test.local";

    private async Task<AuthResponse> RegisterAndLoginAsync(HttpClient client, string? email = null)
    {
        email ??= NewEmail();
        var register = await client.PostAsJsonAsync("/api/v1/auth/register",
            new RegisterRequest(email, "Password123", "Ali", "Valiyev"));
        Assert.Equal(HttpStatusCode.Created, register.StatusCode);
        return await LoginAsync(client, email, "Password123");
    }

    private static async Task<AuthResponse> LoginAsync(HttpClient client, string email, string password)
    {
        var response = await client.PostAsJsonAsync("/api/v1/auth/login", new LoginRequest(email, password));
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        return (await response.Content.ReadFromJsonAsync<AuthResponse>(Json))!;
    }

    private static HttpRequestMessage WithToken(HttpMethod method, string url, string token, object? body = null)
    {
        var request = new HttpRequestMessage(method, url);
        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);
        if (body is not null)
        {
            request.Content = JsonContent.Create(body, options: Json);
        }
        return request;
    }

    [Fact]
    public async Task Register_CreatesStudent_AndLoginReturnsTokens()
    {
        var client = factory.CreateClient();

        var auth = await RegisterAndLoginAsync(client);

        Assert.False(string.IsNullOrWhiteSpace(auth.AccessToken));
        Assert.False(string.IsNullOrWhiteSpace(auth.RefreshToken));
        Assert.Equal("Student", auth.User.Role);

        var me = await client.SendAsync(WithToken(HttpMethod.Get, "/api/v1/auth/me", auth.AccessToken));
        Assert.Equal(HttpStatusCode.OK, me.StatusCode);
        var user = await me.Content.ReadFromJsonAsync<UserDto>(Json);
        Assert.Equal(auth.User.Id, user!.Id);
    }

    [Fact]
    public async Task Register_DuplicateEmail_Returns409()
    {
        var client = factory.CreateClient();
        var email = NewEmail();
        await RegisterAndLoginAsync(client, email);

        var again = await client.PostAsJsonAsync("/api/v1/auth/register",
            new RegisterRequest(email.ToUpperInvariant(), "Password123", "Ali", "Valiyev"));

        Assert.Equal(HttpStatusCode.Conflict, again.StatusCode);
    }

    [Fact]
    public async Task Register_WeakPassword_Returns400()
    {
        var client = factory.CreateClient();

        var response = await client.PostAsJsonAsync("/api/v1/auth/register",
            new RegisterRequest(NewEmail(), "short", "Ali", "Valiyev"));

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task Login_WrongPassword_Returns401()
    {
        var client = factory.CreateClient();
        var email = NewEmail();
        await RegisterAndLoginAsync(client, email);

        var response = await client.PostAsJsonAsync("/api/v1/auth/login", new LoginRequest(email, "WrongPass999"));

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task Login_TooManyFailures_LocksAccount()
    {
        var client = factory.CreateClient();
        var email = NewEmail();
        await RegisterAndLoginAsync(client, email);

        for (var i = 0; i < 5; i++)
        {
            await client.PostAsJsonAsync("/api/v1/auth/login", new LoginRequest(email, "WrongPass999"));
        }

        // To'g'ri parol bilan ham bloklangan.
        var response = await client.PostAsJsonAsync("/api/v1/auth/login", new LoginRequest(email, "Password123"));
        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
        Assert.Contains("bloklangan", await response.Content.ReadAsStringAsync());
    }

    [Fact]
    public async Task Me_WithoutToken_Returns401()
    {
        var client = factory.CreateClient();

        var response = await client.GetAsync("/api/v1/auth/me");

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task Refresh_RotatesToken_AndReuseRevokesAllSessions()
    {
        var client = factory.CreateClient();
        var first = await RegisterAndLoginAsync(client);

        var refreshed = await client.PostAsJsonAsync("/api/v1/auth/refresh", new RefreshTokenRequest(first.RefreshToken));
        Assert.Equal(HttpStatusCode.OK, refreshed.StatusCode);
        var second = (await refreshed.Content.ReadFromJsonAsync<AuthResponse>(Json))!;
        Assert.NotEqual(first.RefreshToken, second.RefreshToken);

        // Eski token qayta ishlatildi: rad etiladi va yangi token ham bekor qilinadi.
        var reuse = await client.PostAsJsonAsync("/api/v1/auth/refresh", new RefreshTokenRequest(first.RefreshToken));
        Assert.Equal(HttpStatusCode.Unauthorized, reuse.StatusCode);

        var afterReuse = await client.PostAsJsonAsync("/api/v1/auth/refresh", new RefreshTokenRequest(second.RefreshToken));
        Assert.Equal(HttpStatusCode.Unauthorized, afterReuse.StatusCode);
    }

    [Fact]
    public async Task Logout_RevokesRefreshToken()
    {
        var client = factory.CreateClient();
        var auth = await RegisterAndLoginAsync(client);

        var logout = await client.SendAsync(WithToken(HttpMethod.Post, "/api/v1/auth/logout", auth.AccessToken,
            new RefreshTokenRequest(auth.RefreshToken)));
        Assert.Equal(HttpStatusCode.NoContent, logout.StatusCode);

        var refresh = await client.PostAsJsonAsync("/api/v1/auth/refresh", new RefreshTokenRequest(auth.RefreshToken));
        Assert.Equal(HttpStatusCode.Unauthorized, refresh.StatusCode);
    }

    [Fact]
    public async Task Student_CannotListUsers_ButAdminCan()
    {
        var client = factory.CreateClient();
        var student = await RegisterAndLoginAsync(client);
        var admin = await LoginAsync(client, AuthApiFactory.AdminEmail, AuthApiFactory.AdminPassword);
        Assert.Equal("Admin", admin.User.Role);

        var asStudent = await client.SendAsync(WithToken(HttpMethod.Get, "/api/v1/users", student.AccessToken));
        Assert.Equal(HttpStatusCode.Forbidden, asStudent.StatusCode);

        var asAdmin = await client.SendAsync(WithToken(HttpMethod.Get, "/api/v1/users", admin.AccessToken));
        Assert.Equal(HttpStatusCode.OK, asAdmin.StatusCode);
    }

    [Fact]
    public async Task User_CanReadOwnProfile_ButNotSomeoneElses()
    {
        var client = factory.CreateClient();
        var alice = await RegisterAndLoginAsync(client);
        var bob = await RegisterAndLoginAsync(client);

        var own = await client.SendAsync(WithToken(HttpMethod.Get, $"/api/v1/users/{alice.User.Id}", alice.AccessToken));
        Assert.Equal(HttpStatusCode.OK, own.StatusCode);

        var other = await client.SendAsync(WithToken(HttpMethod.Get, $"/api/v1/users/{bob.User.Id}", alice.AccessToken));
        Assert.Equal(HttpStatusCode.Forbidden, other.StatusCode);
    }

    [Fact]
    public async Task Admin_CreatesTeacher_WhoCanLogIn()
    {
        var client = factory.CreateClient();
        var admin = await LoginAsync(client, AuthApiFactory.AdminEmail, AuthApiFactory.AdminPassword);
        var email = $"teacher-{Guid.NewGuid():N}@test.local";

        var create = await client.SendAsync(WithToken(HttpMethod.Post, "/api/v1/users", admin.AccessToken,
            new { email, password = "Teacher123", firstName = "Olim", lastName = "Karimov", role = "Teacher" }));
        Assert.Equal(HttpStatusCode.Created, create.StatusCode);

        var teacher = await LoginAsync(client, email, "Teacher123");
        Assert.Equal("Teacher", teacher.User.Role);
    }

    [Fact]
    public async Task Student_CannotCreateUsers()
    {
        var client = factory.CreateClient();
        var student = await RegisterAndLoginAsync(client);

        var create = await client.SendAsync(WithToken(HttpMethod.Post, "/api/v1/users", student.AccessToken,
            new { email = NewEmail(), password = "Teacher123", firstName = "X", lastName = "Y", role = "Admin" }));

        Assert.Equal(HttpStatusCode.Forbidden, create.StatusCode);
    }
}
