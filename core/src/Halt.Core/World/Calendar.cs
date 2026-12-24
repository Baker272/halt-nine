#nullable enable
namespace Halt.Core.World
{
    /// <summary>
    /// Dates are whole days counted from the start of year 0. A year has 12 months of 30 days, and
    /// weeks of 7 days run on without a break.
    /// </summary>
    public static class Calendar
    {
        public const int DaysPerWeek = 7;
        public const int DaysPerMonth = 30;
        public const int MonthsPerYear = 12;
        public const int DaysPerYear = DaysPerMonth * MonthsPerYear;

        private const int FirstYear = 212;
        private const int FirstMonth = 11;

        /// <summary>The date of a day of the run. Day 1 is the first of the eleventh month.</summary>
        public static int DateOfDay(int day) => (FirstYear * DaysPerYear) + ((FirstMonth - 1) * DaysPerMonth) + day - 1;

        /// <summary>From 0 to 6.</summary>
        public static int WeekdayOf(int date) => date % DaysPerWeek;

        public static int YearOf(int date) => date / DaysPerYear;

        /// <summary>From 1 to 12.</summary>
        public static int MonthOf(int date) => (date % DaysPerYear / DaysPerMonth) + 1;

        /// <summary>From 1 to 30.</summary>
        public static int DayOfMonth(int date) => (date % DaysPerMonth) + 1;
    }
}
