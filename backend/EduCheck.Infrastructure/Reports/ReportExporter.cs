using System.Globalization;
using ClosedXML.Excel;
using EduCheck.Application.Interfaces.Reports;
using QuestPDF.Fluent;
using QuestPDF.Helpers;
using QuestPDF.Infrastructure;

namespace EduCheck.Infrastructure.Reports;

/// <summary>
/// Excel (ClosedXML, MIT) va PDF (QuestPDF, Community litsenziyasi: ta'lim va kichik tashkilotlar uchun bepul) hisobotlar.
/// </summary>
public sealed class ReportExporter : IReportExporter
{
    static ReportExporter()
    {
        QuestPDF.Settings.License = LicenseType.Community;
    }

    public ReportFile Export(ReportTable table, ReportFormat format, string fileNameWithoutExtension) => format switch
    {
        ReportFormat.Xlsx => new ReportFile(ToXlsx(table), "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet",
            fileNameWithoutExtension + ".xlsx"),
        ReportFormat.Pdf => new ReportFile(ToPdf(table), "application/pdf", fileNameWithoutExtension + ".pdf"),
        _ => throw new ArgumentOutOfRangeException(nameof(format))
    };

    private static byte[] ToXlsx(ReportTable table)
    {
        using var workbook = new XLWorkbook();
        var sheet = workbook.Worksheets.Add("Hisobot");
        sheet.Cell(1, 1).Value = table.Title;
        sheet.Cell(1, 1).Style.Font.SetBold().Font.SetFontSize(14);
        sheet.Cell(2, 1).Value = $"{table.Subtitle} · {table.GeneratedAtUtc:yyyy-MM-dd HH:mm} UTC";
        sheet.Cell(2, 1).Style.Font.SetItalic();

        const int headerRow = 4;
        for (var c = 0; c < table.Columns.Count; c++)
        {
            var cell = sheet.Cell(headerRow, c + 1);
            cell.Value = table.Columns[c];
            cell.Style.Font.SetBold().Fill.SetBackgroundColor(XLColor.FromHtml("#E8EEF9"));
        }

        for (var r = 0; r < table.Rows.Count; r++)
        {
            for (var c = 0; c < table.Rows[r].Count; c++)
            {
                var cell = sheet.Cell(headerRow + 1 + r, c + 1);
                switch (table.Rows[r][c])
                {
                    case null:
                        break;
                    case int i:
                        cell.Value = i;
                        break;
                    case decimal d:
                        cell.Value = d;
                        cell.Style.NumberFormat.Format = "0.##";
                        break;
                    case DateTime dt:
                        cell.Value = dt;
                        cell.Style.DateFormat.Format = "yyyy-mm-dd hh:mm";
                        break;
                    case var other:
                        cell.Value = other.ToString();
                        break;
                }
            }
        }

        if (table.Rows.Count > 0)
        {
            sheet.Range(headerRow, 1, headerRow + table.Rows.Count, table.Columns.Count).SetAutoFilter();
        }

        sheet.SheetView.FreezeRows(headerRow);
        sheet.Columns().AdjustToContents(headerRow, headerRow + table.Rows.Count, 8, 60);

        using var stream = new MemoryStream();
        workbook.SaveAs(stream);
        return stream.ToArray();
    }

    private static byte[] ToPdf(ReportTable table)
    {
        var landscape = table.Columns.Count > 6;
        return Document.Create(document => document.Page(page =>
        {
            page.Size(landscape ? PageSizes.A4.Landscape() : PageSizes.A4);
            page.Margin(28);
            page.DefaultTextStyle(t => t.FontSize(9));

            page.Header().Column(col =>
            {
                col.Item().Text(table.Title).FontSize(15).Bold();
                col.Item().Text($"{table.Subtitle} · {table.GeneratedAtUtc:yyyy-MM-dd HH:mm} UTC").FontColor(Colors.Grey.Darken1);
                col.Item().PaddingBottom(8);
            });

            page.Content().Table(t =>
            {
                t.ColumnsDefinition(columns =>
                {
                    for (var c = 0; c < table.Columns.Count; c++)
                    {
                        // Ism ustuni kengroq, raqamli ustunlar tor.
                        if (c == 1)
                        {
                            columns.RelativeColumn(3);
                        }
                        else
                        {
                            columns.RelativeColumn();
                        }
                    }
                });

                t.Header(header =>
                {
                    foreach (var column in table.Columns)
                    {
                        header.Cell().Background(Colors.Blue.Lighten5).Padding(4).Text(column).Bold();
                    }
                });

                for (var r = 0; r < table.Rows.Count; r++)
                {
                    var background = r % 2 == 0 ? Colors.White : Colors.Grey.Lighten5;
                    foreach (var value in table.Rows[r])
                    {
                        t.Cell().Background(background).BorderBottom(0.5f).BorderColor(Colors.Grey.Lighten2).Padding(4).Text(Format(value));
                    }
                }
            });

            page.Footer().AlignRight().Text(x =>
            {
                x.Span("EduCheck · ");
                x.CurrentPageNumber();
                x.Span(" / ");
                x.TotalPages();
            });
        })).GeneratePdf();
    }

    private static string Format(object? value) => value switch
    {
        null => "—",
        decimal d => d.ToString("0.##", CultureInfo.InvariantCulture),
        DateTime dt => dt.ToString("yyyy-MM-dd HH:mm", CultureInfo.InvariantCulture),
        _ => value.ToString() ?? string.Empty
    };
}
