namespace CatholicConnect.Parish.API.Controllers.Meeting
{
    /// <summary>
    /// The shared actions of the meeting controllers of the Parish microservice (the minutes of meeting of the councils, associations and communities; decision
    /// P44: the ministry page's right governs its meetings). Each derived controller fixes the ministry kind and carries the menu feature of the ministry page,
    /// so the right of that page is checked on the server.
    /// Service Responsibility:
    /// - IMeetingService applies the business rules, stores the attachment files and returns ResultArgs; the parish and the user are the token's, the ministry
    ///   kind the controller's.
    /// </summary>
    /// <param name="service">The meeting service.</param>
    /// <param name="kind">The ministry kind of the derived controller.</param>
    public abstract class MeetingControllerBase(IMeetingService service, MinistryKind kind): BaseController
    {
        #region GET Methods

        /// <summary>
        /// Returns one page of the meetings of one ministry.
        /// </summary>
        /// <remarks>
        /// Purpose: The Meetings grid of a council, association or community (server-side paging, search, sort).
        /// Request Flow: Client API GET -> {Kind}MeetingController.GetMeetings() -> IMeetingService.GetMeetingsAsync() -> Database.
        /// Validation Details: MeetingQueryDTOValidator runs before the action; FeatureAccessFilter checks the right on the ministry page.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls IMeetingService.GetMeetingsAsync() with the ministry kind.
        /// Response Details: Standard ResultArgs holding a PagedResult of MeetingListResult with status 200, or 400, 401, 403, 500.
        /// </remarks>
        /// <param name="query">The ministry, the paging, search and sort values.</param>
        /// <returns>The page and the total count.</returns>
        /// <response code="200">The page.</response>
        /// <response code="400">The query values are invalid.</response>
        /// <response code="403">No right on the ministry page.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpGet]
        [ActionName(ApiActionName.Parish.GetMeetings)]
        [SwaggerOperation(Summary = ParishSwaggerOperationDocs.Meeting.GetMeetingsSummary, Description = ParishSwaggerOperationDocs.Meeting.GetMeetingsDescription)]
        public async Task<IActionResult> GetMeetings([FromQuery] MeetingQueryDTO query)
        {
            return ApiResultArgs(await service.GetMeetingsAsync(kind, query), APIHttpType.HttpGet);
        }

        /// <summary>
        /// Returns one meeting with its action items and attachments.
        /// </summary>
        /// <remarks>
        /// Purpose: The edit form and the print page.
        /// Request Flow: Client API GET -> {Kind}MeetingController.GetMeeting() -> IMeetingService.GetMeetingAsync() -> Database.
        /// Validation Details: FeatureAccessFilter checks the right on the ministry page.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls IMeetingService.GetMeetingAsync() with the ministry kind.
        /// Response Details: Standard ResultArgs holding MeetingResult with status 200, or 401, 403, 404, 500.
        /// </remarks>
        /// <param name="id">The meeting identifier.</param>
        /// <returns>The meeting.</returns>
        /// <response code="200">The meeting.</response>
        /// <response code="403">No right on the ministry page.</response>
        /// <response code="404">No such meeting of the kind in the parish.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpGet]
        [ActionName(ApiActionName.Parish.GetMeeting)]
        [SwaggerOperation(Summary = ParishSwaggerOperationDocs.Meeting.GetMeetingSummary, Description = ParishSwaggerOperationDocs.Meeting.GetMeetingDescription)]
        public async Task<IActionResult> GetMeeting([FromQuery] int id)
        {
            return ApiResultArgs(await service.GetMeetingAsync(kind, id), APIHttpType.HttpGet);
        }

        /// <summary>
        /// Returns the ministry and the responsible person choices of the meeting form.
        /// </summary>
        /// <remarks>
        /// Purpose: The form header and the Responsible Person select of the action items.
        /// Request Flow: Client API GET -> {Kind}MeetingController.GetMeetingOptions() -> IMeetingService.GetOptionsAsync() -> Database.
        /// Validation Details: FeatureAccessFilter checks the right on the ministry page.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls IMeetingService.GetOptionsAsync() with the ministry kind.
        /// Response Details: Standard ResultArgs holding MeetingOptionsResult with status 200, or 401, 403, 404, 500.
        /// </remarks>
        /// <param name="ministryId">The ministry.</param>
        /// <returns>The ministry and the choices.</returns>
        /// <response code="200">The ministry and the choices.</response>
        /// <response code="403">No right on the ministry page.</response>
        /// <response code="404">No such ministry of the kind in the parish.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpGet]
        [ActionName(ApiActionName.Parish.GetMeetingOptions)]
        [SwaggerOperation(Summary = ParishSwaggerOperationDocs.Meeting.GetMeetingOptionsSummary, Description = ParishSwaggerOperationDocs.Meeting.GetMeetingOptionsDescription)]
        public async Task<IActionResult> GetMeetingOptions([FromQuery] int ministryId)
        {
            return ApiResultArgs(await service.GetOptionsAsync(kind, ministryId), APIHttpType.HttpGet);
        }

