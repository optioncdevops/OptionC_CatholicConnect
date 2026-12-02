namespace CatholicConnect.Parish.Infrastructure.Constants
{
    /// <summary>
    /// The limits of a parish certificate template (the columns of Parish.CertificateTemplate, scripts 612 and 628). The validator is authoritative and the frontend mirrors these values.
    /// </summary>
    public static class CertificateTemplateLimits
    {
        /// <summary>The longest template name (nvarchar(100)).</summary>
        public const int NameMaxLength = 100;

        /// <summary>The longest template description (nvarchar(300)).</summary>
        public const int DescriptionMaxLength = 300;
    }
}
