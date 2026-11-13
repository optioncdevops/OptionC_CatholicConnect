namespace CatholicConnect.Parish.API.Controllers.MyMinistry
{
    /// <summary>
    /// API controller for the Groups page of the Parish microservice (menu "Groups", feature 102): the councils, associations and communities in which the
    /// signed-in user holds an active member row, with their read-only members, activities and minutes of meeting. Reads only; every action needs the right on
    /// the feature, and every read of one ministry answers 404 unless the user is an active member of it.
    /// Service Responsibility:
    /// - IMyMinistryService returns ResultArgs; the parish and the user are the token's, never a value of the request.
    /// </summary>
    [Authorize]
    [FeatureAccess(ParishFeature.MinistryGroups)]
    [ApiExplorerSettings(GroupName = SwaggerModuleDoc.Parish)]
    [SwaggerTag(ParishSwaggerOperationDocs.MyMinistry.ControllerDescription)]
    public class MyMinistryController(IMyMinistryService service): BaseController
    {
        #region GET Methods

        /// <summary>
        /// Returns the cards of the signed-in user's ministries.
        /// </summary>
        /// <remarks>
        /// Purpose: Fill the Groups page.
        /// Request Flow: Client API GET -> MyMinistryController.GetMyMinistries() -> IMyMinistryService.GetMyMinistriesAsync() -> Database.
        /// Validation Details: FeatureAccessFilter checks the right on the feature.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls IMyMinistryService.GetMyMinistriesAsync().
        /// Response Details: Standard ResultArgs holding a list of MyMinistryCardResult with status 200, or 401, 403, 500.
        /// </remarks>
        /// <returns>The cards.</returns>
        /// <response code="200">The cards.</response>
        /// <response code="403">No right on the feature.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpGet]
        [ActionName(ApiActionName.Parish.GetMyMinistries)]
        [SwaggerOperation(Summary = ParishSwaggerOperationDocs.MyMinistry.GetMyMinistriesSummary, Description = ParishSwaggerOperationDocs.MyMinistry.GetMyMinistriesDescription)]
        public async Task<IActionResult> GetMyMinistries()
        {
            return ApiResultArgs(await service.GetMyMinistriesAsync(), APIHttpType.HttpGet);
        }

        /// <summary>
        /// Returns one of the signed-in user's ministries with its member rows.
        /// </summary>
        /// <remarks>
        /// Purpose: The read-only detail of a card.
        /// Request Flow: Client API GET -> MyMinistryController.GetMyMinistry() -> IMyMinistryService.GetMyMinistryAsync() -> Database.
        /// Validation Details: FeatureAccessFilter checks the right on the feature.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls IMyMinistryService.GetMyMinistryAsync().
        /// Response Details: Standard ResultArgs holding MyMinistryResult with status 200, or 401, 403, 404, 500.
        /// </remarks>
        /// <param name="id">The ministry identifier.</param>
        /// <returns>The ministry.</returns>
        /// <response code="200">The ministry.</response>
        /// <response code="403">No right on the feature.</response>
        /// <response code="404">Not one of the user's ministries.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpGet]
        [ActionName(ApiActionName.Parish.GetMyMinistry)]
        [SwaggerOperation(Summary = ParishSwaggerOperationDocs.MyMinistry.GetMyMinistrySummary, Description = ParishSwaggerOperationDocs.MyMinistry.GetMyMinistryDescription)]
        public async Task<IActionResult> GetMyMinistry([FromQuery] int id)
        {
            return ApiResultArgs(await service.GetMyMinistryAsync(id), APIHttpType.HttpGet);
        }

        /// <summary>
        /// Returns one page of the activities of one of the signed-in user's ministries.
        /// </summary>
        /// <remarks>
        /// Purpose: The Activities grid of the detail (server-side paging, search, sort).
        /// Request Flow: Client API GET -> MyMinistryController.GetMyMinistryActivities() -> IMyMinistryService.GetActivitiesAsync() -> Database.
        /// Validation Details: MyMinistryQueryDTOValidator runs before the action; FeatureAccessFilter checks the right on the feature.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls IMyMinistryService.GetActivitiesAsync().
        /// Response Details: Standard ResultArgs holding a PagedResult of MyMinistryActivityResult with status 200, or 400, 401, 403, 500.
        /// </remarks>
        /// <param name="query">The ministry, the paging, search and sort values.</param>
        /// <returns>The page and the total count.</returns>
        /// <response code="200">The page (empty for a ministry that is not the user's).</response>
        /// <response code="400">The query values are invalid.</response>
        /// <response code="403">No right on the feature.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpGet]
        [ActionName(ApiActionName.Parish.GetMyMinistryActivities)]
        [SwaggerOperation(Summary = ParishSwaggerOperationDocs.MyMinistry.GetMyMinistryActivitiesSummary, Description = ParishSwaggerOperationDocs.MyMinistry.GetMyMinistryActivitiesDescription)]
        public async Task<IActionResult> GetMyMinistryActivities([FromQuery] MyMinistryQueryDTO query)
        {
            return ApiResultArgs(await service.GetActivitiesAsync(query), APIHttpType.HttpGet);
        }

        /// <summary>
        /// Returns one page of the meetings of one of the signed-in user's ministries.
        /// </summary>
        /// <remarks>
        /// Purpose: The Minutes Of Meeting grid of the detail (server-side paging, search, sort).
        /// Request Flow: Client API GET -> MyMinistryController.GetMyMinistryMeetings() -> IMyMinistryService.GetMeetingsAsync() -> Database.
        /// Validation Details: MyMinistryQueryDTOValidator runs before the action; FeatureAccessFilter checks the right on the feature.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls IMyMinistryService.GetMeetingsAsync().
        /// Response Details: Standard ResultArgs holding a PagedResult of MeetingBaseResult with status 200, or 400, 401, 403, 500.
        /// </remarks>
        /// <param name="query">The ministry, the paging, search and sort values.</param>
        /// <returns>The page and the total count.</returns>
        /// <response code="200">The page (empty for a ministry that is not the user's).</response>
        /// <response code="400">The query values are invalid.</response>
        /// <response code="403">No right on the feature.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpGet]
        [ActionName(ApiActionName.Parish.GetMyMinistryMeetings)]
        [SwaggerOperation(Summary = ParishSwaggerOperationDocs.MyMinistry.GetMyMinistryMeetingsSummary, Description = ParishSwaggerOperationDocs.MyMinistry.GetMyMinistryMeetingsDescription)]
        public async Task<IActionResult> GetMyMinistryMeetings([FromQuery] MyMinistryQueryDTO query)
        {
            return ApiResultArgs(await service.GetMeetingsAsync(query), APIHttpType.HttpGet);
        }

        /// <summary>
        /// Returns one meeting of one of the signed-in user's ministries.
        /// </summary>
        /// <remarks>
        /// Purpose: The read-only meeting page opened from the detail.
        /// Request Flow: Client API GET -> MyMinistryController.GetMyMinistryMeeting() -> IMyMinistryService.GetMeetingAsync() -> Database.
        /// Validation Details: FeatureAccessFilter checks the right on the feature.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls IMyMinistryService.GetMeetingAsync().
        /// Response Details: Standard ResultArgs holding MeetingResult with status 200, or 401, 403, 404, 500.
        /// </remarks>
        /// <param name="ministryId">The ministry.</param>
        /// <param name="id">The meeting identifier.</param>
        /// <returns>The meeting.</returns>
        /// <response code="200">The meeting.</response>
        /// <response code="403">No right on the feature.</response>
        /// <response code="404">Not a meeting of one of the user's ministries.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpGet]
        [ActionName(ApiActionName.Parish.GetMyMinistryMeeting)]
        [SwaggerOperation(Summary = ParishSwaggerOperationDocs.MyMinistry.GetMyMinistryMeetingSummary, Description = ParishSwaggerOperationDocs.MyMinistry.GetMyMinistryMeetingDescription)]
        public async Task<IActionResult> GetMyMinistryMeeting([FromQuery] int ministryId, [FromQuery] int id)
        {
            return ApiResultArgs(await service.GetMeetingAsync(ministryId, id), APIHttpType.HttpGet);
        }

        /// <summary>
        /// Returns one attachment of a meeting of one of the signed-in user's ministries as a PDF file.
        /// </summary>
        /// <remarks>
        /// Purpose: Download an attachment from the read-only meeting page; the browser never receives a file path.
        /// Request Flow: Client API GET -> MyMinistryController.GetMyMinistryAttachment() -> IMyMinistryService.GetAttachmentAsync() -> Database and file folder.
        /// Validation Details: FeatureAccessFilter checks the right on the feature.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls IMyMinistryService.GetAttachmentAsync().
        /// Response Details: The PDF file (application/pdf) with status 200, or the ResultArgs envelope with 401, 403, 404, 500.
        /// </remarks>
        /// <param name="ministryId">The ministry.</param>
        /// <param name="meetingId">The meeting.</param>
        /// <param name="id">The attachment identifier.</param>
        /// <returns>The PDF file.</returns>
        /// <response code="200">The PDF file.</response>
        /// <response code="403">No right on the feature.</response>
        /// <response code="404">Not an attachment the user may see.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpGet]
        [ActionName(ApiActionName.Parish.GetMyMinistryAttachment)]
        [SwaggerOperation(Summary = ParishSwaggerOperationDocs.MyMinistry.GetMyMinistryAttachmentSummary, Description = ParishSwaggerOperationDocs.MyMinistry.GetMyMinistryAttachmentDescription)]
        public async Task<IActionResult> GetMyMinistryAttachment([FromQuery] int ministryId, [FromQuery] int meetingId, [FromQuery] int id)
        {
            return ApiFileResultArgs(await service.GetAttachmentAsync(ministryId, meetingId, id), APIHttpType.HttpGet);
        }

        #endregion GET Methods
    }
}
