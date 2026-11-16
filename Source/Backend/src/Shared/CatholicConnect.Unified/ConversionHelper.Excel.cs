namespace CatholicConnect.Unified
{
    /// <summary>
    /// Conversions of the values of an uploaded Excel workbook (the import templates of ExcelWorkbookHelper): every cell becomes text, the form a stored
    /// procedure checks set-based; invariant culture throughout.
    /// </summary>
    public static partial class ConversionHelper
    {
        /// <summary>
        /// The text a date cell is given: ISO year-month-day, the form the import procedures parse.
        /// </summary>
        public const string CellDateFormat = "yyyy-MM-dd";

        /// <summary>
        /// The smallest Excel serial number read as a date in a date column (1 = 1900-01-01).
        /// </summary>
        public const double FirstCellDateSerial = 1d;

        /// <summary>
        /// The largest Excel serial number read as a date in a date column (9999-12-31).
        /// </summary>
        public const double LastCellDateSerial = 2958465d;

        /// <summary>
        /// Converts the value of a workbook cell to text.
        /// </summary>
        /// <remarks>
        /// A date becomes yyyy-MM-dd; in a date column a number is an Excel date serial (a date typed in a cell without the date style) and becomes yyyy-MM-dd
        /// too; any other number becomes its digits without a group separator or exponent (a phone or zip number keeps every digit); TRUE and FALSE become
        /// "Yes" and "No" (the words of the templates' yes / no lists); text is trimmed unless the column keeps its spaces (a password); empty text is null.
        /// </remarks>
        /// <param name="value">The cell value as the workbook reader returned it (string, double, DateTime, bool or null).</param>
        /// <param name="isDate">True for a date column.</param>
        /// <param name="keepSpaces">True when leading and trailing spaces belong to the value.</param>
        /// <returns>The text, or null for an empty cell.</returns>
        public static string? ToCellText(object? value, bool isDate, bool keepSpaces)
        {
            string text = value switch
            {
                null => string.Empty,
                DateTime date => date.ToString(CellDateFormat, CultureInfo.InvariantCulture),
                double serial when isDate && serial >= FirstCellDateSerial && serial <= LastCellDateSerial => DateTime.FromOADate(serial).ToString(CellDateFormat, CultureInfo.InvariantCulture),
                double number => number.ToString("0.###############", CultureInfo.InvariantCulture),
                bool flag => flag ? "Yes" : "No",
                _ => ToText(value)
            };

            if (string.IsNullOrWhiteSpace(text))
            {
                return null;
            }

            return keepSpaces ? text : text.Trim();
        }
    }
}
