namespace CatholicConnect.Parish.API.Controllers.Prayer
{
    /// <summary>
    /// API controller for the prayer journal of the Parish microservice (Today tab of the Prayer page, feature 131). Every signed-in parish user with the right reads, adds and
    /// deletes the caller's own entries; the parish and the user are the token's.
    /// Service Responsibility:
    /// - IJournalService applies the business rules and returns ResultArgs.
    /// </summary>
    /// <param name="service">The journal service.</param>
    [Authorize]
    [FeatureAccess(ParishFeature.PrayerWall)]
    [ApiExplorerSettings(GroupName = SwaggerModuleDoc.Parish)]
    [SwaggerTag(ParishSwaggerOperationDocs.Journal.ControllerDescription)]
    public class JournalController(IJournalService service): BaseController
    {
        #region GET Methods

        /// <summary>
        /// Returns one page of the caller's journal entries.
        /// </summary>
        /// <remarks>
        /// Purpose: The entries list of the prayer journal.
        /// Request Flow: Client API GET -> JournalController.GetJournalEntries() -> IJournalService.GetEntriesAsync() -> Database.
        /// Validation Details: JournalQueryDTOValidator runs before the action; FeatureAccessFilter checks the right on Prayer Wall.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls IJournalService.GetEntriesAsync().
        /// Response Details: Standard ResultArgs holding a PagedResult of JournalEntryResult with status 200, or 400, 401, 403, 500.
        /// </remarks>
        /// <param name="query">The paging.</param>
        /// <returns>The page and the total count.</returns>
        /// <response code="200">The page.</response>
        /// <response code="400">The query values are invalid.</response>
        /// <response code="403">No right on Prayer Wall.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpGet]
        [ActionName(ApiActionName.Parish.GetJournalEntries)]
        [SwaggerOperation(Summary = ParishSwaggerOperationDocs.Journal.GetJournalEntriesSummary, Description = ParishSwaggerOperationDocs.Journal.GetJournalEntriesDescription)]
        public async Task<IActionResult> GetJournalEntries([FromQuery] JournalQueryDTO query)
        {
            return ApiResultArgs(await service.GetEntriesAsync(query), APIHttpType.HttpGet);
        }

        #endregion GET Methods

        #region POST Methods

        /// <summary>
        /// Saves an entry in the caller's journal.
        /// </summary>
        /// <remarks>
        /// Purpose: The Save Entry button of the prayer journal.
        /// Request Flow: Client API POST -> JournalController.SaveJournalEntry() -> IJournalService.AddAsync() -> Database.
        /// Validation Details: JournalEntryDTOValidator runs before the action; FeatureAccessFilter checks the right on Prayer Wall.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls IJournalService.AddAsync().
        /// Response Details: Standard ResultArgs with status 201 and the new identifier, or 400, 401, 403, 500.
        /// </remarks>
        /// <param name="input">The entry.</param>
        /// <returns>The outcome.</returns>
        /// <response code="201">Saved.</response>
        /// <response code="400">The entry is empty or too long.</response>
        /// <response code="403">No right on Prayer Wall.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpPost]
        [ActionName(ApiActionName.Parish.SaveJournalEntry)]
        [SwaggerOperation(Summary = ParishSwaggerOperationDocs.Journal.SaveJournalEntrySummary, Description = ParishSwaggerOperationDocs.Journal.SaveJournalEntryDescription)]
        public async Task<IActionResult> SaveJournalEntry([FromBody] JournalEntryDTO input)
        {
            return ApiResultArgs(await service.AddAsync(input), APIHttpType.HttpPost);
        }

        #endregion POST Methods

        #region DELETE Methods

        /// <summary>
        /// Deletes an entry of the caller's journal.
        /// </summary>
        /// <remarks>
        /// Purpose: The delete action of a journal entry.
        /// Request Flow: Client API DELETE -> JournalController.DeleteJournalEntry() -> IJournalService.DeleteAsync() -> Database.
        /// Validation Details: FeatureAccessFilter checks the right on Prayer Wall; the service refuses an identifier below 1.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls IJournalService.DeleteAsync().
        /// Response Details: Standard ResultArgs with status 200, or 401, 403, 404, 500.
        /// </remarks>
        /// <param name="id">The entry identifier.</param>
        /// <returns>The outcome.</returns>
        /// <response code="200">Deleted.</response>
        /// <response code="403">No right on Prayer Wall.</response>
        /// <response code="404">The entry was not found.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpDelete]
        [ActionName(ApiActionName.Parish.DeleteJournalEntry)]
        [SwaggerOperation(Summary = ParishSwaggerOperationDocs.Journal.DeleteJournalEntrySummary, Description = ParishSwaggerOperationDocs.Journal.DeleteJournalEntryDescription)]
        public async Task<IActionResult> DeleteJournalEntry([FromQuery] int id)
        {
            return ApiResultArgs(await service.DeleteAsync(id), APIHttpType.HttpDelete);
        }

        #endregion DELETE Methods
    }
}
