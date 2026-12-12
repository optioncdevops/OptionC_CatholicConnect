namespace CatholicConnect.Parish.API.Controllers.Prayer
{
    /// <summary>
    /// API controller for the staff videos of the Parish microservice (Prayer Content, feature 132). The parish and the user are the token's; reading needs the right on Prayer Content and
    /// saving or deleting needs Read/Write.
    /// Service Responsibility:
    /// - IParishVideoService applies the business rules and returns ResultArgs.
    /// </summary>
    /// <param name="service">The videos service.</param>
    [Authorize]
    [FeatureAccess(ParishFeature.PrayerContent)]
    [ApiExplorerSettings(GroupName = SwaggerModuleDoc.Parish)]
    [SwaggerTag(ParishSwaggerOperationDocs.ParishVideo.ControllerDescription)]
    public class ParishVideoController(IParishVideoService service): BaseController
    {
        #region GET Methods

        /// <summary>
        /// Returns one page of the videos of the parish.
        /// </summary>
        /// <remarks>
        /// Purpose: The staff list of videos on the Prayer Content tab.
        /// Request Flow: Client API GET -> ParishVideoController.GetParishVideos() -> IParishVideoService.GetParishVideosAsync() -> Database.
        /// Validation Details: ParishVideoQueryDTOValidator runs before the action; FeatureAccessFilter checks the right on Prayer Content.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls IParishVideoService.GetParishVideosAsync().
        /// Response Details: Standard ResultArgs holding a PagedResult with status 200, or 400, 401, 403, 500.
        /// </remarks>
        /// <param name="query">The paging, search and sort values.</param>
        /// <returns>The page and the total count.</returns>
        /// <response code="200">The page.</response>
        /// <response code="400">The paging values are invalid.</response>
        /// <response code="403">No right on Prayer Content.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpGet]
        [ActionName(ApiActionName.Parish.GetParishVideos)]
        [SwaggerOperation(Summary = ParishSwaggerOperationDocs.ParishVideo.GetParishVideosSummary, Description = ParishSwaggerOperationDocs.ParishVideo.GetParishVideosDescription)]
        public async Task<IActionResult> GetParishVideos([FromQuery] ParishVideoQueryDTO query)
        {
            return ApiResultArgs(await service.GetParishVideosAsync(query), APIHttpType.HttpGet);
        }

        #endregion GET Methods

        #region POST Methods

        /// <summary>
        /// Adds or changes videos.
        /// </summary>
        /// <remarks>
        /// Purpose: The Save button of the Prayer Content form.
        /// Request Flow: Client API POST -> ParishVideoController.SaveParishVideo() -> IParishVideoService.SaveParishVideoAsync() -> Database.
        /// Validation Details: ParishVideoDTOValidator runs before the action; FeatureAccessFilter checks Read/Write on Prayer Content.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls IParishVideoService.SaveParishVideoAsync().
        /// Response Details: Standard ResultArgs with status 201 (added) or 200 (changed), or 400, 401, 403, 404, 409, 500.
        /// </remarks>
        /// <param name="input">The values; Id 0 adds.</param>
        /// <returns>The outcome.</returns>
        /// <response code="200">Changed.</response>
        /// <response code="201">Added.</response>
        /// <response code="400">A value is invalid.</response>
        /// <response code="403">No Read/Write right on Prayer Content.</response>
        /// <response code="404">The row was not found.</response>
        /// <response code="409">The slot or the hours already exist.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpPost]
        [ActionName(ApiActionName.Parish.SaveParishVideo)]
        [SwaggerOperation(Summary = ParishSwaggerOperationDocs.ParishVideo.SaveParishVideoSummary, Description = ParishSwaggerOperationDocs.ParishVideo.SaveParishVideoDescription)]
        public async Task<IActionResult> SaveParishVideo([FromBody] ParishVideoDTO input)
        {
            return ApiResultArgs(await service.SaveParishVideoAsync(input), APIHttpType.HttpPost);
        }

        #endregion POST Methods

        #region DELETE Methods

        /// <summary>
        /// Deletes one of the videos.
        /// </summary>
        /// <remarks>
        /// Purpose: The Delete button of the Prayer Content list.
        /// Request Flow: Client API DELETE -> ParishVideoController.DeleteParishVideo() -> IParishVideoService.DeleteParishVideoAsync() -> Database.
        /// Validation Details: FeatureAccessFilter checks Read/Write on Prayer Content; the service refuses an identifier below 1.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls IParishVideoService.DeleteParishVideoAsync().
        /// Response Details: Standard ResultArgs with status 200, or 401, 403, 404, 500.
        /// </remarks>
        /// <param name="id">The identifier.</param>
        /// <returns>The outcome.</returns>
        /// <response code="200">Deleted.</response>
        /// <response code="403">No Read/Write right on Prayer Content.</response>
        /// <response code="404">The row was not found.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpDelete]
        [ActionName(ApiActionName.Parish.DeleteParishVideo)]
        [SwaggerOperation(Summary = ParishSwaggerOperationDocs.ParishVideo.DeleteParishVideoSummary, Description = ParishSwaggerOperationDocs.ParishVideo.DeleteParishVideoDescription)]
        public async Task<IActionResult> DeleteParishVideo([FromQuery] int id)
        {
            return ApiResultArgs(await service.DeleteParishVideoAsync(id), APIHttpType.HttpDelete);
        }

        #endregion DELETE Methods
    }
}
