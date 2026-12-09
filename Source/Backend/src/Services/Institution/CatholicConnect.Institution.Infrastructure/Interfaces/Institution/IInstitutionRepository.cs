namespace CatholicConnect.Institution.Infrastructure.Interfaces.Institution
{
    /// <summary>
    /// Repository interface of the Institution Profile page of the Institution microservice (decision IN22, Institutions phase IN3).
    /// Repository Responsibility:
    /// - Calls Institution.usp_InstitutionProfile_Manage; the institution and the user come from UserContextData (the token), never from the request.
    /// </summary>
    public interface IInstitutionRepository
    {
        #region GET Methods

        /// <summary>
        /// Reads the institution of the token with its owner fields and its open supporting parishes.
        /// </summary>
        /// <returns>The profile, or null when the institution is deleted or unknown.</returns>
        Task<InstitutionDetailResult?> GetProfileAsync();

        /// <summary>
        /// Reads the active countries and states of the profile form.
        /// </summary>
        /// <returns>The countries and the states.</returns>
        Task<InstitutionOptionsResult> GetOptionsAsync();

        /// <summary>
        /// Reads the stored logo name of the institution of the token.
        /// </summary>
        /// <returns>The stored name, or null when there is no logo or no institution.</returns>
        Task<string?> GetLogoFileNameAsync();

        #endregion GET Methods

        #region PUT Methods

        /// <summary>
        /// Saves the institution's own fields and, when given, the new stored logo name (or removes the logo when the input asks for it).
        /// </summary>
        /// <param name="input">The institution fields.</param>
        /// <param name="logoFileName">The server-chosen name of a newly stored logo, or null.</param>
        /// <returns>The outcome and the replaced or removed logo name.</returns>
        Task<InstitutionSaveResult> UpdateProfileAsync(InstitutionDTO input, string? logoFileName);

        #endregion PUT Methods
    }
}
