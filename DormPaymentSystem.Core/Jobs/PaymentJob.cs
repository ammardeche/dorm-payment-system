using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using DormPaymentSystem.Core.Interfaces;
using Microsoft.Extensions.Logging;

namespace DormPaymentSystem.Core.Jobs
{
    public class PaymentJob
    {


        private readonly IReservationRepository _reservationRepository;
        private readonly IPaymentService _paymentService;
        private readonly ILogger<PaymentJob> _logger;



        public PaymentJob(
            IReservationRepository reservationRepository,
            IPaymentService paymentService,
            ILogger<PaymentJob> logger
            )
        {
            _reservationRepository = reservationRepository;
            _paymentService = paymentService;
            _logger = logger;
        }


        public async Task RunDailyAsync()
        {
            var reservations = await _reservationRepository.GetAllActiveStudentReservations();
            _logger.LogInformation("Job started. {Count} reservations", reservations.Count);

            // Phase 1: create the missing monthly payments
            int failed = 0;
            foreach (var reservation in reservations)
            {
                try
                {
                    await _paymentService.EnsureMonthlyPaymentsAsync(reservation.Id);
                }
                catch (Exception ex)
                {
                    _logger.LogError(ex, "Payment failed for reservation {Id}", reservation.Id);
                    failed++;
                }
            }

            // Phase 2: mark late payments (this updates Status and DaysLate)
            var overdueCount = await _paymentService.MarkOverduePaymentsAsync();

            // Phase 3: send reminders. After phase 2, so Status and DaysLate are fresh
            int reminderFailed = 0;
            foreach (var reservation in reservations)
            {
                try
                {
                    await _paymentService.SendOverdueRemindersAsync(reservation.Id);
                }
                catch (Exception ex)
                {
                    _logger.LogError(ex, "Reminder failed for reservation {Id}", reservation.Id);
                    reminderFailed++;
                }
            }

            _logger.LogInformation(
                "Job finished. Total: {Total}, Failed: {Failed}, Overdue: {Overdue}, ReminderFailed: {ReminderFailed}",
                reservations.Count, failed, overdueCount, reminderFailed);

        }
    }
}