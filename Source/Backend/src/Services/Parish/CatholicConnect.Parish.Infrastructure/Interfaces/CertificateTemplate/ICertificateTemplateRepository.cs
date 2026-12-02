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

        /// <summary>
        /// Reads the file names of the preview image of a template the signed-in user's parish may use.
        /// </summary>
        /// <param name="templateId">The template identifier.</param>
        /// <returns>The file names, or null when the template has no image or belongs to another parish.</returns>
        Task<CertificateTemplateFileResult?> GetTemplateFileAsync(int templateId);

        #endregion GET Methods

        #region POST Methods

        /// <summary>
        /// Adds a custom template of the signed-in user's parish for an image the service has stored.
        /// </summary>
        /// <param name="input">The sacrament, name and description.</param>
        /// <param name="originalFileName">The name the image was uploaded under.</param>
        /// <param name="storedFileName">The name the service stored the image under.</param>
        /// <returns>The outcome: the new id, or a CertificateTemplateSaveStatus.</returns>
        Task<CertificateTemplateSaveResult> AddCustomTemplateAsync(CustomCertificateTemplateDTO input, string originalFileName, string storedFileName);

        #endregion POST Methods

        #region PUT Methods

        /// <summary>
        /// Saves the template the signed-in user's parish prints one sacrament's certificate with.
        /// </summary>
        /// <param name="input">The sacrament and the template.</param>
        /// <returns>The outcome, read as CertificateTemplateSaveStatus.</returns>
        Task<CertificateTemplateSaveResult> SaveTemplateAsync(CertificateTemplateDTO input);

        #endregion PUT Methods

        #region DELETE Methods

        /// <summary>
        /// Deletes a custom template of the signed-in user's parish (a parish that printed with it falls back to the default).
        /// </summary>
        /// <param name="templateId">The template identifier.</param>
        /// <returns>The outcome with the stored image name to remove.</returns>
        Task<CertificateTemplateDeleteResult> DeleteCustomTemplateAsync(int templateId);

        #endregion DELETE Methods
    }
}
