namespace CatholicConnect.Parish.API.Controllers.CommunityDirectory
{
    /// <summary>
    /// API controller of the read-only Community Directory of the signed-in user's parish (menu Community Directory under Parish, feature 311).
    /// Every action needs a signed-in user with the right on the Community Directory feature (Read Only or Read/Write); there is no write action.
    /// Service Responsibility:
    /// - ICommunityDirectoryService returns ResultArgs; the parish is the token's (UserContextData.ParishId), never the request's.
    /// </summary>
    [Authorize]
    [FeatureAccess(ParishFeature.CommunityDirectory)]
    [ApiExplorerSettings(GroupName = SwaggerModuleDoc.Parish)]
    [SwaggerTag(ParishSwaggerOperationDocs.CommunityDirectory.ControllerDescription)]
    public class CommunityDirectoryController(ICommunityDirectoryService service): BaseController
    {
        #region GET Methods

        /// <summary>
        /// Returns the counts of the directory of the signed-in user's parish.
        /// </summary>
        /// <remarks>
        /// Purpose: Fill the count tiles of the Community Directory page.
        /// Request Flow: Client API GET -> CommunityDirectoryController.GetCommunityDirectorySummary() -> ICommunityDirectoryService.GetSummaryAsync() -> Database.
        /// Validation Details: FeatureAccessFilter checks the right on the feature.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls ICommunityDirectoryService.GetSummaryAsync().
        /// Response Details: Standard ResultArgs holding a CommunityDirectorySummaryResult with status 200, or 401, 403, 500.
        /// </remarks>
        /// <returns>The counts.</returns>
        /// <response code="200">The counts.</response>
        /// <response code="403">No right on the feature.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpGet]
        [ActionName(ApiActionName.Parish.GetCommunityDirectorySummary)]
        [SwaggerOperation(Summary = ParishSwaggerOperationDocs.CommunityDirectory.GetCommunityDirectorySummarySummary, Description = ParishSwaggerOperationDocs.CommunityDirectory.GetCommunityDirectorySummaryDescription)]
        public async Task<IActionResult> GetCommunityDirectorySummary()
        {
            return ApiResultArgs(await service.GetSummaryAsync(), APIHttpType.HttpGet);
        }

        /// <summary>
        /// Returns one page of the families of the signed-in user's parish.
        /// </summary>
        /// <remarks>
        /// Purpose: Fill the Families list of the Community Directory page (name order by default; search anywhere in the code, name, head, phone, e-mail or city).
        /// Request Flow: Client API GET -> CommunityDirectoryController.GetCommunityDirectoryFamilies() -> ICommunityDirectoryService.GetFamilyListAsync() -> Database.
        /// Validation Details: CommunityDirectoryQueryDTOValidator runs before the action; FeatureAccessFilter checks the right on the feature.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls ICommunityDirectoryService.GetFamilyListAsync().
        /// Response Details: Standard ResultArgs holding a PagedResult of CommunityDirectoryFamilyResult with status 200, or 400, 401, 403, 500.
        /// </remarks>
        /// <param name="query">The paging, search and sort values.</param>
        /// <returns>The page and the total count.</returns>
        /// <response code="200">The page.</response>
        /// <response code="400">The query values are invalid.</response>
        /// <response code="403">No right on the feature.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpGet]
        [ActionName(ApiActionName.Parish.GetCommunityDirectoryFamilies)]
        [SwaggerOperation(Summary = ParishSwaggerOperationDocs.CommunityDirectory.GetCommunityDirectoryFamiliesSummary, Description = ParishSwaggerOperationDocs.CommunityDirectory.GetCommunityDirectoryFamiliesDescription)]
        public async Task<IActionResult> GetCommunityDirectoryFamilies([FromQuery] CommunityDirectoryFamilyQueryDTO query)
        {
            return ApiResultArgs(await service.GetFamilyListAsync(query), APIHttpType.HttpGet);
        }

        /// <summary>
        /// Returns one page of the staff of the signed-in user's parish who are not archived.
        /// </summary>
        /// <remarks>
        /// Purpose: Fill the Staff list of the Community Directory page (name order by default; search anywhere in the code, name, role or e-mail).
        /// Request Flow: Client API GET -> CommunityDirectoryController.GetCommunityDirectoryStaff() -> ICommunityDirectoryService.GetStaffListAsync() -> Database.
        /// Validation Details: CommunityDirectoryQueryDTOValidator runs before the action; FeatureAccessFilter checks the right on the feature.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls ICommunityDirectoryService.GetStaffListAsync().
        /// Response Details: Standard ResultArgs holding a PagedResult of CommunityDirectoryStaffResult with status 200, or 400, 401, 403, 500.
        /// </remarks>
        /// <param name="query">The paging, search and sort values.</param>
        /// <returns>The page and the total count.</returns>
        /// <response code="200">The page.</response>
        /// <response code="400">The query values are invalid.</response>
        /// <response code="403">No right on the feature.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpGet]
        [ActionName(ApiActionName.Parish.GetCommunityDirectoryStaff)]
        [SwaggerOperation(Summary = ParishSwaggerOperationDocs.CommunityDirectory.GetCommunityDirectoryStaffSummary, Description = ParishSwaggerOperationDocs.CommunityDirectory.GetCommunityDirectoryStaffDescription)]
        public async Task<IActionResult> GetCommunityDirectoryStaff([FromQuery] CommunityDirectoryQueryDTO query)
        {
            return ApiResultArgs(await service.GetStaffListAsync(query), APIHttpType.HttpGet);
        }

