namespace CatholicConnect.Diocese.API.Controllers.Meeting
{
    /// <summary>
    /// The actions every minutes-of-meeting controller shares. A meeting belongs to a ministry (association, council, commission, community), and the person who may work with it is
    /// the person who may work with that ministry, so there is one thin controller per ministry kind (AssociationMeetingController, CouncilMeetingController,
    /// CommissionMeetingController, CommunityMeetingController), each carrying the FeatureAccess of its ministry and naming its kind here. FeatureAccessFilter therefore checks the
    /// ministry's own right on the server before any action runs (decision D16).
    /// Service Responsibility:
    /// - IMeetingService applies the business rules for the kind the derived controller names and returns ResultArgs; every action is limited to the user's diocese.
    /// </summary>
    [Authorize]
    [ApiExplorerSettings(GroupName = SwaggerModuleDoc.Diocese)]
    public abstract class MeetingControllerBase(IMeetingService service): BaseController
    {
        /// <summary>
        /// Gets the kind of ministry the derived controller serves.
        /// </summary>
        protected abstract MinistryKind Kind { get; }

        #region GET Methods

        /// <summary>
        /// Returns one page of the meetings of one ministry.
        /// </summary>
        /// <remarks>
        /// Purpose: The Minutes of Meeting tab list (server-side paging, search and sort).
        /// Request Flow: Client API GET -> meeting controller GetMeetings() -> IMeetingService.GetMeetingListAsync() -> Database.
        /// Validation Details: MeetingQueryDTOValidator runs before the action; FeatureAccessFilter checks the right on the ministry's feature.
        /// Business Logic: None at the controller level; delegates to the service layer with the controller's ministry kind.
        /// Service Interaction: Calls IMeetingService.GetMeetingListAsync().
        /// Response Details: Standard ResultArgs holding a PagedResult of MeetingSummaryResult with status 200, or 400, 401, 403, 500.
        /// </remarks>
        /// <param name="query">The ministry and the paging, search and sort values.</param>
        /// <returns>The page and the total count.</returns>
        /// <response code="200">The page.</response>
        /// <response code="400">The query values are invalid.</response>
        /// <response code="403">No right on the ministry's feature.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpGet]
        [ActionName(ApiActionName.Diocese.GetMeetings)]
        [SwaggerOperation(Summary = DioceseSwaggerOperationDocs.Meeting.GetMeetingsSummary, Description = DioceseSwaggerOperationDocs.Meeting.GetMeetingsDescription)]
        public async Task<IActionResult> GetMeetings([FromQuery] MeetingQueryDTO query)
        {
            return ApiResultArgs(await service.GetMeetingListAsync(Kind, query), APIHttpType.HttpGet);
        }

        /// <summary>
        /// Returns one meeting with its action items and attachments.
        /// </summary>
        /// <remarks>
        /// Purpose: Fill the meeting form and the view page.
        /// Request Flow: Client API GET -> meeting controller GetMeeting() -> IMeetingService.GetMeetingByIdAsync() -> Database.
        /// Validation Details: None; FeatureAccessFilter checks the right on the ministry's feature.
        /// Business Logic: None at the controller level; delegates to the service layer with the controller's ministry kind.
        /// Service Interaction: Calls IMeetingService.GetMeetingByIdAsync().
        /// Response Details: Standard ResultArgs holding a MeetingResult with status 200, or 401, 403, 404, 500.
        /// </remarks>
        /// <param name="id">The meeting identifier.</param>
        /// <returns>The meeting.</returns>
        /// <response code="200">The meeting.</response>
        /// <response code="403">No right on the ministry's feature.</response>
        /// <response code="404">No such meeting of this ministry kind in the diocese.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpGet]
        [ActionName(ApiActionName.Diocese.GetMeeting)]
        [SwaggerOperation(Summary = DioceseSwaggerOperationDocs.Meeting.GetMeetingSummary, Description = DioceseSwaggerOperationDocs.Meeting.GetMeetingDescription)]
        public async Task<IActionResult> GetMeeting([FromQuery] int id)
        {
            return ApiResultArgs(await service.GetMeetingByIdAsync(Kind, id), APIHttpType.HttpGet);
        }

