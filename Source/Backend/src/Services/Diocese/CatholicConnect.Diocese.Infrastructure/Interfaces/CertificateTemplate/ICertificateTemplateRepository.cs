namespace CatholicConnect.Diocese.Infrastructure.Interfaces.CertificateTemplate
{
    /// <summary>
    /// Data access of the diocese Report Settings page (Diocese.usp_CertificateTemplate_Manage). The diocese and the user come from UserContextData.
    /// </summary>
    public interface ICertificateTemplateRepository
    {
        #region GET Methods

        /// <summary>
        /// Reads every active certificate template the signed-in user's diocese sees (the built-in ones and its own) with the ones it set for all parishes.
        /// </summary>
        /// <returns>The templates by sacrament and sort order.</returns>
        Task<List<CertificateTemplateResult>> GetTemplatesAsync();

        /// <summary>
        /// Reads the banner file name of an active template of the signed-in user's diocese.
        /// </summary>
        /// <param name="id">The diocese template.</param>
        /// <returns>The stored file name, or null when the template is not found or has no banner.</returns>
        Task<string?> GetBannerFileNameAsync(int id);

        #endregion GET Methods

        #region POST Methods

        /// <summary>
        /// Creates a template of the signed-in user's diocese, blank or as an independent copy of a template it sees.
        /// </summary>
        /// <param name="input">The sacrament, the name, the description and the template to copy (or none).</param>
        /// <returns>The outcome with the new identifier and code and the source's banner file.</returns>
        Task<CertificateTemplateCreateResult> CreateTemplateAsync(CertificateTemplateCreateDTO input);

        /// <summary>
        /// Records the stored banner file of a template of the signed-in user's diocese, replacing the previous one.
        /// </summary>
        /// <param name="id">The diocese template.</param>
        /// <param name="bannerFileName">The server-chosen file name under the banner folder.</param>
        /// <returns>The outcome with the file the template held before.</returns>
        Task<CertificateTemplateBannerResult> SetBannerAsync(int id, string bannerFileName);

        #endregion POST Methods

        #region PUT Methods

        /// <summary>
        /// Saves the name and description of a template of the signed-in user's diocese.
        /// </summary>
        /// <param name="input">The diocese template, its name and description.</param>
        /// <returns>The outcome.</returns>
        Task<CertificateTemplateSaveResult> UpdateTemplateAsync(CertificateTemplateUpdateDTO input);

        /// <summary>
        /// Sets a template for all the parishes of the signed-in user's diocese (its sacrament) and removes the parishes' own choice of that sacrament.
        /// </summary>
        /// <param name="templateId">The template (built-in or the diocese's own).</param>
        /// <returns>The outcome.</returns>
        Task<CertificateTemplateSaveResult> SetForAllParishesAsync(int templateId);

        #endregion PUT Methods

        #region DELETE Methods

        /// <summary>
        /// Deletes a template of the signed-in user's diocese (soft delete), the setting for all parishes and every parish's choice of it.
        /// </summary>
        /// <param name="id">The diocese template.</param>
        /// <returns>The outcome with the banner file the template held (the service removes it).</returns>
        Task<CertificateTemplateBannerResult> DeleteTemplateAsync(int id);

        /// <summary>
        /// Clears the banner of a template of the signed-in user's diocese.
        /// </summary>
        /// <param name="id">The diocese template.</param>
        /// <returns>The outcome (NotFound also when it has no banner) with the file the template held.</returns>
        Task<CertificateTemplateBannerResult> RemoveBannerAsync(int id);

        /// <summary>
        /// Stops setting a template for all the parishes of the signed-in user's diocese.
        /// </summary>
        /// <param name="templateId">The template that is set.</param>
        /// <returns>The outcome (NotFound when the template was not set).</returns>
        Task<CertificateTemplateSaveResult> ClearForAllParishesAsync(int templateId);

        #endregion DELETE Methods
    }
}
