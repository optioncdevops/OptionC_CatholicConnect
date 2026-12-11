namespace CatholicConnect.JobPortal.Application.Contracts.Preference
{
    /// <summary>
    /// Business contract of Job Preferences (phase JP3): the employment and workplace types, the Places I Would Work (JP-D12) and Open to Work (JP-D16) of the
    /// signed-in Job Seeker.
    /// </summary>
    public interface IPreferenceService
    {
        #region GET Methods

        /// <summary>
        /// Returns the preferences of the signed-in Job Seeker with the options of the form.
        /// </summary>
        /// <returns>ResultArgs with the PreferencesResult, or Forbidden for an account that is not a current Job Seeker.</returns>
        Task<ResultArgs> GetPreferencesAsync();

        /// <summary>
        /// Returns one page of the places a Job Seeker may choose as Places I Would Work.
        /// </summary>
        /// <param name="query">The kind of place, the optional diocese, the paging and the search.</param>
        /// <returns>ResultArgs with the PagedResult of PreferencePlaceResult.</returns>
        Task<ResultArgs> GetPreferencePlacesAsync(PreferencePlaceQueryDTO query);

        #endregion GET Methods

        #region PUT Methods

        /// <summary>
        /// Replaces the preferences of the signed-in Job Seeker.
        /// </summary>
        /// <param name="input">The types, the places and Open to Work.</param>
        /// <returns>ResultArgs with Success, or the refusal.</returns>
        Task<ResultArgs> SavePreferencesAsync(PreferencesDTO input);

        #endregion PUT Methods
    }
}
