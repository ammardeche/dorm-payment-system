using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;

namespace DormPaymentSystem.Core.Rules
{
    public static class PaymentRules
    {


        public static DateTime CalculateDueDate(DateTime checkIn, int year, int month)
        {
            var dueDate = new DateTime(year, month, 15);



            if (checkIn.Year == year && checkIn.Month == month)
            {
                return checkIn.Date;
            }

            return dueDate;

        }

        public static decimal CalculateMonthAmount(DateTime checkIn, decimal monthlyRate, int year, int month)
        {
            return monthlyRate;
        }


        public static bool ShouldSendReminder(DateTime? lastSentAt, DateTime today, int intervalDays)
        {

            // check the last sent reminder for the payment 
            // it mean reminder for PaymentA was 16Nov after 7 check the last sent if 
            if (lastSentAt == null) return true;

            // the distance in days between today and lastSentAt

            var daysSince = (today - lastSentAt.Value.Date).Days;

            return daysSince >= intervalDays;

        }


        public static decimal GetMonthlyRate(int capacity, decimal doubleRate, decimal singleRate)
        {

            if (capacity < 1 || capacity > 2)
            {
                throw new ArgumentOutOfRangeException(nameof(capacity), capacity, "Room capacity must be 1 or 2.");
            }
            if (capacity == 1) return singleRate;
            return doubleRate;

        }


    }
}