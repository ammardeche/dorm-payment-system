namespace DormPaymentSystem.API.DTOs.Response
{
    public class StudentLoginResponse
    {
        public string Token { get; set; } = null!;
        public string FullName { get; set; } = null!;
        public string StudentNumber { get; set; } = null!;
        public int StudentId { get; set; }
        public string Role { get; set; } = null!;
    }
}