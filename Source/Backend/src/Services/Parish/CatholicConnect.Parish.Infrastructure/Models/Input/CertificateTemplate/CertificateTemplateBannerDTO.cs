namespace CatholicConnect.Parish.Infrastructure.Models.Input.CertificateTemplate
{
    /// <summary>
    /// The banner image of a parish certificate template (POST CertificateTemplate/UploadCertificateTemplateBanner, multipart): the picture its tile shows on
    /// the Report Settings page. The parish and the user are never part of it: the repository takes them from UserContextData.
    /// </summary>
    public class CertificateTemplateBannerDTO
    {
        /// <summary>Gets or sets the parish template (Parish.CertificateTemplate.Id); a built-in template or one of another parish is not found.</summary>
        public int Id { get; set; }

        /// <summary>Gets or sets the banner image (PNG or JPEG, at most CertificateTemplateLimits.BannerMaxBytes).</summary>
        public IFormFile? Banner { get; set; }
    }
}
