using System.Globalization;
using System.Text;
using ClosedXML.Excel;
using DormPaymentSystem.Core.Interfaces;
using DormPaymentSystem.Data.Repositories;
using static DormPaymentSystem.Core.Exceptions.AppException;

namespace DormPaymentSystem.Core.Services
{
    // Why a separate class: PaymentService keeps the payment rules,
    // this class only turns payment rows into files (CSV, Excel, later PDF).
    public class PaymentExportService : IPaymentExportService
    {
        private readonly IPaymentRepository _paymentRepository;

        public PaymentExportService(IPaymentRepository paymentRepository)
        {
            _paymentRepository = paymentRepository;
        }


        // csv
        public async Task<byte[]> ExportPaymentsCsvAsync(DateTime start, DateTime end)
        {
            if (start >= end)
            {
                throw new AppValidationException("startDate must be before endDate.");
            }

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


        // excel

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
    }
}
