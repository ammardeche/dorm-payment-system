using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;

namespace DormPaymentSystem.Core.Entities
{
    public class PaymentsOverview
    {
        public decimal CollectedThisMonth { get; set; }
        public decimal OverdueTotal { get; set; }
        public int OverdueStudents { get; set; }
    }
}