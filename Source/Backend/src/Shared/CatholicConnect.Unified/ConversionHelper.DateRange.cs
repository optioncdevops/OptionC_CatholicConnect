namespace CatholicConnect.Unified
{
    /// <summary>
    /// Conversions of the date range a report filter sends: the first and last day as typed by the user, to the half-open range [start, end) a procedure compares with.
    /// </summary>
    public static partial class ConversionHelper
    {
        /// <summary>
        /// Gives the start of a range: the first day at midnight.
        /// </summary>
        /// <param name="firstDay">The first day of the range, with or without a time; null for no start.</param>
        /// <returns>The first day at 00:00, or null when there is no start.</returns>
        public static DateTime? ToRangeStart(DateTime? firstDay)
        {
            return firstDay?.Date;
        }

        /// <summary>
        /// Gives the exclusive end of a range: midnight after the last day, so the whole last day is included by a "less than" comparison.
        /// </summary>
        /// <param name="lastDay">The last day of the range, with or without a time; null for no end.</param>
        /// <returns>The day after the last day at 00:00, or null when there is no end.</returns>
        public static DateTime? ToRangeEndExclusive(DateTime? lastDay)
        {
            return lastDay?.Date.AddDays(1);
        }
    }
}
