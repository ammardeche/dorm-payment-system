using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Security.Cryptography.X509Certificates;
using System.Text;
using System.Threading.Tasks;
using ClosedXML.Excel;
using DormPaymentSystem.Core.Entities;
using DormPaymentSystem.Core.Enums;
using DormPaymentSystem.Core.Interfaces;
using DormPaymentSystem.Core.Rules;
using DormPaymentSystem.Data.Interfaces;
using DormPaymentSystem.Data.Repositories;
using static DormPaymentSystem.Core.Exceptions.AppException;

namespace DormPaymentSystem.Core.Services
{
    public class PaymentService : IPaymentService
    {

        private readonly IPaymentRepository _paymentRepository;
        private readonly IReservationRepository _reservationRepository;
        private readonly IDormitorySettingsRepository _settingsRepository;
        private readonly INotificationService _notificationService;
        private readonly IUnitOfWork _unitOfWork;

        // no longer needs IStudentRepository or IGuestRepository
        // payment only knows its ReservationId
        public PaymentService(
            IDormitorySettingsRepository settingsRepository,
            IPaymentRepository paymentRepository,
            IReservationRepository reservationRepository,
            INotificationService notificationService,
            IUnitOfWork unitOfWork

            )
        {
            _paymentRepository = paymentRepository;
            _reservationRepository = reservationRepository;
            _settingsRepository = settingsRepository;
            _unitOfWork = unitOfWork;
            _notificationService = notificationService;
        }

        public async Task<(IEnumerable<Payment> Items, int TotalCount)> GetAllPaymentsAsync(
            int? reservationId = null,
            PaymentStatus? status = null,
            DateTime? startDate = null,
            DateTime? endDate = null,
            string? receivedById = null,
            bool? dueToday = null,
            int pageIndex = 1,
            int pageSize = 10)
        {
            if (pageIndex < 1) pageIndex = 1;
            if (pageSize < 1) pageSize = 10;
            if (pageSize > 100) pageSize = 100;

            return await _paymentRepository.GetAllPayments(
                reservationId, status, startDate,
                endDate, receivedById, dueToday,
                pageIndex, pageSize);
        }

        public async Task<Payment?> GetPaymentByIdAsync(int id)
        {
            var payment = await _paymentRepository.GetPaymentById(id);
            if (payment == null)
                throw new AppNotFoundException("Payment not found.");
            return payment;
        }

        public async Task<Payment?> GetPaymentByReceiptNumberAsync(string receiptNumber)
        {
            var payment = await _paymentRepository.GetPaymentByReceiptNumber(receiptNumber);
            if (payment == null)
                throw new AppNotFoundException($"Payment '{receiptNumber}' not found.");
            return payment;
        }

        // receptionist marks an existing pending payment as paid
        // payments are created by ReservationService — not here
        public async Task<Payment> MarkAsPaidAsync(
            int paymentId,
            PaymentMethod method,
            string receivedByUserId)
        {
            var payment = await _paymentRepository.GetPaymentById(paymentId);
            if (payment == null)
                throw new AppNotFoundException("Payment not found.");

            if (payment.Status == PaymentStatus.Paid)
                throw new AppConflictException("Payment is already paid.");

            // calculate days late
            var daysLate = (int)Math.Max(
                0, (DateTime.UtcNow - payment.DueDate).TotalDays);

            payment.Status = PaymentStatus.Paid;
            payment.Method = method;
            payment.ReceivedById = receivedByUserId;
            payment.PaymentDate = DateTime.UtcNow;
            payment.DaysLate = daysLate;
            payment.UpdatedAt = DateTime.UtcNow;

            return await _paymentRepository.UpdatePayment(payment);
        }

        public async Task<Payment> UpdatePaymentAsync(
            int id,
            decimal? amount,
            PaymentMethod? method,
            PaymentStatus? status,
            string? note)
        {
            var payment = await _paymentRepository.GetPaymentById(id);
            if (payment == null)
                throw new AppNotFoundException("Payment not found.");

            if (amount.HasValue)
            {
                if (amount.Value <= 0)
                    throw new AppValidationException("Amount must be greater than 0.");
                payment.Amount = amount.Value;
            }

            if (method.HasValue) payment.Method = method.Value;
            if (status.HasValue) payment.Status = status.Value;
            if (note != null) payment.Note = note;

            payment.UpdatedAt = DateTime.UtcNow;

            return await _paymentRepository.UpdatePayment(payment);
        }

        public async Task<bool> DeletePaymentAsync(int id, string deletedById)
        {
            var payment = await _paymentRepository.GetPaymentById(id);
            if (payment == null)
                throw new AppNotFoundException("Payment not found.");

            if (payment.Status == PaymentStatus.Paid)
                throw new AppValidationException("Cannot delete a paid payment.");

            payment.DeletedById = deletedById;
            return await _paymentRepository.DeletePayment(payment);
        }

