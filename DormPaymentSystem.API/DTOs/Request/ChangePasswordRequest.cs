using System.ComponentModel.DataAnnotations;

namespace DormPaymentSystem.API.DTOs.Request
{
    public class ChangePasswordRequest
    {
        [Required] public string CurrentPassword { get; set; } = null!;
        [Required] public string NewPassword { get; set; } = null!;
    }
}

