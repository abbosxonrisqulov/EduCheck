using EduCheck.API.Extensions;
using EduCheck.API.HealthChecks;
using EduCheck.Application;
using EduCheck.Infrastructure;
using EduCheck.Infrastructure.Persistence;
using Microsoft.AspNetCore.Diagnostics.HealthChecks;
using Serilog;

Log.Logger = new LoggerConfiguration()
    .WriteTo.Console()
    .CreateLogger(); // faqat ishga tushish bosqichidagi xatolar uchun; keyin UseSerilog almashtiradi

try
{
    var builder = WebApplication.CreateBuilder(args);

    builder.Host.UseSerilog((context, services, config) => config
        .ReadFrom.Configuration(context.Configuration)
        .ReadFrom.Services(services)
        .Enrich.FromLogContext());

    builder.Services
        .AddApiServices(builder.Configuration)
        .AddApiAuth(builder.Configuration)
        .AddApplication()
        .AddInfrastructure(builder.Configuration);

    var app = builder.Build();

    // Serilog tashqarida turadi, shunda logga xato middleware qaytargan haqiqiy status kodi yoziladi.
    app.UseSerilogRequestLogging();
    app.UseGlobalExceptionHandling();

    if (app.Environment.IsDevelopment())
    {
        app.UseSwagger();
        app.UseSwaggerUI(options => options.SwaggerEndpoint("/swagger/v1/swagger.json", "EduCheck API v1"));
    }

    app.UseCors(ServiceCollectionExtensions.FrontendCorsPolicy);
    app.UseAuthentication();
    app.UseRateLimiter();
    app.UseAuthorization();

    app.MapControllers();
    // PostgreSQL va Redis ulanishini tekshiradi (readiness).
    app.MapHealthChecks("/api/v1/health/ready", new HealthCheckOptions
    {
        Predicate = check => check.Tags.Contains("ready"),
        ResponseWriter = HealthCheckResponseWriter.WriteAsync
    });

    // Development'da kutilayotgan migratsiyalar avtomatik qo'llanadi (Database:ApplyMigrationsOnStartup)
    // va Seed bo'limi to'ldirilgan bo'lsa boshlang'ich administrator yaratiladi.
    await app.Services.InitializeDatabaseAsync();

    app.Run();
}
catch (Exception ex) when (ex is not HostAbortedException)
{
    Log.Fatal(ex, "EduCheck.API ishga tushmadi");
}
finally
{
    Log.CloseAndFlush();
}

public partial class Program;