        public async Task<decimal> GetTotalCollectedAsync(DateTime startDate, DateTime endDate)
        {
            if (startDate >= endDate)
                throw new AppValidationException("Start date must be before end date.");

            return await _paymentRepository.GetTotalCollected(startDate, endDate);

        }

        // thin method on purpose: there is no business rule here, only the numbers from the repository
        public async Task<OverdueSummaryResponse> GetOverdueSummaryAsync()
        {
            return await _paymentRepository.GetOverdueSummary();
        }

        public async Task<bool> PaymentExistsAsync(int id)
        {
            return await _paymentRepository.PaymentExists(id);
        }

        public async Task<bool> HasPaidForMonthAsync(int reservationId, int month, int year)
        {
            return await _paymentRepository.PaymentExistsForMonth(
                reservationId, month, year);
        }

        public async Task RebuildPaymentsAsync(int reservationId)
        {
            await EnsureMonthlyPaymentsAsync(reservationId);
        }
        public async Task EnsureMonthlyPaymentsAsync(int reservationId)
        {
            var reservation = await _reservationRepository.GetReservationById(reservationId);
            if (reservation == null) return;

            if (reservation.Type != ReservationType.StudentStay)
                return;

            if (reservation.RateSnapshot <= 0)
                throw new AppValidationException(
                    $"Reservation {reservation.Id} has an invalid rate ({reservation.RateSnapshot}).");

            var settings = await _settingsRepository.GetCurrentSettings();
            if (settings == null) return;

            var start = new DateTime(reservation.CheckIn.Year, reservation.CheckIn.Month, 1);
            var now = DateTime.UtcNow;
            var end = new DateTime(now.Year, now.Month, 1);

            for (var date = start; date <= end; date = date.AddMonths(1))
            {
                var exists = await _paymentRepository
                    .PaymentExistsForMonth(reservation.Id, date.Month, date.Year);

                if (exists) continue;

                await _paymentRepository.CreatePayment(new Payment
                {
                    ReservationId = reservation.Id,
                    Amount = PaymentRules.CalculateMonthAmount(reservation.CheckIn, reservation.RateSnapshot, date.Year, date.Month),
                    PaymentMonth = date.Month,
                    PaymentYear = date.Year,
                    DueDate = PaymentRules.CalculateDueDate(reservation.CheckIn, date.Year, date.Month),
                    Status = PaymentStatus.Pending,
                    ReceiptNumber = $"AUTO-{date:yyyyMM}-{reservation.StudentId}",
                    CreatedAt = DateTime.UtcNow,
                    BuildingId = reservation.BuildingId
                });
            }
        }

        public async Task<int> MarkOverduePaymentsAsync()
        {


            // set the today value 
            var today = DateTime.UtcNow.Date;
            // pass the today value to the overdue method to get the overdue payment
            var overduePayments = await _paymentRepository.GetOverduePayments(today);
            // set for each payment a status and daysleft

            foreach (var payment in overduePayments)
            {
                payment.Status = PaymentStatus.Overdue;
                payment.DaysLate = (today - payment.DueDate).Days;
            }
            await _paymentRepository.SaveChanges();


            return overduePayments.Count();

        }

        public async Task SendOverdueRemindersAsync(int reservationId)
        {
            var payments = await _paymentRepository.GetOverduePaymentsWithStudent(reservationId);

            var today = DateTime.UtcNow.Date;
            foreach (var payment in payments)
            {
                if (!PaymentRules.ShouldSendReminder(payment.LastReminderSentAt, today, 7))
                    continue;

                var student = payment.Reservation.Student;
                if (student == null)
                    continue;

                var title = "Payment overdue";
                var message = $"Your payment of {payment.Amount} zł for {payment.PaymentMonth}/{payment.PaymentYear} is overdue by {payment.DaysLate} days.";

                await _unitOfWork.ExecuteInTransactionAsync(async () =>
                {
                    await _notificationService.SendReminderNotificationAsync(
                        student.UserId, payment.BuildingId, title, message);

                    payment.LastReminderSentAt = today;
                    await _paymentRepository.UpdatePayment(payment);
                });
            }



        }

        public async Task<List<MonthlyTotal>> GetCollectedByMonthAsync(int year)
        {
            if (year < 2000 || year > 2100)
            {
                throw new AppValidationException("Year must be between 2000 and 2100.");
            }

            var rows = await _paymentRepository.GetCollectedByMonth(year);

            return Enumerable.Range(1, 12).Select(
                m => new MonthlyTotal
                {
                    Month = m,
                    Total = rows.FirstOrDefault(r => r.Month == m)?.Total ?? 0m

                }).ToList();
        }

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
                ws.Cell(r, 4).Value = row.Method?.ToString() ?? "";
                ws.Cell(r, 5).Value = row.Month;
                ws.Cell(r, 6).Value = row.Year;
                ws.Cell(r, 7).Value = row.PaymentDate;
                r++;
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

