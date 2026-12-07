using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using DormPaymentSystem.Core.Entities;

namespace DormPaymentSystem.API.DTOs.Response
{
    public class PaymentsOverviewResponse
    {

        public decimal CollectedThisMonth { get; set; }
        public decimal OverdueTotal { get; set; }
        public int OverdueStudents { get; set; }

        public PaymentsOverviewResponse(PaymentsOverview p)
        {
            CollectedThisMonth = p.CollectedThisMonth;
            OverdueTotal = p.OverdueTotal;
            OverdueStudents = p.OverdueStudents;
        }
    }
}