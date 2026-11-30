namespace CatholicConnect.Parish.Infrastructure.Models.Input.CertificateTemplate
{
    /// <summary>
    /// The certificate template a parish chooses for one sacrament on the Report Settings page (PUT CertificateTemplate/SaveCertificateTemplate).
    /// The parish and the user are never part of it: the repository takes them from UserContextData.
    /// </summary>
    public class CertificateTemplateDTO
    {
        /// <summary>Gets or sets the sacrament (CertificateSacrament): 1 Baptism, 2 First Holy Communion, 3 Confirmation, 4 Matrimony.</summary>
        public int SacramentType { get; set; }

        /// <summary>Gets or sets the chosen template (Parish.CertificateTemplate.Id); the procedure accepts only an active template of SacramentType.</summary>
        public int TemplateId { get; set; }
    }
}
