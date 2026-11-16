namespace CatholicConnect.Diocese.Application.Constants
{
    /// <summary>
    /// The compiled regular expressions of the Import Staff workbook (generated at compile time); the patterns are the ones of the staff form.
    /// </summary>
    public static partial class StaffImportPatterns
    {
        /// <summary>
        /// Gets the expression a mobile number must match: (999) 999-9999, the format of the staff form.
        /// </summary>
        [GeneratedRegex(VicariateLimits.MobilePattern)]
        public static partial Regex Mobile { get; }

        /// <summary>
        /// Gets the expression a zip code must match: five digits, optionally a dash and four digits.
        /// </summary>
        [GeneratedRegex(DioceseLimits.ZipCodePattern)]
        public static partial Regex ZipCode { get; }
    }
}
