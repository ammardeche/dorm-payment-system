using System.Globalization;
using System.Text;
using ClosedXML.Excel;
using DormPaymentSystem.Core.Interfaces;
using DormPaymentSystem.Data.Repositories;
using QuestPDF.Fluent;
using QuestPDF.Helpers;
using QuestPDF.Infrastructure;
using static DormPaymentSystem.Core.Exceptions.AppException;

namespace DormPaymentSystem.Core.Services
{
    // Why a separate class: PaymentService keeps the payment rules,
    // this class only turns payment rows into files (CSV, Excel, PDF).
    public class PaymentExportService : IPaymentExportService
    {
        private readonly IPaymentRepository _paymentRepository;

        // runs once: QuestPDF is free for personal and small projects (Community license)
        static PaymentExportService()
        {
            QuestPDF.Settings.License = LicenseType.Community;
        }

        public PaymentExportService(IPaymentRepository paymentRepository)
        {
            _paymentRepository = paymentRepository;
        }

        // ---------------------------- CSV ----------------------------
        public async Task<byte[]> ExportPaymentsCsvAsync(DateTime start, DateTime end)
        {
            if (start >= end)
                throw new AppValidationException("startDate must be before endDate.");

            var rows = await _paymentRepository.GetPaidForExport(start, end);

            var sb = new StringBuilder();
            sb.AppendLine("Student;Receipt;Amount;Method;Month;Year;PaymentDate");
            foreach (var row in rows)
            {
                sb.AppendLine(string.Join(";",
                    Escape(row.StudentName),
                    Escape(row.ReceiptNumber),
                    row.Amount.ToString("0.00", CultureInfo.InvariantCulture),
                    row.Method?.ToString() ?? "",
                    row.Month,
                    row.Year,
                    row.PaymentDate.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture)));
            }

            // BOM = 3 bytes at the start, so Excel shows ą, ł correctly
            var utf8 = new UTF8Encoding(encoderShouldEmitUTF8Identifier: true);
            var bom = utf8.GetPreamble();
            var body = utf8.GetBytes(sb.ToString());

            return bom.Concat(body).ToArray();
        }

        private static string Escape(string? value)
        {
            if (string.IsNullOrEmpty(value)) return "";

            // a value with ; or " or a new line must be wrapped in "..."
            if (value.Contains(';') || value.Contains('"') || value.Contains('\n'))
                return "\"" + value.Replace("\"", "\"\"") + "\"";

            return value;
        }

        // ---------------------------- Excel ----------------------------
        public async Task<byte[]> ExportPaymentsExcelAsync(DateTime start, DateTime end)
        {
            if (start >= end)
                throw new AppValidationException("startDate must be before endDate.");

            var rows = await _paymentRepository.GetPaidForExport(start, end);

            using var workbook = new XLWorkbook();
            var ws = workbook.Worksheets.Add("Payments");

            var headers = new[] { "Student", "Receipt", "Amount", "Method", "Month", "Year", "Payment date" };
            for (int i = 0; i < headers.Length; i++)
                ws.Cell(1, i + 1).Value = headers[i];

            var header = ws.Range(1, 1, 1, headers.Length);
            header.Style.Font.Bold = true;
            header.Style.Font.FontColor = XLColor.White;
            header.Style.Fill.BackgroundColor = XLColor.FromHtml("#1F4E79");

            var r = 2;
            foreach (var row in rows)
            {
                ws.Cell(r, 1).Value = row.StudentName;
                ws.Cell(r, 2).Value = row.ReceiptNumber;
                ws.Cell(r, 3).Value = row.Amount;
                ws.Cell(r, 3).Style.NumberFormat.Format = "#,##0.00";
                ws.Cell(r, 4).Value = row.Method?.ToString() ?? "";
                ws.Cell(r, 5).Value = row.Month;
                ws.Cell(r, 6).Value = row.Year;
                ws.Cell(r, 7).Value = row.PaymentDate;
                ws.Cell(r, 7).Style.DateFormat.Format = "yyyy-mm-dd";
                r++;
            }

            if (rows.Count > 0)   // a table needs at least one data row
            {
                var table = ws.Range(1, 1, r - 1, headers.Length).CreateTable("Payments");
                table.Theme = XLTableTheme.TableStyleMedium2;   // blue header + striped rows
                table.ShowRowStripes = true;

                // total row at the bottom
                table.ShowTotalsRow = true;
                table.Field("Student").TotalsRowLabel = "Total";
                table.Field("Amount").TotalsRowFunction = XLTotalsRowFunction.Sum;
                ws.Cell(r, 3).Style.NumberFormat.Format = "#,##0.00";
            }

            ws.Column(3).Style.NumberFormat.Format = "#,##0.00";
            ws.Column(7).Style.DateFormat.Format = "yyyy-mm-dd";
            ws.Columns().AdjustToContents();
            ws.SheetView.FreezeRows(1);

            using var stream = new MemoryStream();
            workbook.SaveAs(stream);
            return stream.ToArray();
        }