        /// <summary>
        /// Returns the lists of the meeting form.
        /// </summary>
        /// <remarks>
        /// Purpose: Fill the Responsible Person list and the date limits of the meeting form.
        /// Request Flow: Client API GET -> meeting controller GetMeetingOptions() -> IMeetingService.GetMeetingOptionsAsync() -> Database.
        /// Validation Details: MeetingPersonQueryDTOValidator runs before the action; FeatureAccessFilter checks the right on the ministry's feature.
        /// Business Logic: None at the controller level; delegates to the service layer with the controller's ministry kind.
        /// Service Interaction: Calls IMeetingService.GetMeetingOptionsAsync().
        /// Response Details: Standard ResultArgs holding a MeetingOptionsResult with status 200, or 400, 401, 403, 404, 500.
        /// </remarks>
        /// <param name="query">The ministry, the search prefix and the number of rows.</param>
        /// <returns>The ministry and the people.</returns>
        /// <response code="200">The lists.</response>
        /// <response code="400">The query values are invalid.</response>
        /// <response code="403">No right on the ministry's feature.</response>
        /// <response code="404">No such ministry of this kind in the diocese.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpGet]
        [ActionName(ApiActionName.Diocese.GetMeetingOptions)]
        [SwaggerOperation(Summary = DioceseSwaggerOperationDocs.Meeting.GetMeetingOptionsSummary, Description = DioceseSwaggerOperationDocs.Meeting.GetMeetingOptionsDescription)]
        public async Task<IActionResult> GetMeetingOptions([FromQuery] MeetingPersonQueryDTO query)
        {
            return ApiResultArgs(await service.GetMeetingOptionsAsync(Kind, query), APIHttpType.HttpGet);
        }

        /// <summary>
        /// Downloads one attachment of a meeting.
        /// </summary>
        /// <remarks>
        /// Purpose: Open an attachment of the minutes.
        /// Request Flow: Client API GET -> meeting controller GetMeetingAttachment() -> IMeetingService.GetAttachmentAsync() -> Database and File folder.
        /// Validation Details: MeetingAttachmentKeyDTOValidator runs before the action; FeatureAccessFilter checks the right on the ministry's feature.
        /// Business Logic: None at the controller level; the service finds the file by attachment, meeting and diocese.
        /// Service Interaction: Calls IMeetingService.GetAttachmentAsync().
        /// Response Details: The PDF (application/pdf) with status 200, or 400, 401, 403, 404, 500.
        /// </remarks>
        /// <param name="key">The meeting and the attachment.</param>
        /// <returns>The PDF file.</returns>
        /// <response code="200">The file.</response>
        /// <response code="400">An identifier is missing.</response>
        /// <response code="403">No right on the ministry's feature.</response>
        /// <response code="404">No such attachment of that meeting, or its file is missing.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpGet]
        [ActionName(ApiActionName.Diocese.GetMeetingAttachment)]
        [SwaggerOperation(Summary = DioceseSwaggerOperationDocs.Meeting.GetMeetingAttachmentSummary, Description = DioceseSwaggerOperationDocs.Meeting.GetMeetingAttachmentDescription)]
        public async Task<IActionResult> GetMeetingAttachment([FromQuery] MeetingAttachmentKeyDTO key)
        {
            return ApiFileResultArgs(await service.GetAttachmentAsync(Kind, key), APIHttpType.HttpGet);
        }

        #endregion GET Methods

        #region POST Methods

