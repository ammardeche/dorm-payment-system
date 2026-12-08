using System.ComponentModel.DataAnnotations;
using DormPaymentSystem.Core.Enums;

namespace DormPaymentSystem.API.DTOs.Response
{
    public class AppCreateInvitationRequest
    {
        [Required] public string GuestFullName { get; set; } = null!;
        [Required] public string GuestDocumentNumber { get; set; } = null!;
        [Required] public DocumentType DocumentType { get; set; }
    }
}



