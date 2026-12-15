namespace CatholicConnect.Diocese.Application.Contracts.CertificateTemplate
{
    /// <summary>
    /// Business logic of the diocese Report Settings page: the certificate templates of each sacrament (built-in and the diocese's own), the diocese templates
    /// created, edited (with their banner) and deleted there (their layouts are designed in the Report API designer), and the template the diocese sets for all
    /// its parishes.
    /// </summary>
    public interface ICertificateTemplateService
    {
        #region GET Methods

        /// <summary>
        /// Returns every active certificate template the diocese sees with the ones it set for all parishes marked.
        /// </summary>
        /// <returns>The result with a List of CertificateTemplateResult.</returns>
        Task<ResultArgs> GetTemplatesAsync();

        /// <summary>
        /// Returns the banner image of a diocese template as a file (the template's tile).
        /// </summary>
        /// <param name="id">The diocese template.</param>
        /// <returns>The result with a FileDownloadResult, or NotFound when the template has no banner.</returns>
        Task<ResultArgs> GetBannerAsync(int id);

        #endregion GET Methods

        #region POST Methods

        /// <summary>
        /// Creates a diocese template, blank or as an independent copy of a template the diocese sees, with the uploaded banner or a copy of the source's banner.
        /// </summary>
        /// <param name="input">The sacrament, the name, the description, the template to copy (or none) and the banner (or none).</param>
        /// <returns>The result with the API's message and the new template's identifier and code.</returns>
        Task<ResultArgs> CreateTemplateAsync(CertificateTemplateCreateDTO input);

        #endregion POST Methods

        #region PUT Methods

        /// <summary>
        /// Changes the name and description of a diocese template and replaces or removes its banner.
        /// </summary>
        /// <param name="input">The diocese template, its name, description, new banner (or none) and whether the banner is removed.</param>
        /// <returns>The result with the API's message.</returns>
        Task<ResultArgs> UpdateTemplateAsync(CertificateTemplateUpdateDTO input);

        /// <summary>
        /// Sets a template for all the parishes of the diocese: each of them prints the sacrament's certificate with it until it picks another one.
        /// </summary>
        /// <param name="input">The template.</param>
        /// <returns>The result with the API's message.</returns>
        Task<ResultArgs> SetForAllParishesAsync(CertificateTemplateForAllParishesDTO input);

        #endregion PUT Methods

        #region DELETE Methods

        /// <summary>
        /// Deletes a diocese template; the parishes that printed with it print their default layout again.
        /// </summary>
        /// <param name="id">The diocese template.</param>
        /// <returns>The result with the API's message.</returns>
        Task<ResultArgs> DeleteTemplateAsync(int id);

        /// <summary>
        /// Stops setting a template for all the parishes of the diocese.
        /// </summary>
        /// <param name="id">The template that is set.</param>
        /// <returns>The result with the API's message.</returns>
        Task<ResultArgs> ClearForAllParishesAsync(int id);

        #endregion DELETE Methods
    }
}
