namespace CatholicConnect.JobPortal.Application.Services.Preference
{
    /// <summary>
    /// Job Preferences of the signed-in Job Seeker (phase JP3, PHASE.md D3-2 and D3-8).
    /// Service Responsibility:
    /// - Owns the ResultArgs of the Job Preferences page: reads the preferences with the options, pages the place picker and saves the whole form, mapping the
    ///   procedure outcomes (SeekerStatus) to catalog messages. The account is always the token's (UserContextData), never a value of the request.
    /// </summary>
    public class PreferenceService(IPreferenceRepository repository, UserContextData userContext, ILogger<PreferenceService> logger): IPreferenceService
    {
        #region GET Methods

        /// <summary>
        /// Returns the preferences of the signed-in Job Seeker with the options of the form.
        /// </summary>
        /// <remarks>
        /// Purpose: The Job Preferences page.
        /// Request Flow: PreferenceController.GetPreferences() -> PreferenceService.GetPreferencesAsync() -> IPreferenceRepository.GetPreferencesAsync().
        /// Business Logic: JobPortal.usp_Preference_Manage ActionId 1 answers no flags row for an account that is not a current Job Seeker; Open to Work is read as
        /// off whenever the account is not adult (D3-8).
        /// Response Details: Success with "Data retrieved successfully." and the PreferencesResult; Forbidden with "This page is for job seekers.";
        /// InternalServerError (logged).
        /// </remarks>
        /// <returns>ResultArgs with the PreferencesResult, or Forbidden.</returns>
        public async Task<ResultArgs> GetPreferencesAsync()
        {
            var result = new ResultArgs();
            try
            {
                var preferences = await repository.GetPreferencesAsync();
                (result.StatusCode, result.StatusMessage) = preferences is null ? (ErrorCodes.Forbidden, JobPortalMessages.SeekerOnly) : (ErrorCodes.Success, ErrorMessages.DataRetrievedSuccessfully);
                result.ResultData = preferences;
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, JobPortalLogMessages.PreferenceFailed, userContext.UserId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        /// <summary>
        /// Returns one page of the places a Job Seeker may choose as Places I Would Work.
        /// </summary>
        /// <remarks>
        /// Purpose: The place picker of Job Preferences (JP-D12).
        /// Request Flow: PreferenceController.GetPreferencePlaces() -> PreferenceService.GetPreferencePlacesAsync() -> IPreferenceRepository.GetPreferencePlacesAsync().
        /// Validation Details: PreferencePlaceQueryDTOValidator ran before the action (a kind of 1 to 3, a diocese above 0 when sent, the paging and search rules).
        /// Business Logic: usp_Preference_Manage ActionId 3 lists only live places (the JP2 rules), paged, sorted and searched by name prefix in SQL.
        /// Response Details: Success with "Data retrieved successfully." and the page; InternalServerError (logged).
        /// </remarks>
        /// <param name="query">The kind of place, the optional diocese, the paging and the search.</param>
        /// <returns>ResultArgs with the PagedResult of PreferencePlaceResult.</returns>
        public async Task<ResultArgs> GetPreferencePlacesAsync(PreferencePlaceQueryDTO query)
        {
            ArgumentNullException.ThrowIfNull(query);
            var result = new ResultArgs();
            try
            {
                result.ResultData = await repository.GetPreferencePlacesAsync(query);
                result.StatusCode = ErrorCodes.Success;
                result.StatusMessage = ErrorMessages.DataRetrievedSuccessfully;
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, JobPortalLogMessages.PreferenceFailed, userContext.UserId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        #endregion GET Methods

        #region PUT Methods

        /// <summary>
        /// Replaces the preferences of the signed-in Job Seeker.
        /// </summary>
        /// <remarks>
        /// Purpose: Save of the Job Preferences page.
        /// Request Flow: PreferenceController.SavePreferences() -> PreferenceService.SavePreferencesAsync() -> IPreferenceRepository.SavePreferencesAsync().
        /// Validation Details: PreferencesDTOValidator ran before the action (lists given, at most PreferenceLimits.TypesMax types and PreferenceLimits.PlacesMax
        /// places, each once, kinds 1 to 3).
        /// Business Logic: usp_Preference_Manage ActionId 2 replaces the three lists and the flag in one transaction and checks every rule again: an unknown or
        /// repeated type or place, more than five places or a malformed list (Invalid), an unknown type or a place that is not live (LookupInvalid), Open to Work for an account that is not adult
        /// (OpenToWorkAdultsOnly, JP-D16), an account that is not a current Job Seeker (NotSeeker).
        /// Response Details: Success with "Saved successfully."; Forbidden with "This page is for job seekers."; UnprocessableEntity with the rule's text;
        /// InternalServerError (logged).
        /// </remarks>
        /// <param name="input">The types, the places and Open to Work.</param>
        /// <returns>ResultArgs with Success, or the refusal.</returns>
        public async Task<ResultArgs> SavePreferencesAsync(PreferencesDTO input)
        {
            ArgumentNullException.ThrowIfNull(input);
            var result = new ResultArgs();
            try
            {
                var saved = await repository.SavePreferencesAsync(input);
                (result.StatusCode, result.StatusMessage) = (SeekerStatus)saved.Result switch
                {
                    SeekerStatus.Done => (ErrorCodes.Success, ErrorMessages.SavedSuccessfully),
                    SeekerStatus.NotSeeker => (ErrorCodes.Forbidden, JobPortalMessages.SeekerOnly),
                    SeekerStatus.OpenToWorkAdultsOnly => (ErrorCodes.UnprocessableEntity, JobPortalMessages.OpenToWorkAdultsOnly),
                    SeekerStatus.Invalid => (ErrorCodes.UnprocessableEntity, JobPortalMessages.SeekerValueInvalid),
                    SeekerStatus.LookupInvalid => (ErrorCodes.UnprocessableEntity, JobPortalMessages.PreferenceChoiceInvalid),
                    SeekerStatus.NotFound or SeekerStatus.ResumeLimit => (ErrorCodes.InternalServerError, ErrorMessages.SaveFailed),
                    _ => (ErrorCodes.InternalServerError, ErrorMessages.SaveFailed)
                };
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, JobPortalLogMessages.PreferenceFailed, userContext.UserId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        #endregion PUT Methods
    }
}
