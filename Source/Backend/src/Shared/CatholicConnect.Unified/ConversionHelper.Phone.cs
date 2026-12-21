namespace CatholicConnect.Unified
{
    /// <summary>
    /// Conversions of a typed phone number to the form that is stored: digits only, without the formatting characters and without the country calling code
    /// (the code is kept in its own column).
    /// </summary>
    public static partial class ConversionHelper
    {
        /// <summary>
        /// Reduces a typed phone number to its national digits: every character that is not a digit is removed, and the country calling code is dropped when the number
        /// was typed with it (a leading plus sign and the code, or, for the code +1, eleven digits that start with 1). "(202) 555-0123" and "+1 202-555-0123" with the code
        /// "+1" both give "2025550123".
        /// </summary>
        /// <param name="phone">The typed number, with or without formatting characters.</param>
        /// <param name="countryCode">The country calling code of the number ("+1", "+91"), or null or blank when the number has none.</param>
        /// <returns>The national digits, or null when the text is null, blank or holds no digit.</returns>
        public static string? ToNationalPhoneDigits(string? phone, string? countryCode)
        {
            if (string.IsNullOrWhiteSpace(phone))
            {
                return null;
            }

            string digits = string.Concat(phone.Where(char.IsAsciiDigit));
            string codeDigits = string.Concat((countryCode ?? string.Empty).Where(char.IsAsciiDigit));
            bool typedWithCode = phone.TrimStart().StartsWith('+') || (codeDigits == "1" && digits.Length == 11);
            if (codeDigits.Length > 0 && typedWithCode && digits.StartsWith(codeDigits, StringComparison.Ordinal))
            {
                digits = digits[codeDigits.Length..];
            }

            return digits.Length == 0 ? null : digits;
        }
    }
}
