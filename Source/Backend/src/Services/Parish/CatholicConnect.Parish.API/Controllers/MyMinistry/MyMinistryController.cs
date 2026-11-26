namespace CatholicConnect.Parish.API.Controllers.MyMinistry
{
    /// <summary>
    /// API controller for the Groups page of the Parish microservice (menu "Groups", feature 102): the councils, associations and communities in which the
    /// signed-in user holds an active member row, with their read-only members, activities and minutes of meeting, and the edit of a ministry and its members by
    /// an active office bearer of it (P64). Every action needs the right on the feature (the writes run with Read Only: the office-bearer rule is the authority),
    /// every read of one ministry answers 404 unless the user is an active member of it, and every edit read or change answers 403 unless the user is an active
    /// office bearer of it.
    /// Service Responsibility:
    /// - IMyMinistryService returns ResultArgs; the parish and the user are the token's, the kind the edit right's, never a value of the request.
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

        /// <summary>
        /// Returns one of the signed-in office bearer's ministries for the edit form.
        /// </summary>
        /// <remarks>
        /// Purpose: The edit form opened from a Groups card (P64).
        /// Request Flow: Client API GET -> MyMinistryController.GetMyMinistryForEdit() -> IMyMinistryService.GetMinistryForEditAsync() -> Database.
        /// Validation Details: FeatureAccessFilter checks the right on the feature; the service checks that the user is an active office bearer of the ministry.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls IMyMinistryService.GetMinistryForEditAsync().
        /// Response Details: Standard ResultArgs holding MinistryResult with status 200, or 401, 403, 404, 500.
        /// </remarks>
        /// <param name="id">The ministry identifier.</param>
        /// <returns>The ministry.</returns>
        /// <response code="200">The ministry.</response>
        /// <response code="403">No right on the feature, or not an active office bearer of the ministry.</response>
        /// <response code="404">No such ministry.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpGet]
        [ActionName(ApiActionName.Parish.GetMyMinistryForEdit)]
        [SwaggerOperation(Summary = ParishSwaggerOperationDocs.MyMinistry.GetMyMinistryForEditSummary, Description = ParishSwaggerOperationDocs.MyMinistry.GetMyMinistryForEditDescription)]
        public async Task<IActionResult> GetMyMinistryForEdit([FromQuery] int id)
        {
            return ApiResultArgs(await service.GetMinistryForEditAsync(id), APIHttpType.HttpGet);
        }

        /// <summary>
        /// Returns the lists of the member dialog opened from Groups.
        /// </summary>
        /// <remarks>
        /// Purpose: The Role and Member Type selects.
        /// Request Flow: Client API GET -> MyMinistryController.GetMyMinistryOptions() -> IMyMinistryService.GetOptionsAsync() -> Database.
        /// Validation Details: FeatureAccessFilter checks the right on the feature.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls IMyMinistryService.GetOptionsAsync().
        /// Response Details: Standard ResultArgs holding MinistryOptionsResult with status 200, or 401, 403, 500.
        /// </remarks>
        /// <returns>The roles and the member types.</returns>
        /// <response code="200">The lists.</response>
        /// <response code="403">No right on the feature.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpGet]
        [ActionName(ApiActionName.Parish.GetMyMinistryOptions)]
        [SwaggerOperation(Summary = ParishSwaggerOperationDocs.MyMinistry.GetMyMinistryOptionsSummary, Description = ParishSwaggerOperationDocs.MyMinistry.GetMyMinistryOptionsDescription)]
        public async Task<IActionResult> GetMyMinistryOptions()
        {
            return ApiResultArgs(await service.GetOptionsAsync(), APIHttpType.HttpGet);
        }

        /// <summary>
        /// Returns one page of the members of one of the signed-in office bearer's ministries.
        /// </summary>
        /// <remarks>
        /// Purpose: The Members card of the edit form opened from Groups (server-side paging, search and sort).
        /// Request Flow: Client API GET -> MyMinistryController.GetMyMinistryMembers() -> IMyMinistryService.GetMembersAsync() -> Database.
        /// Validation Details: MinistryMemberQueryDTOValidator runs before the action; FeatureAccessFilter checks the right on the feature; the service checks that the user is an active office bearer of the ministry.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls IMyMinistryService.GetMembersAsync().
        /// Response Details: Standard ResultArgs holding a PagedResult of MinistryMemberResult with status 200, or 400, 401, 403, 500.
        /// </remarks>
        /// <param name="query">The ministry, the paging, search and sort values.</param>
        /// <returns>The page and the total count.</returns>
        /// <response code="200">The page.</response>
        /// <response code="400">The query values are invalid.</response>
        /// <response code="403">No right on the feature, or not an active office bearer of the ministry.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpGet]
        [ActionName(ApiActionName.Parish.GetMyMinistryMembers)]
        [SwaggerOperation(Summary = ParishSwaggerOperationDocs.MyMinistry.GetMyMinistryMembersSummary, Description = ParishSwaggerOperationDocs.MyMinistry.GetMyMinistryMembersDescription)]
        public async Task<IActionResult> GetMyMinistryMembers([FromQuery] MinistryMemberQueryDTO query)
        {
            return ApiResultArgs(await service.GetMembersAsync(query), APIHttpType.HttpGet);
        }

        /// <summary>
        /// Returns one member row of one of the signed-in office bearer's ministries.
        /// </summary>
        /// <remarks>
        /// Purpose: The edit dialog of a member opened from Groups.
        /// Request Flow: Client API GET -> MyMinistryController.GetMyMinistryMember() -> IMyMinistryService.GetMemberAsync() -> Database.
        /// Validation Details: FeatureAccessFilter checks the right on the feature; the service checks that the user is an active office bearer of the ministry of the row.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls IMyMinistryService.GetMemberAsync().
        /// Response Details: Standard ResultArgs holding MinistryMemberResult with status 200, or 401, 403, 404, 500.
        /// </remarks>
        /// <param name="id">The member row identifier.</param>
        /// <returns>The member.</returns>
        /// <response code="200">The member.</response>
        /// <response code="403">No right on the feature, or not an active office bearer of the ministry of the row.</response>
        /// <response code="404">No such member row.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpGet]
        [ActionName(ApiActionName.Parish.GetMyMinistryMember)]
        [SwaggerOperation(Summary = ParishSwaggerOperationDocs.MyMinistry.GetMyMinistryMemberSummary, Description = ParishSwaggerOperationDocs.MyMinistry.GetMyMinistryMemberDescription)]
        public async Task<IActionResult> GetMyMinistryMember([FromQuery] int id)
        {
            return ApiResultArgs(await service.GetMemberAsync(id), APIHttpType.HttpGet);
        }

        /// <summary>
        /// Returns one page of the people of one type an office bearer may add to the ministry.
        /// </summary>
        /// <remarks>
        /// Purpose: The person picker of the member dialog opened from Groups.
        /// Request Flow: Client API GET -> MyMinistryController.SearchMyMinistryPeople() -> IMyMinistryService.SearchPeopleAsync() -> Database.
        /// Validation Details: MyMinistryPeopleQueryDTOValidator runs before the action; FeatureAccessFilter checks the right on the feature; the service checks that
        /// the user is an active office bearer of the ministry.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls IMyMinistryService.SearchPeopleAsync().
        /// Response Details: Standard ResultArgs holding a PagedResult of PersonSearchResult with status 200, or 400, 401, 403, 500.
        /// </remarks>
        /// <param name="query">The ministry, the member type, the paging and the search.</param>
        /// <returns>The page and the total count.</returns>
        /// <response code="200">The page.</response>
        /// <response code="400">The query values are invalid.</response>
        /// <response code="403">No right on the feature, or not an active office bearer of the ministry.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpGet]
        [ActionName(ApiActionName.Parish.SearchMyMinistryPeople)]
        [SwaggerOperation(Summary = ParishSwaggerOperationDocs.MyMinistry.SearchMyMinistryPeopleSummary, Description = ParishSwaggerOperationDocs.MyMinistry.SearchMyMinistryPeopleDescription)]
        public async Task<IActionResult> SearchMyMinistryPeople([FromQuery] MyMinistryPeopleQueryDTO query)
        {
            return ApiResultArgs(await service.SearchPeopleAsync(query), APIHttpType.HttpGet);
        }

        #endregion GET Methods

        #region POST Methods

        /// <summary>
        /// Adds a member to one of the signed-in office bearer's ministries.
        /// </summary>
        /// <remarks>
        /// Purpose: Save the add dialog of a member opened from Groups.
        /// Request Flow: Client API POST -> MyMinistryController.SaveMyMinistryMember() -> IMyMinistryService.AddMemberAsync() -> Database.
        /// Validation Details: MinistryMemberDTOValidator runs before the action; FeatureAccessFilter checks the right on the feature (Read Only is enough); the
        /// service checks that the user is an active office bearer of the ministry.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls IMyMinistryService.AddMemberAsync().
        /// Response Details: Standard ResultArgs holding the new identifier with status 201, or 400, 401, 403, 404, 409, 422, 500.
        /// </remarks>
        /// <param name="input">The dialog values with the ministry.</param>
        /// <returns>The outcome and the new identifier.</returns>
        /// <response code="201">Saved.</response>
        /// <response code="400">The body is invalid.</response>
        /// <response code="403">No right on the feature, or not an active office bearer of the ministry.</response>
        /// <response code="404">No such ministry.</response>
        /// <response code="409">The ministry is inactive or the person holds the role.</response>
        /// <response code="422">A person, role or date rule is broken.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpPost]
        [FeatureAccess(ParishFeature.MinistryGroups, ReadIsEnough = true)]
        [ActionName(ApiActionName.Parish.SaveMyMinistryMember)]
        [SwaggerOperation(Summary = ParishSwaggerOperationDocs.MyMinistry.SaveMyMinistryMemberSummary, Description = ParishSwaggerOperationDocs.MyMinistry.SaveMyMinistryMemberDescription)]
        public async Task<IActionResult> SaveMyMinistryMember([FromBody] MinistryMemberDTO input)
        {
            return ApiResultArgs(await service.AddMemberAsync(input), APIHttpType.HttpPost);
        }

        #endregion POST Methods

        #region PUT Methods

        /// <summary>
        /// Updates one of the signed-in office bearer's ministries.
        /// </summary>
        /// <remarks>
        /// Purpose: Save the edit form opened from Groups.
        /// Request Flow: Client API PUT -> MyMinistryController.UpdateMyMinistry() -> IMyMinistryService.UpdateMinistryAsync() -> Database.
        /// Validation Details: MinistryUpdateDTOValidator runs before the action; FeatureAccessFilter checks the right on the feature (Read Only is enough); the
        /// service checks that the user is an active office bearer of the ministry.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls IMyMinistryService.UpdateMinistryAsync().
        /// Response Details: Standard ResultArgs with status 200, or 400, 401, 403, 404, 409, 500.
        /// </remarks>
        /// <param name="input">The form with the identifier.</param>
        /// <returns>The outcome.</returns>
        /// <response code="200">Updated.</response>
        /// <response code="400">The body is invalid.</response>
        /// <response code="403">No right on the feature, or not an active office bearer of the ministry.</response>
        /// <response code="404">No such ministry.</response>
        /// <response code="409">The name exists for the kind.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpPut]
        [FeatureAccess(ParishFeature.MinistryGroups, ReadIsEnough = true)]
        [ActionName(ApiActionName.Parish.UpdateMyMinistry)]
        [SwaggerOperation(Summary = ParishSwaggerOperationDocs.MyMinistry.UpdateMyMinistrySummary, Description = ParishSwaggerOperationDocs.MyMinistry.UpdateMyMinistryDescription)]
        public async Task<IActionResult> UpdateMyMinistry([FromBody] MinistryUpdateDTO input)
        {
            return ApiResultArgs(await service.UpdateMinistryAsync(input), APIHttpType.HttpPut);
        }

        /// <summary>
        /// Updates a member row of one of the signed-in office bearer's ministries.
        /// </summary>
        /// <remarks>
        /// Purpose: Save the edit dialog of a member opened from Groups.
        /// Request Flow: Client API PUT -> MyMinistryController.UpdateMyMinistryMember() -> IMyMinistryService.UpdateMemberAsync() -> Database.
        /// Validation Details: MinistryMemberUpdateDTOValidator runs before the action; FeatureAccessFilter checks the right on the feature (Read Only is enough);
        /// the service checks that the user is an active office bearer of the ministry of the row.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls IMyMinistryService.UpdateMemberAsync().
        /// Response Details: Standard ResultArgs with status 200, or 400, 401, 403, 404, 409, 422, 500.
        /// </remarks>
        /// <param name="input">The dialog values with the member row identifier.</param>
        /// <returns>The outcome.</returns>
        /// <response code="200">Updated.</response>
        /// <response code="400">The body is invalid.</response>
        /// <response code="403">No right on the feature, or not an active office bearer of the ministry of the row.</response>
        /// <response code="404">No such member row.</response>
        /// <response code="409">The ministry is inactive or the person holds the role.</response>
        /// <response code="422">A person, role or date rule is broken.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpPut]
        [FeatureAccess(ParishFeature.MinistryGroups, ReadIsEnough = true)]
        [ActionName(ApiActionName.Parish.UpdateMyMinistryMember)]
        [SwaggerOperation(Summary = ParishSwaggerOperationDocs.MyMinistry.UpdateMyMinistryMemberSummary, Description = ParishSwaggerOperationDocs.MyMinistry.UpdateMyMinistryMemberDescription)]
        public async Task<IActionResult> UpdateMyMinistryMember([FromBody] MinistryMemberUpdateDTO input)
        {
            return ApiResultArgs(await service.UpdateMemberAsync(input), APIHttpType.HttpPut);
        }

        #endregion PUT Methods

        #region DELETE Methods

        /// <summary>
        /// Removes a member row of one of the signed-in office bearer's ministries.
        /// </summary>
        /// <remarks>
        /// Purpose: The delete action of the Members card opened from Groups.
        /// Request Flow: Client API DELETE -> MyMinistryController.DeleteMyMinistryMember() -> IMyMinistryService.DeleteMemberAsync() -> Database.
        /// Validation Details: FeatureAccessFilter checks the right on the feature (Read Only is enough); the service checks that the user is an active office
        /// bearer of the ministry of the row.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls IMyMinistryService.DeleteMemberAsync().
        /// Response Details: Standard ResultArgs with status 200, or 401, 403, 404, 409, 500.
        /// </remarks>
        /// <param name="id">The member row identifier.</param>
        /// <returns>The outcome.</returns>
        /// <response code="200">Deleted.</response>
        /// <response code="403">No right on the feature, or not an active office bearer of the ministry of the row.</response>
        /// <response code="404">No such member row.</response>
        /// <response code="409">The ministry is inactive.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpDelete]
        [FeatureAccess(ParishFeature.MinistryGroups, ReadIsEnough = true)]
        [ActionName(ApiActionName.Parish.DeleteMyMinistryMember)]
        [SwaggerOperation(Summary = ParishSwaggerOperationDocs.MyMinistry.DeleteMyMinistryMemberSummary, Description = ParishSwaggerOperationDocs.MyMinistry.DeleteMyMinistryMemberDescription)]
        public async Task<IActionResult> DeleteMyMinistryMember([FromQuery] int id)
        {
            return ApiResultArgs(await service.DeleteMemberAsync(id), APIHttpType.HttpDelete);
        }

        #endregion DELETE Methods
    }
}
