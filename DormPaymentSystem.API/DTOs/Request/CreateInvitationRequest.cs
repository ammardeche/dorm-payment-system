using System.ComponentModel.DataAnnotations;
using DormPaymentSystem.Core.Enums;

namespace DormPaymentSystem.API.DTOs.Request
{
    public class CreateInvitationRequest
    {
        [Range(1, int.MaxValue)] public int InvitedByStudentId { get; set; }
        [Required] public string GuestFullName { get; set; } = null!;
        [Required] public string GuestDocumentNumber { get; set; } = null!;
        [Required] public DocumentType DocumentType { get; set; }

    }
}