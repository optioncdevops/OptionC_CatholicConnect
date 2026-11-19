namespace CatholicConnect.Donor.API.Controllers.Feedback
{
    /// <summary>
    /// API controller for donor feedback and the Admin's replies (legacy savefeedback-donor, getfeedback-donor, getfeedback-donoradmin,
    /// savefeedback-donoradmin; D-B.10, D-B.11, PHASE.md 1.1 "Feedback (G7)"). Every action carries its own role, re-checked on the server by
    /// DonorRoleAccessFilter: the donor's Add Feedback actions are Donor, the replies page is Admin, and the Events select serves both. The
    /// donor, the organisation scope and the replier come from the token (legacy defect 1).
    /// Service Responsibility:
    /// - IFeedbackService reads and writes the feedback and returns ResultArgs.
    /// </summary>
    [Authorize]
    [ApiExplorerSettings(GroupName = SwaggerModuleDoc.Donor)]
    [SwaggerTag(DonorSwaggerOperationDocs.Feedback.ControllerDescription)]
    public class FeedbackController(IFeedbackService service): BaseController
    {
        #region GET Methods

        /// <summary>
        /// Returns the caller's organisations with the "Responded/Total" counts of his feedback.
        /// </summary>
        /// <remarks>
        /// Purpose: The Organization's select and the sections of the Feedback List.
        /// Request Flow: Client API GET -> FeedbackController.GetMyOrganizations() -> IFeedbackService.GetMyOrganizationsAsync() -> Database.
        /// Validation Details: None.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls IFeedbackService.GetMyOrganizationsAsync().
        /// Response Details: Standard ResultArgs holding a list of FeedbackOrganizationResult with status 200, 401, 403 or 500.
        /// </remarks>
        /// <returns>The organisations.</returns>
        /// <response code="200">The organisations.</response>
        /// <response code="401">No valid token.</response>
        /// <response code="403">The caller is not a Donor.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpGet]
        [DonorRoleAccess(DonorRole.Donor)]
        [ActionName(ApiActionName.Donor.GetMyOrganizations)]
        [SwaggerOperation(Summary = DonorSwaggerOperationDocs.Feedback.GetMyOrganizationsSummary, Description = DonorSwaggerOperationDocs.Feedback.GetMyOrganizationsDescription)]
        public async Task<IActionResult> GetMyOrganizations()
        {
            return ApiResultArgs(await service.GetMyOrganizationsAsync(), APIHttpType.HttpGet);
        }

        /// <summary>
        /// Returns the fund-raising, not-deleted events of an organisation (a donor's own organisation; the Admin's token organisation).
        /// </summary>
        /// <remarks>
        /// Purpose: The Events select of Add Feedback and of the Admin's filters.
        /// Request Flow: Client API GET -> FeedbackController.GetEvents() -> IFeedbackService.GetEventsAsync() -> Database.
        /// Validation Details: FeedbackOrganizationKeyDTOValidator runs before the action.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls IFeedbackService.GetEventsAsync().
        /// Response Details: Standard ResultArgs holding a list of FeedbackEventResult with status 200, 400, 401, 403, 404 or 500.
        /// </remarks>
        /// <param name="key">organizationId (a donor; ignored for an Admin).</param>
        /// <returns>The events.</returns>
        /// <response code="200">The events.</response>
        /// <response code="400">The query is invalid.</response>
        /// <response code="401">No valid token.</response>
        /// <response code="403">The caller is neither a Donor nor an Admin.</response>
        /// <response code="404">The organisation is not the donor's.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpGet]
        [DonorRoleAccess(DonorRole.Donor, DonorRole.Admin)]
        [ActionName(ApiActionName.Donor.GetEvents)]
        [SwaggerOperation(Summary = DonorSwaggerOperationDocs.Feedback.GetEventsSummary, Description = DonorSwaggerOperationDocs.Feedback.GetEventsDescription)]
        public async Task<IActionResult> GetEvents([FromQuery] FeedbackOrganizationKeyDTO key)
        {
            return ApiResultArgs(await service.GetEventsAsync(key), APIHttpType.HttpGet);
        }

        /// <summary>
        /// Returns one page of the caller's own feedback.
        /// </summary>
        /// <remarks>
        /// Purpose: The Feedback List of Add Feedback.
        /// Request Flow: Client API GET -> FeedbackController.GetMine() -> IFeedbackService.GetMineAsync() -> Database.
        /// Validation Details: MyFeedbackQueryDTOValidator runs before the action.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls IFeedbackService.GetMineAsync().
        /// Response Details: Standard ResultArgs holding a PagedResult of MyFeedbackResult with status 200, 400, 401, 403 or 500.
        /// </remarks>
        /// <param name="query">pageNumber, pageSize, search (feedback prefix), sortBy (posted), sortDescending, organizationId.</param>
        /// <returns>The page.</returns>
        /// <response code="200">The page.</response>
        /// <response code="400">The query is invalid.</response>
        /// <response code="401">No valid token.</response>
        /// <response code="403">The caller is not a Donor.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpGet]
        [DonorRoleAccess(DonorRole.Donor)]
        [ActionName(ApiActionName.Donor.GetMine)]
        [SwaggerOperation(Summary = DonorSwaggerOperationDocs.Feedback.GetMineSummary, Description = DonorSwaggerOperationDocs.Feedback.GetMineDescription)]
        public async Task<IActionResult> GetMine([FromQuery] MyFeedbackQueryDTO query)
        {
            return ApiResultArgs(await service.GetMineAsync(query), APIHttpType.HttpGet);
        }

        /// <summary>
        /// Returns one page of the donors with feedback to the Admin's organisation in the filter, with their counts.
        /// </summary>
        /// <remarks>
        /// Purpose: The donor cards of the Admin's Feedback page.
        /// Request Flow: Client API GET -> FeedbackController.GetDonorSummary() -> IFeedbackService.GetDonorSummaryAsync() -> Database.
        /// Validation Details: FeedbackFilterQueryDTOValidator runs before the action.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls IFeedbackService.GetDonorSummaryAsync().
        /// Response Details: Standard ResultArgs holding a PagedResult of FeedbackDonorSummaryResult with status 200, 400, 401, 403 or 500.
        /// </remarks>
        /// <param name="query">pageNumber, pageSize, search (donor name prefix), sortBy (name, total), sortDescending, donorId, eventId, feedbackTypeId, startDate, endDate.</param>
        /// <returns>The page.</returns>
        /// <response code="200">The page.</response>
        /// <response code="400">The query is invalid.</response>
        /// <response code="401">No valid token.</response>
        /// <response code="403">The caller is not an Admin.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpGet]
        [DonorRoleAccess(DonorRole.Admin)]
        [ActionName(ApiActionName.Donor.GetDonorSummary)]
        [SwaggerOperation(Summary = DonorSwaggerOperationDocs.Feedback.GetDonorSummarySummary, Description = DonorSwaggerOperationDocs.Feedback.GetDonorSummaryDescription)]
        public async Task<IActionResult> GetDonorSummary([FromQuery] FeedbackFilterQueryDTO query)
        {
            return ApiResultArgs(await service.GetDonorSummaryAsync(query), APIHttpType.HttpGet);
        }

        /// <summary>
        /// Returns one page of the feedback of the Admin's organisation in the filter.
        /// </summary>
        /// <remarks>
        /// Purpose: The feedback rows of a donor card.
        /// Request Flow: Client API GET -> FeedbackController.GetList() -> IFeedbackService.GetListAsync() -> Database.
        /// Validation Details: FeedbackFilterQueryDTOValidator runs before the action.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls IFeedbackService.GetListAsync().
        /// Response Details: Standard ResultArgs holding a PagedResult of FeedbackListResult with status 200, 400, 401, 403 or 500.
        /// </remarks>
        /// <param name="query">pageNumber, pageSize, search (donor name prefix), sortBy (posted, donor), sortDescending, donorId, eventId, feedbackTypeId, startDate, endDate.</param>
        /// <returns>The page.</returns>
        /// <response code="200">The page.</response>
        /// <response code="400">The query is invalid.</response>
        /// <response code="401">No valid token.</response>
        /// <response code="403">The caller is not an Admin.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpGet]
        [DonorRoleAccess(DonorRole.Admin)]
        [ActionName(ApiActionName.Donor.GetList)]
        [SwaggerOperation(Summary = DonorSwaggerOperationDocs.Feedback.GetListSummary, Description = DonorSwaggerOperationDocs.Feedback.GetListDescription)]
        public async Task<IActionResult> GetList([FromQuery] FeedbackFilterQueryDTO query)
        {
            return ApiResultArgs(await service.GetListAsync(query), APIHttpType.HttpGet);
        }

        /// <summary>
        /// Returns the donors who posted feedback to the Admin's organisation.
        /// </summary>
        /// <remarks>
        /// Purpose: The Donor List filter.
        /// Request Flow: Client API GET -> FeedbackController.GetDonors() -> IFeedbackService.GetDonorsAsync() -> Database.
        /// Validation Details: None.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls IFeedbackService.GetDonorsAsync().
        /// Response Details: Standard ResultArgs holding a list of FeedbackDonorResult with status 200, 401, 403 or 500.
        /// </remarks>
        /// <returns>The donors.</returns>
        /// <response code="200">The donors.</response>
        /// <response code="401">No valid token.</response>
        /// <response code="403">The caller is not an Admin.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpGet]
        [DonorRoleAccess(DonorRole.Admin)]
        [ActionName(ApiActionName.Donor.GetDonors)]
        [SwaggerOperation(Summary = DonorSwaggerOperationDocs.Feedback.GetDonorsSummary, Description = DonorSwaggerOperationDocs.Feedback.GetDonorsDescription)]
        public async Task<IActionResult> GetDonors()
        {
            return ApiResultArgs(await service.GetDonorsAsync(), APIHttpType.HttpGet);
        }

        #endregion GET Methods

        #region POST Methods

        /// <summary>
        /// Saves a feedback of the caller.
        /// </summary>
        /// <remarks>
        /// Purpose: Save of Add Feedback.
        /// Request Flow: Client API POST -> FeedbackController.Save() -> IFeedbackService.SaveAsync() -> Database.
        /// Validation Details: FeedbackDTOValidator runs before the action.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls IFeedbackService.SaveAsync().
        /// Response Details: Standard ResultArgs holding a FeedbackSaveResult with status 201, or 400, 401, 403, 404, 500.
        /// </remarks>
        /// <param name="input">The organisation, the optional event, the type and the text.</param>
        /// <returns>The outcome.</returns>
        /// <response code="201">The feedback was saved.</response>
        /// <response code="400">The body is invalid.</response>
        /// <response code="401">No valid token.</response>
        /// <response code="403">The caller is not a Donor.</response>
        /// <response code="404">The organisation or the event is not the caller's.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpPost]
        [DonorRoleAccess(DonorRole.Donor)]
        [ActionName(ApiActionName.Donor.Save)]
        [SwaggerOperation(Summary = DonorSwaggerOperationDocs.Feedback.SaveSummary, Description = DonorSwaggerOperationDocs.Feedback.SaveDescription)]
        public async Task<IActionResult> Save([FromBody] FeedbackDTO input)
        {
            return ApiResultArgs(await service.SaveAsync(input), APIHttpType.HttpPost);
        }

        /// <summary>
        /// Saves the Admin's reply to a feedback of his organisation.
        /// </summary>
        /// <remarks>
        /// Purpose: Reply of the Admin's Feedback page.
        /// Request Flow: Client API POST -> FeedbackController.Reply() -> IFeedbackService.ReplyAsync() -> Database.
        /// Validation Details: FeedbackReplyDTOValidator runs before the action.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls IFeedbackService.ReplyAsync().
        /// Response Details: Standard ResultArgs with status 200, or 400, 401, 403, 404, 409, 500.
        /// </remarks>
        /// <param name="input">The feedback and the reply.</param>
        /// <returns>The outcome.</returns>
        /// <response code="200">The reply was saved.</response>
        /// <response code="400">The body is invalid.</response>
        /// <response code="401">No valid token.</response>
        /// <response code="403">The caller is not an Admin.</response>
        /// <response code="404">The feedback is not of the Admin's organisation.</response>
        /// <response code="409">The feedback has a reply already.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpPost]
        [DonorRoleAccess(DonorRole.Admin)]
        [ActionName(ApiActionName.Donor.Reply)]
        [SwaggerOperation(Summary = DonorSwaggerOperationDocs.Feedback.ReplySummary, Description = DonorSwaggerOperationDocs.Feedback.ReplyDescription)]
        public async Task<IActionResult> Reply([FromBody] FeedbackReplyDTO input)
        {
            return ApiResultArgs(await service.ReplyAsync(input), APIHttpType.HttpPost);
        }

        #endregion POST Methods
    }
}
