namespace BeautyBook.Tests.Helpers
{
    public static class TestDates
    {
        // A date in the future that is not a Sunday (the salon is closed on Sundays).
        public static DateTime NextWorkday()
        {
            var date = DateTime.Today.AddDays(2);

            while (date.DayOfWeek == DayOfWeek.Sunday)
            {
                date = date.AddDays(1);
            }

            return date;
        }

        public static DateTime NextSunday()
        {
            var date = DateTime.Today.AddDays(2);

            while (date.DayOfWeek != DayOfWeek.Sunday)
            {
                date = date.AddDays(1);
            }

            return date;
        }
    }
}