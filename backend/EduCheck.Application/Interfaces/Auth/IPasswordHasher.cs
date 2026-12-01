namespace EduCheck.Application.Interfaces.Auth;

/// <summary>Parolni xavfsiz xeshlash (PBKDF2). Parolning o'zi hech qachon saqlanmaydi.</summary>
public interface IPasswordHasher
{
    string Hash(string password);

    /// <param name="needsRehash">Xesh eski algoritm/parametrlar bilan yaratilgan bo'lsa true.</param>
    bool Verify(string passwordHash, string password, out bool needsRehash);
}
