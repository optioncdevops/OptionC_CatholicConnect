namespace CatholicConnect.Parish.Application.Contracts.CertificateTemplate
{
    /// <summary>
    /// Business logic of the Report Settings page: the certificate templates of each sacrament and the one the parish prints.
    /// </summary>
    public interface ICertificateTemplateService
    {
        #region GET Methods

        /// <summary>
        /// Returns every active certificate template with the one the parish prints marked.
        /// </summary>
        /// <returns>The result with a List of CertificateTemplateResult.</returns>
        Task<ResultArgs> GetTemplatesAsync();

        /// <summary>
        /// Returns the template code the parish prints each sacrament's certificate with.
        /// </summary>
        /// <returns>The result with a List of SelectedCertificateTemplateResult.</returns>
        Task<ResultArgs> GetSelectedTemplatesAsync();

        /// <summary>
        /// Returns the preview image of a template the parish may use, as a file.
        /// </summary>
        /// <param name="templateId">The template identifier.</param>
        /// <returns>The result with a FileDownloadResult.</returns>
        Task<ResultArgs> GetTemplateImageAsync(int templateId);

        #endregion GET Methods

        #region POST Methods

        /// <summary>
        /// Stores the preview image and adds a custom template of the parish.
        /// </summary>
        /// <param name="input">The sacrament, name, description and image.</param>
        /// <returns>The result with the new template id and the API's message.</returns>
        Task<ResultArgs> AddCustomTemplateAsync(CustomCertificateTemplateDTO input);

        #endregion POST Methods

        #region PUT Methods

        /// <summary>
        /// Sets the template the parish prints one sacrament's certificate with.
        /// </summary>
        /// <param name="input">The sacrament and the template.</param>
        /// <returns>The result with the API's message.</returns>
        Task<ResultArgs> SaveTemplateAsync(CertificateTemplateDTO input);

        #endregion PUT Methods

        #region DELETE Methods

        /// <summary>
        /// Deletes a custom template of the parish and its preview image.
        /// </summary>
        /// <param name="templateId">The template identifier.</param>
        /// <returns>The result with the API's message.</returns>
        Task<ResultArgs> DeleteCustomTemplateAsync(int templateId);

        #endregion DELETE Methods
    }
}