        /// <summary>
        /// Returns one page of the associations, councils or communities of the signed-in user's parish.
        /// </summary>
        /// <remarks>
        /// Purpose: Fill the Associations, Councils and Communities lists of the Community Directory page (name order by default; search anywhere in the name or description).
        /// Request Flow: Client API GET -> CommunityDirectoryController.GetCommunityDirectoryMinistries() -> ICommunityDirectoryService.GetMinistryListAsync() -> Database.
        /// Validation Details: CommunityDirectoryMinistryQueryDTOValidator runs before the action; FeatureAccessFilter checks the right on the feature.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls ICommunityDirectoryService.GetMinistryListAsync().
        /// Response Details: Standard ResultArgs holding a PagedResult of CommunityDirectoryMinistryResult with status 200, or 400, 401, 403, 500.
        /// </remarks>
        /// <param name="query">The ministry kind, paging, search and sort values.</param>
        /// <returns>The page and the total count.</returns>
        /// <response code="200">The page.</response>
        /// <response code="400">The query values are invalid.</response>
        /// <response code="403">No right on the feature.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpGet]
        [ActionName(ApiActionName.Parish.GetCommunityDirectoryMinistries)]
        [SwaggerOperation(Summary = ParishSwaggerOperationDocs.CommunityDirectory.GetCommunityDirectoryMinistriesSummary, Description = ParishSwaggerOperationDocs.CommunityDirectory.GetCommunityDirectoryMinistriesDescription)]
        public async Task<IActionResult> GetCommunityDirectoryMinistries([FromQuery] CommunityDirectoryMinistryQueryDTO query)
        {
            return ApiResultArgs(await service.GetMinistryListAsync(query), APIHttpType.HttpGet);
        }

        /// <summary>
        /// Returns the Parish tab: the parish, its clergy and its recurring Mass times.
        /// </summary>
        /// <remarks>
        /// Purpose: Fill the Parish tab of the Community Directory page.
        /// Request Flow: Client API GET -> CommunityDirectoryController.GetCommunityDirectoryParish() -> ICommunityDirectoryService.GetParishAsync() -> Database.
        /// Validation Details: FeatureAccessFilter checks the right on the feature.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls ICommunityDirectoryService.GetParishAsync().
        /// Response Details: Standard ResultArgs with status 200, or 401, 403, 500.
        /// </remarks>
        /// <returns>The data.</returns>
        /// <response code="200">The data.</response>
        /// <response code="403">No right on the feature.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpGet]
        [ActionName(ApiActionName.Parish.GetCommunityDirectoryParish)]
        [SwaggerOperation(Summary = ParishSwaggerOperationDocs.CommunityDirectory.GetCommunityDirectoryParishSummary, Description = ParishSwaggerOperationDocs.CommunityDirectory.GetCommunityDirectoryParishDescription)]
        public async Task<IActionResult> GetCommunityDirectoryParish()
        {
            return ApiResultArgs(await service.GetParishAsync(), APIHttpType.HttpGet);
        }

        /// <summary>
        /// Returns the active councils of the parish with their active members.
        /// </summary>
        /// <remarks>
        /// Purpose: Fill the Parish Council tab.
        /// Request Flow: Client API GET -> CommunityDirectoryController.GetCommunityDirectoryCouncils() -> ICommunityDirectoryService.GetCouncilsAsync() -> Database.
        /// Validation Details: FeatureAccessFilter checks the right on the feature.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls ICommunityDirectoryService.GetCouncilsAsync().
        /// Response Details: Standard ResultArgs with status 200, or 401, 403, 500.
        /// </remarks>
        /// <returns>The data.</returns>
        /// <response code="200">The data.</response>
        /// <response code="403">No right on the feature.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpGet]
        [ActionName(ApiActionName.Parish.GetCommunityDirectoryCouncils)]
        [SwaggerOperation(Summary = ParishSwaggerOperationDocs.CommunityDirectory.GetCommunityDirectoryCouncilsSummary, Description = ParishSwaggerOperationDocs.CommunityDirectory.GetCommunityDirectoryCouncilsDescription)]
        public async Task<IActionResult> GetCommunityDirectoryCouncils()
        {
            return ApiResultArgs(await service.GetCouncilsAsync(), APIHttpType.HttpGet);
        }

