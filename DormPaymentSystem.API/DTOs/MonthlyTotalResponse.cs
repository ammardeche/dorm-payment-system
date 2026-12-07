using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using DormPaymentSystem.Core.Entities;

namespace DormPaymentSystem.API.DTOs
{
    public class MonthlyTotalResponse
    {


        public int Month { get; set; }
        public decimal Total { get; set; }
        public MonthlyTotalResponse(MonthlyTotal t)
        {
            Month = t.Month;
            Total = t.Total;
        }

    }
}