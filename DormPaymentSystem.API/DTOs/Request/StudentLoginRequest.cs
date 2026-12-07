using System.ComponentModel.DataAnnotations;

namespace DormPaymentSystem.API.DTOs.Request
{
    public class StudentLoginRequest
    {
        [Required] public string StudentNumber { get; set; } = null!;
        [Required] public string Password { get; set; } = null!;
    }
}