namespace CatholicConnect.Unified
{
    /// <summary>
    /// Conversions of a period of time to the "years, months and days" text the history grids show (the legacy dbo.GetExperience).
    /// </summary>
    public static partial class ConversionHelper
    {
        /// <summary>
        /// Converts the period between two dates to text such as "2 Years 3 Months 1 Day".
        /// </summary>
        /// <param name="from">The first day of the period.</param>
        /// <param name="to">The last day of the period (the current date for a period that is still running).</param>
        /// <returns>The text; a part that is zero is left out, a period shorter than a day is "0 Days", and a period that ends before it starts is an empty string.</returns>
        public static string ToExperienceText(DateTime from, DateTime to)
        {
            var start = from.Date;
            var end = to.Date;
            if (end < start)
            {
                return string.Empty;
            }

            int years = end.Year - start.Year;
            if (start.AddYears(years) > end)
            {
                years--;
            }

            var afterYears = start.AddYears(years);
            int months = ((end.Year - afterYears.Year) * 12) + end.Month - afterYears.Month;
            if (afterYears.AddMonths(months) > end)
            {
                months--;
            }

            int days = (end - afterYears.AddMonths(months)).Days;
            List<string> parts = [];
            if (years > 0)
            {
                parts.Add($"{years.ToString(CultureInfo.InvariantCulture)} {(years == 1 ? "Year" : "Years")}");
            }

            if (months > 0)
            {
                parts.Add($"{months.ToString(CultureInfo.InvariantCulture)} {(months == 1 ? "Month" : "Months")}");
            }

            if (days > 0 || parts.Count == 0)
            {
                parts.Add($"{days.ToString(CultureInfo.InvariantCulture)} {(days == 1 ? "Day" : "Days")}");
            }

            return string.Join(' ', parts);
        }
    }
}
