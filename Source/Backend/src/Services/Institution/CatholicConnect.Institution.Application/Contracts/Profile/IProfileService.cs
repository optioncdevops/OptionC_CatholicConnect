namespace CatholicConnect.Institution.Application.Contracts.Profile
{
    /// <summary>
    /// My Profile of the Institution portal (decision IN20).
    /// </summary>
    public interface IProfileService
    {
        #region GET Methods

        /// <summary>
        /// Returns the profile of the signed-in account in the institution of its token.
        /// </summary>
        /// <returns>ResultArgs containing a ProfileResult.</returns>
        Task<ResultArgs> GetProfileAsync();

        #endregion GET Methods

        #region PUT Methods

        /// <summary>
        /// Updates the names of the signed-in account.
        /// </summary>
        /// <param name="input">The first and last name.</param>
        /// <returns>ResultArgs with the outcome.</returns>
        Task<ResultArgs> UpdateProfileAsync(ProfileDTO input);

        #endregion PUT Methods
    }
}
