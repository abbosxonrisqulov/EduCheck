using System.Net;
using System.Text.Json;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;

namespace EduCheck.Tests.Api;

public sealed class ReadinessEndpointTests(ReadinessEndpointTests.Factory factory) : IClassFixture<ReadinessEndpointTests.Factory>
{
    public sealed class Factory : WebApplicationFactory<Program>
    {
        protected override void ConfigureWebHost(IWebHostBuilder builder)
        {
            builder.UseEnvironment("Development");
            // Ataylab ishlamaydigan port: tekshiruv xato sababini qaytarishi kerak.
            builder.UseSetting("ConnectionStrings:Postgres", "Host=127.0.0.1;Port=1;Database=educheck;Username=educheck;Password=x;Timeout=2");
            builder.UseSetting("Jwt:SigningKey", "test-signing-key-test-signing-key-0123456789");
            builder.UseSetting("Seed:AdminEmail", "");
            builder.UseSetting("ConnectionStrings:Redis", "127.0.0.1:1,abortConnect=false,connectTimeout=1000");
            builder.UseSetting("Database:ApplyMigrationsOnStartup", "false");
        }
    }

    [Fact]
    public async Task Ready_WhenPostgresUnreachable_ReturnsJsonWithErrorReason()
    {
        var client = factory.CreateClient();

        var response = await client.GetAsync("/api/v1/health/ready");

        Assert.Equal(HttpStatusCode.ServiceUnavailable, response.StatusCode);
        using var json = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
        var postgres = json.RootElement.GetProperty("checks").GetProperty("postgres");
        Assert.Equal("Unhealthy", postgres.GetProperty("status").GetString());
        Assert.False(string.IsNullOrWhiteSpace(postgres.GetProperty("error").GetString()));
        Assert.Contains("127.0.0.1:1", postgres.GetProperty("description").GetString());
    }
}
