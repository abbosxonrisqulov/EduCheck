using System.Text;
using System.Threading.RateLimiting;
using EduCheck.API.Authorization;
using EduCheck.API.Security;
using EduCheck.Domain.Enums;
using EduCheck.Infrastructure.Identity;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Authorization;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.Tokens;

namespace EduCheck.API.Extensions;

public static class AuthExtensions
{
    public const string AuthRateLimitPolicy = "auth";
    public const string RunRateLimitPolicy = "run";

    public static IServiceCollection AddApiAuth(this IServiceCollection services, IConfiguration configuration)
    {
        services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme).AddJwtBearer();

        // JwtBearer sozlamasi JwtOptions'dan olinadi (kalit user-secrets yoki muhit o'zgaruvchisidan keladi).
        services.AddOptions<JwtBearerOptions>(JwtBearerDefaults.AuthenticationScheme)
            .Configure<IOptions<JwtOptions>>((bearer, jwtOptions) =>
            {
                var jwt = jwtOptions.Value;
                bearer.MapInboundClaims = false;
                bearer.TokenValidationParameters = new TokenValidationParameters
                {
                    ValidateIssuer = true,
                    ValidIssuer = jwt.Issuer,
                    ValidateAudience = true,
                    ValidAudience = jwt.Audience,
                    ValidateIssuerSigningKey = true,
                    IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(jwt.SigningKey)),
                    ValidAlgorithms = [SecurityAlgorithms.HmacSha256],
                    ValidateLifetime = true,
                    ClockSkew = TimeSpan.FromSeconds(30),
                    RoleClaimType = AuthClaimTypes.Role,
                    NameClaimType = AuthClaimTypes.Name
                };
                bearer.Events = new JwtBearerEvents { OnTokenValidated = ActiveUserValidator.ValidateAsync };
            });

        services.AddAuthorizationBuilder()
            .AddPolicy(Policies.AdminOnly, p => p.RequireRole(nameof(UserRole.Admin)))
            .AddPolicy(Policies.TeacherOrAdmin, p => p.RequireRole(nameof(UserRole.Teacher), nameof(UserRole.Admin)))
            .AddPolicy(Policies.StudentOnly, p => p.RequireRole(nameof(UserRole.Student)))
            .AddPolicy(Policies.OwnerOrAdmin, p => p.RequireAuthenticatedUser().AddRequirements(new ResourceOwnerRequirement()));
        services.AddSingleton<IAuthorizationHandler, ResourceOwnerHandler>();

        // Parol tanlashga (brute force) qarshi: login/register/refresh uchun IP bo'yicha cheklov.
        var permitLimit = configuration.GetValue("RateLimiting:AuthPermitPerMinute", 10);
        services.AddMemoryCache();
        services.AddRateLimiter(options =>
        {
            options.RejectionStatusCode = StatusCodes.Status429TooManyRequests;
            options.OnRejected = (context, _) =>
            {
                if (context.Lease.TryGetMetadata(MetadataName.RetryAfter, out var retryAfter))
                {
                    context.HttpContext.Response.Headers.RetryAfter = ((int)retryAfter.TotalSeconds).ToString();
                }

                return ValueTask.CompletedTask;
            };

            // Umumiy himoya: har bir foydalanuvchi (yoki IP) daqiqasiga N ta so'rov. Avtomatlashtirilgan suiiste'molga qarshi.
            var globalPermit = configuration.GetValue("RateLimiting:GlobalPermitPerMinute", 300);
            options.GlobalLimiter = PartitionedRateLimiter.Create<HttpContext, string>(context =>
                context.Request.Path.StartsWithSegments("/api/v1/health")
                    ? RateLimitPartition.GetNoLimiter("health")
                    : RateLimitPartition.GetFixedWindowLimiter(
                        context.User.FindFirst(AuthClaimTypes.UserId)?.Value ?? context.Connection.RemoteIpAddress?.ToString() ?? "unknown",
                        _ => new FixedWindowRateLimiterOptions { PermitLimit = globalPermit, Window = TimeSpan.FromMinutes(1), QueueLimit = 0 }));
            options.AddPolicy(AuthRateLimitPolicy, context => RateLimitPartition.GetFixedWindowLimiter(
                context.Connection.RemoteIpAddress?.ToString() ?? "unknown",
                _ => new FixedWindowRateLimiterOptions
                {
                    PermitLimit = permitLimit,
                    Window = TimeSpan.FromMinutes(1),
                    QueueLimit = 0
                }));

            // "Sinab ko'rish": foydalanuvchi bo'yicha daqiqasiga N ta (sandbox resursini himoya qilish).
            var runPermit = configuration.GetValue("RateLimiting:RunPermitPerMinute", 10);
            options.AddPolicy(RunRateLimitPolicy, context => RateLimitPartition.GetFixedWindowLimiter(
                context.User.FindFirst(AuthClaimTypes.UserId)?.Value ?? context.Connection.RemoteIpAddress?.ToString() ?? "unknown",
                _ => new FixedWindowRateLimiterOptions
                {
                    PermitLimit = runPermit,
                    Window = TimeSpan.FromMinutes(1),
                    QueueLimit = 0
                }));
        });

        return services;
    }
}
