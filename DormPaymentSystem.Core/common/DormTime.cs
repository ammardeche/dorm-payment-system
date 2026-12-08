namespace DormPaymentSystem.Core.common
{
    // The dormitory is in Warsaw, the server clock is UTC.
    //
    // Rule:
    //  - STORED timestamps (CreatedAt, UpdatedAt, DeletedAt) stay in UTC. Use DateTime.UtcNow.
    //  - BUSINESS dates (due date, overdue, "this month", PaymentDate) use Warsaw time. Use DormTime.
    //
    // Why: at 00:30 on the 1st in Warsaw it is still the 31st in UTC. With UTC the job and the
    // monthly reports would use the wrong day or month for one or two hours.
    public static class DormTime
    {
        private static readonly TimeZoneInfo Warsaw = LoadWarsaw();

        // Warsaw date and time right now (handles summer/winter time by itself)
        public static DateTime Now => TimeZoneInfo.ConvertTimeFromUtc(DateTime.UtcNow, Warsaw);

        // Warsaw calendar day, time 00:00
        public static DateTime Today => Now.Date;

        private static TimeZoneInfo LoadWarsaw()
        {
            try
            {
                // IANA name: works on Linux, macOS and modern Windows
                return TimeZoneInfo.FindSystemTimeZoneById("Europe/Warsaw");
            }
            catch (TimeZoneNotFoundException)
            {
                // older Windows only knows its own name for the same zone
                return TimeZoneInfo.FindSystemTimeZoneById("Central European Standard Time");
            }
        }
    }
}
