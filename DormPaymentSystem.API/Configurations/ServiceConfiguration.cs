using DormPaymentSystem.API.BackgroundServices;
using DormPaymentSystem.API.Infrastructure;
using DormPaymentSystem.Core.Entities;
using DormPaymentSystem.Core.Interfaces;
using DormPaymentSystem.Core.Interfaces.Building;
using DormPaymentSystem.Core.Interfaces.ProblemReports;
using DormPaymentSystem.Core.Jobs;
using DormPaymentSystem.Core.Services;
using DormPaymentSystem.Data;
using DormPaymentSystem.Data.Interfaces;
using DormPaymentSystem.Data.Repositories;

namespace DormPaymentSystem.API.Configurations
{
    public static class ServiceConfiguration
    {
        public static IServiceCollection AddApplicationService(this IServiceCollection _service)
        {

            // room 
            _service.AddScoped<IRoomRepository, RoomRepository>();
            _service.AddScoped<IRoomService, RoomService>();
            // payment
            _service.AddScoped<IPaymentRepository, PaymentRepository>();
            _service.AddScoped<IPaymentService, PaymentService>();
            _service.AddScoped<IPaymentExportService, PaymentExportService>();
            // student 
            _service.AddScoped<IStudentService, StudentService>();
            _service.AddScoped<IStudentRepository, StudentRepository>();
            // notification
            _service.AddScoped<INotificationService, NotificationService>();
            _service.AddScoped<INotificationRepository, NotificationRepository>();
            // guest 
            _service.AddScoped<IGuestService, GuestService>();
            _service.AddScoped<IGuestRepository, GuestRepository>();
            // invitation
            _service.AddScoped<IInvitationService, InvitationService>();
            _service.AddScoped<IInvitationRepository, InvitationRepository>();
            // auth 
            _service.AddScoped<IAuthService, AuthService>();
            // user 
            _service.AddScoped<IUserService, UserService>();
            // token
            _service.AddScoped<ITokenService, TokenService>();
            // reservation
            _service.AddScoped<IReservationRepository, ReservationRepository>();
            _service.AddScoped<IReservationService, ReservationService>();
            // dormitory settings
            _service.AddScoped<IDormitorySettingsRepository, DormitorySettingsRepository>();
            _service.AddScoped<IDormitorySettingsService, DormitorySettingsService>();
            // Notification 
            _service.AddScoped<INotificationRepository, NotificationRepository>();
            _service.AddScoped<INotificationService, NotificationService>();
            //  Unit Of Work

            _service.AddScoped<IUnitOfWork, UnitOfWork>();
            // hangfire 

            // building contect
            _service.AddScoped<BuildingContext>();
            _service.AddScoped<ICurrentBuilding>(sp => sp.GetRequiredService<BuildingContext>());
            // building service and repository

            _service.AddScoped<IBuildingMemberShipRepository, BuildingMemberShipRepository>();
            _service.AddScoped<IBuildingMemberShipService, BuildingMemberShipService>();

            // PaymentJob
            _service.AddScoped<PaymentJob>();
            // Payment Background Service 
            _service.AddHostedService<PaymentBackgroundService>();

            // Problem reports
            _service.AddScoped<IProblemReportRepository, ProblemReportRepository>();
            _service.AddScoped<IProblemReportService, ProblemReportService>();

            // now
            _service.AddSingleton<IEmailSender, ConsoleEmailSender>();
          
            // later
            // _service.AddSingleton<IEmailSender, SmtpEmailSender>();

            return _service;
        }
    }
}