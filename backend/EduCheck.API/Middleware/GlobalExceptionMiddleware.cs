using System.Net;
using EduCheck.Application.Common.Exceptions;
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
        catch (Exception ex) when (context.RequestAborted.IsCancellationRequested &&
                                   ex is OperationCanceledException or BadHttpRequestException or IOException)
        {
            // Mijoz so'rovni o'zi uzdi (sahifa yopildi/yangilandi): bu server xatosi emas.
            logger.LogInformation("Mijoz so'rovni bekor qildi: {Method} {Path}", context.Request.Method, context.Request.Path);
            if (!context.Response.HasStarted)
            {
                context.Response.StatusCode = 499;
            }
        }
        catch (Exception ex)
        {
            if (context.Response.HasStarted)
            {
                logger.LogError(ex, "Javob yuborilayotganda xato: {Method} {Path}", context.Request.Method, context.Request.Path);
                throw;
            }

            var (status, title) = ex switch
            {
                AuthenticationFailedException => (HttpStatusCode.Unauthorized, "Autentifikatsiya muvaffaqiyatsiz"),
                ConflictException => (HttpStatusCode.Conflict, "Ziddiyat"),
                NotFoundException => (HttpStatusCode.NotFound, "Topilmadi"),
                ForbiddenException => (HttpStatusCode.Forbidden, "Ruxsat yo'q"),
                ConcurrencyConflictException => (HttpStatusCode.Conflict, "Ziddiyat"),
                ValidationFailedException => (HttpStatusCode.BadRequest, "Noto'g'ri so'rov"),
                ServiceUnavailableException => (HttpStatusCode.ServiceUnavailable, "Servis vaqtincha ishlamayapti"),
                BadHttpRequestException bad => ((HttpStatusCode)bad.StatusCode, "Noto'g'ri so'rov"),
                ArgumentException => (HttpStatusCode.BadRequest, "Noto'g'ri so'rov"),
                KeyNotFoundException => (HttpStatusCode.NotFound, "Topilmadi"),
                UnauthorizedAccessException => (HttpStatusCode.Forbidden, "Ruxsat yo'q"),
                _ => (HttpStatusCode.InternalServerError, "Serverda kutilmagan xato yuz berdi")
            };

            // Kutilgan (biznes) xatolar foydalanuvchiga tushunarli xabar bilan qaytariladi va ogohlantirish sifatida loglanadi.
            var isExpected = ex is AuthenticationFailedException or ConflictException or NotFoundException
                or ForbiddenException or ConcurrencyConflictException or ValidationFailedException or ServiceUnavailableException
                or BadHttpRequestException;
            if (isExpected)
            {
                logger.LogWarning("{Method} {Path}: {Message}", context.Request.Method, context.Request.Path, ex.Message);
            }
            else
            {
                logger.LogError(ex, "Ushlanmagan xato: {Method} {Path}", context.Request.Method, context.Request.Path);
            }

            var problem = new ProblemDetails
            {
                Status = (int)status,
                Title = title,
                Detail = isExpected || environment.IsDevelopment() ? ex.Message : null,
                Instance = context.Request.Path
            };
            problem.Extensions["traceId"] = context.TraceIdentifier;

            context.Response.Clear();
            context.Response.StatusCode = (int)status;
            await context.Response.WriteAsJsonAsync(problem, options: null, contentType: "application/problem+json");
        }
    }
}
