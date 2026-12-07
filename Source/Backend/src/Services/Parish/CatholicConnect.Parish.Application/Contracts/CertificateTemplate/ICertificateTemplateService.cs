namespace CatholicConnect.Parish.Application.Contracts.CertificateTemplate
{
    /// <summary>
    /// Business logic of the Report Settings page: the certificate templates of each sacrament (built-in and the parish's own), the one the parish prints,
    /// and the parish templates created, renamed and deleted there (their layouts are designed in the Report API designer).
    /// </summary>
    public interface ICertificateTemplateService
    {
        #region GET Methods

        /// <summary>
        /// Returns every active certificate template the parish sees with the one it prints marked (Report Settings).
        /// </summary>
        /// <returns>The result with a List of CertificateTemplateResult.</returns>
        Task<ResultArgs> GetTemplatesAsync();

        /// <summary>
        /// Returns the templates a certificate can be printed with and the one the parish prints by default (the certificate pages).
        /// </summary>
        /// <returns>The result with a List of CertificateTemplateResult.</returns>
        Task<ResultArgs> GetTemplateOptionsAsync();

        /// <summary>
        /// Returns the banner image of a parish template as a file (Report Settings, the template's tile).
        /// </summary>
        /// <param name="id">The parish template.</param>
        /// <returns>The result with a FileDownloadResult, or NotFound when the template has no banner.</returns>
        Task<ResultArgs> GetBannerAsync(int id);

        #endregion GET Methods

        #region POST Methods

        /// <summary>
        /// Creates a parish template, blank or as an independent copy of a template the parish sees.
        /// </summary>
        /// <param name="input">The sacrament, the name, the description and the template to copy (or none).</param>
        /// <returns>The result with the API's message and the new template's identifier and code.</returns>
        Task<ResultArgs> CreateTemplateAsync(CertificateTemplateCreateDTO input);

        /// <summary>
        /// Stores the banner image of a parish template, replacing the previous one.
        /// </summary>
        /// <param name="input">The parish template and the image.</param>
        /// <returns>The result with the API's message.</returns>
        Task<ResultArgs> UploadBannerAsync(CertificateTemplateBannerDTO input);

        #endregion POST Methods

        #region PUT Methods

        /// <summary>
        /// Sets the template the parish prints one sacrament's certificate with.
        /// </summary>
        /// <param name="input">The sacrament and the template.</param>
        /// <returns>The result with the API's message.</returns>
        Task<ResultArgs> SaveTemplateAsync(CertificateTemplateDTO input);

        /// <summary>
        /// Renames a parish template and changes its description.
        /// </summary>
        /// <param name="input">The parish template, its name and description.</param>
        /// <returns>The result with the API's message.</returns>
        Task<ResultArgs> UpdateTemplateAsync(CertificateTemplateUpdateDTO input);

        #endregion PUT Methods

        #region DELETE Methods

        /// <summary>
        /// Deletes a parish template; the parish then prints its default layout where it had chosen it.
        /// </summary>
        /// <param name="id">The parish template.</param>
        /// <returns>The result with the API's message.</returns>
        Task<ResultArgs> DeleteTemplateAsync(int id);

        /// <summary>
        /// Removes the banner image of a parish template and its file.
        /// </summary>
        /// <param name="id">The parish template.</param>
        /// <returns>The result with the API's message.</returns>
        Task<ResultArgs> RemoveBannerAsync(int id);

        #endregion DELETE Methods
    }
}
