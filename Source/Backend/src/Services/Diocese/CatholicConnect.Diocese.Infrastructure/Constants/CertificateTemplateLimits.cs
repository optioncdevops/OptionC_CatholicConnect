namespace CatholicConnect.Diocese.Infrastructure.Constants
{
    /// <summary>
    /// The limits of a diocese certificate template (the columns of Parish.CertificateTemplate, scripts 612, 642, 673 and 925, and the banner upload). The
    /// validator is authoritative and the frontend mirrors these values.
    /// </summary>
    public static class CertificateTemplateLimits
    {
        /// <summary>The longest template name (nvarchar(100)).</summary>
        public const int NameMaxLength = 100;

        /// <summary>The longest template description (nvarchar(300)).</summary>
        public const int DescriptionMaxLength = 300;

        /// <summary>The largest banner image of a diocese template, in bytes (1 MB).</summary>
        public const int BannerMaxBytes = 1_048_576;

        /// <summary>The longest stored banner file name (nvarchar(255), script 673).</summary>
        public const int BannerFileNameMaxLength = 255;
    }
}
