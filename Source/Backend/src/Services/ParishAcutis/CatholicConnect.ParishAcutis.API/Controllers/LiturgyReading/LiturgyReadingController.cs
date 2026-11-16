namespace CatholicConnect.ParishAcutis.API.Controllers.LiturgyReading
{
    /// <summary>
    /// API controller for the Liturgy Calendar of the ParishAcutis microservice (menu feature "Liturgy Calendar"): the daily readings shown in a calendar and a grid.
    /// Every action needs a signed-in user with the right on the feature: Read Only may read, Read/Write may also change.
    /// Service Responsibility:
    /// - ILiturgyReadingService applies the business rules and returns ResultArgs; the creator and updater are the signed-in user, never a value of the request.
    /// </summary>
    [Authorize]
    [FeatureAccess(ParishAcutisFeature.LiturgyCalendar)]
    [ApiExplorerSettings(GroupName = SwaggerModuleDoc.ParishAcutis)]
    [SwaggerTag(ParishAcutisSwaggerOperationDocs.LiturgyReading.ControllerDescription)]
    public class LiturgyReadingController(ILiturgyReadingService service, ILiturgyReadingImportService importService): BaseController
    {
        #region GET Methods

        /// <summary>
        /// Returns one page of the readings for the grid.
        /// </summary>
        /// <remarks>
        /// Purpose: The reading grid (server-side paging, search by title, sort and date range).
        /// Request Flow: Client API GET -> LiturgyReadingController.GetReadings() -> ILiturgyReadingService.GetReadingListAsync() -> Database.
        /// Validation Details: LiturgyReadingQueryDTOValidator runs before the action; FeatureAccessFilter checks the right on the feature.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls ILiturgyReadingService.GetReadingListAsync().
        /// Response Details: Standard ResultArgs holding a PagedResult of LiturgyReadingListResult with status 200, or 400, 401, 403, 500.
        /// </remarks>
        /// <param name="query">Paging, search, sort and date range values.</param>
        /// <returns>The page and the total count.</returns>
        /// <response code="200">The page.</response>
        /// <response code="400">The query values are invalid.</response>
        /// <response code="403">No right on the feature.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpGet]
        [ActionName(ApiActionName.ParishAcutis.GetReadings)]
        [SwaggerOperation(Summary = ParishAcutisSwaggerOperationDocs.LiturgyReading.GetReadingsSummary, Description = ParishAcutisSwaggerOperationDocs.LiturgyReading.GetReadingsDescription)]
        public async Task<IActionResult> GetReadings([FromQuery] LiturgyReadingQueryDTO query)
        {
            return ApiResultArgs(await service.GetReadingListAsync(query), APIHttpType.HttpGet);
        }

        /// <summary>
        /// Returns the readings of a window of dates for the calendar view.
        /// </summary>
        /// <remarks>
        /// Purpose: Fill the calendar for the visible dates (identifier, date and title only).
        /// Request Flow: Client API GET -> LiturgyReadingController.GetCalendar() -> ILiturgyReadingService.GetCalendarAsync() -> Database.
        /// Validation Details: LiturgyCalendarQueryDTOValidator runs before the action (both dates, in order, at most 62 days); FeatureAccessFilter checks the right on the feature.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls ILiturgyReadingService.GetCalendarAsync().
        /// Response Details: Standard ResultArgs holding a list of LiturgyReadingCalendarResult with status 200, or 400, 401, 403, 500.
        /// </remarks>
        /// <param name="query">The first and the last date of the window.</param>
        /// <returns>The events of the window.</returns>
        /// <response code="200">The events.</response>
        /// <response code="400">The window is invalid.</response>
        /// <response code="403">No right on the feature.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpGet]
        [ActionName(ApiActionName.ParishAcutis.GetCalendar)]
        [SwaggerOperation(Summary = ParishAcutisSwaggerOperationDocs.LiturgyReading.GetCalendarSummary, Description = ParishAcutisSwaggerOperationDocs.LiturgyReading.GetCalendarDescription)]
        public async Task<IActionResult> GetCalendar([FromQuery] LiturgyCalendarQueryDTO query)
        {
            return ApiResultArgs(await service.GetCalendarAsync(query), APIHttpType.HttpGet);
        }

        /// <summary>
        /// Returns one reading with its nine content columns.
        /// </summary>
        /// <remarks>
        /// Purpose: Fill the reading popup and the edit form.
        /// Request Flow: Client API GET -> LiturgyReadingController.GetReading() -> ILiturgyReadingService.GetReadingByIdAsync() -> Database.
        /// Validation Details: FeatureAccessFilter checks the right on the feature.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls ILiturgyReadingService.GetReadingByIdAsync().
        /// Response Details: Standard ResultArgs holding a LiturgyReadingResult with status 200, or 401, 403, 404, 500.
        /// </remarks>
        /// <param name="id">The reading identifier.</param>
        /// <returns>The reading.</returns>
        /// <response code="200">The reading.</response>
        /// <response code="403">No right on the feature.</response>
        /// <response code="404">No such reading.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpGet]
        [ActionName(ApiActionName.ParishAcutis.GetReading)]
        [SwaggerOperation(Summary = ParishAcutisSwaggerOperationDocs.LiturgyReading.GetReadingSummary, Description = ParishAcutisSwaggerOperationDocs.LiturgyReading.GetReadingDescription)]
        public async Task<IActionResult> GetReading([FromQuery] int id)
        {
            return ApiResultArgs(await service.GetReadingByIdAsync(id), APIHttpType.HttpGet);
        }

        /// <summary>
        /// Downloads the Excel template of the reading import.
        /// </summary>
        /// <remarks>
        /// Purpose: The Download Template step of the Import Reading page.
        /// Request Flow: Client API GET -> LiturgyReadingController.GetTemplate() -> ILiturgyReadingImportService.GetImportTemplate().
        /// Validation Details: FeatureAccessFilter checks the right on the feature.
        /// Business Logic: None at the controller level; the service builds the workbook in memory (no file is kept).
        /// Service Interaction: Calls ILiturgyReadingImportService.GetImportTemplate().
        /// Response Details: The .xlsx file (LiturgyReadingTemplate.xlsx) with status 200, or the standard ResultArgs with status 401, 403, 500.
        /// </remarks>
        /// <returns>The template workbook.</returns>
        /// <response code="200">The template file.</response>
        /// <response code="403">No right on the feature.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpGet]
        [ActionName(ApiActionName.ParishAcutis.GetTemplate)]
        [SwaggerOperation(Summary = ParishAcutisSwaggerOperationDocs.LiturgyReading.GetTemplateSummary, Description = ParishAcutisSwaggerOperationDocs.LiturgyReading.GetTemplateDescription)]
        public IActionResult GetTemplate()
        {
            return ApiFileResultArgs(importService.GetImportTemplate(), APIHttpType.HttpGet);
        }

        #endregion GET Methods

        #region POST Methods

        /// <summary>
        /// Adds a reading.
        /// </summary>
        /// <remarks>
        /// Purpose: The Save button of the add form (JSON body).
        /// Request Flow: Client API POST -> LiturgyReadingController.SaveReading() -> ILiturgyReadingService.AddReadingAsync() -> Database.
        /// Validation Details: LiturgyReadingDTOValidator runs before the action; FeatureAccessFilter checks Read/Write on the feature.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls ILiturgyReadingService.AddReadingAsync().
        /// Response Details: Standard ResultArgs holding the new id with status 201, or 400, 401, 403, 409, 500.
        /// </remarks>
        /// <param name="input">The values of the new reading.</param>
        /// <returns>The new identifier.</returns>
        /// <response code="201">Created.</response>
        /// <response code="400">The form is invalid.</response>
        /// <response code="403">No Read/Write right on the feature.</response>
        /// <response code="409">A reading already exists for the date.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpPost]
        [ActionName(ApiActionName.ParishAcutis.SaveReading)]
        [SwaggerOperation(Summary = ParishAcutisSwaggerOperationDocs.LiturgyReading.SaveReadingSummary, Description = ParishAcutisSwaggerOperationDocs.LiturgyReading.SaveReadingDescription)]
        public async Task<IActionResult> SaveReading([FromBody] LiturgyReadingDTO input)
        {
            return ApiResultArgs(await service.AddReadingAsync(input), APIHttpType.HttpPost);
        }

        /// <summary>
        /// Checks an uploaded Excel workbook of readings without saving it.
        /// </summary>
        /// <remarks>
        /// Purpose: The Validate Data step of the Import Reading page (multipart form data, field name file).
        /// Request Flow: Client API POST -> LiturgyReadingController.ImportValidate() -> ILiturgyReadingImportService.ValidateImportAsync() -> Database.
        /// Validation Details: LiturgyReadingImportDTOValidator runs before the action (file present, not empty, at most 2 MB, .xlsx); FeatureAccessFilter checks Read/Write on the feature.
        /// Business Logic: None at the controller level; the service reads the workbook and checks every row.
        /// Service Interaction: Calls ILiturgyReadingImportService.ValidateImportAsync().
        /// Response Details: Standard ResultArgs holding the counts, every row and the errors with status 200 (also when rows have errors), or 400, 401, 403, 422 for a problem with the file, 500.
        /// </remarks>
        /// <param name="input">The uploaded workbook.</param>
        /// <returns>The validation result.</returns>
        /// <response code="200">The file was read; the data holds the counts and the errors.</response>
        /// <response code="400">The upload is invalid.</response>
        /// <response code="403">No Read/Write right on the feature.</response>
        /// <response code="422">The file is not a readable workbook or has the wrong headings or too many rows.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpPost]
        [ActionName(ApiActionName.ParishAcutis.ImportValidate)]
        [SwaggerOperation(Summary = ParishAcutisSwaggerOperationDocs.LiturgyReading.ImportValidateSummary, Description = ParishAcutisSwaggerOperationDocs.LiturgyReading.ImportValidateDescription)]
        public async Task<IActionResult> ImportValidate([FromForm] LiturgyReadingImportDTO input)
        {
            return ApiResultArgs(await importService.ValidateImportAsync(input), APIHttpType.HttpPost);
        }

        /// <summary>
        /// Saves the readings of an uploaded Excel workbook, all or none.
        /// </summary>
        /// <remarks>
        /// Purpose: The Save Data step of the Import Reading page (multipart form data, field name file).
        /// Request Flow: Client API POST -> LiturgyReadingController.ImportCommit() -> ILiturgyReadingImportService.CommitImportAsync() -> Database.
        /// Validation Details: LiturgyReadingImportDTOValidator runs before the action; FeatureAccessFilter checks Read/Write on the feature.
        /// Business Logic: None at the controller level; the service checks the file again and saves it in one transaction.
        /// Service Interaction: Calls ILiturgyReadingImportService.CommitImportAsync().
        /// Response Details: Standard ResultArgs holding the number of readings saved with status 201, or 400, 401, 403, 409 (a date is taken), 422 (the file has errors; the data holds them), 500.
        /// </remarks>
        /// <param name="input">The uploaded workbook.</param>
        /// <returns>The number of readings saved.</returns>
        /// <response code="201">Imported.</response>
        /// <response code="400">The upload is invalid.</response>
        /// <response code="403">No Read/Write right on the feature.</response>
        /// <response code="409">A reading already exists for a date of the file.</response>
        /// <response code="422">The file has errors; nothing was saved.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpPost]
        [ActionName(ApiActionName.ParishAcutis.ImportCommit)]
        [SwaggerOperation(Summary = ParishAcutisSwaggerOperationDocs.LiturgyReading.ImportCommitSummary, Description = ParishAcutisSwaggerOperationDocs.LiturgyReading.ImportCommitDescription)]
        public async Task<IActionResult> ImportCommit([FromForm] LiturgyReadingImportDTO input)
        {
            return ApiResultArgs(await importService.CommitImportAsync(input), APIHttpType.HttpPost);
        }

        #endregion POST Methods

        #region PUT Methods

        /// <summary>
        /// Updates a reading.
        /// </summary>
        /// <remarks>
        /// Purpose: The Save button of the edit form (JSON body).
        /// Request Flow: Client API PUT -> LiturgyReadingController.UpdateReading() -> ILiturgyReadingService.UpdateReadingAsync() -> Database.
        /// Validation Details: LiturgyReadingUpdateDTOValidator runs before the action; FeatureAccessFilter checks Read/Write on the feature.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls ILiturgyReadingService.UpdateReadingAsync().
        /// Response Details: Standard ResultArgs with status 200, or 400, 401, 403, 404, 409, 500.
        /// </remarks>
        /// <param name="input">The identifier and the new values.</param>
        /// <returns>The outcome.</returns>
        /// <response code="200">Updated.</response>
        /// <response code="400">The form is invalid.</response>
        /// <response code="403">No Read/Write right on the feature.</response>
        /// <response code="404">No such reading.</response>
        /// <response code="409">Another reading already has the date.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpPut]
        [ActionName(ApiActionName.ParishAcutis.UpdateReading)]
        [SwaggerOperation(Summary = ParishAcutisSwaggerOperationDocs.LiturgyReading.UpdateReadingSummary, Description = ParishAcutisSwaggerOperationDocs.LiturgyReading.UpdateReadingDescription)]
        public async Task<IActionResult> UpdateReading([FromBody] LiturgyReadingUpdateDTO input)
        {
            return ApiResultArgs(await service.UpdateReadingAsync(input), APIHttpType.HttpPut);
        }

        #endregion PUT Methods

        #region DELETE Methods

        /// <summary>
        /// Deletes a reading.
        /// </summary>
        /// <remarks>
        /// Purpose: The delete action of the grid and the popup.
        /// Request Flow: Client API DELETE -> LiturgyReadingController.DeleteReading() -> ILiturgyReadingService.DeleteReadingAsync() -> Database.
        /// Validation Details: FeatureAccessFilter checks Read/Write on the feature.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls ILiturgyReadingService.DeleteReadingAsync().
        /// Response Details: Standard ResultArgs with status 200, or 401, 403, 404, 500.
        /// </remarks>
        /// <param name="id">The reading identifier.</param>
        /// <returns>The outcome.</returns>
        /// <response code="200">Deleted.</response>
        /// <response code="403">No Read/Write right on the feature.</response>
        /// <response code="404">No such reading.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpDelete]
        [ActionName(ApiActionName.ParishAcutis.DeleteReading)]
        [SwaggerOperation(Summary = ParishAcutisSwaggerOperationDocs.LiturgyReading.DeleteReadingSummary, Description = ParishAcutisSwaggerOperationDocs.LiturgyReading.DeleteReadingDescription)]
        public async Task<IActionResult> DeleteReading([FromQuery] int id)
        {
            return ApiResultArgs(await service.DeleteReadingAsync(id), APIHttpType.HttpDelete);
        }

        #endregion DELETE Methods
    }
}
