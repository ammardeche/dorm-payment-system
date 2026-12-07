using System.ComponentModel.DataAnnotations;

namespace DormPaymentSystem.API.DTOs.Request
{
    public class UpdateFcmTokenRequest
    {
        [Required] public string FcmToken { get; set; } = null!;

    }
}