namespace CatholicConnect.Unified
{
    /// <summary>
    /// Strict conversions of a typed text to a number or a flag, for a value that arrives as text and must be judged before it is used (a setting value of the AI Settings page). They never guess: text that is not
    /// exactly a number or a flag gives false, so a validator can refuse it (rule 0.19.5).
    /// </summary>
    public static partial class ConversionHelper
    {
        /// <summary>
        /// Reads a whole number from text: an optional sign and digits only (no group separator, no decimal point, no exponent), culture independent, surrounding blanks ignored.
        /// </summary>
        /// <param name="value">The text.</param>
        /// <param name="result">The number when the text is one, else 0.</param>
        /// <returns>True when the text is a whole number that fits a long.</returns>
        public static bool TryToWholeNumber(string? value, out long result)
        {
            return long.TryParse(value?.Trim(), NumberStyles.AllowLeadingSign, CultureInfo.InvariantCulture, out result);
        }

        /// <summary>
        /// Reads a decimal number from text: an optional sign, digits and a point as the decimal separator (no group separator, no exponent), culture independent, surrounding blanks ignored.
        /// </summary>
        /// <param name="value">The text.</param>
        /// <param name="result">The number when the text is one, else 0.</param>
        /// <returns>True when the text is a decimal number.</returns>
        public static bool TryToDecimalNumber(string? value, out decimal result)
        {
            return decimal.TryParse(value?.Trim(), NumberStyles.AllowLeadingSign | NumberStyles.AllowDecimalPoint, CultureInfo.InvariantCulture, out result);
        }

        /// <summary>
        /// Reads a flag from text: exactly "true" or "false", letter case ignored, surrounding blanks ignored (no 1, 0, yes or no).
        /// </summary>
        /// <param name="value">The text.</param>
        /// <param name="result">The flag when the text is one, else false.</param>
        /// <returns>True when the text is "true" or "false".</returns>
        public static bool TryToFlag(string? value, out bool result)
        {
            return bool.TryParse(value?.Trim(), out result);
        }
    }
}
