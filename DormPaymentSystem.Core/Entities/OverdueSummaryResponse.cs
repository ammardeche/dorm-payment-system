using System;

namespace DormPaymentSystem.Core.Entities
{
    // two numbers for the dashboard card "Overdue": how many students, how much money
    public class OverdueSummaryResponse
    {
        // DIFFERENT students with at least one overdue payment (one student with 2 late months = 1)
        public int OverdueStudents { get; set; }

        // sum of Amount of all overdue student payments
        public decimal OverdueTotal { get; set; }
    }
}
