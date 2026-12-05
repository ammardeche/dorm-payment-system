using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;

namespace DormPaymentSystem.API.DTOs.Request
{
    public class CreateDormitorySettingsRequest
    {

        public decimal GuestRatePerNight { get; set; }

        public decimal StudentDoubleRate { get; set; }
        public decimal InvitationRatePerNight { get; set; }

        public DateTime EffectiveFrom { get; set; }

    }
}