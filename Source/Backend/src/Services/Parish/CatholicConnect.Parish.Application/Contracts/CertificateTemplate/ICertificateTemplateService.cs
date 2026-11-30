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

        #endregion GET Methods

        #region PUT Methods

        /// <summary>
        /// Sets the template the parish prints one sacrament's certificate with.
        /// </summary>
        /// <param name="input">The sacrament and the template.</param>
        /// <returns>The result with the API's message.</returns>
        Task<ResultArgs> SaveTemplateAsync(CertificateTemplateDTO input);

        #endregion PUT Methods
    }
}