        /// <summary>
        /// Adds a meeting to a ministry.
        /// </summary>
        /// <remarks>
        /// Purpose: Save the add form.
        /// Request Flow: Client API POST -> meeting controller SaveMeeting() -> IMeetingService.AddMeetingAsync() -> Database.
        /// Validation Details: MeetingDTOValidator runs before the action; FeatureAccessFilter checks Read/Write on the ministry's feature.
        /// Business Logic: None at the controller level; delegates to the service layer with the controller's ministry kind.
        /// Service Interaction: Calls IMeetingService.AddMeetingAsync().
        /// Response Details: Standard ResultArgs holding the new id with status 201, or 400, 401, 403, 404, 409, 422, 500.
        /// </remarks>
        /// <param name="input">The values of the new meeting.</param>
        /// <returns>The outcome.</returns>
        /// <response code="201">Created.</response>
        /// <response code="400">The body is invalid.</response>
        /// <response code="403">No Read/Write right on the ministry's feature.</response>
        /// <response code="404">No such ministry of this kind in the diocese.</response>
        /// <response code="409">The ministry has a meeting with the name.</response>
        /// <response code="422">The ministry is inactive, the start is before it was established, or a responsible person or a deadline is not valid.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpPost]
        [ActionName(ApiActionName.Diocese.SaveMeeting)]
        [SwaggerOperation(Summary = DioceseSwaggerOperationDocs.Meeting.SaveMeetingSummary, Description = DioceseSwaggerOperationDocs.Meeting.SaveMeetingDescription)]
        public async Task<IActionResult> SaveMeeting([FromBody] MeetingDTO input)
        {
            return ApiResultArgs(await service.AddMeetingAsync(Kind, input), APIHttpType.HttpPost);
        }

        /// <summary>
        /// Uploads one PDF attachment to a meeting.
        /// </summary>
        /// <remarks>
        /// Purpose: The attachment upload of the meeting form.
        /// Request Flow: Client API POST (multipart) -> meeting controller SaveMeetingAttachment() -> IMeetingService.SaveAttachmentAsync() -> File folder and Database.
        /// Validation Details: MeetingAttachmentDTOValidator runs before the action (PDF by extension and signature, under 3 MB); FeatureAccessFilter checks Read/Write on the ministry's feature.
        /// Business Logic: None at the controller level; delegates to the service layer with the controller's ministry kind.
        /// Service Interaction: Calls IMeetingService.SaveAttachmentAsync().
        /// Response Details: Standard ResultArgs holding the attachment with status 201, or 400, 401, 403, 404, 422, 500.
        /// </remarks>
        /// <param name="input">The meeting and the file.</param>
        /// <returns>The outcome.</returns>
        /// <response code="201">Created.</response>
        /// <response code="400">No file, too large, or not a PDF.</response>
        /// <response code="403">No Read/Write right on the ministry's feature.</response>
        /// <response code="404">No such meeting of this ministry kind in the diocese.</response>
        /// <response code="422">The ministry is inactive, or the meeting already has five attachments.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpPost]
        [ActionName(ApiActionName.Diocese.SaveMeetingAttachment)]
        [SwaggerOperation(Summary = DioceseSwaggerOperationDocs.Meeting.SaveMeetingAttachmentSummary, Description = DioceseSwaggerOperationDocs.Meeting.SaveMeetingAttachmentDescription)]
        public async Task<IActionResult> SaveMeetingAttachment([FromForm] MeetingAttachmentDTO input)
        {
            return ApiResultArgs(await service.SaveAttachmentAsync(Kind, input), APIHttpType.HttpPost);
        }

        #endregion POST Methods

        #region PUT Methods

        /// <summary>
        /// Updates a meeting and, when given, replaces its action items.
        /// </summary>
        /// <remarks>
        /// Purpose: Save the edit form.
        /// Request Flow: Client API PUT -> meeting controller UpdateMeeting() -> IMeetingService.UpdateMeetingAsync() -> Database.
        /// Validation Details: MeetingUpdateDTOValidator runs before the action; FeatureAccessFilter checks Read/Write on the ministry's feature.
        /// Business Logic: None at the controller level; delegates to the service layer with the controller's ministry kind.
        /// Service Interaction: Calls IMeetingService.UpdateMeetingAsync().
        /// Response Details: Standard ResultArgs with status 200, or 400, 401, 403, 404, 409, 422, 500.
        /// </remarks>
        /// <param name="input">The identifier and the new values.</param>
        /// <returns>The outcome.</returns>
        /// <response code="200">Updated.</response>
        /// <response code="400">The body is invalid.</response>
        /// <response code="403">No Read/Write right on the ministry's feature.</response>
        /// <response code="404">No such meeting of this ministry kind in the diocese.</response>
        /// <response code="409">The ministry has another meeting with the name.</response>
        /// <response code="422">The ministry is inactive, the start is before it was established, or a responsible person or a deadline is not valid.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpPut]
        [ActionName(ApiActionName.Diocese.UpdateMeeting)]
        [SwaggerOperation(Summary = DioceseSwaggerOperationDocs.Meeting.UpdateMeetingSummary, Description = DioceseSwaggerOperationDocs.Meeting.UpdateMeetingDescription)]
        public async Task<IActionResult> UpdateMeeting([FromBody] MeetingUpdateDTO input)
        {
            return ApiResultArgs(await service.UpdateMeetingAsync(Kind, input), APIHttpType.HttpPut);
        }

