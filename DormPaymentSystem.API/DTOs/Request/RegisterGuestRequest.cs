using System.ComponentModel.DataAnnotations;
using DormPaymentSystem.Core.Enums;

namespace DormPaymentSystem.API.DTOs.Request
{
    public class RegisterGuestRequest
    {
        [Required]
        public string FullName { get; set; } = null!;

        [Required]
        public string DocumentNumber { get; set; } = null!;
        public DocumentType DocumentType { get; set; }
    }
}