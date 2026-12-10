namespace EduCheck.Application.Interfaces.Reports;

public enum ReportFormat
{
    Xlsx = 1,
    Pdf = 2
}

/// <summary>Jadval ko'rinishidagi hisobot (baholar varag'i, reyting).</summary>
public sealed record ReportTable(
    string Title,
    string Subtitle,
    IReadOnlyList<string> Columns,
    IReadOnlyList<IReadOnlyList<object?>> Rows,
    DateTime GeneratedAtUtc);

public sealed record ReportFile(byte[] Content, string ContentType, string FileName);

/// <summary>Hisobotni Excel (ClosedXML) yoki PDF (QuestPDF) faylga aylantiradi. Infrastructure qatlamida.</summary>
public interface IReportExporter
{
    ReportFile Export(ReportTable table, ReportFormat format, string fileNameWithoutExtension);
}
