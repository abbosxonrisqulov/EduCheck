namespace EduCheck.Application.Common.Exceptions;

/// <summary>Kirish ma'lumotlari noto'g'ri yoki token yaroqsiz (HTTP 401).</summary>
public sealed class AuthenticationFailedException(string message) : Exception(message);

/// <summary>Resurs allaqachon mavjud, masalan email band (HTTP 409).</summary>
public sealed class ConflictException(string message) : Exception(message);

/// <summary>So'ralgan obyekt topilmadi (HTTP 404).</summary>
public sealed class NotFoundException(string message) : Exception(message);

/// <summary>Foydalanuvchida bu amal uchun ruxsat yo'q (HTTP 403).</summary>
public sealed class ForbiddenException(string message) : Exception(message);

/// <summary>Obyektni bir vaqtda boshqa so'rov o'zgartirib qo'ydi (optimistik parallellik).</summary>
public sealed class ConcurrencyConflictException(string message, Exception? inner = null) : Exception(message, inner);

/// <summary>So'rov biznes qoidasiga zid, masalan muddat o'tmishda yoki test holati yo'q (HTTP 400).</summary>
public sealed class ValidationFailedException(string message) : Exception(message);

/// <summary>Tashqi servis (masalan, Judge0) vaqtincha ishlamayapti (HTTP 503).</summary>
public sealed class ServiceUnavailableException(string message) : Exception(message);
