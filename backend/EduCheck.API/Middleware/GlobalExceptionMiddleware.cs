using System.Net;
using Microsoft.AspNetCore.Mvc;

namespace EduCheck.API.Middleware;

/// <summary>
/// Barcha ushlanmagan xatolarni log qiladi va RFC 7807 ProblemDetails ko'rinishida qaytaradi.
/// Production muhitida ichki tafsilotlar mijozga ko'rsatilmaydi.
/// </summary>
public sealed class GlobalExceptionMiddleware(
    RequestDelegate next,
    ILogger<GlobalExceptionMiddleware> logger,
    IHostEnvironment environment)
{
    public async Task InvokeAsync(HttpContext context)
    {
        try
        {
            await next(context);
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Ushlanmagan xato: {Method} {Path}", context.Request.Method, context.Request.Path);

            if (context.Response.HasStarted)
            {
                throw;
            }

            var (status, title) = ex switch
            {
                ArgumentException => (HttpStatusCode.BadRequest, "Noto'g'ri so'rov"),
                KeyNotFoundException => (HttpStatusCode.NotFound, "Topilmadi"),
                UnauthorizedAccessException => (HttpStatusCode.Forbidden, "Ruxsat yo'q"),
                _ => (HttpStatusCode.InternalServerError, "Serverda kutilmagan xato yuz berdi")
            };

            var problem = new ProblemDetails
            {
                Status = (int)status,
                Title = title,
                Detail = environment.IsDevelopment() ? ex.Message : null,
                Instance = context.Request.Path
            };
            problem.Extensions["traceId"] = context.TraceIdentifier;

            context.Response.Clear();
            context.Response.StatusCode = (int)status;
            await context.Response.WriteAsJsonAsync(problem, options: null, contentType: "application/problem+json");
        }
    }
}
