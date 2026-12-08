namespace CatholicConnect.JobPortal.API.Controllers.Preference
{
    /// <summary>
    /// The job preferences of the signed-in Job Seeker (phase JP3, PHASE.md D3-2 and D3-8): employment and workplace types, Places I Would Work and Open to Work.
    /// Every action needs a Job Portal token of a current Job Seeker (SeekerAccessFilter); the account is the token's, never a value of the request.
    /// </summary>
    [Authorize]
    [SeekerAccess]
    [ApiExplorerSettings(GroupName = SwaggerModuleDoc.JobPortal)]
    [SwaggerTag(JobPortalSwaggerOperationDocs.Preference.ControllerDescription)]
    public class PreferenceController(IPreferenceService service): BaseController
    {
        #region GET Methods

        /// <summary>
        /// Returns the job preferences of the signed-in Job Seeker with the options.
        /// </summary>
        /// <remarks>
        /// Purpose: Job Preferences. Request Flow: PreferenceController.GetPreferences() -> PreferenceService.GetPreferencesAsync() -> usp_Preference_Manage ActionId 1.
        /// </remarks>
        /// <returns>The types, the places, Open to Work, whether the account is adult, and the type options.</returns>
        /// <response code="200">The preferences.</response>
        /// <response code="401">No valid token, or the account is no longer active.</response>
        /// <response code="403">The account is not a current Job Seeker.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpGet]
        [ActionName(ApiActionName.JobPortal.GetPreferences)]
        [SwaggerOperation(Summary = JobPortalSwaggerOperationDocs.Preference.GetPreferencesSummary, Description = JobPortalSwaggerOperationDocs.Preference.GetPreferencesDescription)]
        public async Task<IActionResult> GetPreferences()
        {
            return ApiResultArgs(await service.GetPreferencesAsync(), APIHttpType.HttpGet);
        }

        /// <summary>
        /// Returns one page of the places a Job Seeker may choose.
        /// </summary>
        /// <remarks>
        /// Purpose: The place picker of Job Preferences. Request Flow: PreferenceController.GetPreferencePlaces() -> PreferenceService.GetPreferencePlacesAsync() ->
        /// usp_Preference_Manage ActionId 3.
        /// Validation Details: PreferencePlaceQueryDTOValidator (paging, search, a kind of 1 to 3, a diocese above 0 when sent, no sort other than Name).
        /// </remarks>
        /// <param name="query">The kind of place, the optional diocese, the paging and the search.</param>
        /// <returns>One page of places with the total count.</returns>
        /// <response code="200">The page.</response>
        /// <response code="400">The query is not valid.</response>
        /// <response code="401">No valid token, or the account is no longer active.</response>
        /// <response code="403">The account is not a current Job Seeker.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpGet]
        [ActionName(ApiActionName.JobPortal.GetPreferencePlaces)]
        [SwaggerOperation(Summary = JobPortalSwaggerOperationDocs.Preference.GetPreferencePlacesSummary, Description = JobPortalSwaggerOperationDocs.Preference.GetPreferencePlacesDescription)]
        public async Task<IActionResult> GetPreferencePlaces([FromQuery] PreferencePlaceQueryDTO query)
        {
            return ApiResultArgs(await service.GetPreferencePlacesAsync(query), APIHttpType.HttpGet);
        }

        #endregion GET Methods

        #region PUT Methods

        /// <summary>
        /// Replaces the job preferences.
        /// </summary>
        /// <remarks>
        /// Purpose: Save of Job Preferences. Request Flow: PreferenceController.SavePreferences() -> PreferenceService.SavePreferencesAsync() -> usp_Preference_Manage ActionId 2.
        /// Validation Details: PreferencesDTOValidator.
        /// </remarks>
        /// <param name="input">The types, the places and Open to Work.</param>
        /// <returns>Saved.</returns>
        /// <response code="200">Saved.</response>
        /// <response code="400">A list is missing, too long, or holds a value that is not valid or twice.</response>
        /// <response code="401">No valid token, or the account is no longer active.</response>
        /// <response code="403">The account is not a current Job Seeker.</response>
        /// <response code="422">A type or place that is not available, or Open to Work for an account that is not adult.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpPut]
        [RequestSizeLimit(PreferenceLimits.RequestMaxBytes)]
        [ActionName(ApiActionName.JobPortal.SavePreferences)]
        [SwaggerOperation(Summary = JobPortalSwaggerOperationDocs.Preference.SavePreferencesSummary, Description = JobPortalSwaggerOperationDocs.Preference.SavePreferencesDescription)]
        public async Task<IActionResult> SavePreferences([FromBody] PreferencesDTO input)
        {
            return ApiResultArgs(await service.SavePreferencesAsync(input), APIHttpType.HttpPut);
        }

        #endregion PUT Methods
    }
}
