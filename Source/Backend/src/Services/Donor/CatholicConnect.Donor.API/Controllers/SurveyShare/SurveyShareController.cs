namespace CatholicConnect.Donor.API.Controllers.SurveyShare
{
    /// <summary>
    /// API controller for survey sharing (legacy fetch-survey-sharedetails and share-survey, GETs with the organisation, the recipients and the
    /// link from the browser, and the survey link of Login/index; D-B.19, owner answer Q2 "do as legacy"). Every action carries its own role,
    /// re-checked on the server by DonorRoleAccessFilter: the pickers and Send Survey are the Admin's, Open the Donor's, and Resolve has none: it
    /// is the one anonymous action, because the landing page must show the survey title and the organisation name of a link before sign-in, and
    /// it answers only those two names (one generic answer for any link that is not valid). The Donor service has no rate limiter yet (phase 4).
    /// Service Responsibility:
    /// - ISurveyShareService reads the pickers, shares, resolves and opens links, and returns ResultArgs.
    /// </summary>
    [Authorize]
    [ApiExplorerSettings(GroupName = SwaggerModuleDoc.Donor)]
    [SwaggerTag(DonorSwaggerOperationDocs.SurveyShare.ControllerDescription)]
    public class SurveyShareController(ISurveyShareService service): BaseController
    {
        #region GET Methods

        /// <summary>
        /// Returns one page of the donors a survey can be sent to.
        /// </summary>
        /// <remarks>
        /// Purpose: The donor list of Send Survey.
        /// Request Flow: Client API GET -> SurveyShareController.GetDonors() -> ISurveyShareService.GetDonorsAsync() -> Database.
        /// Validation Details: SurveySharePickerQueryDTOValidator runs before the action.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls ISurveyShareService.GetDonorsAsync().
        /// Response Details: Standard ResultArgs holding a PagedResult of SurveyShareDonorResult with status 200, 400, 401, 403 or 500.
        /// </remarks>
        /// <param name="query">surveyId, pageNumber, pageSize, search (name or e-mail prefix), sortDescending.</param>
        /// <returns>The page.</returns>
        /// <response code="200">The page.</response>
        /// <response code="400">The query is invalid.</response>
        /// <response code="401">No valid token.</response>
        /// <response code="403">The caller is not an Admin.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpGet]
        [DonorRoleAccess(DonorRole.Admin)]
        [ActionName(ApiActionName.Donor.GetDonors)]
        [SwaggerOperation(Summary = DonorSwaggerOperationDocs.SurveyShare.GetDonorsSummary, Description = DonorSwaggerOperationDocs.SurveyShare.GetDonorsDescription)]
        public async Task<IActionResult> GetDonors([FromQuery] SurveySharePickerQueryDTO query)
        {
            return ApiResultArgs(await service.GetDonorsAsync(query), APIHttpType.HttpGet);
        }

        /// <summary>
        /// Returns one page of the groups a survey can be sent to.
        /// </summary>
        /// <remarks>
        /// Purpose: The group list of Send Survey.
        /// Request Flow: Client API GET -> SurveyShareController.GetGroups() -> ISurveyShareService.GetGroupsAsync() -> Database.
        /// Validation Details: SurveySharePickerQueryDTOValidator runs before the action.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls ISurveyShareService.GetGroupsAsync().
        /// Response Details: Standard ResultArgs holding a PagedResult of SurveyShareGroupResult with status 200, 400, 401, 403 or 500.
        /// </remarks>
        /// <param name="query">surveyId, pageNumber, pageSize, search (name prefix), sortDescending.</param>
        /// <returns>The page.</returns>
        /// <response code="200">The page.</response>
        /// <response code="400">The query is invalid.</response>
        /// <response code="401">No valid token.</response>
        /// <response code="403">The caller is not an Admin.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpGet]
        [DonorRoleAccess(DonorRole.Admin)]
        [ActionName(ApiActionName.Donor.GetGroups)]
        [SwaggerOperation(Summary = DonorSwaggerOperationDocs.SurveyShare.GetGroupsSummary, Description = DonorSwaggerOperationDocs.SurveyShare.GetGroupsDescription)]
        public async Task<IActionResult> GetGroups([FromQuery] SurveySharePickerQueryDTO query)
        {
            return ApiResultArgs(await service.GetGroupsAsync(query), APIHttpType.HttpGet);
        }

        #endregion GET Methods

        #region POST Methods

        /// <summary>
        /// Shares a survey with donors and groups of the organisation; mail is off.
        /// </summary>
        /// <remarks>
        /// Purpose: Send Survey on an event survey card.
        /// Request Flow: Client API POST -> SurveyShareController.Share() -> ISurveyShareService.ShareAsync() -> Database.
        /// Validation Details: SurveyShareDTOValidator runs before the action.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls ISurveyShareService.ShareAsync().
        /// Response Details: Standard ResultArgs holding a SurveyShareSaveResult with status 201, 200, or 400, 401, 403, 404, 500.
        /// </remarks>
        /// <param name="input">The survey, the donors and the groups.</param>
        /// <returns>The outcome.</returns>
        /// <response code="201">The survey was shared with at least one new recipient.</response>
        /// <response code="200">Every recipient had the survey already.</response>
        /// <response code="400">The body is invalid.</response>
        /// <response code="401">No valid token.</response>
        /// <response code="403">The caller is not an Admin.</response>
        /// <response code="404">The survey, a donor or a group is out of scope; nothing was saved.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpPost]
        [DonorRoleAccess(DonorRole.Admin)]
        [ActionName(ApiActionName.Donor.Share)]
        [SwaggerOperation(Summary = DonorSwaggerOperationDocs.SurveyShare.ShareSummary, Description = DonorSwaggerOperationDocs.SurveyShare.ShareDescription)]
        public async Task<IActionResult> Share([FromBody] SurveyShareDTO input)
        {
            return ApiResultArgs(await service.ShareAsync(input), APIHttpType.HttpPost);
        }

        /// <summary>
        /// Resolves a survey link to the survey title and the organisation name. Anonymous on purpose: the landing page shows them before sign-in.
        /// </summary>
        /// <remarks>
        /// Purpose: The landing /survey/{token} before sign-in.
        /// Request Flow: Client API POST -> SurveyShareController.Resolve() -> ISurveyShareService.ResolveAsync() -> Database.
        /// Validation Details: ShareTokenDTOValidator runs before the action.
        /// Business Logic: None at the controller level; delegates to the service layer. The token travels in the body, never in a URL.
        /// Service Interaction: Calls ISurveyShareService.ResolveAsync().
        /// Response Details: Standard ResultArgs holding a SurveyShareResolveResult with status 200, or 400, 404, 500.
        /// </remarks>
        /// <param name="input">The token.</param>
        /// <returns>The two names.</returns>
        /// <response code="200">The survey title and the organisation name.</response>
        /// <response code="400">The body is invalid.</response>
        /// <response code="404">The link is not valid or has expired.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpPost]
        [AllowAnonymous]
        [EnableRateLimiting(PublicRateLimit.PublicPolicy)]
        [ActionName(ApiActionName.Donor.Resolve)]
        [SwaggerOperation(Summary = DonorSwaggerOperationDocs.SurveyShare.ResolveSummary, Description = DonorSwaggerOperationDocs.SurveyShare.ResolveDescription)]
        public async Task<IActionResult> Resolve([FromBody] ShareTokenDTO input)
        {
            return ApiResultArgs(await service.ResolveAsync(input), APIHttpType.HttpPost);
        }

        /// <summary>
        /// Opens a survey link for its recipient: the survey and the event to answer.
        /// </summary>
        /// <remarks>
        /// Purpose: The landing after sign-in.
        /// Request Flow: Client API POST -> SurveyShareController.Open() -> ISurveyShareService.OpenAsync() -> Database.
        /// Validation Details: ShareTokenDTOValidator runs before the action.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls ISurveyShareService.OpenAsync().
        /// Response Details: Standard ResultArgs holding a SurveyShareOpenResult with status 200, or 400, 401, 403, 404, 500.
        /// </remarks>
        /// <param name="input">The token.</param>
        /// <returns>The survey and event.</returns>
        /// <response code="200">The survey and the event.</response>
        /// <response code="400">The body is invalid.</response>
        /// <response code="401">No valid token.</response>
        /// <response code="403">The caller is not a Donor.</response>
        /// <response code="404">The link is not valid, has expired, or is not the caller's.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpPost]
        [DonorRoleAccess(DonorRole.Donor)]
        [ActionName(ApiActionName.Donor.Open)]
        [SwaggerOperation(Summary = DonorSwaggerOperationDocs.SurveyShare.OpenSummary, Description = DonorSwaggerOperationDocs.SurveyShare.OpenDescription)]
        public async Task<IActionResult> Open([FromBody] ShareTokenDTO input)
        {
            return ApiResultArgs(await service.OpenAsync(input), APIHttpType.HttpPost);
        }

        #endregion POST Methods
    }
}
