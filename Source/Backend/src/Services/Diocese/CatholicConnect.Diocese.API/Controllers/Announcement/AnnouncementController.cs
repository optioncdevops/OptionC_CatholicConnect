namespace CatholicConnect.Diocese.API.Controllers.Announcement
{
    /// <summary>
    /// API controller for the announcements of the signed-in user's diocese in the Diocese microservice (menu feature "Announcements").
    /// Service Responsibility:
    /// - IAnnouncementService applies the business rules and returns ResultArgs; every action is limited to the user's diocese, and what a user sees and may change is decided on the
    ///   server from the token (the visibility rule, the author rule).
    /// </summary>
    [Authorize]
    [FeatureAccess(DioceseFeature.Announcements)]
    [ApiExplorerSettings(GroupName = SwaggerModuleDoc.Diocese)]
    [SwaggerTag(DioceseSwaggerOperationDocs.Announcement.ControllerDescription)]
    public class AnnouncementController(IAnnouncementService service): BaseController
    {
        #region GET Methods

        /// <summary>
        /// Returns one page of the announcements the signed-in user may see.
        /// </summary>
        /// <remarks>
        /// Purpose: The announcement list (server-side paging, search and sort); with fromDate and toDate the previous announcements.
        /// Request Flow: Client API GET -> AnnouncementController.GetAnnouncements() -> IAnnouncementService.GetAnnouncementListAsync() -> Database.
        /// Validation Details: AnnouncementQueryDTOValidator runs before the action; FeatureAccessFilter checks the right on the feature.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls IAnnouncementService.GetAnnouncementListAsync().
        /// Response Details: Standard ResultArgs holding a PagedResult of AnnouncementSummaryResult with status 200, or 400, 401, 403, 500.
        /// </remarks>
        /// <param name="query">Paging, search, sort and the optional date range.</param>
        /// <returns>The page and the total count.</returns>
        /// <response code="200">The page.</response>
        /// <response code="400">The query values are invalid.</response>
        /// <response code="403">No right on the feature, or a date range asked for without the right to change announcements.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpGet]
        [ActionName(ApiActionName.Diocese.GetAnnouncements)]
        [SwaggerOperation(Summary = DioceseSwaggerOperationDocs.Announcement.GetAnnouncementsSummary, Description = DioceseSwaggerOperationDocs.Announcement.GetAnnouncementsDescription)]
        public async Task<IActionResult> GetAnnouncements([FromQuery] AnnouncementQueryDTO query)
        {
            return ApiResultArgs(await service.GetAnnouncementListAsync(query), APIHttpType.HttpGet);
        }

        /// <summary>
        /// Returns one announcement with its audience when the signed-in user may see it.
        /// </summary>
        /// <remarks>
        /// Purpose: Fill the announcement edit form and the read-only dialog.
        /// Request Flow: Client API GET -> AnnouncementController.GetAnnouncement() -> IAnnouncementService.GetAnnouncementByIdAsync() -> Database.
        /// Validation Details: None; FeatureAccessFilter checks the right on the feature.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls IAnnouncementService.GetAnnouncementByIdAsync().
        /// Response Details: Standard ResultArgs holding an AnnouncementResult with status 200, or 401, 403, 404, 500.
        /// </remarks>
        /// <param name="id">The announcement identifier.</param>
        /// <returns>The announcement.</returns>
        /// <response code="200">The announcement.</response>
        /// <response code="403">No right on the feature.</response>
        /// <response code="404">No such announcement, or one the user may not see.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpGet]
        [ActionName(ApiActionName.Diocese.GetAnnouncement)]
        [SwaggerOperation(Summary = DioceseSwaggerOperationDocs.Announcement.GetAnnouncementSummary, Description = DioceseSwaggerOperationDocs.Announcement.GetAnnouncementDescription)]
        public async Task<IActionResult> GetAnnouncement([FromQuery] int id)
        {
            return ApiResultArgs(await service.GetAnnouncementByIdAsync(id), APIHttpType.HttpGet);
        }

        /// <summary>
        /// Returns the audiences the diocese can address.
        /// </summary>
        /// <remarks>
        /// Purpose: Fill the Post To select of the form.
        /// Request Flow: Client API GET -> AnnouncementController.GetAnnouncementOptions() -> IAnnouncementService.GetAnnouncementOptionsAsync() -> Database.
        /// Validation Details: None; FeatureAccessFilter checks the right on the feature.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls IAnnouncementService.GetAnnouncementOptionsAsync().
        /// Response Details: Standard ResultArgs holding the options (id and name) with status 200, or 401, 403, 500.
        /// </remarks>
        /// <returns>The audience options.</returns>
        /// <response code="200">The options.</response>
        /// <response code="403">No right on the feature.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpGet]
        [ActionName(ApiActionName.Diocese.GetAnnouncementOptions)]
        [SwaggerOperation(Summary = DioceseSwaggerOperationDocs.Announcement.GetAnnouncementOptionsSummary, Description = DioceseSwaggerOperationDocs.Announcement.GetAnnouncementOptionsDescription)]
        public async Task<IActionResult> GetAnnouncementOptions()
        {
            return ApiResultArgs(await service.GetAnnouncementOptionsAsync(), APIHttpType.HttpGet);
        }

        #endregion GET Methods

        #region POST Methods

        /// <summary>
        /// Adds an announcement to the diocese.
        /// </summary>
        /// <remarks>
        /// Purpose: Save the add form.
        /// Request Flow: Client API POST -> AnnouncementController.SaveAnnouncement() -> IAnnouncementService.AddAnnouncementAsync() -> Database.
        /// Validation Details: AnnouncementDTOValidator runs before the action; FeatureAccessFilter checks Read/Write on the feature.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls IAnnouncementService.AddAnnouncementAsync().
        /// Response Details: Standard ResultArgs holding the new id with status 201, or 400, 401, 403, 409, 422, 500.
        /// </remarks>
        /// <param name="input">The values of the new announcement.</param>
        /// <returns>The outcome.</returns>
        /// <response code="201">Created.</response>
        /// <response code="400">The body is invalid.</response>
        /// <response code="403">No Read/Write right on the feature.</response>
        /// <response code="409">An announcement with the same title exists.</response>
        /// <response code="422">An audience is not one the diocese offers.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpPost]
        [ActionName(ApiActionName.Diocese.SaveAnnouncement)]
        [SwaggerOperation(Summary = DioceseSwaggerOperationDocs.Announcement.SaveAnnouncementSummary, Description = DioceseSwaggerOperationDocs.Announcement.SaveAnnouncementDescription)]
        public async Task<IActionResult> SaveAnnouncement([FromBody] AnnouncementDTO input)
        {
            return ApiResultArgs(await service.AddAnnouncementAsync(input), APIHttpType.HttpPost);
        }

        #endregion POST Methods

        #region PUT Methods

        /// <summary>
        /// Updates an announcement of the diocese; only its author can.
        /// </summary>
        /// <remarks>
        /// Purpose: Save the edit form.
        /// Request Flow: Client API PUT -> AnnouncementController.UpdateAnnouncement() -> IAnnouncementService.UpdateAnnouncementAsync() -> Database.
        /// Validation Details: AnnouncementUpdateDTOValidator runs before the action; FeatureAccessFilter checks Read/Write on the feature.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls IAnnouncementService.UpdateAnnouncementAsync().
        /// Response Details: Standard ResultArgs with status 200, or 400, 401, 403, 404, 409, 422, 500.
        /// </remarks>
        /// <param name="input">The identifier and the new values.</param>
        /// <returns>The outcome.</returns>
        /// <response code="200">Updated.</response>
        /// <response code="400">The body is invalid.</response>
        /// <response code="403">No Read/Write right on the feature, or the user is not the author.</response>
        /// <response code="404">No such announcement in the diocese.</response>
        /// <response code="409">An announcement with the same title exists.</response>
        /// <response code="422">An audience is not one the diocese offers.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpPut]
        [ActionName(ApiActionName.Diocese.UpdateAnnouncement)]
        [SwaggerOperation(Summary = DioceseSwaggerOperationDocs.Announcement.UpdateAnnouncementSummary, Description = DioceseSwaggerOperationDocs.Announcement.UpdateAnnouncementDescription)]
        public async Task<IActionResult> UpdateAnnouncement([FromBody] AnnouncementUpdateDTO input)
        {
            return ApiResultArgs(await service.UpdateAnnouncementAsync(input), APIHttpType.HttpPut);
        }

        #endregion PUT Methods

        #region DELETE Methods

        /// <summary>
        /// Deletes an announcement of the diocese; only its author can.
        /// </summary>
        /// <remarks>
        /// Purpose: The delete action of the list.
        /// Request Flow: Client API DELETE -> AnnouncementController.DeleteAnnouncement() -> IAnnouncementService.DeleteAnnouncementAsync() -> Database.
        /// Validation Details: None; FeatureAccessFilter checks Read/Write on the feature.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls IAnnouncementService.DeleteAnnouncementAsync().
        /// Response Details: Standard ResultArgs with status 200, or 401, 403, 404, 500.
        /// </remarks>
        /// <param name="id">The announcement identifier.</param>
        /// <returns>The outcome.</returns>
        /// <response code="200">Deleted.</response>
        /// <response code="403">No Read/Write right on the feature, or the user is not the author.</response>
        /// <response code="404">No such announcement in the diocese.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpDelete]
        [ActionName(ApiActionName.Diocese.DeleteAnnouncement)]
        [SwaggerOperation(Summary = DioceseSwaggerOperationDocs.Announcement.DeleteAnnouncementSummary, Description = DioceseSwaggerOperationDocs.Announcement.DeleteAnnouncementDescription)]
        public async Task<IActionResult> DeleteAnnouncement([FromQuery] int id)
        {
            return ApiResultArgs(await service.DeleteAnnouncementAsync(id), APIHttpType.HttpDelete);
        }

        #endregion DELETE Methods
    }
}