        #endregion PUT Methods

        #region DELETE Methods

        /// <summary>
        /// Deletes a meeting and its attachment files.
        /// </summary>
        /// <remarks>
        /// Purpose: The delete action of the Minutes of Meeting tab.
        /// Request Flow: Client API DELETE -> meeting controller DeleteMeeting() -> IMeetingService.DeleteMeetingAsync() -> Database and File folder.
        /// Validation Details: None; FeatureAccessFilter checks Read/Write on the ministry's feature.
        /// Business Logic: None at the controller level; delegates to the service layer with the controller's ministry kind.
        /// Service Interaction: Calls IMeetingService.DeleteMeetingAsync().
        /// Response Details: Standard ResultArgs with status 200, or 401, 403, 404, 422, 500.
        /// </remarks>
        /// <param name="id">The meeting identifier.</param>
        /// <returns>The outcome.</returns>
        /// <response code="200">Deleted.</response>
        /// <response code="403">No Read/Write right on the ministry's feature.</response>
        /// <response code="404">No such meeting of this ministry kind in the diocese.</response>
        /// <response code="422">The ministry is inactive: its minutes cannot be changed.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpDelete]
        [ActionName(ApiActionName.Diocese.DeleteMeeting)]
        [SwaggerOperation(Summary = DioceseSwaggerOperationDocs.Meeting.DeleteMeetingSummary, Description = DioceseSwaggerOperationDocs.Meeting.DeleteMeetingDescription)]
        public async Task<IActionResult> DeleteMeeting([FromQuery] int id)
        {
            return ApiResultArgs(await service.DeleteMeetingAsync(Kind, id), APIHttpType.HttpDelete);
        }

        /// <summary>
        /// Removes one attachment of a meeting.
        /// </summary>
        /// <remarks>
        /// Purpose: The attachment removal of the meeting form.
        /// Request Flow: Client API DELETE -> meeting controller DeleteMeetingAttachment() -> IMeetingService.DeleteAttachmentAsync() -> Database and File folder.
        /// Validation Details: MeetingAttachmentKeyDTOValidator runs before the action; FeatureAccessFilter checks Read/Write on the ministry's feature.
        /// Business Logic: None at the controller level; the service removes the row only when it belongs to the named meeting of the diocese.
        /// Service Interaction: Calls IMeetingService.DeleteAttachmentAsync().
        /// Response Details: Standard ResultArgs with status 200, or 400, 401, 403, 404, 422, 500.
        /// </remarks>
        /// <param name="key">The meeting and the attachment.</param>
        /// <returns>The outcome.</returns>
        /// <response code="200">Removed.</response>
        /// <response code="400">An identifier is missing.</response>
        /// <response code="403">No Read/Write right on the ministry's feature.</response>
        /// <response code="404">No such attachment of that meeting in the diocese.</response>
        /// <response code="422">The ministry is inactive: its minutes cannot be changed.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpDelete]
        [ActionName(ApiActionName.Diocese.DeleteMeetingAttachment)]
        [SwaggerOperation(Summary = DioceseSwaggerOperationDocs.Meeting.DeleteMeetingAttachmentSummary, Description = DioceseSwaggerOperationDocs.Meeting.DeleteMeetingAttachmentDescription)]
        public async Task<IActionResult> DeleteMeetingAttachment([FromQuery] MeetingAttachmentKeyDTO key)
        {
            return ApiResultArgs(await service.DeleteAttachmentAsync(Kind, key), APIHttpType.HttpDelete);
        }

        #endregion DELETE Methods
    }
}
