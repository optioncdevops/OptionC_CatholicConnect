namespace CatholicConnect.Diocese.Application.Constants
{
    /// <summary>
    /// The compiled regular expressions of the Import Vicariate workbook (generated at compile time).
    /// </summary>
    public static partial class VicariateImportPatterns
    {
        /// <summary>
        /// Gets the expression a mobile number must match: (999) 999-9999, the format of the vicariate form.
        /// </summary>
        [GeneratedRegex(VicariateLimits.MobilePattern)]
        public static partial Regex Mobile { get; }
    }
}
