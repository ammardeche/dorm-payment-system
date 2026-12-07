using System.ComponentModel.DataAnnotations;
using DormPaymentSystem.Core.Enums;

namespace DormPaymentSystem.API.DTOs.Request
{
    public class SendNotificationRequest
    {
        [Required] public string Title { get; set; } = null!;
        [Required] public string Message { get; set; } = null!;
        [Required] public NotificationType Type { get; set; }
    }
}