using DormPaymentSystem.API.Controller.AuthController;
using DormPaymentSystem.API.DTOs.Response;
using DormPaymentSystem.API.Middleware;
using DormPaymentSystem.Core.common;
using DormPaymentSystem.Core.Enums;
using DormPaymentSystem.Core.Interfaces;
using Microsoft.AspNetCore.Mvc;

namespace DormPaymentSystem.API.Controller.App
{

    public class MyPaymentController : AppControllerBase
    {

        private readonly IPaymentService _paymentService;
        private readonly IReservationService _reservationService;


        public MyPaymentController(IPaymentService paymentService, IReservationService reservationService)
        {
            _paymentService = paymentService;
            _reservationService = reservationService;
        }


        [HttpGet("my-payments")]
        public async Task<IActionResult> GetMyPayments(
            [FromQuery] PaymentStatus? status,
            [FromQuery] int pageIndex = 1,
            [FromQuery] int pageSize = 10
        )
        {
            var studentId = GetCurrentStudentId();

            // never trust paging values from the client: keep them in a safe range
            if (pageIndex < 1) pageIndex = 1;
            if (pageSize < 1) pageSize = 10;
            if (pageSize > 50) pageSize = 50;

            // get the active reservation for the student

            var reservation = await _reservationService.GetActiveReservationByStudentIdAsync(studentId);

            // no active reservation = nothing to show (not an error): empty list, same shape
            if (reservation == null)
                return Ok(new Response<IEnumerable<PaymentResponse>>(
                    new List<PaymentResponse>(),
                    new Pagination(pageSize, pageIndex, 0)));

            var (payments, totalCount) = await _paymentService.GetAllPaymentsAsync(
                reservationId: reservation.Id,
                status: status,
                pageIndex: pageIndex,
                pageSize: pageSize

            );

            var pagination = new Pagination(pageSize, pageIndex, totalCount);
            return Ok(new Response<IEnumerable<PaymentResponse>>(payments.Select(p => new PaymentResponse(p)).ToList(), pagination));
        }

        [HttpGet("pending")]

        public async Task<IActionResult> GetMyPendingPayments(
        )
        {

            var studentId = GetCurrentStudentId();

            // get the active reservation for the student 

            var reservation = await _reservationService.GetActiveReservationByStudentIdAsync(studentId);

            // no active reservation = no pending payments (empty list, not an error)
            if (reservation == null)
                return Ok(new Response<IEnumerable<PaymentResponse>>(new List<PaymentResponse>()));

            var (payments, _) = await _paymentService.GetAllPaymentsAsync(
                reservationId: reservation.Id,
                status: PaymentStatus.Pending,
                pageIndex: 1,
                pageSize: 100
            );

            return Ok(new Response<IEnumerable<PaymentResponse>>(payments.Select(p => new PaymentResponse(p)).ToList()));
        }

        // get summary of total amount 
        [HttpGet("summary")]
        public async Task<IActionResult> GetSummary()
        {
            var studentId = GetCurrentStudentId();

            // get the active reservation for the student

            var reservation = await _reservationService.GetActiveReservationByStudentIdAsync(studentId);

            // no active reservation = nothing to sum: a summary with all numbers at 0
            if (reservation == null)
                return Ok(new Response<PaymentSummaryResponse>(new PaymentSummaryResponse()));

            var (payments, _) = await _paymentService.GetAllPaymentsAsync(
                reservationId: reservation.Id,
                pageSize: 1000
            );
            // amount 
            var totalExpected = payments.Sum(p => p.Amount); // ALL generated invoices
            var TotalPaid = payments.Where(p => p.Status == PaymentStatus.Paid).Sum(p => p.Amount);
            var TotalPending = payments.Where(p => p.Status == PaymentStatus.Pending).Sum(p => p.Amount);
            var TotalOverdue = payments.Where(p => p.Status == PaymentStatus.Overdue).Sum(p => p.Amount);

            var summary = new PaymentSummaryResponse
            {
                TotalPaid = TotalPaid,
                TotalPending = TotalPending,
                TotalOverdue = TotalOverdue,
                PendingCount = payments.Count(p => p.Status == PaymentStatus.Pending),
                OverdueCount = payments.Count(p => p.Status == PaymentStatus.Overdue),
                PaidCount = payments.Count(p => p.Status == PaymentStatus.Paid),
                TotalExpected = totalExpected,
                RemainingBalance = totalExpected - TotalPaid
            };

            return Ok(new Response<PaymentSummaryResponse>(summary));
        }


        [HttpGet("{id:int}")]
        public async Task<IActionResult> GetById(int id)
        {
            var studentId = GetCurrentStudentId();
            var payment = await _paymentService.GetPaymentByIdAsync(id, studentId);
            return Ok(new Response<PaymentResponse>(new PaymentResponse(payment)));
        }

    }
}