        /// <summary>
        /// Returns one attachment of a meeting as a PDF file.
        /// </summary>
        /// <remarks>
        /// Purpose: Open an attachment; the browser never receives a file path.
        /// Request Flow: Client API GET -> {Kind}MeetingController.GetMeetingAttachment() -> IMeetingService.GetAttachmentAsync() -> Database and file folder.
        /// Validation Details: FeatureAccessFilter checks the right on the ministry page.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls IMeetingService.GetAttachmentAsync() with the ministry kind.
        /// Response Details: The PDF file (application/pdf) with status 200, or the ResultArgs envelope with 401, 403, 404, 500.
        /// </remarks>
        /// <param name="meetingId">The meeting.</param>
        /// <param name="id">The attachment identifier.</param>
        /// <returns>The PDF file.</returns>
        /// <response code="200">The PDF file.</response>
        /// <response code="403">No right on the ministry page.</response>
        /// <response code="404">No such attachment of a meeting of the kind in the parish.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpGet]
        [ActionName(ApiActionName.Parish.GetMeetingAttachment)]
        [SwaggerOperation(Summary = ParishSwaggerOperationDocs.Meeting.GetMeetingAttachmentSummary, Description = ParishSwaggerOperationDocs.Meeting.GetMeetingAttachmentDescription)]
        public async Task<IActionResult> GetMeetingAttachment([FromQuery] int meetingId, [FromQuery] int id)
        {
            return ApiFileResultArgs(await service.GetAttachmentAsync(kind, meetingId, id), APIHttpType.HttpGet);
        }

        #endregion GET Methods

        #region POST Methods

        /// <summary>
        /// Adds a meeting with its action items.
        /// </summary>
        /// <remarks>
        /// Purpose: Save the add form.
        /// Request Flow: Client API POST -> {Kind}MeetingController.SaveMeeting() -> IMeetingService.AddMeetingAsync() -> Database.
        /// Validation Details: MeetingDTOValidator runs before the action; FeatureAccessFilter checks the Read/Write right on the ministry page.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls IMeetingService.AddMeetingAsync() with the ministry kind.
        /// Response Details: Standard ResultArgs holding the new id with status 201, or 400, 401, 403, 404, 409, 422, 500.
        /// </remarks>
        /// <param name="input">The form with the ministry.</param>
        /// <returns>The outcome and the new identifier.</returns>
        /// <response code="201">Saved.</response>
        /// <response code="400">The form is invalid.</response>
        /// <response code="403">No Read/Write right on the ministry page.</response>
        /// <response code="404">No such ministry of the kind in the parish.</response>
        /// <response code="409">The name is used in the ministry, or the ministry is inactive.</response>
        /// <response code="422">The start is before the establishment date, or a responsible person is not an active member.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpPost]
        [ActionName(ApiActionName.Parish.SaveMeeting)]
        [SwaggerOperation(Summary = ParishSwaggerOperationDocs.Meeting.SaveMeetingSummary, Description = ParishSwaggerOperationDocs.Meeting.SaveMeetingDescription)]
        public async Task<IActionResult> SaveMeeting([FromBody] MeetingDTO input)
        {
            return ApiResultArgs(await service.AddMeetingAsync(kind, input), APIHttpType.HttpPost);
        }

        /// <summary>
        /// Uploads a PDF attachment of a meeting.
        /// </summary>
        /// <remarks>
        /// Purpose: The attachment upload of the meeting form.
        /// Request Flow: Client API POST (multipart) -> {Kind}MeetingController.SaveMeetingAttachment() -> IMeetingService.AddAttachmentAsync() -> File folder and Database.
        /// Validation Details: MeetingAttachmentDTOValidator runs before the action; FeatureAccessFilter checks the Read/Write right on the ministry page.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls IMeetingService.AddAttachmentAsync() with the ministry kind.
        /// Response Details: Standard ResultArgs holding the new attachment id with status 201, or 400, 401, 403, 404, 409, 500.
        /// </remarks>
        /// <param name="input">The meeting and the PDF file.</param>
        /// <returns>The new attachment identifier.</returns>
        /// <response code="201">Created.</response>
        /// <response code="400">No file, too large, or not a PDF file.</response>
        /// <response code="403">No Read/Write right on the ministry page.</response>
        /// <response code="404">No such meeting of the kind in the parish.</response>
        /// <response code="409">The meeting already has 5 files, or the ministry is inactive.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpPost]
        [ActionName(ApiActionName.Parish.SaveMeetingAttachment)]
        [SwaggerOperation(Summary = ParishSwaggerOperationDocs.Meeting.SaveMeetingAttachmentSummary, Description = ParishSwaggerOperationDocs.Meeting.SaveMeetingAttachmentDescription)]
        public async Task<IActionResult> SaveMeetingAttachment([FromForm] MeetingAttachmentDTO input)
        {
            return ApiResultArgs(await service.AddAttachmentAsync(kind, input), APIHttpType.HttpPost);
        }

