using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using DormPaymentSystem.Core.Entities;
using DormPaymentSystem.Core.Enums;
using DormPaymentSystem.Core.Interfaces;
using DormPaymentSystem.Core.Rules;
using DormPaymentSystem.Data.Interfaces;
using DormPaymentSystem.Data.Repositories;
using static DormPaymentSystem.Core.Exceptions.AppException;

namespace DormPaymentSystem.Core.Services
{
    public class ReservationService : IReservationService
    {
        private readonly IReservationRepository _reservationRepository;
        private readonly IStudentRepository _studentRepository;
        private readonly IGuestRepository _guestRepository;
        private readonly IRoomRepository _roomRepository;
        private readonly IInvitationRepository _invitationRepository;
        private readonly IDormitorySettingsRepository _settingsRepository;
        private readonly IPaymentRepository _paymentRepository;
        private readonly IPaymentService _paymentService;
        private readonly IUnitOfWork _unitOfWork;

        public ReservationService(

            IReservationRepository reservationRepository,
            IStudentRepository studentRepository,
            IGuestRepository guestRepository,
            IRoomRepository roomRepository,
            IInvitationRepository invitationRepository,
            IDormitorySettingsRepository settingsRepository,
            IPaymentRepository paymentRepository,
            IPaymentService paymentService,
            IUnitOfWork unitOfWork
            )
        {
            _reservationRepository = reservationRepository;
            _studentRepository = studentRepository;
            _guestRepository = guestRepository;
            _roomRepository = roomRepository;
            _invitationRepository = invitationRepository;
            _settingsRepository = settingsRepository;
            _paymentRepository = paymentRepository;
            _paymentService = paymentService;
            _unitOfWork = unitOfWork;
        }

        public async Task<(IEnumerable<Reservation> Items, int TotalCount)> GetAllReservationsAsync(
            int? studentId = null,
            int? guestId = null,
            int? roomId = null,
            ReservationType? type = null,
            ReservationStatus? status = null,
            int pageIndex = 1,
            int pageSize = 10)
        {
            if (pageIndex < 1) pageIndex = 1;
            if (pageSize < 1) pageSize = 10;
            if (pageSize > 100) pageSize = 100;

            return await _reservationRepository.GetAllReservations(
                studentId, guestId, roomId, type, status, pageIndex, pageSize);
        }

        public async Task<Reservation?> GetReservationByIdAsync(int id)
        {
            var reservation = await _reservationRepository.GetReservationById(id);
            if (reservation == null)
                throw new AppNotFoundException($"Reservation with id '{id}' not found.");
            return reservation;
        }

        public async Task<Reservation?> GetActiveReservationByStudentIdAsync(int studentId)
        {
            return await _reservationRepository.GetActiveReservationByStudentId(studentId);
        }

