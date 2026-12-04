namespace EduCheck.API.Security;

/// <summary>
/// Xavfsizlik sarlavhalari. API faqat JSON va fayl qaytaradi, shuning uchun CSP eng qattiq holatda:
/// hech qanday skript/uslub yuklanmaydi va javobni iframe ichiga joylab bo'lmaydi (clickjacking).
/// Swagger UI (faqat Development) uchun CSP qo'yilmaydi.
/// </summary>
public sealed class SecurityHeadersMiddleware(RequestDelegate next)
{
    public Task InvokeAsync(HttpContext context)
    {
        context.Response.OnStarting(() =>
        {
            var headers = context.Response.Headers;
            headers.XContentTypeOptions = "nosniff";
            headers.XFrameOptions = "DENY";
            headers["Referrer-Policy"] = "no-referrer";
            headers["Permissions-Policy"] = "camera=(), microphone=(), geolocation=(), payment=()";
            headers["Cross-Origin-Opener-Policy"] = "same-origin";
            headers["Cross-Origin-Resource-Policy"] = "same-site";
            if (!context.Request.Path.StartsWithSegments("/swagger"))
            {
                headers.ContentSecurityPolicy = "default-src 'none'; frame-ancestors 'none'; base-uri 'none'";
            }

            // Shaxsiy ma'lumotlar (baholar, kod) proxy yoki brauzer keshida qolmasin.
            if (context.Request.Path.StartsWithSegments("/api") && !headers.ContainsKey("Cache-Control"))
            {
                headers.CacheControl = "no-store";
            }

            return Task.CompletedTask;
        });

        return next(context);
    }
}

/// <summary>So'rov tanasi hajmini cheklaydi (Content-Length bo'yicha darhol, aks holda Kestrel limiti orqali).</summary>
public sealed class RequestBodyLimitMiddleware(RequestDelegate next, long maxBytes)
{
    public Task InvokeAsync(HttpContext context)
    {
        if (context.Request.ContentLength > maxBytes)
        {
            context.Response.StatusCode = StatusCodes.Status413PayloadTooLarge;
            return context.Response.WriteAsJsonAsync(new
            {
                status = 413,
                title = "So'rov juda katta",
                detail = $"So'rov hajmi {maxBytes / 1024} KB dan oshmasligi kerak."
            }, options: null, contentType: "application/problem+json");
        }

        if (context.Features.Get<Microsoft.AspNetCore.Http.Features.IHttpMaxRequestBodySizeFeature>() is { IsReadOnly: false } feature)
        {
            feature.MaxRequestBodySize = maxBytes;
        }

        return next(context);
    }
}
