namespace DormPaymentSystem.Core.Interfaces
{
    // Builds downloadable files (CSV, Excel) from payment data.
    // Separate from IPaymentService: payment rules and file formatting are two different jobs.
    public interface IPaymentExportService
    {
        // CSV text as bytes (UTF-8 with BOM, ';' separator)
        Task<byte[]> ExportPaymentsCsvAsync(DateTime start, DateTime end);

        // real .xlsx file as bytes (styled header, number and date formats)
        Task<byte[]> ExportPaymentsExcelAsync(DateTime start, DateTime end);

        // PDF

        Task<byte[]> ExportMonthlyReportPdfAsync(int year, int month);

    }
}
