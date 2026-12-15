namespace CatholicConnect.Parish.Infrastructure.Interfaces.CertificateTemplate
{
    /// <summary>
    /// Data access of the Report Settings page (Parish.usp_CertificateTemplate_Manage). The parish and the user come from UserContextData.
    /// </summary>
    public interface ICertificateTemplateRepository
    {
        #region GET Methods

        /// <summary>
        /// Reads every active certificate template the signed-in user's parish sees (the built-in ones, its diocese's and its own) with IsSelected and IsSetByDiocese.
        /// </summary>
        /// <returns>The templates by sacrament and sort order.</returns>
        Task<List<CertificateTemplateResult>> GetTemplatesAsync();

        /// <summary>
        /// Reads the banner file name of an active template of the signed-in user's parish or of its diocese.
        /// </summary>
        /// <param name="id">The template.</param>
        /// <returns>The stored file name, or null when the template is not found or has no banner.</returns>
        Task<string?> GetBannerFileNameAsync(int id);

        #endregion GET Methods

        #region POST Methods

        /// <summary>
        /// Creates a template of the signed-in user's parish, blank or as an independent copy of a template it sees.
        /// </summary>
        /// <param name="input">The sacrament, the name, the description and the template to copy (or none).</param>
        /// <returns>The outcome, read as CertificateTemplateSaveStatus, with the new identifier and code and the source's banner file.</returns>
        Task<CertificateTemplateCreateResult> CreateTemplateAsync(CertificateTemplateCreateDTO input);

        /// <summary>
        /// Records the stored banner file of a template of the signed-in user's parish, replacing the previous one.
        /// </summary>
        /// <param name="id">The parish template.</param>
        /// <param name="bannerFileName">The server-chosen file name under the banner folder.</param>
        /// <returns>The outcome, read as CertificateTemplateSaveStatus, with the file the template held before.</returns>
        Task<CertificateTemplateBannerResult> SetBannerAsync(int id, string bannerFileName);

        #endregion POST Methods

        #region PUT Methods

        /// <summary>
        /// Saves the template the signed-in user's parish prints one sacrament's certificate with.
        /// </summary>
        /// <param name="input">The sacrament and the template.</param>
        /// <returns>The outcome, read as CertificateTemplateSaveStatus.</returns>
        Task<CertificateTemplateSaveResult> SaveTemplateAsync(CertificateTemplateDTO input);

        /// <summary>
        /// Saves the name and description of a template of the signed-in user's parish.
        /// </summary>
        /// <param name="input">The parish template, its name and description.</param>
        /// <returns>The outcome, read as CertificateTemplateSaveStatus.</returns>
        Task<CertificateTemplateSaveResult> UpdateTemplateAsync(CertificateTemplateUpdateDTO input);

        #endregion PUT Methods

        #region DELETE Methods

        /// <summary>
        /// Deletes a template of the signed-in user's parish (soft delete) and the parish's choice of it.
        /// </summary>
        /// <param name="id">The parish template.</param>
        /// <returns>The outcome, read as CertificateTemplateSaveStatus, with the banner file the template held (the service removes it).</returns>
        Task<CertificateTemplateBannerResult> DeleteTemplateAsync(int id);

        /// <summary>
        /// Clears the banner of a template of the signed-in user's parish.
        /// </summary>
        /// <param name="id">The parish template.</param>
        /// <returns>The outcome, read as CertificateTemplateSaveStatus (NotFound also when it has no banner), with the file the template held.</returns>
        Task<CertificateTemplateBannerResult> RemoveBannerAsync(int id);

        #endregion DELETE Methods
    }
}
