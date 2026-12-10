namespace EduCheck.Application.DTOs.Similarity;

/// <summary>O'xshashlik darajasi: o'qituvchi diqqatini qaratish uchun signal, ayblov emas.</summary>
public enum SimilarityLevel
{
    Medium = 1,
    High = 2
}

public sealed record SimilarityStudentDto(Guid StudentId, string FullName, Guid SubmissionId, int AttemptNumber, DateTime SubmittedAtUtc);

/// <param name="Similarity">O'xshashlik foizi (0–100).</param>
/// <param name="MatchedFragments">Umumiy kod bo'laklari soni.</param>
public sealed record SimilarityPairDto(
    SimilarityStudentDto First,
    SimilarityStudentDto Second,
    decimal Similarity,
    int MatchedFragments,
    SimilarityLevel Level);

/// <summary>
/// Topshiriq bo'yicha o'xshash yechimlar. Har bir talabaning oxirgi urinishi solishtiriladi.
/// <see cref="SkippedShort"/>: juda qisqa bo'lgani uchun solishtirilmagan yechimlar.
/// </summary>
public sealed record SimilarityReportDto(
    Guid AssignmentId,
    string Title,
    int ComparedSubmissions,
    int SkippedShort,
    decimal MinSimilarity,
    IReadOnlyList<SimilarityPairDto> Pairs,
    DateTime GeneratedAtUtc);

public sealed record LineRangeDto(int Start, int End);

/// <summary>Ikki yechimni yonma-yon ko'rish: mos kelgan qatorlar belgilanadi.</summary>
public sealed record SimilarityComparisonDto(
    SimilarityStudentDto First,
    SimilarityStudentDto Second,
    string FirstSource,
    string SecondSource,
    IReadOnlyList<LineRangeDto> FirstLines,
    IReadOnlyList<LineRangeDto> SecondLines,
    decimal Similarity);
