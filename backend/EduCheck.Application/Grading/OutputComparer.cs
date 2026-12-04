namespace EduCheck.Application.Grading;

/// <summary>
/// Kutilgan va haqiqiy chiqishni deterministik solishtirish.
/// Qator oxiridagi bo'sh joylar, oxirgi bo'sh qatorlar va Windows qator oxirlari (\r\n) e'tiborga olinmaydi;
/// qator ichidagi bo'sh joylar va harflar katta-kichikligi muhim.
/// </summary>
public static class OutputComparer
{
    public static bool AreEqual(string? expected, string? actual) => Normalize(expected) == Normalize(actual);

    public static string Normalize(string? text)
    {
        if (string.IsNullOrEmpty(text))
        {
            return string.Empty;
        }

        var lines = text.Replace("\r\n", "\n").Replace('\r', '\n').Split('\n').Select(l => l.TrimEnd());
        return string.Join('\n', lines).TrimEnd('\n');
    }
}
