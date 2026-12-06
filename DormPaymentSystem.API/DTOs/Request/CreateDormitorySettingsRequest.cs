using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.Linq;
using System.Threading.Tasks;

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


        public DateTime EffectiveFrom { get; set; }

    }
}