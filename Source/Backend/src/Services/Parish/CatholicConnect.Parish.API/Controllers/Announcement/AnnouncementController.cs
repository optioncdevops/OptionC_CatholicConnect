namespace CatholicConnect.Parish.API.Controllers.Announcement
{
    /// <summary>
    /// API controller for the announcements of the Parish microservice (menu "Announcements", feature 21): the parish's own announcements and the diocese's
    /// addressed to it (P54), each shown to the audience it names; only the author or the Pastor changes or deletes one (P66). Every action needs a signed-in user with the right
    /// on the feature: Read Only may read, Read/Write may also change.
    /// Service Responsibility:
    /// - IAnnouncementService applies the business rules and returns ResultArgs; the parish, the user and the role are the token's.
    /// </summary>
    [Authorize]
    [FeatureAccess(ParishFeature.Announcements)]
    [ApiExplorerSettings(GroupName = SwaggerModuleDoc.Parish)]
    [SwaggerTag(ParishSwaggerOperationDocs.Announcement.ControllerDescription)]
    public class AnnouncementController(IAnnouncementService service): BaseController
    {
        #region GET Methods

        /// <summary>
        /// Returns one page of the announcements the caller may see.
        /// </summary>
        /// <remarks>
        /// Purpose: The Announcements grid (server-side paging, search, sort, the optional range).
        /// Request Flow: Client API GET -> AnnouncementController.GetAnnouncements() -> IAnnouncementService.GetAnnouncementsAsync() -> Database.
        /// Validation Details: AnnouncementQueryDTOValidator runs before the action; FeatureAccessFilter checks the right on the feature.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls IAnnouncementService.GetAnnouncementsAsync().
        /// Response Details: Standard ResultArgs holding a PagedResult of AnnouncementListResult with status 200, or 400, 401, 403, 500.
        /// </remarks>
        /// <param name="query">The paging, search, sort values and the optional range.</param>
        /// <returns>The page and the total count.</returns>
        /// <response code="200">The page.</response>
        /// <response code="400">The query values are invalid.</response>
        /// <response code="403">No right on the feature.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpGet]
        [ActionName(ApiActionName.Parish.GetAnnouncements)]
        [SwaggerOperation(Summary = ParishSwaggerOperationDocs.Announcement.GetAnnouncementsSummary, Description = ParishSwaggerOperationDocs.Announcement.GetAnnouncementsDescription)]
        public async Task<IActionResult> GetAnnouncements([FromQuery] AnnouncementQueryDTO query)
        {
            return ApiResultArgs(await service.GetAnnouncementsAsync(query), APIHttpType.HttpGet);
        }

        /// <summary>
        /// Returns one announcement.
        /// </summary>
        /// <remarks>
        /// Purpose: The edit form and the view of an announcement.
        /// Request Flow: Client API GET -> AnnouncementController.GetAnnouncement() -> IAnnouncementService.GetAnnouncementAsync() -> Database.
        /// Validation Details: FeatureAccessFilter checks the right on the feature.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls IAnnouncementService.GetAnnouncementAsync().
        /// Response Details: Standard ResultArgs holding AnnouncementResult with status 200, or 401, 403, 404, 500.
        /// </remarks>
        /// <param name="id">The announcement identifier.</param>
        /// <returns>The announcement.</returns>
        /// <response code="200">The announcement.</response>
        /// <response code="403">No right on the feature.</response>
        /// <response code="404">No such announcement the caller may see.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpGet]
        [ActionName(ApiActionName.Parish.GetAnnouncement)]
        [SwaggerOperation(Summary = ParishSwaggerOperationDocs.Announcement.GetAnnouncementSummary, Description = ParishSwaggerOperationDocs.Announcement.GetAnnouncementDescription)]
        public async Task<IActionResult> GetAnnouncement([FromQuery] int id)
        {
            return ApiResultArgs(await service.GetAnnouncementAsync(id), APIHttpType.HttpGet);
        }

        /// <summary>
        /// Returns the audiences a parish announcement may address.
        /// </summary>
        /// <remarks>
        /// Purpose: The Post To select of the form.
        /// Request Flow: Client API GET -> AnnouncementController.GetAnnouncementOptions() -> IAnnouncementService.GetOptionsAsync() -> Database.
        /// Validation Details: FeatureAccessFilter checks the right on the feature.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls IAnnouncementService.GetOptionsAsync().
        /// Response Details: Standard ResultArgs holding the audiences with status 200, or 401, 403, 500.
        /// </remarks>
        /// <returns>The audiences.</returns>
        /// <response code="200">The audiences.</response>
        /// <response code="403">No right on the feature.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpGet]
        [ActionName(ApiActionName.Parish.GetAnnouncementOptions)]
        [SwaggerOperation(Summary = ParishSwaggerOperationDocs.Announcement.GetAnnouncementOptionsSummary, Description = ParishSwaggerOperationDocs.Announcement.GetAnnouncementOptionsDescription)]
        public async Task<IActionResult> GetAnnouncementOptions()
        {
            return ApiResultArgs(await service.GetOptionsAsync(), APIHttpType.HttpGet);
        }

        #endregion GET Methods

        #region POST Methods

        /// <summary>
        /// Adds an announcement.
        /// </summary>
        /// <remarks>
        /// Purpose: Save the add form.
        /// Request Flow: Client API POST -> AnnouncementController.SaveAnnouncement() -> IAnnouncementService.AddAnnouncementAsync() -> Database.
        /// Validation Details: AnnouncementDTOValidator runs before the action; FeatureAccessFilter checks Read/Write on the feature.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls IAnnouncementService.AddAnnouncementAsync().
        /// Response Details: Standard ResultArgs holding the new id with status 201, or 400, 401, 403, 404, 409, 422, 500.
        /// </remarks>
        /// <param name="input">The form.</param>
        /// <returns>The outcome and the new identifier.</returns>
        /// <response code="201">Saved.</response>
        /// <response code="400">The form is invalid.</response>
        /// <response code="403">No Read/Write right on the feature.</response>
        /// <response code="404">The parish is gone.</response>
        /// <response code="409">The title exists in the parish.</response>
        /// <response code="422">An audience is not one a parish may address.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpPost]
        [ActionName(ApiActionName.Parish.SaveAnnouncement)]
        [SwaggerOperation(Summary = ParishSwaggerOperationDocs.Announcement.SaveAnnouncementSummary, Description = ParishSwaggerOperationDocs.Announcement.SaveAnnouncementDescription)]
        public async Task<IActionResult> SaveAnnouncement([FromBody] AnnouncementDTO input)
        {
            return ApiResultArgs(await service.AddAnnouncementAsync(input), APIHttpType.HttpPost);
        }

        #endregion POST Methods

        #region PUT Methods

        /// <summary>
        /// Updates an announcement.
        /// </summary>
        /// <remarks>
        /// Purpose: Save the edit form.
        /// Request Flow: Client API PUT -> AnnouncementController.UpdateAnnouncement() -> IAnnouncementService.UpdateAnnouncementAsync() -> Database.
        /// Validation Details: AnnouncementUpdateDTOValidator runs before the action; FeatureAccessFilter checks Read/Write on the feature.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls IAnnouncementService.UpdateAnnouncementAsync().
        /// Response Details: Standard ResultArgs with status 200, or 400, 401, 403, 404, 409, 422, 500.
        /// </remarks>
        /// <param name="input">The form with the identifier.</param>
        /// <returns>The outcome.</returns>
        /// <response code="200">Updated.</response>
        /// <response code="400">The form is invalid.</response>
        /// <response code="403">No Read/Write right on the feature, or the caller is neither the author nor the Pastor.</response>
        /// <response code="404">No such announcement in the parish.</response>
        /// <response code="409">The title exists in the parish.</response>
        /// <response code="422">An audience is not one a parish may address.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpPut]
        [ActionName(ApiActionName.Parish.UpdateAnnouncement)]
        [SwaggerOperation(Summary = ParishSwaggerOperationDocs.Announcement.UpdateAnnouncementSummary, Description = ParishSwaggerOperationDocs.Announcement.UpdateAnnouncementDescription)]
        public async Task<IActionResult> UpdateAnnouncement([FromBody] AnnouncementUpdateDTO input)
        {
            return ApiResultArgs(await service.UpdateAnnouncementAsync(input), APIHttpType.HttpPut);
        }

        #endregion PUT Methods

        #region DELETE Methods

        /// <summary>
        /// Deletes an announcement.
        /// </summary>
        /// <remarks>
        /// Purpose: The delete action of the grid.
        /// Request Flow: Client API DELETE -> AnnouncementController.DeleteAnnouncement() -> IAnnouncementService.DeleteAnnouncementAsync() -> Database.
        /// Validation Details: FeatureAccessFilter checks Read/Write on the feature.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls IAnnouncementService.DeleteAnnouncementAsync().
        /// Response Details: Standard ResultArgs with status 200, or 401, 403, 404, 500.
        /// </remarks>
        /// <param name="id">The announcement identifier.</param>
        /// <returns>The outcome.</returns>
        /// <response code="200">Deleted.</response>
        /// <response code="403">No Read/Write right on the feature, or the caller is neither the author nor the Pastor.</response>
        /// <response code="404">No such announcement in the parish.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpDelete]
        [ActionName(ApiActionName.Parish.DeleteAnnouncement)]
        [SwaggerOperation(Summary = ParishSwaggerOperationDocs.Announcement.DeleteAnnouncementSummary, Description = ParishSwaggerOperationDocs.Announcement.DeleteAnnouncementDescription)]
        public async Task<IActionResult> DeleteAnnouncement([FromQuery] int id)
        {
            return ApiResultArgs(await service.DeleteAnnouncementAsync(id), APIHttpType.HttpDelete);
        }

        #endregion DELETE Methods
    }
}
