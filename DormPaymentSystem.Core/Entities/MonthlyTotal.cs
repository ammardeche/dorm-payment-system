using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;

namespace DormPaymentSystem.Core.Entities
{
    public class MonthlyTotal
    {
        public int Month { get; set; }
        public decimal Total { get; set; }
    }
}