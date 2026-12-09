namespace CatholicConnect.Report.Infrastructure.Common
{
    /// <summary>
    /// Forgiving type conversions (bad input gives a default value, never an exception); only the conversions this service uses (add one here when a feature needs it).
    /// All parsing uses the invariant culture so results do not depend on the server's regional settings.
    /// </summary>
    public static class ConversionHelper
    {
        /// <summary>
        /// Converts any value to text.
        /// </summary>
        /// <param name="value">The value; null gives an empty string.</param>
        /// <returns>The text.</returns>
        public static string ToText(object? value)
        {
            return Convert.ToString(value, CultureInfo.InvariantCulture) ?? string.Empty;
        }

        /// <summary>
        /// Converts a value to a 32-bit integer.
        /// </summary>
        /// <param name="value">The value to parse.</param>
        /// <returns>The number, or 0 when it cannot be parsed.</returns>
        public static int ToInt32(object? value)
        {
            return int.TryParse(ToText(value), NumberStyles.Integer, CultureInfo.InvariantCulture, out int result) ? result : 0;
        }

        /// <summary>
        /// Converts a value to a GUID (the single-use view ticket of a certificate).
        /// </summary>
        /// <param name="value">The value to parse.</param>
        /// <returns>The GUID, or Guid.Empty when it cannot be parsed.</returns>
        public static Guid ToGuid(object? value)
        {
            return Guid.TryParse(ToText(value), CultureInfo.InvariantCulture, out var result) ? result : Guid.Empty;
        }
    }
}
