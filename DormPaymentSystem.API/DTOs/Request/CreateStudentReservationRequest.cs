using System.ComponentModel.DataAnnotations;

namespace DormPaymentSystem.API.DTOs.Request
{
    public class CreateStudentReservationRequest
    {
        [Required] public int StudentId { get; set; }
        [Required] public int RoomId { get; set; }
        [Required] public DateTime CheckIn { get; set; }
    }
}

