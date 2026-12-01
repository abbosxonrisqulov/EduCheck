using System.Net;
using System.Net.Http.Json;
using EduCheck.Application.DTOs;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;

namespace EduCheck.Tests.Api;

public sealed class HealthEndpointTests(HealthEndpointTests.Factory factory) : IClassFixture<HealthEndpointTests.Factory>
{
    public sealed class Factory : WebApplicationFactory<Program>
    {
        protected override void ConfigureWebHost(IWebHostBuilder builder)
        {
            builder.UseEnvironment("Testing");
            builder.UseSetting("ConnectionStrings:Postgres", "Host=localhost;Database=educheck_test;Username=test;Password=test");
            builder.UseSetting("Jwt:SigningKey", "test-signing-key-test-signing-key-0123456789");
            builder.UseSetting("Seed:AdminEmail", "");
            builder.UseSetting("ConnectionStrings:Redis", "localhost:6379,abortConnect=false");
        }
    }

    [Fact]
    public async Task Get_Health_ReturnsHealthy()
    {
        var client = factory.CreateClient();

        var response = await client.GetAsync("/api/v1/health");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var body = await response.Content.ReadFromJsonAsync<HealthStatusDto>();
        Assert.NotNull(body);
        Assert.Equal("Healthy", body.Status);
        Assert.Equal("Testing", body.Environment);
    }
}
