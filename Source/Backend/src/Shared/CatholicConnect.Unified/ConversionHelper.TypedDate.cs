namespace CatholicConnect.Unified
{
    /// <summary>
    /// Conversion of a calendar date a person typed (or pasted from a table) to a date, in the few written forms the portals use, with no guessing. Used where a date arrives as text that no date picker produced, for example
    /// a date the AI chat reads from a pasted table.
    /// </summary>
    public static partial class ConversionHelper
    {
        /// <summary>
        /// The only forms <see cref="TryParseTypedDate"/> accepts: the API's ISO form, the United States form with or without leading zeros, and day, month name and year with a dash. Anything else, in particular a form where
        /// the day and the month could be swapped (such as 15/01/2015 read as day first), is refused instead of guessed.
        /// </summary>
        public static readonly string[] TypedDateFormats = ["yyyy-MM-dd", "MM/dd/yyyy", "M/d/yyyy", "dd-MMM-yyyy", "d-MMM-yyyy"];

        /// <summary>
        /// Reads a date written as yyyy-MM-dd, MM/dd/yyyy (month first, the portals' own display form), or dd-MMM-yyyy (for example 15-Jan-2015). The match is exact and uses the invariant culture; a real calendar date is required
        /// (31-Feb-2015 is refused). Nothing else is accepted: no two-digit years, no day-first slash dates, no free text.
        /// </summary>
        /// <param name="text">The text typed, with or without spaces around it; null or blank gives false.</param>
        /// <param name="date">The date when the text is one of the accepted forms; otherwise the default value.</param>
        /// <returns>True when the text is a date in one of the accepted forms.</returns>
        public static bool TryParseTypedDate(string? text, out DateOnly date)
        {
            date = default;
            return !string.IsNullOrWhiteSpace(text) && DateOnly.TryParseExact(text.Trim(), TypedDateFormats, CultureInfo.InvariantCulture, DateTimeStyles.None, out date);
        }
    }
}
