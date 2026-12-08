using DormPaymentSystem.Core.Entities;
using DormPaymentSystem.Core.Enums;
using DormPaymentSystem.Core.Interfaces;
using DormPaymentSystem.Data.Seeders;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;

namespace DormPaymentSystem.Data.Data
{
    public class DormPaymentDbContext : IdentityDbContext<User>
    {
        private readonly ICurrentBuilding _currentBuilding;
        public DormPaymentDbContext(
            DbContextOptions<DormPaymentDbContext> options,
             ICurrentBuilding currentBuilding
             ) : base(options)
        {
            _currentBuilding = currentBuilding;
        }

        public DbSet<Student> Students { get; set; }
        public DbSet<Invitation> Invitations { get; set; }
        public DbSet<Guest> Guests { get; set; }
        public DbSet<Reservation> Reservations { get; set; }
        public DbSet<Payment> Payments { get; set; }
        public DbSet<Room> Rooms { get; set; }
        public DbSet<DormitorySettings> DormitorySettings { get; set; }
        public DbSet<Notification> Notifications { get; set; }
        public DbSet<Building> Buildings { get; set; }
        public DbSet<ProblemReport> ProblemReports { get; set; }

        public DbSet<BuildingMembership> BuildingMemberships { get; set; }
        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            base.OnModelCreating(modelBuilder);

            RoleSeeder.SeedRoles(modelBuilder);
            BuildingSeeder.SeedBuildings(modelBuilder);

            // BUILDINGMEMBERSHIP    
            modelBuilder.Entity<BuildingMembership>()
        .HasKey(m => new { m.UserId, m.BuildingId });
            // ─────────────────────────────────────────
            // ROOM
            // ─────────────────────────────────────────

            modelBuilder.Entity<Room>()
              .HasOne(r => r.Building)
             .WithMany()
               .HasForeignKey(r => r.BuildingId)
              .OnDelete(DeleteBehavior.Restrict);

            modelBuilder.Entity<Room>().HasQueryFilter(r =>
            _currentBuilding.BuildingId == null || r.BuildingId == _currentBuilding.BuildingId);

            // ─────────────────────────────────────────
            // STUDENT
            // ─────────────────────────────────────────

            // Student → User (one to one)
            modelBuilder.Entity<Student>()
                .HasOne(s => s.User)
                .WithOne(u => u.Student)
                .HasForeignKey<Student>(s => s.UserId)
                .OnDelete(DeleteBehavior.Restrict);

            // one UserId per student
            modelBuilder.Entity<Student>()
                .HasIndex(s => s.UserId)
                .IsUnique();

            // one StudentNumber per student
            modelBuilder.Entity<Student>()
                .HasIndex(s => s.StudentNumber)
                .IsUnique();

            // Student → Room
            modelBuilder.Entity<Student>()
                .HasOne(s => s.Room)
                .WithMany(r => r.Students)
                .HasForeignKey(s => s.RoomId)
                .OnDelete(DeleteBehavior.SetNull);

            modelBuilder.Entity<Student>()
               .HasOne(s => s.Building)
               .WithMany()
             .HasForeignKey(s => s.BuildingId)
              .OnDelete(DeleteBehavior.Restrict);

            modelBuilder.Entity<Student>().HasQueryFilter(s =>
                _currentBuilding.BuildingId == null || s.BuildingId == _currentBuilding.BuildingId);
            // ─────────────────────────────────────────
            // RESERVATION
            // ─────────────────────────────────────────

            modelBuilder.Entity<Reservation>()
.HasOne(r => r.Building)
.WithMany()
.HasForeignKey(r => r.BuildingId)
.OnDelete(DeleteBehavior.Restrict);

            modelBuilder.Entity<Reservation>().HasQueryFilter(r =>
                _currentBuilding.BuildingId == null || r.BuildingId == _currentBuilding.BuildingId);

            // Reservation → Room
            modelBuilder.Entity<Reservation>()
                .HasOne(r => r.Room)
                .WithMany(r => r.Reservations)
                .HasForeignKey(r => r.RoomId)
                .OnDelete(DeleteBehavior.Restrict);

