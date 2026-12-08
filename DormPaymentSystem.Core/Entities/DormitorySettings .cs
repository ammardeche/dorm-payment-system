namespace DormPaymentSystem.Core.Entities
{
    public class DormitorySettings
    {
        public int Id { get; set; }

        public decimal GuestRatePerNight { get; set; }

        public decimal StudentDoubleRate { get; set; }
        public decimal StudentSingleRate { get; set; }

        public decimal InvitationRatePerNight { get; set; }

        // how many days to wait before sending the next overdue reminder (the reception can change it)
        public int ReminderIntervalDays { get; set; } = 7;

        // track when this pricing became active
        public DateTime EffectiveFrom { get; set; } = DateTime.UtcNow;
        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
        public DateTime? UpdatedAt { get; set; }
    }
}