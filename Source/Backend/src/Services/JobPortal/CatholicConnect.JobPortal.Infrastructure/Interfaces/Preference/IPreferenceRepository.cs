namespace CatholicConnect.JobPortal.Infrastructure.Interfaces.Preference
{
    /// <summary>
    /// Data access of Job Preferences (phase JP3): JobPortal.usp_Preference_Manage (script 706), always for the signed-in account.
    /// </summary>
    public interface IPreferenceRepository
    {
        #region GET Methods

        /// <summary>
        /// Reads the preference set and the form options (ActionId 1).
        /// </summary>
        /// <returns>The preferences, or null when the account is not a current Job Seeker.</returns>
        Task<PreferencesResult?> GetPreferencesAsync();

        /// <summary>
        /// Reads one page of the place picker (ActionId 3).
        /// </summary>
        /// <param name="query">The kind of place, the optional diocese, the paging and the search.</param>
        /// <returns>The page and the total count.</returns>
        Task<PagedResult<PreferencePlaceResult>> GetPreferencePlacesAsync(PreferencePlaceQueryDTO query);

        #endregion GET Methods

        #region PUT Methods

        /// <summary>
        /// Saves the whole preference set (ActionId 2).
        /// </summary>
        /// <param name="input">The types, the places and Open to Work.</param>
        /// <returns>The outcome (SeekerStatus).</returns>
        Task<SeekerResult> SavePreferencesAsync(PreferencesDTO input);

        #endregion PUT Methods
    }
}