        public async Task<Reservation> CreateStudentReservationAsync(
            int studentId,
            int roomId,
            DateTime checkIn,
            string userId)
        {
            // 1. validate student
            var student = await _studentRepository.GetStudentById(studentId);
            if (student == null)
                throw new AppNotFoundException($"Student with id '{studentId}' not found.");

            if (!student.IsActive)
                throw new AppValidationException("Cannot create reservation for inactive student.");

            // 2. check no active reservation already
            var existing = await _reservationRepository
                .GetActiveReservationByStudentId(studentId);
            if (existing != null)
                throw new AppConflictException("Student already has an active reservation.");

            // 3. validate room
            var room = await _roomRepository.GetRoomById(roomId);
            if (room == null)
                throw new AppNotFoundException($"Room with id '{roomId}' not found.");

            if (room.CurrentOccupancy >= room.Capacity)
                throw new AppValidationException("Room is full.");

            // 4. get pricing
            var settings = await _settingsRepository.GetCurrentSettings();
            if (settings == null)
                throw new AppValidationException("Dormitory pricing not configured. Contact admin.");

            //  here we need to create a transaction to ensure that all operations are atomic and consistent. If any step fails, the entire operation should be rolled back to maintain data integrity.
            var monthlyRate = PaymentRules.GetMonthlyRate(
                  room.Capacity,
                doubleRate: settings.StudentDoubleRate,
                     singleRate: settings.StudentSingleRate);


            if (monthlyRate <= 0)
                throw new AppValidationException("Room rate is not configured. Contact admin.");
            Reservation reservation = null!;

            await _unitOfWork.ExecuteInTransactionAsync(async () =>
            {
                // 5. create reservation — CheckOut is null, we don't know when they leave
                reservation = new Reservation
                {
                    Type = ReservationType.StudentStay,
                    Status = ReservationStatus.Active,
                    StudentId = studentId,
                    RoomId = roomId,
                    CheckIn = checkIn,
                    CheckOut = null,            // unknown — set when student leaves
                    RateSnapshot = monthlyRate,
                    TotalAmount = 0             // grows each month as payments are added
                };

                await _reservationRepository.CreateReservation(reservation);

                // 6. create ONLY the first month payment
                var firstPayment = new Payment
                {
                    ReservationId = reservation.Id,
                    Amount = PaymentRules.CalculateMonthAmount(checkIn, reservation.RateSnapshot, checkIn.Year, checkIn.Month),
                    PaymentMonth = checkIn.Month,
                    PaymentYear = checkIn.Year,
                    DueDate = PaymentRules.CalculateDueDate(checkIn.Date, checkIn.Year, checkIn.Month),
                    Status = PaymentStatus.Pending,
                    ReceivedById = userId,
                    ReceiptNumber = GenerateReceiptNumber("STD", studentId, 0),
                    CreatedAt = DateTime.UtcNow,
                    BuildingId = reservation.BuildingId
                };



                await _paymentRepository.CreatePayment(firstPayment);
                // throw new Exception("Testing transaction rollback");
                await _paymentService.EnsureMonthlyPaymentsAsync(reservationId: reservation.Id);

                // 7. update room occupancy
                room.CurrentOccupancy += 1;
                if (room.CurrentOccupancy >= room.Capacity)
                    room.Status = RoomStatus.Full;
                await _roomRepository.UpdateRoom(room);

                // 8. update student room
                student.RoomId = roomId;
                await _studentRepository.UpdateStudent(student);
            });

            return reservation;
        }

        public async Task<Reservation> CreateGuestReservationAsync(
            int guestId,
            int roomId,
            DateTime checkIn,
            DateTime checkOut,
            string userId)
        {
            // 1. validate guest
            var guest = await _guestRepository.GetGuestById(guestId);
            if (guest == null)
                throw new AppNotFoundException($"Guest with id '{guestId}' not found.");

            // 2. check guest has no active reservation
            var existing = await _reservationRepository
                .GetActiveReservationByGuestId(guestId);
            if (existing != null)
                throw new AppConflictException("Guest already has an active reservation.");

            // 3. validate dates
            if (checkOut <= checkIn)
                throw new AppValidationException("Check-out must be after check-in.");

            // 4. validate room
            var room = await _roomRepository.GetRoomById(roomId);
            if (room == null)
                throw new AppNotFoundException($"Room with id '{roomId}' not found.");

            if (room.CurrentOccupancy >= room.Capacity)
                throw new AppValidationException("Room is full.");

            // 5. get pricing
            var settings = await _settingsRepository.GetCurrentSettings();
            if (settings == null)
                throw new AppValidationException(
                    "Dormitory pricing is not configured. Contact admin.");

            // 6. calculate nights and total
            var nights = (int)Math.Ceiling((checkOut - checkIn).TotalDays);
            if (nights < 1) nights = 1;

            Reservation reservation = null!;

            await _unitOfWork.ExecuteInTransactionAsync(async () =>
            {
                reservation = new Reservation
                {
                    Type = ReservationType.GuestStay,
                    Status = ReservationStatus.Active,
                    GuestId = guestId,
                    RoomId = roomId,
                    CheckIn = checkIn,
                    CheckOut = checkOut,
                    RateSnapshot = settings.GuestRatePerNight,
                    TotalAmount = settings.GuestRatePerNight * nights
                };

                await _reservationRepository.CreateReservation(reservation);

                // 7. create single payment for full stay
                var payment = new Payment
                {
                    ReservationId = reservation.Id,
                    Amount = reservation.TotalAmount,
                    PaymentMonth = checkIn.Month,
                    PaymentYear = checkIn.Year,
                    DueDate = checkIn,
                    Status = PaymentStatus.Pending,
                    ReceivedById = userId,
                    ReceiptNumber = GenerateReceiptNumber("GST", guestId, 0),
                    CreatedAt = DateTime.UtcNow
                };
                await _paymentRepository.CreatePayment(payment);

                // 8. update room occupancy
                room.CurrentOccupancy += 1;
                if (room.CurrentOccupancy >= room.Capacity)
                    room.Status = RoomStatus.Full;
                await _roomRepository.UpdateRoom(room);
            });

            return reservation;
        }