        /// <summary>
        /// Returns the next and the last council meetings of the parish.
        /// </summary>
        /// <remarks>
        /// Purpose: Fill the Meetings card of the Parish Council tab.
        /// Request Flow: Client API GET -> CommunityDirectoryController.GetCommunityDirectoryMeetings() -> ICommunityDirectoryService.GetMeetingsAsync() -> Database.
        /// Validation Details: FeatureAccessFilter checks the right on the feature.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls ICommunityDirectoryService.GetMeetingsAsync().
        /// Response Details: Standard ResultArgs with status 200, or 401, 403, 500.
        /// </remarks>
        /// <returns>The data.</returns>
        /// <response code="200">The data.</response>
        /// <response code="403">No right on the feature.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpGet]
        [ActionName(ApiActionName.Parish.GetCommunityDirectoryMeetings)]
        [SwaggerOperation(Summary = ParishSwaggerOperationDocs.CommunityDirectory.GetCommunityDirectoryMeetingsSummary, Description = ParishSwaggerOperationDocs.CommunityDirectory.GetCommunityDirectoryMeetingsDescription)]
        public async Task<IActionResult> GetCommunityDirectoryMeetings()
        {
            return ApiResultArgs(await service.GetMeetingsAsync(), APIHttpType.HttpGet);
        }

        /// <summary>
        /// Returns the active schools of the parish with their active staff.
        /// </summary>
        /// <remarks>
        /// Purpose: Fill the School tab.
        /// Request Flow: Client API GET -> CommunityDirectoryController.GetCommunityDirectorySchools() -> ICommunityDirectoryService.GetSchoolsAsync() -> Database.
        /// Validation Details: FeatureAccessFilter checks the right on the feature.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls ICommunityDirectoryService.GetSchoolsAsync().
        /// Response Details: Standard ResultArgs with status 200, or 401, 403, 500.
        /// </remarks>
        /// <returns>The data.</returns>
        /// <response code="200">The data.</response>
        /// <response code="403">No right on the feature.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpGet]
        [ActionName(ApiActionName.Parish.GetCommunityDirectorySchools)]
        [SwaggerOperation(Summary = ParishSwaggerOperationDocs.CommunityDirectory.GetCommunityDirectorySchoolsSummary, Description = ParishSwaggerOperationDocs.CommunityDirectory.GetCommunityDirectorySchoolsDescription)]
        public async Task<IActionResult> GetCommunityDirectorySchools()
        {
            return ApiResultArgs(await service.GetSchoolsAsync(), APIHttpType.HttpGet);
        }

        /// <summary>
        /// Searches the families, staff, associations, councils and communities of the parish by name.
        /// </summary>
        /// <remarks>
        /// Purpose: Fill the results of the search box of the Community Directory page.
        /// Request Flow: Client API GET -> CommunityDirectoryController.SearchCommunityDirectory() -> ICommunityDirectoryService.SearchAsync() -> Database.
        /// Validation Details: CommunityDirectoryQueryDTOValidator runs before the action; FeatureAccessFilter checks the right on the feature.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls ICommunityDirectoryService.SearchAsync().
        /// Response Details: Standard ResultArgs with status 200, or 400, 401, 403, 500.
        /// </remarks>
        /// <param name="query">The search text and the paging.</param>
        /// <returns>The data.</returns>
        /// <response code="200">The data.</response>
        /// <response code="400">The query values are invalid.</response>
        /// <response code="403">No right on the feature.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpGet]
        [ActionName(ApiActionName.Parish.SearchCommunityDirectory)]
        [SwaggerOperation(Summary = ParishSwaggerOperationDocs.CommunityDirectory.SearchCommunityDirectorySummary, Description = ParishSwaggerOperationDocs.CommunityDirectory.SearchCommunityDirectoryDescription)]
        public async Task<IActionResult> SearchCommunityDirectory([FromQuery] CommunityDirectoryQueryDTO query)
        {
            return ApiResultArgs(await service.SearchAsync(query), APIHttpType.HttpGet);
        }

        /// <summary>
        /// Returns the first letters of the family names of the parish.
        /// </summary>
        /// <remarks>
        /// Purpose: Enable the A to Z buttons of the Members tab.
        /// Request Flow: Client API GET -> CommunityDirectoryController.GetCommunityDirectoryLetters() -> ICommunityDirectoryService.GetLettersAsync() -> Database.
        /// Validation Details: FeatureAccessFilter checks the right on the feature.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls ICommunityDirectoryService.GetLettersAsync().
        /// Response Details: Standard ResultArgs with status 200, or 401, 403, 500.
        /// </remarks>
        /// <returns>The data.</returns>
        /// <response code="200">The data.</response>
        /// <response code="403">No right on the feature.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpGet]
        [ActionName(ApiActionName.Parish.GetCommunityDirectoryLetters)]
        [SwaggerOperation(Summary = ParishSwaggerOperationDocs.CommunityDirectory.GetCommunityDirectoryLettersSummary, Description = ParishSwaggerOperationDocs.CommunityDirectory.GetCommunityDirectoryLettersDescription)]
        public async Task<IActionResult> GetCommunityDirectoryLetters()
        {
            return ApiResultArgs(await service.GetLettersAsync(), APIHttpType.HttpGet);
        }

        #endregion GET Methods
    }
}
