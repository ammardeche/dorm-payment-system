using System.ComponentModel.DataAnnotations;

namespace DormPaymentSystem.API.DTOs.Request
{
    public class CreateGuestReservationRequest
    {
        [Required] public int GuestId { get; set; }
        [Required] public int RoomId { get; set; }
        [Required] public DateTime CheckIn { get; set; }
        [Required] public DateTime CheckOut { get; set; }
    }
}