        // ---------------------------- PDF ----------------------------
        public async Task<byte[]> ExportMonthlyReportPdfAsync(int year, int month)
        {
            if (year < 2000 || year > 2100)
                throw new AppValidationException("year must be between 2000 and 2100.");
            if (month < 1 || month > 12)
                throw new AppValidationException("month must be between 1 and 12.");

            var start = new DateTime(year, month, 1);
            var end = start.AddMonths(1);                       // exclusive end

            var rows = await _paymentRepository.GetPaidForExport(start, end);
            var overdue = await _paymentRepository.GetOverdueSummary();   // today's numbers
            var collected = rows.Sum(r => r.Amount);

            var pdf = QuestPDF.Fluent.Document.Create(container =>
            {
                container.Page(page =>
                {
                    page.Size(PageSizes.A4);
                    page.Margin(30);
                    page.DefaultTextStyle(x => x.FontSize(11));

                    page.Header().Text($"Monthly payments report {month:00}/{year}")
                        .FontSize(20).SemiBold();

                    page.Content().PaddingVertical(15).Column(col =>
                    {
                        col.Spacing(15);

                        // 3 boxes in one row
                        col.Item().Row(row =>
                        {
                            row.Spacing(10);
                            row.RelativeItem().Element(c => Box(c, "Collected", Money(collected)));
                            row.RelativeItem().Element(c => Box(c, "Overdue total (today)", Money(overdue.OverdueTotal)));
                            row.RelativeItem().Element(c => Box(c, "Overdue students (today)", overdue.OverdueStudents.ToString()));
                        });

                        if (rows.Count == 0)
                        {
                            col.Item().Text("No payments in this month.");
                            return;
                        }

                        // the table
                        col.Item().Table(table =>
                        {
                            table.ColumnsDefinition(c =>
                            {
                                c.RelativeColumn(3);   // student
                                c.RelativeColumn(3);   // receipt
                                c.RelativeColumn(2);   // amount
                                c.RelativeColumn(2);   // date
                            });

                            table.Header(h =>
                            {
                                h.Cell().Background(Colors.Blue.Darken3).Padding(5).Text("Student").FontColor(Colors.White).SemiBold();
                                h.Cell().Background(Colors.Blue.Darken3).Padding(5).Text("Receipt").FontColor(Colors.White).SemiBold();
                                h.Cell().Background(Colors.Blue.Darken3).Padding(5).AlignRight().Text("Amount").FontColor(Colors.White).SemiBold();
                                h.Cell().Background(Colors.Blue.Darken3).Padding(5).Text("Date").FontColor(Colors.White).SemiBold();
                            });

                            for (int i = 0; i < rows.Count; i++)
                            {
                                var r = rows[i];
                                var bg = i % 2 == 0 ? Colors.White : Colors.Grey.Lighten4;   // striped rows

                                table.Cell().Background(bg).Padding(5).Text(r.StudentName);
                                table.Cell().Background(bg).Padding(5).Text(r.ReceiptNumber);
                                table.Cell().Background(bg).Padding(5).AlignRight().Text(Money(r.Amount));
                                table.Cell().Background(bg).Padding(5).Text(r.PaymentDate.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture));
                            }

                            // total row
                            table.Cell().ColumnSpan(2).Padding(5).Text("Total").SemiBold();
                            table.Cell().Padding(5).AlignRight().Text(Money(collected)).SemiBold();
                            table.Cell();
                        });
                    });

                    page.Footer().AlignCenter().Text(t =>
                    {
                        t.Span("Page ");
                        t.CurrentPageNumber();
                    });
                });
            }).GeneratePdf();

            return pdf;
        }

        private static void Box(IContainer c, string title, string value)
        {
            c.Border(1).BorderColor(Colors.Grey.Lighten1).Padding(10).Column(col =>
            {
                col.Item().Text(title).FontSize(9).FontColor(Colors.Grey.Darken1);
                col.Item().Text(value).FontSize(16).SemiBold();
            });
        }

        private static string Money(decimal value) =>
            value.ToString("0.00", CultureInfo.InvariantCulture) + " PLN";
    }
}