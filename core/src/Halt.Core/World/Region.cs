#nullable enable
namespace Halt.Core.World
{
    /// <summary>A region that issues passports, with the marks of a real one.</summary>
    public sealed class Region
    {
        public Region(Term term, Term sealShape, int closedWeekday, int serialMultiple, int graceDays)
        {
            Term = term;
            SealShape = sealShape;
            ClosedWeekday = closedWeekday;
            SerialMultiple = serialMultiple;
            GraceDays = graceDays;
        }

        public Term Term { get; }

        public Term SealShape { get; }

        /// <summary>The weekday its passport office is shut, as in <see cref="Calendar.WeekdayOf"/>.</summary>
        public int ClosedWeekday { get; }

        /// <summary>The digits of a real serial number add up to a multiple of this.</summary>
        public int SerialMultiple { get; }

        /// <summary>How many days its passports stay good after the date on them.</summary>
        public int GraceDays { get; }
    }
}
