namespace CatholicConnect.Parish.API.Controllers.ParishProfile
{
    /// <summary>
    /// API controller for the Parish profile pages of the Parish microservice (menu feature "Parish": the profile, its edit with the logo; menu feature
    /// "Our Pastors": the current pastors). Every action needs a signed-in user with the right on the feature: Read Only may read, Read/Write may also change.
    /// Service Responsibility:
    /// - IParishProfileService applies the business rules, stores the logo files and returns ResultArgs; the parish is the signed-in user's, never a value of the request.
    /// </summary>
    [Authorize]
    [FeatureAccess(ParishFeature.Parish)]
    [ApiExplorerSettings(GroupName = SwaggerModuleDoc.Parish)]
    [SwaggerTag(ParishSwaggerOperationDocs.ParishProfile.ControllerDescription)]
    public class ParishProfileController(IParishProfileService service): BaseController
    {
        #region GET Methods

        /// <summary>
        /// Returns the parish of the signed-in user with its clergy, mission parishes office timings, mass schedule, ministries and staff.
        /// </summary>
        /// <remarks>
        /// Purpose: Fill the Parish page and the edit form.
        /// Request Flow: Client API GET -> ParishProfileController.GetProfile() -> IParishProfileService.GetProfileAsync() -> Database.
        /// Validation Details: FeatureAccessFilter checks the right on the feature.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls IParishProfileService.GetProfileAsync().
        /// Response Details: Standard ResultArgs holding a ParishProfileDetailResult with status 200, or 401, 403, 404, 500.
        /// </remarks>
        /// <returns>The profile.</returns>
        /// <response code="200">The profile.</response>
        /// <response code="403">No right on the feature.</response>
        /// <response code="404">The parish no longer exists.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpGet]
        [ActionName(ApiActionName.Parish.GetParishProfile)]
        [SwaggerOperation(Summary = ParishSwaggerOperationDocs.ParishProfile.GetProfileSummary, Description = ParishSwaggerOperationDocs.ParishProfile.GetProfileDescription)]
        public async Task<IActionResult> GetProfile()
        {
            return ApiResultArgs(await service.GetProfileAsync(), APIHttpType.HttpGet);
        }

        /// <summary>
        /// Returns the lists of the edit form.
        /// </summary>
        /// <remarks>
        /// Purpose: Fill the Vicariate, Parish Priest, Pastors, clergy, Country and State selects.
        /// Request Flow: Client API GET -> ParishProfileController.GetOptions() -> IParishProfileService.GetOptionsAsync() -> Database.
        /// Validation Details: FeatureAccessFilter checks the right on the feature.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls IParishProfileService.GetOptionsAsync().
        /// Response Details: Standard ResultArgs holding a ParishProfileOptionsResult with status 200, or 401, 403, 500.
        /// </remarks>
        /// <returns>The lists.</returns>
        /// <response code="200">The lists.</response>
        /// <response code="403">No right on the feature.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpGet]
        [ActionName(ApiActionName.Parish.GetParishOptions)]
        [SwaggerOperation(Summary = ParishSwaggerOperationDocs.ParishProfile.GetOptionsSummary, Description = ParishSwaggerOperationDocs.ParishProfile.GetOptionsDescription)]
        public async Task<IActionResult> GetOptions()
        {
            return ApiResultArgs(await service.GetOptionsAsync(), APIHttpType.HttpGet);
        }

        /// <summary>
        /// Returns the logo of the parish as an image file.
        /// </summary>
        /// <remarks>
        /// Purpose: Show the logo on the Parish page and the edit form; the browser never receives a file path.
        /// Request Flow: Client API GET -> ParishProfileController.GetLogo() -> IParishProfileService.GetLogoAsync() -> Database and file folder.
        /// Validation Details: FeatureAccessFilter checks the right on the feature.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls IParishProfileService.GetLogoAsync().
        /// Response Details: The image file (image/png or image/jpeg) with status 200, or the ResultArgs envelope with 401, 403, 404, 500.
        /// </remarks>
        /// <returns>The image.</returns>
        /// <response code="200">The image.</response>
        /// <response code="403">No right on the feature.</response>
        /// <response code="404">No logo.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpGet]
        [ActionName(ApiActionName.Parish.GetParishLogo)]
        [SwaggerOperation(Summary = ParishSwaggerOperationDocs.ParishProfile.GetLogoSummary, Description = ParishSwaggerOperationDocs.ParishProfile.GetLogoDescription)]
        public async Task<IActionResult> GetLogo()
        {
            return ApiFileResultArgs(await service.GetLogoAsync(), APIHttpType.HttpGet);
        }

