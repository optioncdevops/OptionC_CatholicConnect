namespace CatholicConnect.Parish.Infrastructure.Constants
{
    /// <summary>
    /// Limits of a custom certificate template (Report Settings). The text lengths equal the Parish.CertificateTemplate columns (scripts 612 and 613);
    /// the preview image follows the image rules of the portals (PNG or JPEG by signature and extension, ParishSettingLimits). The validator is
    /// authoritative and the frontend mirrors these values.
    /// </summary>
    public static class CertificateTemplateLimits
    {
        /// <summary>The longest template name (nvarchar(100)).</summary>
        public const int NameMaxLength = 100;

        /// <summary>The longest template description (nvarchar(300)).</summary>
        public const int DescriptionMaxLength = 300;

        /// <summary>The largest preview image accepted, in bytes (2 MB).</summary>
        public const int ImageMaxBytes = 2_097_152;

        /// <summary>The longest original file name stored with a preview image (nvarchar(255)).</summary>
        public const int OriginalFileNameMaxLength = 255;

        /// <summary>The longest stored file name of a preview image (nvarchar(100)); a GUID plus the extension.</summary>
        public const int StoredFileNameMaxLength = 100;
    }
}