        public async Task<Reservation> CheckOutAsync(int reservationId)
        {
            var reservation = await _reservationRepository.GetReservationById(reservationId);
            if (reservation == null)
                throw new AppNotFoundException($"Reservation with id '{reservationId}' not found.");

            if (reservation.Status != ReservationStatus.Active)
                throw new AppValidationException("Reservation is not active.");


            if (reservation.Type == ReservationType.StudentStay && reservation.StudentId.HasValue)
            {
                // business rule: a student cannot leave while any payment is not paid.
                // 409 Conflict (not 422): the data is valid, but the CURRENT STATE of the
                // student (unpaid months) blocks the action. The receptionist fixes the state, then retries.
                if (await _paymentRepository.HasUnpaidPayment(reservation.StudentId.Value))
                {
                    throw new AppConflictException("Student has unpaid payments and cannot check out.");
                }
            }


            await _unitOfWork.ExecuteInTransactionAsync(
                async () =>
                {
                    // set checkout
                    reservation.Status = ReservationStatus.CheckedOut;
                    reservation.CheckOut = DateTime.UtcNow;
                    await _reservationRepository.UpdateReservation(reservation);

                    if (reservation.Type != ReservationType.InvitationStay)
                    {
                        var room = await _roomRepository.GetRoomById(reservation.RoomId);
                        if (room != null)
                        {
                            room.CurrentOccupancy = Math.Max(0, room.CurrentOccupancy - 1);
                            room.Status = room.CurrentOccupancy < room.Capacity
                                ? RoomStatus.Available
                                : RoomStatus.Full;
                            await _roomRepository.UpdateRoom(room);
                        }
                    }
                }
            );

            return reservation;
        }



        public async Task<Invitation> ApproveInvitationAsync(int invitationId)
        {

            // check the invitation
            var invitation = await _invitationRepository.GetInvitationById(invitationId);

            if (invitation == null)
                throw new AppNotFoundException("invitation does not exist ");

            // check the invitaion status 

            if (invitation.Status != InvitationStatus.Pending)
                throw new AppConflictException("invitation should be pending");

            // check if the student is active 
            var student = await _studentRepository.GetStudentById(invitation.InvitedByStudentId);
            if (student == null)
                throw new AppNotFoundException("student does not exist");
            if (!student.IsActive)
                throw new AppValidationException("student no longer is active ");

            var inviterReservation = await GetActiveReservationByStudentIdAsync(student.Id);
            if (inviterReservation == null)
            {
                throw new AppConflictException("The student has no active reservation, so there is no room for the guest.");
            }

            // get pricing BEFORE the transaction: if the rate is wrong, nothing is saved
            var settings = await _settingsRepository.GetCurrentSettings();
            if (settings == null)
                throw new AppValidationException("Dormitory pricing is not configured. Contact admin.");

            // guard: a 0 rate must never become an invitation reservation
            if (settings.InvitationRatePerNight <= 0)
                throw new AppValidationException("Invitation rate is not configured. Contact admin.");

            var checkIn = DateTime.UtcNow;
            var checkOut = checkIn.AddDays(1);

            // same formula as the guest stay: rate x nights (one night for now)
            var nights = (int)Math.Ceiling((checkOut - checkIn).TotalDays);

            Reservation reservation = null!;


            await _unitOfWork.ExecuteInTransactionAsync(async () =>
            {
                reservation = new Reservation
                {
                    Type = ReservationType.InvitationStay,
                    Status = ReservationStatus.Active,
                    GuestId = invitation.GuestId,
                    InvitationId = invitation.Id,
                    RoomId = inviterReservation.RoomId,
                    CheckIn = checkIn,
                    CheckOut = checkOut,
                    RateSnapshot = settings.InvitationRatePerNight,
                    TotalAmount = settings.InvitationRatePerNight * nights
                };

                await _reservationRepository.CreateReservation(reservation);

                invitation.Status = InvitationStatus.Used;
                invitation.ReservationId = reservation.Id;
                await _invitationRepository.UpdateInvitation(invitation);
            });

            return invitation;

        }

        // ── HELPERS ──────────────────────────────────────────────────
        private static string GenerateReceiptNumber(string prefix, int entityId, int index)
        {
            var datePart = DateTime.UtcNow.ToString("yyyyMMdd");
            var randomPart = new Random().Next(1000, 9999);
            return $"RCPT-{datePart}-{prefix}{entityId}-{index}-{randomPart}";
        }


    }
}
