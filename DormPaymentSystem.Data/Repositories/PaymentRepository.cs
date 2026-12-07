using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using DormPaymentSystem.Core.Entities;
using DormPaymentSystem.Core.Enums;
using DormPaymentSystem.Data.Data;
using Microsoft.EntityFrameworkCore;

namespace DormPaymentSystem.Data.Repositories
{
    public class PaymentRepository : IPaymentRepository
    {
        private readonly DormPaymentDbContext _context;
        public PaymentRepository(DormPaymentDbContext context)
        {
            _context = context;
        }

        public async Task<(IEnumerable<Payment> Items, int TotalCount)> GetAllPayments(
            int? reservationId = null,
            PaymentStatus? status = null,
            DateTime? startDate = null,
            DateTime? endDate = null,
            string? receivedById = null,
            bool? dueToday = null,
            int pageIndex = 1,
            int pageSize = 10)
        {
            var query = _context.Payments
                .AsNoTracking()
                .Include(p => p.Reservation)
                    .ThenInclude(r => r.Student)
                .Include(p => p.Reservation)
                    .ThenInclude(r => r.Guest)
                .Include(p => p.ReceivedBy)
                .Where(p => !p.IsDeleted)
                .AsQueryable();

            if (reservationId.HasValue)
                query = query.Where(p => p.ReservationId == reservationId.Value);

            if (status.HasValue)
                query = query.Where(p => p.Status == status.Value);

            if (startDate.HasValue)
                query = query.Where(p => p.CreatedAt >= startDate.Value);

            if (endDate.HasValue)
                query = query.Where(p => p.CreatedAt <= endDate.Value);

            if (!string.IsNullOrWhiteSpace(receivedById))
                query = query.Where(p => p.ReceivedById == receivedById);

            if (dueToday.HasValue && dueToday.Value)
                query = query.Where(p => p.DueDate.Date == DateTime.UtcNow.Date);

            var totalCount = await query.CountAsync();

            var items = await query
                .OrderByDescending(p => p.CreatedAt)
                .Skip((pageIndex - 1) * pageSize)
                .Take(pageSize)
                .ToListAsync();

            return (items, totalCount);
        }

        public async Task<Payment?> GetPaymentById(int id)
        {
            return await _context.Payments
                .Include(p => p.Reservation)
                    .ThenInclude(r => r.Student)
                .Include(p => p.Reservation)
                    .ThenInclude(r => r.Guest)
                .Include(p => p.ReceivedBy)
                .FirstOrDefaultAsync(p => p.Id == id && !p.IsDeleted);
        }

        public async Task<Payment?> GetPaymentByReceiptNumber(string receiptNumber)
        {
            return await _context.Payments
                .Include(p => p.Reservation)
                    .ThenInclude(r => r.Student)
                .Include(p => p.Reservation)
                    .ThenInclude(r => r.Guest)
                .Include(p => p.ReceivedBy)
                .FirstOrDefaultAsync(p => p.ReceiptNumber == receiptNumber && !p.IsDeleted);
        }

        public async Task<Payment> CreatePayment(Payment payment)
        {
            await _context.Payments.AddAsync(payment);
            await SaveChanges();
            return payment;
        }

        public async Task<Payment> UpdatePayment(Payment payment)
        {
            _context.Payments.Update(payment);
            await SaveChanges();
            return payment;
        }

        public async Task<bool> DeletePayment(Payment payment)
        {
            payment.IsDeleted = true;
            payment.DeletedAt = DateTime.UtcNow;
            _context.Payments.Update(payment);
            await SaveChanges();
            return true;
        }

        public async Task<bool> PaymentExists(int id)
        {
            return await _context.Payments
                .AnyAsync(p => p.Id == id && !p.IsDeleted);
        }

        // now checks by reservationId instead of studentId
        public async Task<bool> PaymentExistsForMonth(int reservationId, int month, int year)
        {
            return await _context.Payments
                .AnyAsync(p =>
                    p.ReservationId == reservationId &&
                    p.PaymentMonth == month &&
                    p.PaymentYear == year &&
                    !p.IsDeleted);
        }

        public async Task SaveChanges()
        {
            await _context.SaveChangesAsync();
        }

