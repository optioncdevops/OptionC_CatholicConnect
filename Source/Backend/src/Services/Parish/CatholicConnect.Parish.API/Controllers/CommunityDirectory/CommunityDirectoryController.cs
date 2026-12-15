namespace CatholicConnect.Parish.API.Controllers.CommunityDirectory
{
    /// <summary>
    /// API controller of the Community Directory of the signed-in user's parish (menu Community Directory under Parish, feature 311; members too since script 866).
    /// Every action needs a signed-in user with the right on the Community Directory feature (Read Only or Read/Write); the caller's own household listing
    /// (SaveMyDirectoryListing) needs only Read Only, the "Who to contact for..." writes (script 868) need Read/Write.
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

        /// <summary>
        /// Returns the directory listing choices of the signed-in user's household.
        /// </summary>
        /// <remarks>
        /// Purpose: Fill the My Listing card of the Members tab.
        /// Request Flow: Client API GET -> CommunityDirectoryController.GetMyDirectoryListing() -> ICommunityDirectoryService.GetMyListingAsync() -> Database.
        /// Validation Details: FeatureAccessFilter checks the right on the feature.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls ICommunityDirectoryService.GetMyListingAsync().
        /// Response Details: Standard ResultArgs holding a CommunityDirectoryListingResult, or no data when the user belongs to no family; status 200, or 401, 403, 500.
        /// </remarks>
        /// <returns>The choices.</returns>
        /// <response code="200">The choices, or no data.</response>
        /// <response code="403">No right on the feature.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpGet]
        [ActionName(ApiActionName.Parish.GetMyDirectoryListing)]
        [SwaggerOperation(Summary = ParishSwaggerOperationDocs.CommunityDirectory.GetMyDirectoryListingSummary, Description = ParishSwaggerOperationDocs.CommunityDirectory.GetMyDirectoryListingDescription)]
        public async Task<IActionResult> GetMyDirectoryListing()
        {
            return ApiResultArgs(await service.GetMyListingAsync(), APIHttpType.HttpGet);
        }

        /// <summary>
        /// Returns the "Who to contact for..." list of the signed-in user's parish.
        /// </summary>
        /// <remarks>
        /// Purpose: Fill the "Who To Contact For" card of the Parish tab and the Directory Contacts page.
        /// Request Flow: Client API GET -> CommunityDirectoryController.GetDirectoryContacts() -> ICommunityDirectoryService.GetContactListAsync() -> Database.
        /// Validation Details: FeatureAccessFilter checks the right on the feature (Read Only is enough).
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls ICommunityDirectoryService.GetContactListAsync().
        /// Response Details: Standard ResultArgs holding a list of DirectoryContactListResult; status 200, or 401, 403, 500.
        /// </remarks>
        /// <returns>The topics.</returns>
        /// <response code="200">The topics.</response>
        /// <response code="403">No right on the feature.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpGet]
        [ActionName(ApiActionName.Parish.GetDirectoryContacts)]
        [SwaggerOperation(Summary = ParishSwaggerOperationDocs.CommunityDirectory.GetDirectoryContactsSummary, Description = ParishSwaggerOperationDocs.CommunityDirectory.GetDirectoryContactsDescription)]
        public async Task<IActionResult> GetDirectoryContacts()
        {
            return ApiResultArgs(await service.GetContactListAsync(), APIHttpType.HttpGet);
        }

        /// <summary>
        /// Returns one "Who to contact for..." topic of the signed-in user's parish.
        /// </summary>
        /// <remarks>
        /// Purpose: Fill the edit form of a topic.
        /// Request Flow: Client API GET -> CommunityDirectoryController.GetDirectoryContactById() -> ICommunityDirectoryService.GetContactByIdAsync() -> Database.
        /// Validation Details: DirectoryContactKeyDTOValidator runs before the action; FeatureAccessFilter checks the right on the feature.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls ICommunityDirectoryService.GetContactByIdAsync().
        /// Response Details: Standard ResultArgs holding a DirectoryContactResult; status 200, or 400, 401, 403, 404, 500.
        /// </remarks>
        /// <param name="key">The identifier of the topic.</param>
        /// <returns>The topic.</returns>
        /// <response code="200">The topic.</response>
        /// <response code="400">The id is invalid.</response>
        /// <response code="403">No right on the feature.</response>
        /// <response code="404">No topic of the parish has this id.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpGet]
        [ActionName(ApiActionName.Parish.GetDirectoryContactById)]
        [SwaggerOperation(Summary = ParishSwaggerOperationDocs.CommunityDirectory.GetDirectoryContactByIdSummary, Description = ParishSwaggerOperationDocs.CommunityDirectory.GetDirectoryContactByIdDescription)]
        public async Task<IActionResult> GetDirectoryContactById([FromQuery] DirectoryContactKeyDTO key)
        {
            return ApiResultArgs(await service.GetContactByIdAsync(key), APIHttpType.HttpGet);
        }

        /// <summary>
        /// Returns the people a "Who to contact for..." topic may write to.
        /// </summary>
        /// <remarks>
        /// Purpose: Fill the Message To select of the topic form.
        /// Request Flow: Client API GET -> CommunityDirectoryController.GetDirectoryContactOptions() -> ICommunityDirectoryService.GetContactOptionListAsync() -> Database.
        /// Validation Details: FeatureAccessFilter checks the right on the feature.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls ICommunityDirectoryService.GetContactOptionListAsync().
        /// Response Details: Standard ResultArgs holding a list of DirectoryContactOptionResult; status 200, or 401, 403, 500.
        /// </remarks>
        /// <returns>The people.</returns>
        /// <response code="200">The people.</response>
        /// <response code="403">No right on the feature.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpGet]
        [ActionName(ApiActionName.Parish.GetDirectoryContactOptions)]
        [SwaggerOperation(Summary = ParishSwaggerOperationDocs.CommunityDirectory.GetDirectoryContactOptionsSummary, Description = ParishSwaggerOperationDocs.CommunityDirectory.GetDirectoryContactOptionsDescription)]
        public async Task<IActionResult> GetDirectoryContactOptions()
        {
            return ApiResultArgs(await service.GetContactOptionListAsync(), APIHttpType.HttpGet);
        }

        #endregion GET Methods

        #region POST Methods

        /// <summary>
        /// Adds a "Who to contact for..." topic to the signed-in user's parish.
        /// </summary>
        /// <remarks>
        /// Purpose: Save a new topic of the Directory Contacts page.
        /// Request Flow: Client API POST -> CommunityDirectoryController.SaveDirectoryContact() -> ICommunityDirectoryService.AddContactAsync() -> Database.
        /// Validation Details: DirectoryContactDTOValidator runs before the action; FeatureAccessFilter checks Read/Write on the feature.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls ICommunityDirectoryService.AddContactAsync().
        /// Response Details: Standard ResultArgs holding the new id; status 201, or 400, 401, 403, 409 (topic exists), 422 (50 topics, or the message person is not allowed), 500.
        /// </remarks>
        /// <param name="input">The topic.</param>
        /// <returns>The outcome.</returns>
        /// <response code="201">Saved.</response>
        /// <response code="400">The values are invalid.</response>
        /// <response code="403">No Read/Write right on the feature.</response>
        /// <response code="409">The topic is already in the list.</response>
        /// <response code="422">The list has 50 topics, or the message person is not a priest or staff member who signs in.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpPost]
        [ActionName(ApiActionName.Parish.SaveDirectoryContact)]
        [SwaggerOperation(Summary = ParishSwaggerOperationDocs.CommunityDirectory.SaveDirectoryContactSummary, Description = ParishSwaggerOperationDocs.CommunityDirectory.SaveDirectoryContactDescription)]
        public async Task<IActionResult> SaveDirectoryContact([FromBody] DirectoryContactDTO input)
        {
            return ApiResultArgs(await service.AddContactAsync(input), APIHttpType.HttpPost);
        }

        /// <summary>
        /// Tells a ministry or group of the signed-in user's parish that the user is interested ("I'm Interested", script 880).
        /// </summary>
        /// <remarks>
        /// Purpose: Send the interest of the Ministries and Groups tabs of the Community Directory.
        /// Request Flow: Client API POST -> CommunityDirectoryController.ExpressMinistryInterest() -> ICommunityDirectoryService.ExpressInterestAsync() -> Database.
        /// Validation Details: MinistryInterestDTOValidator runs before the action; FeatureAccessFilter accepts Read Only (ReadIsEnough): a parishioner sends only
        /// the own interest, never parish data.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls ICommunityDirectoryService.ExpressInterestAsync().
        /// Response Details: Standard ResultArgs holding the new id; status 201, or 400, 401, 403, 404 (no such active ministry or group), 409 (already told, or
        /// already serving), 500.
        /// </remarks>
        /// <param name="input">The ministry and the optional note.</param>
        /// <returns>The outcome.</returns>
        /// <response code="201">Sent.</response>
        /// <response code="400">The values are invalid.</response>
        /// <response code="403">No right on the feature.</response>
        /// <response code="404">The ministry is not an active ministry or group of the parish.</response>
        /// <response code="409">The user already told this ministry, or already serves in it.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpPost]
        [FeatureAccess(ParishFeature.CommunityDirectory, ReadIsEnough = true)]
        [ActionName(ApiActionName.Parish.ExpressMinistryInterest)]
        [SwaggerOperation(Summary = ParishSwaggerOperationDocs.CommunityDirectory.ExpressMinistryInterestSummary, Description = ParishSwaggerOperationDocs.CommunityDirectory.ExpressMinistryInterestDescription)]
        public async Task<IActionResult> ExpressMinistryInterest([FromBody] MinistryInterestDTO input)
        {
            return ApiResultArgs(await service.ExpressInterestAsync(input), APIHttpType.HttpPost);
        }

        #endregion POST Methods

        #region PUT Methods

        /// <summary>
        /// Saves the directory listing choices of the signed-in user's household.
        /// </summary>
        /// <remarks>
        /// Purpose: Save the switches of the My Listing card.
        /// Request Flow: Client API PUT -> CommunityDirectoryController.SaveMyDirectoryListing() -> ICommunityDirectoryService.SaveMyListingAsync() -> Database.
        /// Validation Details: CommunityDirectoryListingDTOValidator runs before the action; FeatureAccessFilter accepts Read Only (ReadIsEnough): a member changes
        /// only the household's own listing, never parish data.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls ICommunityDirectoryService.SaveMyListingAsync().
        /// Response Details: Standard ResultArgs holding no data; status 200, or 400, 401, 403 (no right, or no family of the parish), 500.
        /// </remarks>
        /// <param name="input">The seven switches.</param>
        /// <returns>The outcome.</returns>
        /// <response code="200">Saved.</response>
        /// <response code="400">The values are invalid.</response>
        /// <response code="403">No right on the feature, or the user belongs to no family of the parish.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpPut]
        [FeatureAccess(ParishFeature.CommunityDirectory, ReadIsEnough = true)]
        [ActionName(ApiActionName.Parish.SaveMyDirectoryListing)]
        [SwaggerOperation(Summary = ParishSwaggerOperationDocs.CommunityDirectory.SaveMyDirectoryListingSummary, Description = ParishSwaggerOperationDocs.CommunityDirectory.SaveMyDirectoryListingDescription)]
        public async Task<IActionResult> SaveMyDirectoryListing([FromBody] CommunityDirectoryListingDTO input)
        {
            return ApiResultArgs(await service.SaveMyListingAsync(input), APIHttpType.HttpPut);
        }

        /// <summary>
        /// Updates a "Who to contact for..." topic of the signed-in user's parish.
        /// </summary>
        /// <remarks>
        /// Purpose: Save an edited topic of the Directory Contacts page.
        /// Request Flow: Client API PUT -> CommunityDirectoryController.UpdateDirectoryContact() -> ICommunityDirectoryService.UpdateContactAsync() -> Database.
        /// Validation Details: DirectoryContactUpdateDTOValidator runs before the action; FeatureAccessFilter checks Read/Write on the feature.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls ICommunityDirectoryService.UpdateContactAsync().
        /// Response Details: Standard ResultArgs holding no data; status 200, or 400, 401, 403, 404, 409, 422, 500.
        /// </remarks>
        /// <param name="input">The topic and its id.</param>
        /// <returns>The outcome.</returns>
        /// <response code="200">Updated.</response>
        /// <response code="400">The values are invalid.</response>
        /// <response code="403">No Read/Write right on the feature.</response>
        /// <response code="404">No topic of the parish has this id.</response>
        /// <response code="409">The topic is already in the list.</response>
        /// <response code="422">The message person is not a priest or staff member who signs in.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpPut]
        [ActionName(ApiActionName.Parish.UpdateDirectoryContact)]
        [SwaggerOperation(Summary = ParishSwaggerOperationDocs.CommunityDirectory.UpdateDirectoryContactSummary, Description = ParishSwaggerOperationDocs.CommunityDirectory.UpdateDirectoryContactDescription)]
        public async Task<IActionResult> UpdateDirectoryContact([FromBody] DirectoryContactUpdateDTO input)
        {
            return ApiResultArgs(await service.UpdateContactAsync(input), APIHttpType.HttpPut);
        }

        #endregion PUT Methods

        #region DELETE Methods

        /// <summary>
        /// Deletes a "Who to contact for..." topic of the signed-in user's parish.
        /// </summary>
        /// <remarks>
        /// Purpose: Remove a topic from the Directory Contacts page.
        /// Request Flow: Client API DELETE -> CommunityDirectoryController.DeleteDirectoryContact() -> ICommunityDirectoryService.DeleteContactAsync() -> Database.
        /// Validation Details: DirectoryContactKeyDTOValidator runs before the action; FeatureAccessFilter checks Read/Write on the feature.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls ICommunityDirectoryService.DeleteContactAsync().
        /// Response Details: Standard ResultArgs holding no data; status 200, or 400, 401, 403, 404, 500.
        /// </remarks>
        /// <param name="key">The identifier of the topic.</param>
        /// <returns>The outcome.</returns>
        /// <response code="200">Deleted.</response>
        /// <response code="400">The id is invalid.</response>
        /// <response code="403">No Read/Write right on the feature.</response>
        /// <response code="404">No topic of the parish has this id.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpDelete]
        [ActionName(ApiActionName.Parish.DeleteDirectoryContact)]
        [SwaggerOperation(Summary = ParishSwaggerOperationDocs.CommunityDirectory.DeleteDirectoryContactSummary, Description = ParishSwaggerOperationDocs.CommunityDirectory.DeleteDirectoryContactDescription)]
        public async Task<IActionResult> DeleteDirectoryContact([FromQuery] DirectoryContactKeyDTO key)
        {
            return ApiResultArgs(await service.DeleteContactAsync(key), APIHttpType.HttpDelete);
        }

        #endregion DELETE Methods
    }
}