            // Reservation → Student (nullable)
            modelBuilder.Entity<Reservation>()
                .HasOne(r => r.Student)
                .WithMany(s => s.Reservations)
                .HasForeignKey(r => r.StudentId)
                .OnDelete(DeleteBehavior.Restrict);

            // Reservation → Guest (nullable)
            modelBuilder.Entity<Reservation>()
                .HasOne(r => r.Guest)
                .WithMany(g => g.Reservations)
                .HasForeignKey(r => r.GuestId)
                .OnDelete(DeleteBehavior.Restrict);

            modelBuilder.Entity<Guest>(guest =>
             {
                 guest.Property(g => g.DocumentNumber)
                     .HasMaxLength(50)
                          .IsRequired();

                 guest.HasIndex(g => new { g.DocumentType, g.DocumentNumber })
                     .IsUnique();
             });

            // Reservation → Invitation (nullable, one to one)
            modelBuilder.Entity<Reservation>()
                .HasOne(r => r.Invitation)
                .WithOne(i => i.Reservation)
                .HasForeignKey<Reservation>(r => r.InvitationId)
                .OnDelete(DeleteBehavior.SetNull);

            // decimal precision
            modelBuilder.Entity<Reservation>()
                .Property(r => r.RateSnapshot)
                .HasPrecision(18, 2);

            modelBuilder.Entity<Reservation>()
                .Property(r => r.TotalAmount)
                .HasPrecision(18, 2);

            // ─────────────────────────────────────────
            // PAYMENT
            // ─────────────────────────────────────────

            modelBuilder.Entity<Payment>()
.HasOne(s => s.Building)
.WithMany()
.HasForeignKey(s => s.BuildingId)
.OnDelete(DeleteBehavior.Restrict);

            modelBuilder.Entity<Payment>().HasQueryFilter(s =>
                _currentBuilding.BuildingId == null || s.BuildingId == _currentBuilding.BuildingId);

            // Payment → Reservation
            modelBuilder.Entity<Payment>()
                .HasOne(p => p.Reservation)
                .WithMany(r => r.Payments)
                .HasForeignKey(p => p.ReservationId)
                .OnDelete(DeleteBehavior.Restrict);

            // Payment → ReceivedBy (admin/receptionist)
            modelBuilder.Entity<Payment>()
                .HasOne(p => p.ReceivedBy)
                .WithMany(u => u.ReceivedPayments)
                .HasForeignKey(p => p.ReceivedById)
                .OnDelete(DeleteBehavior.SetNull);

            modelBuilder.Entity<Payment>()
                .Property(p => p.Amount)
                .HasPrecision(18, 2);

            modelBuilder.Entity<Payment>(payment =>
            {
                payment.HasIndex(p => new { p.ReservationId, p.PaymentMonth, p.PaymentYear })
                .IsUnique()
                .HasFilter("[IsDeleted] = 0 ");
            });

            // ─────────────────────────────────────────
            // INVITATION
            // ─────────────────────────────────────────

            // Invitation → Student (who sent it)
            modelBuilder.Entity<Invitation>()
                .HasOne(i => i.InvitedByStudent)
                .WithMany(s => s.Invitations)
                .HasForeignKey(i => i.InvitedByStudentId)
                .OnDelete(DeleteBehavior.Restrict);

            // Invitation → Guest (who is invited)
            modelBuilder.Entity<Invitation>()
                .HasOne(i => i.Guest)
                .WithMany(g => g.Invitations)
                .HasForeignKey(i => i.GuestId)
                .OnDelete(DeleteBehavior.Restrict);

            modelBuilder.Entity<Invitation>()
                .HasOne(s => s.Building)
                .WithMany()
                .HasForeignKey(s => s.BuildingId)
                .OnDelete(DeleteBehavior.Restrict);

            modelBuilder.Entity<Invitation>().HasQueryFilter(s =>
                _currentBuilding.BuildingId == null || s.BuildingId == _currentBuilding.BuildingId);