        public async Task<bool> HasUnpaidPayment(int studentId)
        {
            return await _context.Payments.AnyAsync(

                 p => p.Reservation.StudentId == studentId &&
                 p.Reservation.Type == ReservationType.StudentStay &&
                 !p.IsDeleted && p.Status != PaymentStatus.Paid
             );
        }

        public async Task<List<Payment>> GetOverduePayments(DateTime today)
        {
            return await _context.Payments.Where(
            p => (p.Status == PaymentStatus.Pending || p.Status == PaymentStatus.Overdue) && p.DueDate < today && !p.IsDeleted)
            .ToListAsync();
        }

        // Dashboard card "Overdue": 2 numbers, calculated by the DATABASE (not by loading all rows).
        // The global query filter already limits Payments to the current building.
        public async Task<OverdueSummaryResponse> GetOverdueSummary()
        {
            // one base query, used twice: overdue, not deleted, student stays only
            // (same rule as HasUnpaidPayment, so the card and the check-out rule agree)
            var overdue = _context.Payments
                .AsNoTracking()
                .Where(p => p.Status == PaymentStatus.Overdue
                         && !p.IsDeleted
                         && p.Reservation.Type == ReservationType.StudentStay);

            // SUM of an empty set is NULL in SQL. Casting to decimal? makes EF accept the NULL,
            // and "?? 0m" turns it into 0 (no overdue = 0 zl, not an exception)
            var total = await overdue.SumAsync(p => (decimal?)p.Amount) ?? 0m;

            // count DIFFERENT students: select the student id, Distinct, then Count
            var students = await overdue
                .Select(p => p.Reservation.StudentId)
                .Distinct()
                .CountAsync();

            return new OverdueSummaryResponse
            {
                OverdueStudents = students,
                OverdueTotal = total
            };
        }

        // we create this method why ? because if we use the getAllPayments we will receive 10 payment only with each request and we want to send reminder for all overdue payments for a specific reservation so we create this method to get all overdue payments for a specific reservation
        public async Task<List<Payment>> GetOverduePaymentsWithStudent(int reservationId)
        {
            return await _context.Payments.
            Include(p => p.Reservation)
            .ThenInclude(r => r.Student).Where(p => p.ReservationId == reservationId && p.Status == PaymentStatus.Overdue && !p.IsDeleted).ToListAsync();
        }

        public async Task<decimal> GetTotalCollected(DateTime start, DateTime end)
        {
            return await _context.Payments
            .Where(
                p => p.Status == PaymentStatus.Paid &&
                p.PaymentDate >= start && p.PaymentDate < end &&
                !p.IsDeleted
                )
            .SumAsync(p => (decimal?)p.Amount) ?? 0m;
        }

        public async Task<List<MonthlyTotal>> GetCollectedByMonth(int year)
        {
            var start = new DateTime(year, 1, 1);
            var end = new DateTime(year + 1, 1, 1);
            return await _context.Payments
            .Where(
              p => p.Status == PaymentStatus.Paid &&
              p.PaymentDate >= start &&
              p.PaymentDate < end &&
              !p.IsDeleted
              )
              .GroupBy(p => p.PaymentDate.Month)
              .Select(g => new MonthlyTotal { Month = g.Key, Total = g.Sum(p => p.Amount) })
              .OrderBy(x => x.Month)
              .ToListAsync();
        }

        public async Task<List<PaymentExportRow>> GetPaidForExport(DateTime start, DateTime end)
        {
            return await _context.Payments.Where(p =>
                p.Status == PaymentStatus.Paid &&
                p.PaymentDate >= start && p.PaymentDate < end &&
                p.Reservation.Type == ReservationType.StudentStay &&
                !p.IsDeleted
            )
            .OrderBy(p => p.PaymentDate)
            .Select(
                p => new PaymentExportRow
                {
                    StudentName = p.Reservation.Student.FirstName + " " + p.Reservation.Student.LastName,
                    ReceiptNumber = p.ReceiptNumber,
                    Amount = p.Amount,
                    Method = p.Method,
                    Month = p.PaymentMonth,
                    Year = p.PaymentYear,
                    PaymentDate = p.PaymentDate

                }
            ).ToListAsync();
        }
    }
}