        #endregion POST Methods

        #region PUT Methods

        /// <summary>
        /// Updates a meeting and replaces its action items.
        /// </summary>
        /// <remarks>
        /// Purpose: Save the edit form.
        /// Request Flow: Client API PUT -> {Kind}MeetingController.UpdateMeeting() -> IMeetingService.UpdateMeetingAsync() -> Database.
        /// Validation Details: MeetingUpdateDTOValidator runs before the action; FeatureAccessFilter checks the Read/Write right on the ministry page.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls IMeetingService.UpdateMeetingAsync() with the ministry kind.
        /// Response Details: Standard ResultArgs with status 200, or 400, 401, 403, 404, 409, 422, 500.
        /// </remarks>
        /// <param name="input">The form with the identifier.</param>
        /// <returns>The outcome.</returns>
        /// <response code="200">Updated.</response>
        /// <response code="400">The form is invalid.</response>
        /// <response code="403">No Read/Write right on the ministry page.</response>
        /// <response code="404">No such meeting of the kind in the parish.</response>
        /// <response code="409">The name is used in the ministry, or the ministry is inactive.</response>
        /// <response code="422">The start is before the establishment date, or a responsible person is not an active member.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpPut]
        [ActionName(ApiActionName.Parish.UpdateMeeting)]
        [SwaggerOperation(Summary = ParishSwaggerOperationDocs.Meeting.UpdateMeetingSummary, Description = ParishSwaggerOperationDocs.Meeting.UpdateMeetingDescription)]
        public async Task<IActionResult> UpdateMeeting([FromBody] MeetingUpdateDTO input)
        {
            return ApiResultArgs(await service.UpdateMeetingAsync(kind, input), APIHttpType.HttpPut);
        }

        #endregion PUT Methods

        #region DELETE Methods

        /// <summary>
        /// Deletes a meeting.
        /// </summary>
        /// <remarks>
        /// Purpose: The delete action of the meetings grid.
        /// Request Flow: Client API DELETE -> {Kind}MeetingController.DeleteMeeting() -> IMeetingService.DeleteMeetingAsync() -> Database.
        /// Validation Details: FeatureAccessFilter checks the Read/Write right on the ministry page.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls IMeetingService.DeleteMeetingAsync() with the ministry kind.
        /// Response Details: Standard ResultArgs with status 200, or 401, 403, 404, 409, 500.
        /// </remarks>
        /// <param name="id">The meeting identifier.</param>
        /// <returns>The outcome.</returns>
        /// <response code="200">Deleted.</response>
        /// <response code="403">No Read/Write right on the ministry page.</response>
        /// <response code="404">No such meeting of the kind in the parish.</response>
        /// <response code="409">The ministry is inactive.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpDelete]
        [ActionName(ApiActionName.Parish.DeleteMeeting)]
        [SwaggerOperation(Summary = ParishSwaggerOperationDocs.Meeting.DeleteMeetingSummary, Description = ParishSwaggerOperationDocs.Meeting.DeleteMeetingDescription)]
        public async Task<IActionResult> DeleteMeeting([FromQuery] int id)
        {
            return ApiResultArgs(await service.DeleteMeetingAsync(kind, id), APIHttpType.HttpDelete);
        }

        /// <summary>
        /// Removes an attachment of a meeting and its file.
        /// </summary>
        /// <remarks>
        /// Purpose: The remove action of an attachment on the meeting form.
        /// Request Flow: Client API DELETE -> {Kind}MeetingController.DeleteMeetingAttachment() -> IMeetingService.RemoveAttachmentAsync() -> Database and file folder.
        /// Validation Details: FeatureAccessFilter checks the Read/Write right on the ministry page.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls IMeetingService.RemoveAttachmentAsync() with the ministry kind.
        /// Response Details: Standard ResultArgs with status 200, or 401, 403, 404, 409, 500.
        /// </remarks>
        /// <param name="meetingId">The meeting.</param>
        /// <param name="id">The attachment identifier.</param>
        /// <returns>The outcome.</returns>
        /// <response code="200">Deleted.</response>
        /// <response code="403">No Read/Write right on the ministry page.</response>
        /// <response code="404">No such attachment of a meeting of the kind in the parish.</response>
        /// <response code="409">The ministry is inactive.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpDelete]
        [ActionName(ApiActionName.Parish.DeleteMeetingAttachment)]
        [SwaggerOperation(Summary = ParishSwaggerOperationDocs.Meeting.DeleteMeetingAttachmentSummary, Description = ParishSwaggerOperationDocs.Meeting.DeleteMeetingAttachmentDescription)]
        public async Task<IActionResult> DeleteMeetingAttachment([FromQuery] int meetingId, [FromQuery] int id)
        {
            return ApiResultArgs(await service.RemoveAttachmentAsync(kind, meetingId, id), APIHttpType.HttpDelete);
        }

        #endregion DELETE Methods
    }
}
