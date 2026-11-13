namespace CatholicConnect.Parish.API.Controllers.DailyReading
{
    /// <summary>
    /// API controller for the daily readings of the Parish microservice (menu "Daily Reading", feature 63): the parish's own readings, independent of the
    /// liturgy calendar. Every action needs a signed-in user with the right on the feature: Read Only may read, Read/Write may also change (the legacy controller
    /// was anonymous).
    /// Service Responsibility:
    /// - IDailyReadingService applies the business rules and returns ResultArgs; the parish and the user are the token's.
    /// </summary>
    [Authorize]
    [FeatureAccess(ParishFeature.DailyReadings)]
    [ApiExplorerSettings(GroupName = SwaggerModuleDoc.Parish)]
    [SwaggerTag(ParishSwaggerOperationDocs.DailyReading.ControllerDescription)]
    public class DailyReadingController(IDailyReadingService service): BaseController
    {
        #region GET Methods

        /// <summary>
        /// Returns one page of the daily readings.
        /// </summary>
        /// <remarks>
        /// Purpose: The Daily Reading grid (server-side paging, search, sort).
        /// Request Flow: Client API GET -> DailyReadingController.GetDailyReadings() -> IDailyReadingService.GetReadingsAsync() -> Database.
        /// Validation Details: DailyReadingQueryDTOValidator runs before the action; FeatureAccessFilter checks the right on the feature.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls IDailyReadingService.GetReadingsAsync().
        /// Response Details: Standard ResultArgs holding a PagedResult of DailyReadingListResult with status 200, or 400, 401, 403, 500.
        /// </remarks>
        /// <param name="query">The paging, search and sort values.</param>
        /// <returns>The page and the total count.</returns>
        /// <response code="200">The page.</response>
        /// <response code="400">The query values are invalid.</response>
        /// <response code="403">No right on the feature.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpGet]
        [ActionName(ApiActionName.Parish.GetDailyReadings)]
        [SwaggerOperation(Summary = ParishSwaggerOperationDocs.DailyReading.GetDailyReadingsSummary, Description = ParishSwaggerOperationDocs.DailyReading.GetDailyReadingsDescription)]
        public async Task<IActionResult> GetDailyReadings([FromQuery] DailyReadingQueryDTO query)
        {
            return ApiResultArgs(await service.GetReadingsAsync(query), APIHttpType.HttpGet);
        }

        /// <summary>
        /// Returns one daily reading.
        /// </summary>
        /// <remarks>
        /// Purpose: The edit form.
        /// Request Flow: Client API GET -> DailyReadingController.GetDailyReading() -> IDailyReadingService.GetReadingAsync() -> Database.
        /// Validation Details: FeatureAccessFilter checks the right on the feature.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls IDailyReadingService.GetReadingAsync().
        /// Response Details: Standard ResultArgs holding DailyReadingResult with status 200, or 401, 403, 404, 500.
        /// </remarks>
        /// <param name="id">The reading identifier.</param>
        /// <returns>The reading.</returns>
        /// <response code="200">The reading.</response>
        /// <response code="403">No right on the feature.</response>
        /// <response code="404">No such reading in the parish.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpGet]
        [ActionName(ApiActionName.Parish.GetDailyReading)]
        [SwaggerOperation(Summary = ParishSwaggerOperationDocs.DailyReading.GetDailyReadingSummary, Description = ParishSwaggerOperationDocs.DailyReading.GetDailyReadingDescription)]
        public async Task<IActionResult> GetDailyReading([FromQuery] int id)
        {
            return ApiResultArgs(await service.GetReadingAsync(id), APIHttpType.HttpGet);
        }

        #endregion GET Methods

        #region POST Methods

        /// <summary>
        /// Adds a daily reading.
        /// </summary>
        /// <remarks>
        /// Purpose: Save the add form.
        /// Request Flow: Client API POST -> DailyReadingController.SaveDailyReading() -> IDailyReadingService.AddReadingAsync() -> Database.
        /// Validation Details: DailyReadingDTOValidator runs before the action; FeatureAccessFilter checks Read/Write on the feature.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls IDailyReadingService.AddReadingAsync().
        /// Response Details: Standard ResultArgs holding the new id with status 201, or 400, 401, 403, 404, 409, 500.
        /// </remarks>
        /// <param name="input">The form.</param>
        /// <returns>The outcome and the new identifier.</returns>
        /// <response code="201">Saved.</response>
        /// <response code="400">The form is invalid.</response>
        /// <response code="403">No Read/Write right on the feature.</response>
        /// <response code="409">The title exists in the parish.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpPost]
        [ActionName(ApiActionName.Parish.SaveDailyReading)]
        [SwaggerOperation(Summary = ParishSwaggerOperationDocs.DailyReading.SaveDailyReadingSummary, Description = ParishSwaggerOperationDocs.DailyReading.SaveDailyReadingDescription)]
        public async Task<IActionResult> SaveDailyReading([FromBody] DailyReadingDTO input)
        {
            return ApiResultArgs(await service.AddReadingAsync(input), APIHttpType.HttpPost);
        }

        #endregion POST Methods

        #region PUT Methods

        /// <summary>
        /// Updates a daily reading.
        /// </summary>
        /// <remarks>
        /// Purpose: Save the edit form.
        /// Request Flow: Client API PUT -> DailyReadingController.UpdateDailyReading() -> IDailyReadingService.UpdateReadingAsync() -> Database.
        /// Validation Details: DailyReadingUpdateDTOValidator runs before the action; FeatureAccessFilter checks Read/Write on the feature.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls IDailyReadingService.UpdateReadingAsync().
        /// Response Details: Standard ResultArgs with status 200, or 400, 401, 403, 404, 409, 500.
        /// </remarks>
        /// <param name="input">The form with the identifier.</param>
        /// <returns>The outcome.</returns>
        /// <response code="200">Updated.</response>
        /// <response code="400">The form is invalid.</response>
        /// <response code="403">No Read/Write right on the feature.</response>
        /// <response code="404">No such reading in the parish.</response>
        /// <response code="409">The title exists in the parish.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpPut]
        [ActionName(ApiActionName.Parish.UpdateDailyReading)]
        [SwaggerOperation(Summary = ParishSwaggerOperationDocs.DailyReading.UpdateDailyReadingSummary, Description = ParishSwaggerOperationDocs.DailyReading.UpdateDailyReadingDescription)]
        public async Task<IActionResult> UpdateDailyReading([FromBody] DailyReadingUpdateDTO input)
        {
            return ApiResultArgs(await service.UpdateReadingAsync(input), APIHttpType.HttpPut);
        }

        #endregion PUT Methods

        #region DELETE Methods

        /// <summary>
        /// Deletes a daily reading.
        /// </summary>
        /// <remarks>
        /// Purpose: The delete action of the grid.
        /// Request Flow: Client API DELETE -> DailyReadingController.DeleteDailyReading() -> IDailyReadingService.DeleteReadingAsync() -> Database.
        /// Validation Details: FeatureAccessFilter checks Read/Write on the feature.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls IDailyReadingService.DeleteReadingAsync().
        /// Response Details: Standard ResultArgs with status 200, or 401, 403, 404, 500.
        /// </remarks>
        /// <param name="id">The reading identifier.</param>
        /// <returns>The outcome.</returns>
        /// <response code="200">Deleted.</response>
        /// <response code="403">No Read/Write right on the feature.</response>
        /// <response code="404">No such reading in the parish.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpDelete]
        [ActionName(ApiActionName.Parish.DeleteDailyReading)]
        [SwaggerOperation(Summary = ParishSwaggerOperationDocs.DailyReading.DeleteDailyReadingSummary, Description = ParishSwaggerOperationDocs.DailyReading.DeleteDailyReadingDescription)]
        public async Task<IActionResult> DeleteDailyReading([FromQuery] int id)
        {
            return ApiResultArgs(await service.DeleteReadingAsync(id), APIHttpType.HttpDelete);
        }

        #endregion DELETE Methods
    }
}
