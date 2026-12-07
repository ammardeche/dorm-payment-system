using System.ComponentModel.DataAnnotations;
using DormPaymentSystem.Core.Enums;

namespace DormPaymentSystem.API.DTOs.Request
{
    public class MarkAsPaidRequest
    {
        [Required] public PaymentMethod Method { get; set; }

    }
}