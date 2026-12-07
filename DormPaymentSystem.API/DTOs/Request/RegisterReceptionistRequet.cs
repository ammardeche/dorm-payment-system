using System.ComponentModel.DataAnnotations;

namespace DormPaymentSystem.API.DTOs.Request
{
    public class RegisterReceptionistRequest
    {
        [Required] public string FirstName { get; set; } = null!;
        [Required] public string LastName { get; set; } = null!;
        [Required, EmailAddress] public string Email { get; set; } = null!;
        [Required] public string Password { get; set; } = null!;
        [Range(1, int.MaxValue)] public int BuildingId { get; set; }
    }
}