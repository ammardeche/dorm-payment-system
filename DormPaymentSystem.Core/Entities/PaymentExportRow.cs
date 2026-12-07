using DormPaymentSystem.Core.Enums;

namespace DormPaymentSystem.Core.Entities
{
    public class PaymentExportRow
    {
        public string StudentName { get; set; } = null!;
        public string ReceiptNumber { get; set; } = null!;
        public decimal Amount { get; set; }
        public PaymentMethod? Method { get; set; }
        public int Month { get; set; }
        public int Year { get; set; }
        public DateTime PaymentDate { get; set; }
    }
}