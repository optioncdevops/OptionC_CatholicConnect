namespace CatholicConnect.Parish.API.Controllers.Song
{
    /// <summary>
    /// API controller for the song library of the Parish microservice (menu "Song Library", feature 61): songs with a category, a link and lyrics (no file, as in
    /// the legacy), and the inline "add category" of the song form. Every action needs a signed-in user with the right on the feature: Read Only may read,
    /// Read/Write may also change.
    /// Service Responsibility:
    /// - ISongService applies the business rules and returns ResultArgs; the parish and the user are the token's.
    /// </summary>
    [Authorize]
    [FeatureAccess(ParishFeature.SongLibrary)]
    [ApiExplorerSettings(GroupName = SwaggerModuleDoc.Parish)]
    [SwaggerTag(ParishSwaggerOperationDocs.Song.ControllerDescription)]
    public class SongController(ISongService service): BaseController
    {
        #region GET Methods

        /// <summary>
        /// Returns one page of the songs.
        /// </summary>
        /// <remarks>
        /// Purpose: The Song Library grid (server-side paging, search, sort, the category filter).
        /// Request Flow: Client API GET -> SongController.GetSongs() -> ISongService.GetSongsAsync() -> Database.
        /// Validation Details: SongQueryDTOValidator runs before the action; FeatureAccessFilter checks the right on the feature.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls ISongService.GetSongsAsync().
        /// Response Details: Standard ResultArgs holding a PagedResult of SongListResult with status 200, or 400, 401, 403, 500.
        /// </remarks>
        /// <param name="query">The paging, search, sort values and the category.</param>
        /// <returns>The page and the total count.</returns>
        /// <response code="200">The page.</response>
        /// <response code="400">The query values are invalid.</response>
        /// <response code="403">No right on the feature.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpGet]
        [ActionName(ApiActionName.Parish.GetSongs)]
        [SwaggerOperation(Summary = ParishSwaggerOperationDocs.Song.GetSongsSummary, Description = ParishSwaggerOperationDocs.Song.GetSongsDescription)]
        public async Task<IActionResult> GetSongs([FromQuery] SongQueryDTO query)
        {
            return ApiResultArgs(await service.GetSongsAsync(query), APIHttpType.HttpGet);
        }

        /// <summary>
        /// Returns one song.
        /// </summary>
        /// <remarks>
        /// Purpose: The edit form.
        /// Request Flow: Client API GET -> SongController.GetSong() -> ISongService.GetSongAsync() -> Database.
        /// Validation Details: FeatureAccessFilter checks the right on the feature.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls ISongService.GetSongAsync().
        /// Response Details: Standard ResultArgs holding SongResult with status 200, or 401, 403, 404, 500.
        /// </remarks>
        /// <param name="id">The song identifier.</param>
        /// <returns>The song.</returns>
        /// <response code="200">The song.</response>
        /// <response code="403">No right on the feature.</response>
        /// <response code="404">No such song in the parish.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpGet]
        [ActionName(ApiActionName.Parish.GetSong)]
        [SwaggerOperation(Summary = ParishSwaggerOperationDocs.Song.GetSongSummary, Description = ParishSwaggerOperationDocs.Song.GetSongDescription)]
        public async Task<IActionResult> GetSong([FromQuery] int id)
        {
            return ApiResultArgs(await service.GetSongAsync(id), APIHttpType.HttpGet);
        }

        /// <summary>
        /// Returns the song categories of the parish.
        /// </summary>
        /// <remarks>
        /// Purpose: The Category select of the form and the filter of the grid.
        /// Request Flow: Client API GET -> SongController.GetSongOptions() -> ISongService.GetOptionsAsync() -> Database.
        /// Validation Details: FeatureAccessFilter checks the right on the feature.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls ISongService.GetOptionsAsync().
        /// Response Details: Standard ResultArgs holding the categories with status 200, or 401, 403, 500.
        /// </remarks>
        /// <returns>The categories.</returns>
        /// <response code="200">The categories.</response>
        /// <response code="403">No right on the feature.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpGet]
        [ActionName(ApiActionName.Parish.GetSongOptions)]
        [SwaggerOperation(Summary = ParishSwaggerOperationDocs.Song.GetSongOptionsSummary, Description = ParishSwaggerOperationDocs.Song.GetSongOptionsDescription)]
        public async Task<IActionResult> GetSongOptions()
        {
            return ApiResultArgs(await service.GetOptionsAsync(), APIHttpType.HttpGet);
        }

        #endregion GET Methods

        #region POST Methods

        /// <summary>
        /// Adds a song.
        /// </summary>
        /// <remarks>
        /// Purpose: Save the add form.
        /// Request Flow: Client API POST -> SongController.SaveSong() -> ISongService.AddSongAsync() -> Database.
        /// Validation Details: SongDTOValidator runs before the action; FeatureAccessFilter checks Read/Write on the feature.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls ISongService.AddSongAsync().
        /// Response Details: Standard ResultArgs holding the new id with status 201, or 400, 401, 403, 404, 409, 422, 500.
        /// </remarks>
        /// <param name="input">The form.</param>
        /// <returns>The outcome and the new identifier.</returns>
        /// <response code="201">Saved.</response>
        /// <response code="400">The form is invalid.</response>
        /// <response code="403">No Read/Write right on the feature.</response>
        /// <response code="409">The name exists in the parish.</response>
        /// <response code="422">The category is not of the parish.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpPost]
        [ActionName(ApiActionName.Parish.SaveSong)]
        [SwaggerOperation(Summary = ParishSwaggerOperationDocs.Song.SaveSongSummary, Description = ParishSwaggerOperationDocs.Song.SaveSongDescription)]
        public async Task<IActionResult> SaveSong([FromBody] SongDTO input)
        {
            return ApiResultArgs(await service.AddSongAsync(input), APIHttpType.HttpPost);
        }

        /// <summary>
        /// Adds a song category.
        /// </summary>
        /// <remarks>
        /// Purpose: The inline "add category" of the song form.
        /// Request Flow: Client API POST -> SongController.SaveSongCategory() -> ISongService.AddCategoryAsync() -> Database.
        /// Validation Details: SongCategoryDTOValidator runs before the action; FeatureAccessFilter checks Read/Write on the feature.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls ISongService.AddCategoryAsync().
        /// Response Details: Standard ResultArgs holding the new category id with status 201, or 400, 401, 403, 409, 500.
        /// </remarks>
        /// <param name="input">The category name.</param>
        /// <returns>The outcome and the new category identifier.</returns>
        /// <response code="201">Saved.</response>
        /// <response code="400">The name is missing or too long.</response>
        /// <response code="403">No Read/Write right on the feature.</response>
        /// <response code="409">The category exists in the parish.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpPost]
        [ActionName(ApiActionName.Parish.SaveSongCategory)]
        [SwaggerOperation(Summary = ParishSwaggerOperationDocs.Song.SaveSongCategorySummary, Description = ParishSwaggerOperationDocs.Song.SaveSongCategoryDescription)]
        public async Task<IActionResult> SaveSongCategory([FromBody] SongCategoryDTO input)
        {
            return ApiResultArgs(await service.AddCategoryAsync(input), APIHttpType.HttpPost);
        }

        #endregion POST Methods

        #region PUT Methods

        /// <summary>
        /// Updates a song.
        /// </summary>
        /// <remarks>
        /// Purpose: Save the edit form.
        /// Request Flow: Client API PUT -> SongController.UpdateSong() -> ISongService.UpdateSongAsync() -> Database.
        /// Validation Details: SongUpdateDTOValidator runs before the action; FeatureAccessFilter checks Read/Write on the feature.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls ISongService.UpdateSongAsync().
        /// Response Details: Standard ResultArgs with status 200, or 400, 401, 403, 404, 409, 422, 500.
        /// </remarks>
        /// <param name="input">The form with the identifier.</param>
        /// <returns>The outcome.</returns>
        /// <response code="200">Updated.</response>
        /// <response code="400">The form is invalid.</response>
        /// <response code="403">No Read/Write right on the feature.</response>
        /// <response code="404">No such song in the parish.</response>
        /// <response code="409">The name exists in the parish.</response>
        /// <response code="422">The category is not of the parish.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpPut]
        [ActionName(ApiActionName.Parish.UpdateSong)]
        [SwaggerOperation(Summary = ParishSwaggerOperationDocs.Song.UpdateSongSummary, Description = ParishSwaggerOperationDocs.Song.UpdateSongDescription)]
        public async Task<IActionResult> UpdateSong([FromBody] SongUpdateDTO input)
        {
            return ApiResultArgs(await service.UpdateSongAsync(input), APIHttpType.HttpPut);
        }

        #endregion PUT Methods

        #region DELETE Methods

        /// <summary>
        /// Deletes a song.
        /// </summary>
        /// <remarks>
        /// Purpose: The delete action of the grid.
        /// Request Flow: Client API DELETE -> SongController.DeleteSong() -> ISongService.DeleteSongAsync() -> Database.
        /// Validation Details: FeatureAccessFilter checks Read/Write on the feature.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls ISongService.DeleteSongAsync().
        /// Response Details: Standard ResultArgs with status 200, or 401, 403, 404, 409, 500.
        /// </remarks>
        /// <param name="id">The song identifier.</param>
        /// <returns>The outcome.</returns>
        /// <response code="200">Deleted.</response>
        /// <response code="403">No Read/Write right on the feature.</response>
        /// <response code="404">No such song in the parish.</response>
        /// <response code="409">A worship schedule uses the song.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpDelete]
        [ActionName(ApiActionName.Parish.DeleteSong)]
        [SwaggerOperation(Summary = ParishSwaggerOperationDocs.Song.DeleteSongSummary, Description = ParishSwaggerOperationDocs.Song.DeleteSongDescription)]
        public async Task<IActionResult> DeleteSong([FromQuery] int id)
        {
            return ApiResultArgs(await service.DeleteSongAsync(id), APIHttpType.HttpDelete);
        }

        #endregion DELETE Methods
    }
}
