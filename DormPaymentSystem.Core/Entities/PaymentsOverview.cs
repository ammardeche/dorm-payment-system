namespace DormPaymentSystem.Core.Entities
{
    public class PaymentsOverview
    {
        public decimal CollectedThisMonth { get; set; }
        public decimal OverdueTotal { get; set; }
        public int OverdueStudents { get; set; }
    }
}