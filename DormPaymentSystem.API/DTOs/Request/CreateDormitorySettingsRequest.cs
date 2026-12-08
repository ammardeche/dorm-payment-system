using System.ComponentModel.DataAnnotations;

namespace DormPaymentSystem.API.DTOs.Request
{
    public class CreateDormitorySettingsRequest
    {

        [Required]
        [Range(0.01, 100000)]
        public decimal GuestRatePerNight { get; set; }
        [Required]
        [Range(0.01, 100000)]
        public decimal StudentDoubleRate { get; set; }
        [Required]
        [Range(0.01, 100000)]
        public decimal StudentSingleRate { get; set; }
        [Required]
        [Range(0.01, 100000)]
        public decimal InvitationRatePerNight { get; set; }

        // days between two overdue reminders; 7 if the client does not send it
        [Range(1, 30)]
        public int ReminderIntervalDays { get; set; } = 7;

        public DateTime EffectiveFrom { get; set; }

    }
}