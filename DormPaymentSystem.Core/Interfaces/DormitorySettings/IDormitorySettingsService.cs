using DormPaymentSystem.Core.Entities;

namespace DormPaymentSystem.Core.Interfaces
{
    public interface IDormitorySettingsService
    {
        Task<DormitorySettings> GetCurrentSettingsAsync();

        Task<DormitorySettings> CreateSettingsAsync(
            decimal guestRatePerNight,
            decimal studentDoubleRate,
            decimal studentSingleRate,
            decimal invitationRatePerNight,
            int reminderIntervalDays
            );

        Task<DormitorySettings> UpdateSettingsAsync(
            decimal guestRatePerNight,
            decimal studentDoubleRate,
            decimal studentSingleRate,
            decimal invitationRatePerNight,
            int reminderIntervalDays
            );
    }
}