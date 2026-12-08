using System.ComponentModel.DataAnnotations;

namespace DormPaymentSystem.API.DTOs.Request
{
    public class CreateRoomRequest
    {
        [Required] public int RoomNumber { get; set; }
        [Required] public int Capacity { get; set; }
        [Required] public int FloorNumber { get; set; }  // replaces FloorId
    }
}