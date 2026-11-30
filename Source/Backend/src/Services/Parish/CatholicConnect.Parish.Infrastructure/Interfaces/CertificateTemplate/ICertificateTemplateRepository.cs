namespace CatholicConnect.Parish.Infrastructure.Interfaces.CertificateTemplate
{
    /// <summary>
    /// Data access of the Report Settings page (Parish.usp_CertificateTemplate_Manage). The parish and the user come from UserContextData.
    /// </summary>
    public interface ICertificateTemplateRepository
    {
        #region GET Methods

        /// <summary>
        /// Reads every active certificate template with IsSelected for the signed-in user's parish.
        /// </summary>
        /// <returns>The templates by sacrament and sort order.</returns>
        Task<List<CertificateTemplateResult>> GetTemplatesAsync();

        /// <summary>
        /// Reads the template code the signed-in user's parish prints each sacrament's certificate with.
        /// </summary>
        /// <returns>One row per sacrament.</returns>
        Task<List<SelectedCertificateTemplateResult>> GetSelectedTemplatesAsync();

        #endregion GET Methods

        #region PUT Methods

        /// <summary>
        /// Saves the template the signed-in user's parish prints one sacrament's certificate with.
        /// </summary>
        /// <param name="input">The sacrament and the template.</param>
        /// <returns>The outcome, read as CertificateTemplateSaveStatus.</returns>
        Task<CertificateTemplateSaveResult> SaveTemplateAsync(CertificateTemplateDTO input);

        #endregion PUT Methods
    }
}
