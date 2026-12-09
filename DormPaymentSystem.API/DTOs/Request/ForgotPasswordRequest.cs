using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.Linq;
using System.Threading.Tasks;

namespace DormPaymentSystem.API.DTOs.Request
{
    public class ForgotPasswordRequest
    {
        [Required]
        public string Login { get; set; } = null!;

        public class ResetPasswordRequest
        {
            [Required] public string Login { get; set; } = null!;
            [Required] public string Token { get; set; } = null!;
            [Required] public string NewPassword { get; set; } = null!;
        }
    }
}