namespace CatholicConnect.Report.Infrastructure.Constants
{
    /// <summary>
    /// The limits of a parish certificate template layout (the columns of Parish.CertificateTemplate, Parish scripts 612 and 642). CertificateLayoutDraftValidator
    /// is authoritative for the layout size.
    /// </summary>
    public static class CertificateLayoutLimits
    {
        /// <summary>The longest template code (varchar(30)).</summary>
        public const int CodeMaxLength = 30;

        /// <summary>The largest saved layout in bytes (5 MB, embedded pictures included); a larger design is refused with ReportMessages.CertificateDesignTooLarge.</summary>
        public const int LayoutMaxBytes = 5 * 1024 * 1024;
    }
}