            // ─────────────────────────────────────────
            // NOTIFICATION
            // ─────────────────────────────────────────

            // Notification → Recipient
            // Notification → Recipient
            modelBuilder.Entity<Notification>()
                .HasOne(n => n.Recipient)
                .WithMany(u => u.ReceivedNotifications)
                .HasForeignKey(n => n.RecipientUserId)
                .OnDelete(DeleteBehavior.Restrict); // changed from Cascade to Restrict

            // Notification → Sender (nullable)
            modelBuilder.Entity<Notification>()
                .HasOne(n => n.Sender)
                .WithMany(u => u.SentNotifications)
                .HasForeignKey(n => n.SenderUserId)
                .OnDelete(DeleteBehavior.SetNull);


            modelBuilder.Entity<Notification>()
              .HasOne(r => r.Building)
             .WithMany()
               .HasForeignKey(r => r.BuildingId)
              .OnDelete(DeleteBehavior.Restrict);

            modelBuilder.Entity<Notification>().HasQueryFilter(r =>
            _currentBuilding.BuildingId == null || r.BuildingId == _currentBuilding.BuildingId);

            // ─────────────────────────────────────────
            // DORMITORY SETTINGS
            // ─────────────────────────────────────────

            modelBuilder.Entity<DormitorySettings>()
                .Property(d => d.GuestRatePerNight)
                .HasPrecision(18, 2);

            modelBuilder.Entity<DormitorySettings>()
                .Property(d => d.StudentDoubleRate)
                .HasPrecision(18, 2);
            modelBuilder.Entity<DormitorySettings>()
              .Property(d => d.StudentSingleRate)
              .HasPrecision(18, 2);
            modelBuilder.Entity<DormitorySettings>()
              .Property(d => d.InvitationRatePerNight)
              .HasPrecision(18, 2);

            // existing settings rows get 7 when the column is added (not 0)
            modelBuilder.Entity<DormitorySettings>()
              .Property(d => d.ReminderIntervalDays)
              .HasDefaultValue(7);

            // ─────────────────────────────────────────
            // PROBLEM REPORT
            // ─────────────────────────────────────────

            modelBuilder.Entity<ProblemReport>()
                .HasOne(r => r.Building)
                .WithMany()
                .HasForeignKey(r => r.BuildingId)
                .OnDelete(DeleteBehavior.Restrict);

            // Restrict: we cannot delete a student who still has reports
            modelBuilder.Entity<ProblemReport>()
                .HasOne(r => r.Student)
                .WithMany()
                .HasForeignKey(r => r.StudentId)
                .OnDelete(DeleteBehavior.Restrict);

            // only this building's reports, and not the soft-deleted ones
            modelBuilder.Entity<ProblemReport>().HasQueryFilter(r =>
                !r.IsDeleted &&
                (_currentBuilding.BuildingId == null || r.BuildingId == _currentBuilding.BuildingId));

            // the staff list is filtered by status, so an index helps
            modelBuilder.Entity<ProblemReport>()
                .HasIndex(r => r.Status);

            // store the status as text ("Open") in SQL; easier to read in the database
            modelBuilder.Entity<ProblemReport>()
                .Property(r => r.Status)
                .HasConversion<string>()
                .HasMaxLength(20);

            modelBuilder.Entity<ProblemReport>()
                .Property(r => r.Title)
                .HasMaxLength(150);

            modelBuilder.Entity<ProblemReport>()
                .Property(r => r.Description)
                .HasMaxLength(2000);

        }


        public override Task<int> SaveChangesAsync(bool acceptAllChangesOnSuccess, CancellationToken ct = default)
        {
            if (_currentBuilding.BuildingId is int buildingId)
            {
                foreach (var entry in ChangeTracker.Entries<IBuildingScoped>()
                             .Where(e => e.State == EntityState.Added && e.Entity.BuildingId == 0))
                    entry.Entity.BuildingId = buildingId;
            }
            return base.SaveChangesAsync(acceptAllChangesOnSuccess, ct);
        }
    }
}