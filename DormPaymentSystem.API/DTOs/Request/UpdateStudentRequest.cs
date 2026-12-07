namespace DormPaymentSystem.API.DTOs.Request
{
    public class UpdateStudentRequest
    {

        public string? FirstName { get; set; }
        public string? LastName { get; set; }
        public string? Email { get; set; }
        public string? PhoneNumber { get; set; }
        public int RoomId { get; set; }

    }
}