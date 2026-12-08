namespace CatholicConnect.Institution.Application.Contracts.Institution
{
    /// <summary>
    /// Service contract of the Institution Profile page of the Institution microservice (decision IN22, Institutions phase IN3).
    /// Acts as the business-logic layer between InstitutionController and IInstitutionRepository.
    /// Responsibility:
    /// - Reads the institution of the token, its form lists and its logo, and saves the fields the institution keeps itself; owns every ResultArgs.
    /// </summary>
    public interface IInstitutionService
    {
        #region GET Methods

        /// <summary>
        /// Returns the institution of the token: the owner fields (read only), the institution's own fields and the supporting parishes.
        /// </summary>
        /// <returns>ResultArgs containing an InstitutionDetailResult.</returns>
        Task<ResultArgs> GetProfileAsync();

        /// <summary>
        /// Returns the countries and states of the profile form.
        /// </summary>
        /// <returns>ResultArgs containing an InstitutionOptionsResult.</returns>
        Task<ResultArgs> GetOptionsAsync();

        /// <summary>
        /// Returns the logo of the institution as an image file.
        /// </summary>
        /// <returns>ResultArgs containing a FileDownloadResult.</returns>
        Task<ResultArgs> GetLogoAsync();

        #endregion GET Methods

        #region PUT Methods

        /// <summary>
        /// Saves the institution's own fields and its logo (new, kept or removed).
        /// </summary>
        /// <param name="input">The institution fields and the logo.</param>
        /// <returns>ResultArgs with the outcome.</returns>
        Task<ResultArgs> UpdateProfileAsync(InstitutionDTO input);

        #endregion PUT Methods
    }
}
