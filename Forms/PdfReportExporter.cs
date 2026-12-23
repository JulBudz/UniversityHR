
using System.Data;
using System.Globalization;
using QuestPDF.Fluent;
using QuestPDF.Helpers;
using QuestPDF.Infrastructure;

namespace UniversityHR.Forms;

public static class PdfReportExporter
{
    public static void Export(
        DataTable data,
        string reportTitle,
        string filePath)
    {
        // Учебное использование QuestPDF
        QuestPDF.Settings.License = LicenseType.Community;

        Document.Create(document =>
        {
            document.Page(page =>
            {
                page.Size(PageSizes.A4.Landscape());
                page.Margin(25);
                page.DefaultTextStyle(x => x.FontSize(8));

                page.Header().Column(column =>
                {
                    column.Item()
                        .Text("UniversityHR")
                        .FontSize(20)
                        .Bold()
                        .FontColor(Colors.Blue.Darken2);

                    column.Item()
                        .Text("Информационная система управления кадрами")
                        .FontSize(10)
                        .FontColor(Colors.Grey.Darken1);

                    column.Item()
                        .PaddingTop(10)
                        .Text(reportTitle)
                        .FontSize(15)
                        .Bold();

                    column.Item()
                        .PaddingBottom(10)
                        .Text($"Дата формирования: {DateTime.Now:dd.MM.yyyy HH:mm}")
                        .FontSize(9);
                });

                page.Content().Column(content =>
                {
                    if (data.Columns.Count == 0)
                    {
                        content.Item().Text("Нет данных для отображения.");
                        return;
                    }

                    if (data.Rows.Count == 0)
                    {
                        content.Item().Text("По выбранному запросу записи не найдены.");
                        return;
                    }

                    content.Item().Table(table =>
                    {
                        table.ColumnsDefinition(columns =>
                        {
                            foreach (DataColumn col in data.Columns)
                                columns.RelativeColumn();
                        });

                        table.Header(header =>
                        {
                            foreach (DataColumn col in data.Columns)
                            {
                                header.Cell()
                                    .Element(HeaderStyle)
                                    .Text(col.ColumnName);
                            }
                        });

                        foreach (DataRow row in data.Rows)
                        {
                            foreach (DataColumn col in data.Columns)
                            {
                                string value = row[col] == DBNull.Value
                                    ? "—"
                                    : Convert.ToString(
                                        row[col],
                                        CultureInfo.CurrentCulture) ?? "";

                                table.Cell()
                                    .Element(CellStyle)
                                    .Text(value);
                            }
                        }
                    });

                    content.Item()
                        .PaddingTop(12)
                        .AlignRight()
                        .Text($"Всего записей: {data.Rows.Count}")
                        .Bold();
                });


                page.Footer()
                    .AlignCenter()
                    .DefaultTextStyle(x =>
                        x.FontSize(8).FontColor(Colors.Grey.Darken1))
                    .Text(text =>
                    {
                        text.Span("UniversityHR  |  Страница ");
                        text.CurrentPageNumber();
                        text.Span(" из ");
                        text.TotalPages();
                    });

            });
        }).GeneratePdf(filePath);
    }

    private static IContainer HeaderStyle(IContainer container)
    {
        return container
            .Background(Colors.Blue.Darken2)
            .Border(0.5f)
            .BorderColor(Colors.Grey.Lighten1)
            .Padding(5)
            .DefaultTextStyle(x =>
                x.FontColor(Colors.White).Bold().FontSize(8));
    }

    private static IContainer CellStyle(IContainer container)
    {
        return container
            .Border(0.5f)
            .BorderColor(Colors.Grey.Lighten2)
            .Padding(5);
    }
}
