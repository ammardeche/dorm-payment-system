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
            _logger.LogInformation("job started {count} reservations ", reservations.Count);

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

            var overdueCount = await _paymentService.MarkOverduePaymentsAsync();
            _logger.LogInformation("Job finished. Total: {Total}, Failed: {Failed}, Overdue: {Overdue}",
            reservations.Count, failed, overdueCount);

        }
    }
}