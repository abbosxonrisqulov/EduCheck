using EduCheck.API.Extensions;
using EduCheck.API.HealthChecks;
using EduCheck.API.Security;
using Microsoft.AspNetCore.HttpOverrides;
using EduCheck.Application;
using EduCheck.Infrastructure;
using EduCheck.Infrastructure.Persistence;
using Microsoft.AspNetCore.Diagnostics.HealthChecks;
using Serilog;

// Docker HEALTHCHECK: `dotnet EduCheck.API.dll --healthcheck` (obrazda curl shart emas).
if (args.Contains("--healthcheck"))
{
    return await HealthProbe.RunAsync();
}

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

    // Server sarlavhasi (Kestrel versiyasi) va so'rov hajmi cheklovi.
    var maxBodyBytes = builder.Configuration.GetValue("Security:MaxRequestBodyKb", 1024) * 1024L;
    builder.WebHost.ConfigureKestrel(options =>
    {
        options.AddServerHeader = false;
        options.Limits.MaxRequestBodySize = maxBodyBytes;
    });

    // Nginx (reverse proxy) ortida: haqiqiy IP (rate limiting, audit) va HTTPS sxemasi X-Forwarded-* dan olinadi.
    if (builder.Configuration.GetValue("Security:BehindReverseProxy", false))
    {
        builder.Services.Configure<ForwardedHeadersOptions>(options =>
        {
            options.ForwardedHeaders = ForwardedHeaders.XForwardedFor | ForwardedHeaders.XForwardedProto;
            // API tashqariga to'g'ridan-to'g'ri ochilmaydi, faqat ichki Docker tarmog'idagi nginx orqali.
            options.KnownIPNetworks.Clear();
            options.KnownProxies.Clear();
        });
    }

    builder.Services
        .AddApiServices(builder.Configuration)
        .AddApiAuth(builder.Configuration)
        .AddApplication()
        .AddInfrastructure(builder.Configuration);

    var app = builder.Build();

    // Serilog tashqarida turadi, shunda logga xato middleware qaytargan haqiqiy status kodi yoziladi.
    if (app.Configuration.GetValue("Security:BehindReverseProxy", false))
    {
        app.UseForwardedHeaders();
    }

    app.UseSerilogRequestLogging();
    app.UseGlobalExceptionHandling();
    app.UseMiddleware<SecurityHeadersMiddleware>();
    app.UseMiddleware<RequestBodyLimitMiddleware>(maxBodyBytes);

    if (!app.Environment.IsDevelopment() && !app.Environment.IsEnvironment("Testing"))
    {
        app.UseHsts();
        if (app.Configuration.GetValue("Security:HttpsRedirection", true))
        {
            app.UseHttpsRedirection();
        }
    }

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
    return 1;
}
finally
{
    Log.CloseAndFlush();
}

return 0;

public partial class Program;
