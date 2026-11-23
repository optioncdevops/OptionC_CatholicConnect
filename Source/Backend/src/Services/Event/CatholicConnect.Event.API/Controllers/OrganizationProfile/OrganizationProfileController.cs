namespace CatholicConnect.Event.API.Controllers.OrganizationProfile
{
    /// <summary>
    /// API controller for the organization profile of the signed-in user's parish. Every action needs a signed-in user with the right on the Organization Profile
    /// feature: Read Only may read, Read/Write may also change.
    /// Service Responsibility:
    /// - IOrganizationProfileService applies the business rules and returns ResultArgs; the parish and the user are the signed-in user's.
    /// </summary>
    [Authorize]
    [FeatureAccess(EventFeature.OrganizationProfile)]
    [ApiExplorerSettings(GroupName = SwaggerModuleDoc.Event)]
    [SwaggerTag(EventSwaggerOperationDocs.OrganizationProfile.ControllerDescription)]
    public class OrganizationProfileController(IOrganizationProfileService service): BaseController
    {
        #region GET Methods

        /// <summary>
        /// Returns the organization profile of the parish.
        /// </summary>
        /// <remarks>
        /// Purpose: Fill the Organization Profile form.
        /// Request Flow: Client API GET -> OrganizationProfileController.GetOrganizationProfile() -> IOrganizationProfileService.GetOrganizationProfileAsync() -> Database.
        /// Validation Details: FeatureAccessFilter checks the right on the Organization Profile feature.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls IOrganizationProfileService.GetOrganizationProfileAsync().
        /// Response Details: Standard ResultArgs holding an OrganizationProfileResult with status 200, or 401, 403, 404, 500.
        /// </remarks>
        /// <returns>The profile.</returns>
        /// <response code="200">The profile.</response>
        /// <response code="403">No right on the Organization Profile feature.</response>
        /// <response code="404">The parish does not exist.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpGet]
        [ActionName(ApiActionName.Event.GetOrganizationProfile)]
        [SwaggerOperation(Summary = EventSwaggerOperationDocs.OrganizationProfile.GetOrganizationProfileSummary, Description = EventSwaggerOperationDocs.OrganizationProfile.GetOrganizationProfileDescription)]
        public async Task<IActionResult> GetOrganizationProfile()
        {
            return ApiResultArgs(await service.GetOrganizationProfileAsync(), APIHttpType.HttpGet);
        }

        /// <summary>
        /// Returns the countries, the states of one country, the industries and the business types.
        /// </summary>
        /// <remarks>
        /// Purpose: Fill the dependent Country and State selects.
        /// Request Flow: Client API GET -> OrganizationProfileController.GetOrganizationProfileOptions() -> IOrganizationProfileService.GetOrganizationProfileOptionsAsync() -> Database.
        /// Validation Details: OrganizationProfileOptionsQueryDTOValidator runs before the action; FeatureAccessFilter checks the right on the Organization Profile feature.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls IOrganizationProfileService.GetOrganizationProfileOptionsAsync().
        /// Response Details: Standard ResultArgs holding an OrganizationProfileOptionsResult with status 200, or 400, 401, 403, 500.
        /// </remarks>
        /// <param name="query">The country whose states are listed.</param>
        /// <returns>The lists.</returns>
        /// <response code="200">The lists.</response>
        /// <response code="400">The country is invalid.</response>
        /// <response code="403">No right on the Organization Profile feature.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpGet]
        [ActionName(ApiActionName.Event.GetOrganizationProfileOptions)]
        [SwaggerOperation(Summary = EventSwaggerOperationDocs.OrganizationProfile.GetOrganizationProfileOptionsSummary, Description = EventSwaggerOperationDocs.OrganizationProfile.GetOrganizationProfileOptionsDescription)]
        public async Task<IActionResult> GetOrganizationProfileOptions([FromQuery] OrganizationProfileOptionsQueryDTO query)
        {
            return ApiResultArgs(await service.GetOrganizationProfileOptionsAsync(query), APIHttpType.HttpGet);
        }

        #endregion GET Methods

        #region PUT Methods

        /// <summary>
        /// Saves the organization profile of the parish.
        /// </summary>
        /// <remarks>
        /// Purpose: The Save button of the Organization Profile form.
        /// Request Flow: Client API PUT -> OrganizationProfileController.SaveOrganizationProfile() -> IOrganizationProfileService.SaveOrganizationProfileAsync() -> Database.
        /// Validation Details: OrganizationProfileDTOValidator runs before the action; FeatureAccessFilter checks Read/Write on the Organization Profile feature.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls IOrganizationProfileService.SaveOrganizationProfileAsync().
        /// Response Details: Standard ResultArgs with status 200, or 400, 401, 403, 422, 500.
        /// </remarks>
        /// <param name="input">The profile.</param>
        /// <returns>The outcome.</returns>
        /// <response code="200">Saved.</response>
        /// <response code="400">The form is invalid.</response>
        /// <response code="403">No Read/Write right on the Organization Profile feature.</response>
        /// <response code="422">The state does not belong to the country, is required, or the country is invalid.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpPut]
        [ActionName(ApiActionName.Event.SaveOrganizationProfile)]
        [SwaggerOperation(Summary = EventSwaggerOperationDocs.OrganizationProfile.SaveOrganizationProfileSummary, Description = EventSwaggerOperationDocs.OrganizationProfile.SaveOrganizationProfileDescription)]
        public async Task<IActionResult> SaveOrganizationProfile([FromBody] OrganizationProfileDTO input)
        {
            return ApiResultArgs(await service.SaveOrganizationProfileAsync(input), APIHttpType.HttpPut);
        }

        #endregion PUT Methods
    }
}