        /// <summary>
        /// Returns the current parish priest and clergy of the parish.
        /// </summary>
        /// <remarks>
        /// Purpose: Fill the Our Pastors page.
        /// Request Flow: Client API GET -> ParishProfileController.GetPastors() -> IParishProfileService.GetPastorsAsync() -> Database.
        /// Validation Details: FeatureAccessFilter checks the right on the Our Pastors feature (the attribute of the action).
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls IParishProfileService.GetPastorsAsync().
        /// Response Details: Standard ResultArgs holding a list of ParishClergyResult with status 200, or 401, 403, 500.
        /// </remarks>
        /// <returns>The clergy.</returns>
        /// <response code="200">The clergy.</response>
        /// <response code="403">No right on the feature.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpGet]
        [FeatureAccess(ParishFeature.OurPastors)]
        [ActionName(ApiActionName.Parish.GetPastors)]
        [SwaggerOperation(Summary = ParishSwaggerOperationDocs.ParishProfile.GetPastorsSummary, Description = ParishSwaggerOperationDocs.ParishProfile.GetPastorsDescription)]
        public async Task<IActionResult> GetPastors()
        {
            return ApiResultArgs(await service.GetPastorsAsync(), APIHttpType.HttpGet);
        }

        /// <summary>
        /// Returns the cluster of the parish with its parishes and the clergy serving it.
        /// </summary>
        /// <remarks>
        /// Purpose: Fill the read-only Cluster card of the Parish page.
        /// Request Flow: Client API GET -> ParishProfileController.GetParishCluster() -> IParishProfileService.GetClusterAsync() -> Database.
        /// Validation Details: None; FeatureAccessFilter checks the right on the Parish feature (the attribute of the class).
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls IParishProfileService.GetClusterAsync().
        /// Response Details: Standard ResultArgs holding a ParishClusterDetailResult (Cluster null when the parish is in no cluster) with status 200, or 401, 403, 500.
        /// </remarks>
        /// <returns>The cluster card.</returns>
        /// <response code="200">The cluster card.</response>
        /// <response code="403">No right on the feature.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpGet]
        [ActionName(ApiActionName.Parish.GetParishCluster)]
        [SwaggerOperation(Summary = ParishSwaggerOperationDocs.ParishProfile.GetParishClusterSummary, Description = ParishSwaggerOperationDocs.ParishProfile.GetParishClusterDescription)]
        public async Task<IActionResult> GetParishCluster()
        {
            return ApiResultArgs(await service.GetClusterAsync(), APIHttpType.HttpGet);
        }

        /// <summary>
        /// Returns one page of the pastor history of the parish.
        /// </summary>
        /// <remarks>
        /// Purpose: Fill the Pastor History grid at the bottom of the Parish page.
        /// Request Flow: Client API GET -> ParishProfileController.GetPastorHistory() -> IParishProfileService.GetPastorHistoryAsync() -> Database.
        /// Validation Details: PastorHistoryQueryDTOValidator runs before the action; FeatureAccessFilter checks the right on the Parish feature.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls IParishProfileService.GetPastorHistoryAsync().
        /// Response Details: Standard ResultArgs holding a PagedResult of PastorHistoryResult with status 200, or 400, 401, 403, 500.
        /// </remarks>
        /// <param name="query">The paging, search and sort values.</param>
        /// <returns>The page.</returns>
        /// <response code="200">The page.</response>
        /// <response code="400">The paging values are invalid.</response>
        /// <response code="403">No right on the feature.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpGet]
        [ActionName(ApiActionName.Parish.GetPastorHistory)]
        [SwaggerOperation(Summary = ParishSwaggerOperationDocs.ParishProfile.GetPastorHistorySummary, Description = ParishSwaggerOperationDocs.ParishProfile.GetPastorHistoryDescription)]
        public async Task<IActionResult> GetPastorHistory([FromQuery] PastorHistoryQueryDTO query)
        {
            return ApiResultArgs(await service.GetPastorHistoryAsync(query), APIHttpType.HttpGet);
        }

        #endregion GET Methods

        #region PUT Methods

        /// <summary>
        /// Saves the profile of the parish, with a new or removed logo.
        /// </summary>
        /// <remarks>
        /// Purpose: The Save button of the edit form.
        /// Request Flow: Client API PUT (multipart) -> ParishProfileController.UpdateParish() -> IParishProfileService.UpdateParishAsync() -> File folder and Database.
        /// Validation Details: ParishProfileUpdateDTOValidator runs before the action; FeatureAccessFilter checks Read/Write on the feature.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls IParishProfileService.UpdateParishAsync().
        /// Response Details: Standard ResultArgs with status 200, or 400, 401, 403, 404, 409, 422, 500.
        /// </remarks>
        /// <param name="input">The form with the optional logo.</param>
        /// <returns>The outcome.</returns>
        /// <response code="200">Updated.</response>
        /// <response code="400">The form is invalid.</response>
        /// <response code="403">No Read/Write right on the feature.</response>
        /// <response code="404">The parish no longer exists.</response>
        /// <response code="409">The e-mail is used by another parish.</response>
        /// <response code="422">The vicariate, state or clergy is not valid, a priest is in two lists, or the parish priest is also in a list.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpPut]
        [ActionName(ApiActionName.Parish.UpdateParishProfile)]
        [SwaggerOperation(Summary = ParishSwaggerOperationDocs.ParishProfile.UpdateParishSummary, Description = ParishSwaggerOperationDocs.ParishProfile.UpdateParishDescription)]
        public async Task<IActionResult> UpdateParish([FromForm] ParishProfileUpdateDTO input)
        {
            return ApiResultArgs(await service.UpdateParishAsync(input), APIHttpType.HttpPut);
        }

        #endregion PUT Methods
    }
}
