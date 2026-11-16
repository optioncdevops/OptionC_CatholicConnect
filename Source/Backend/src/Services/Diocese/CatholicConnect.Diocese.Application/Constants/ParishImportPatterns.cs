namespace CatholicConnect.Diocese.Application.Constants
{
    /// <summary>
    /// The compiled regular expressions of the Import Parish workbook (generated at compile time); the patterns are the ones of the parish form.
    /// </summary>
    public static partial class ParishImportPatterns
    {
        /// <summary>
        /// Gets the expression a mobile number must match: at least 10 digits, the rule of the parish form.
        /// </summary>
        [GeneratedRegex(DioceseLimits.PhonePattern)]
        public static partial Regex Mobile { get; }

        /// <summary>
        /// Gets the expression a zip code must match: five digits, optionally a dash and four digits.
        /// </summary>
        [GeneratedRegex(DioceseLimits.ZipCodePattern)]
        public static partial Regex ZipCode { get; }

        /// <summary>
        /// Gets the expression a person name must match: letters, spaces, apostrophes, dots and hyphens.
        /// </summary>
        [GeneratedRegex(ParishLimits.PersonNamePattern)]
        public static partial Regex PersonName { get; }

        /// <summary>
        /// Gets the expression a new password must match: a lower-case letter, an upper-case letter, a digit and a special character.
        /// </summary>
        [GeneratedRegex(AuthenticationLimits.PasswordPattern)]
        public static partial Regex Password { get; }
    }
}
