namespace CatholicConnect.Institution.Infrastructure.Interfaces.Profile
{
    /// <summary>
    /// Data access of My Profile of the Institution portal (decision IN20).
    /// </summary>
    public interface IProfileRepository
    {
        #region GET Methods

        /// <summary>
        /// Reads the profile of the signed-in account in the institution of its token.
        /// </summary>
        /// <returns>The profile, or null when the account has no row in that institution.</returns>
        Task<ProfileResult?> GetProfileAsync();

        #endregion GET Methods

        #region PUT Methods

        /// <summary>
        /// Updates the names of the signed-in account.
        /// </summary>
        /// <param name="input">The first and last name.</param>
        /// <returns>1 updated, 0 not found.</returns>
        Task<int> UpdateProfileAsync(ProfileDTO input);

        #endregion PUT Methods
    }
}
