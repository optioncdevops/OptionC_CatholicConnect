namespace CatholicConnect.Diocese.API.Controllers.Council
{
    /// <summary>
    /// API controller for the councils of the signed-in user's diocese in the Diocese microservice (menu feature "Council").
    /// Service Responsibility:
    /// - IMinistryService applies the business rules for the kind Council and returns ResultArgs; every action is limited to the user's diocese.
    /// </summary>
    [Authorize]
    [FeatureAccess(DioceseFeature.Council)]
    [ApiExplorerSettings(GroupName = SwaggerModuleDoc.Diocese)]
    [SwaggerTag(DioceseSwaggerOperationDocs.Council.ControllerDescription)]
    public class CouncilController(IMinistryService service): BaseController
    {
        #region GET Methods

        /// <summary>
        /// Returns one page of the diocese's councils.
        /// </summary>
        /// <remarks>
        /// Purpose: The council list (server-side paging, search and sort).
        /// Request Flow: Client API GET -> CouncilController.GetCouncils() -> IMinistryService.GetMinistryListAsync() -> Database.
        /// Validation Details: MinistryQueryDTOValidator runs before the action; FeatureAccessFilter checks the right on the feature.
        /// Business Logic: None at the controller level; delegates to the service layer with the kind Council.
        /// Service Interaction: Calls IMinistryService.GetMinistryListAsync().
        /// Response Details: Standard ResultArgs holding a PagedResult of MinistrySummaryResult with status 200, or 400, 401, 403, 500.
        /// </remarks>
        /// <param name="query">Paging, search and sort values.</param>
        /// <returns>The page and the total count.</returns>
        /// <response code="200">The page.</response>
        /// <response code="400">The query values are invalid.</response>
        /// <response code="403">No right on the feature.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpGet]
        [ActionName(ApiActionName.Diocese.GetCouncils)]
        [SwaggerOperation(Summary = DioceseSwaggerOperationDocs.Council.GetCouncilsSummary, Description = DioceseSwaggerOperationDocs.Council.GetCouncilsDescription)]
        public async Task<IActionResult> GetCouncils([FromQuery] MinistryQueryDTO query)
        {
            return ApiResultArgs(await service.GetMinistryListAsync(MinistryKind.Council, query), APIHttpType.HttpGet);
        }

        /// <summary>
        /// Returns one council of the diocese with its members.
        /// </summary>
        /// <remarks>
        /// Purpose: Fill the council edit form.
        /// Request Flow: Client API GET -> CouncilController.GetCouncil() -> IMinistryService.GetMinistryByIdAsync() -> Database.
        /// Validation Details: None; FeatureAccessFilter checks the right on the feature.
        /// Business Logic: None at the controller level; delegates to the service layer with the kind Council.
        /// Service Interaction: Calls IMinistryService.GetMinistryByIdAsync().
        /// Response Details: Standard ResultArgs holding a MinistryResult with status 200, or 401, 403, 404, 500.
        /// </remarks>
        /// <param name="id">The council identifier.</param>
        /// <returns>The council and its members.</returns>
        /// <response code="200">The council.</response>
        /// <response code="403">No right on the feature.</response>
        /// <response code="404">No such council in the diocese.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpGet]
        [ActionName(ApiActionName.Diocese.GetCouncil)]
        [SwaggerOperation(Summary = DioceseSwaggerOperationDocs.Council.GetCouncilSummary, Description = DioceseSwaggerOperationDocs.Council.GetCouncilDescription)]
        public async Task<IActionResult> GetCouncil([FromQuery] int id)
        {
            return ApiResultArgs(await service.GetMinistryByIdAsync(MinistryKind.Council, id), APIHttpType.HttpGet);
        }

        /// <summary>
        /// Returns the lists of the council member form.
        /// </summary>
        /// <remarks>
        /// Purpose: Fill the office-bearer role list and search the people a member may be chosen from.
        /// Request Flow: Client API GET -> CouncilController.GetCouncilOptions() -> IMinistryService.GetMinistryOptionsAsync() -> Database.
        /// Validation Details: MinistryPersonQueryDTOValidator runs before the action; FeatureAccessFilter checks the right on the feature.
        /// Business Logic: None at the controller level; delegates to the service layer with the kind Council.
        /// Service Interaction: Calls IMinistryService.GetMinistryOptionsAsync().
        /// Response Details: Standard ResultArgs holding a MinistryOptionsResult with status 200, or 400, 401, 403, 500.
        /// </remarks>
        /// <param name="query">The search prefix and the number of rows.</param>
        /// <returns>The roles and the people.</returns>
        /// <response code="200">The lists.</response>
        /// <response code="400">The query values are invalid.</response>
        /// <response code="403">No right on the feature.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpGet]
        [ActionName(ApiActionName.Diocese.GetCouncilOptions)]
        [SwaggerOperation(Summary = DioceseSwaggerOperationDocs.Council.GetCouncilOptionsSummary, Description = DioceseSwaggerOperationDocs.Council.GetCouncilOptionsDescription)]
        public async Task<IActionResult> GetCouncilOptions([FromQuery] MinistryPersonQueryDTO query)
        {
            return ApiResultArgs(await service.GetMinistryOptionsAsync(MinistryKind.Council, query), APIHttpType.HttpGet);
        }

        #endregion GET Methods

        #region POST Methods

        /// <summary>
        /// Adds a council to the diocese with its first members.
        /// </summary>
        /// <remarks>
        /// Purpose: The Save button of the add form.
        /// Request Flow: Client API POST -> CouncilController.SaveCouncil() -> IMinistryService.AddMinistryAsync() -> Database.
        /// Validation Details: MinistryDTOValidator runs before the action; FeatureAccessFilter checks Read/Write on the feature.
        /// Business Logic: None at the controller level; delegates to the service layer with the kind Council.
        /// Service Interaction: Calls IMinistryService.AddMinistryAsync().
        /// Response Details: Standard ResultArgs holding the new id with status 201, or 400, 401, 403, 409, 422, 500.
        /// </remarks>
        /// <param name="input">The values of the new council and its members.</param>
        /// <returns>The new identifier.</returns>
        /// <response code="201">The council was added.</response>
        /// <response code="400">The body is invalid.</response>
        /// <response code="403">No write right on the feature.</response>
        /// <response code="409">The name exists.</response>
        /// <response code="422">A member breaks a rule.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpPost]
        [ActionName(ApiActionName.Diocese.SaveCouncil)]
        [SwaggerOperation(Summary = DioceseSwaggerOperationDocs.Council.SaveCouncilSummary, Description = DioceseSwaggerOperationDocs.Council.SaveCouncilDescription)]
        public async Task<IActionResult> SaveCouncil([FromBody] MinistryDTO input)
        {
            return ApiResultArgs(await service.AddMinistryAsync(MinistryKind.Council, input), APIHttpType.HttpPost);
        }

        #endregion POST Methods

        #region PUT Methods

        /// <summary>
        /// Updates a council of the diocese and its members.
        /// </summary>
        /// <remarks>
        /// Purpose: The Save button of the edit form.
        /// Request Flow: Client API PUT -> CouncilController.UpdateCouncil() -> IMinistryService.UpdateMinistryAsync() -> Database.
        /// Validation Details: MinistryUpdateDTOValidator runs before the action; FeatureAccessFilter checks Read/Write on the feature.
        /// Business Logic: None at the controller level; delegates to the service layer with the kind Council.
        /// Service Interaction: Calls IMinistryService.UpdateMinistryAsync().
        /// Response Details: Standard ResultArgs with status 200, or 400, 401, 403, 404, 409, 422, 500.
        /// </remarks>
        /// <param name="input">The identifier, the new values and the member list.</param>
        /// <returns>The outcome.</returns>
        /// <response code="200">The council was updated.</response>
        /// <response code="400">The body is invalid.</response>
        /// <response code="403">No write right on the feature.</response>
        /// <response code="404">No such council in the diocese.</response>
        /// <response code="409">The name exists.</response>
        /// <response code="422">A member breaks a rule.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpPut]
        [ActionName(ApiActionName.Diocese.UpdateCouncil)]
        [SwaggerOperation(Summary = DioceseSwaggerOperationDocs.Council.UpdateCouncilSummary, Description = DioceseSwaggerOperationDocs.Council.UpdateCouncilDescription)]
        public async Task<IActionResult> UpdateCouncil([FromBody] MinistryUpdateDTO input)
        {
            return ApiResultArgs(await service.UpdateMinistryAsync(MinistryKind.Council, input), APIHttpType.HttpPut);
        }

        #endregion PUT Methods

        #region DELETE Methods

        /// <summary>
        /// Deletes a council of the diocese and its members (soft delete).
        /// </summary>
        /// <remarks>
        /// Purpose: The delete action of the list.
        /// Request Flow: Client API DELETE -> CouncilController.DeleteCouncil() -> IMinistryService.DeleteMinistryAsync() -> Database.
        /// Validation Details: None; FeatureAccessFilter checks Read/Write on the feature.
        /// Business Logic: None at the controller level; delegates to the service layer with the kind Council.
        /// Service Interaction: Calls IMinistryService.DeleteMinistryAsync().
        /// Response Details: Standard ResultArgs with status 200, or 401, 403, 404, 500.
        /// </remarks>
        /// <param name="id">The council identifier.</param>
        /// <returns>The outcome.</returns>
        /// <response code="200">The council was deleted.</response>
        /// <response code="403">No write right on the feature.</response>
        /// <response code="404">No such council in the diocese.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpDelete]
        [ActionName(ApiActionName.Diocese.DeleteCouncil)]
        [SwaggerOperation(Summary = DioceseSwaggerOperationDocs.Council.DeleteCouncilSummary, Description = DioceseSwaggerOperationDocs.Council.DeleteCouncilDescription)]
        public async Task<IActionResult> DeleteCouncil([FromQuery] int id)
        {
            return ApiResultArgs(await service.DeleteMinistryAsync(MinistryKind.Council, id), APIHttpType.HttpDelete);
        }

        #endregion DELETE Methods
    }
}
