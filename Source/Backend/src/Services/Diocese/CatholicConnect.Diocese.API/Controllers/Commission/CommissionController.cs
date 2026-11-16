namespace CatholicConnect.Diocese.API.Controllers.Commission
{
    /// <summary>
    /// API controller for the commissions of the signed-in user's diocese in the Diocese microservice (menu feature "Commissions").
    /// Service Responsibility:
    /// - IMinistryService applies the business rules for the kind Commission and returns ResultArgs; every action is limited to the user's diocese.
    /// </summary>
    [Authorize]
    [FeatureAccess(DioceseFeature.Commissions)]
    [ApiExplorerSettings(GroupName = SwaggerModuleDoc.Diocese)]
    [SwaggerTag(DioceseSwaggerOperationDocs.Commission.ControllerDescription)]
    public class CommissionController(IMinistryService service): BaseController
    {
        #region GET Methods

        /// <summary>
        /// Returns one page of the diocese's commissions.
        /// </summary>
        /// <remarks>
        /// Purpose: The commission list (server-side paging, search and sort).
        /// Request Flow: Client API GET -> CommissionController.GetCommissions() -> IMinistryService.GetMinistryListAsync() -> Database.
        /// Validation Details: MinistryQueryDTOValidator runs before the action; FeatureAccessFilter checks the right on the feature.
        /// Business Logic: None at the controller level; delegates to the service layer with the kind Commission.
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
        [ActionName(ApiActionName.Diocese.GetCommissions)]
        [SwaggerOperation(Summary = DioceseSwaggerOperationDocs.Commission.GetCommissionsSummary, Description = DioceseSwaggerOperationDocs.Commission.GetCommissionsDescription)]
        public async Task<IActionResult> GetCommissions([FromQuery] MinistryQueryDTO query)
        {
            return ApiResultArgs(await service.GetMinistryListAsync(MinistryKind.Commission, query), APIHttpType.HttpGet);
        }

        /// <summary>
        /// Returns one commission of the diocese with its members.
        /// </summary>
        /// <remarks>
        /// Purpose: Fill the commission edit form.
        /// Request Flow: Client API GET -> CommissionController.GetCommission() -> IMinistryService.GetMinistryByIdAsync() -> Database.
        /// Validation Details: None; FeatureAccessFilter checks the right on the feature.
        /// Business Logic: None at the controller level; delegates to the service layer with the kind Commission.
        /// Service Interaction: Calls IMinistryService.GetMinistryByIdAsync().
        /// Response Details: Standard ResultArgs holding a MinistryResult with status 200, or 401, 403, 404, 500.
        /// </remarks>
        /// <param name="id">The commission identifier.</param>
        /// <returns>The commission and its members.</returns>
        /// <response code="200">The commission.</response>
        /// <response code="403">No right on the feature.</response>
        /// <response code="404">No such commission in the diocese.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpGet]
        [ActionName(ApiActionName.Diocese.GetCommission)]
        [SwaggerOperation(Summary = DioceseSwaggerOperationDocs.Commission.GetCommissionSummary, Description = DioceseSwaggerOperationDocs.Commission.GetCommissionDescription)]
        public async Task<IActionResult> GetCommission([FromQuery] int id)
        {
            return ApiResultArgs(await service.GetMinistryByIdAsync(MinistryKind.Commission, id), APIHttpType.HttpGet);
        }

        /// <summary>
        /// Returns the lists of the commission member form.
        /// </summary>
        /// <remarks>
        /// Purpose: Fill the office-bearer role list and search the people a member may be chosen from.
        /// Request Flow: Client API GET -> CommissionController.GetCommissionOptions() -> IMinistryService.GetMinistryOptionsAsync() -> Database.
        /// Validation Details: MinistryPersonQueryDTOValidator runs before the action; FeatureAccessFilter checks the right on the feature.
        /// Business Logic: None at the controller level; delegates to the service layer with the kind Commission.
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
        [ActionName(ApiActionName.Diocese.GetCommissionOptions)]
        [SwaggerOperation(Summary = DioceseSwaggerOperationDocs.Commission.GetCommissionOptionsSummary, Description = DioceseSwaggerOperationDocs.Commission.GetCommissionOptionsDescription)]
        public async Task<IActionResult> GetCommissionOptions([FromQuery] MinistryPersonQueryDTO query)
        {
            return ApiResultArgs(await service.GetMinistryOptionsAsync(MinistryKind.Commission, query), APIHttpType.HttpGet);
        }

        #endregion GET Methods

        #region POST Methods

        /// <summary>
        /// Adds a commission to the diocese with its first members.
        /// </summary>
        /// <remarks>
        /// Purpose: The Save button of the add form.
        /// Request Flow: Client API POST -> CommissionController.SaveCommission() -> IMinistryService.AddMinistryAsync() -> Database.
        /// Validation Details: MinistryDTOValidator runs before the action; FeatureAccessFilter checks Read/Write on the feature.
        /// Business Logic: None at the controller level; delegates to the service layer with the kind Commission.
        /// Service Interaction: Calls IMinistryService.AddMinistryAsync().
        /// Response Details: Standard ResultArgs holding the new id with status 201, or 400, 401, 403, 409, 422, 500.
        /// </remarks>
        /// <param name="input">The values of the new commission and its members.</param>
        /// <returns>The new identifier.</returns>
        /// <response code="201">The commission was added.</response>
        /// <response code="400">The body is invalid.</response>
        /// <response code="403">No write right on the feature.</response>
        /// <response code="409">The name exists.</response>
        /// <response code="422">A member breaks a rule.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpPost]
        [ActionName(ApiActionName.Diocese.SaveCommission)]
        [SwaggerOperation(Summary = DioceseSwaggerOperationDocs.Commission.SaveCommissionSummary, Description = DioceseSwaggerOperationDocs.Commission.SaveCommissionDescription)]
        public async Task<IActionResult> SaveCommission([FromBody] MinistryDTO input)
        {
            return ApiResultArgs(await service.AddMinistryAsync(MinistryKind.Commission, input), APIHttpType.HttpPost);
        }

        #endregion POST Methods

        #region PUT Methods

        /// <summary>
        /// Updates a commission of the diocese and its members.
        /// </summary>
        /// <remarks>
        /// Purpose: The Save button of the edit form.
        /// Request Flow: Client API PUT -> CommissionController.UpdateCommission() -> IMinistryService.UpdateMinistryAsync() -> Database.
        /// Validation Details: MinistryUpdateDTOValidator runs before the action; FeatureAccessFilter checks Read/Write on the feature.
        /// Business Logic: None at the controller level; delegates to the service layer with the kind Commission.
        /// Service Interaction: Calls IMinistryService.UpdateMinistryAsync().
        /// Response Details: Standard ResultArgs with status 200, or 400, 401, 403, 404, 409, 422, 500.
        /// </remarks>
        /// <param name="input">The identifier, the new values and the member list.</param>
        /// <returns>The outcome.</returns>
        /// <response code="200">The commission was updated.</response>
        /// <response code="400">The body is invalid.</response>
        /// <response code="403">No write right on the feature.</response>
        /// <response code="404">No such commission in the diocese.</response>
        /// <response code="409">The name exists.</response>
        /// <response code="422">A member breaks a rule.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpPut]
        [ActionName(ApiActionName.Diocese.UpdateCommission)]
        [SwaggerOperation(Summary = DioceseSwaggerOperationDocs.Commission.UpdateCommissionSummary, Description = DioceseSwaggerOperationDocs.Commission.UpdateCommissionDescription)]
        public async Task<IActionResult> UpdateCommission([FromBody] MinistryUpdateDTO input)
        {
            return ApiResultArgs(await service.UpdateMinistryAsync(MinistryKind.Commission, input), APIHttpType.HttpPut);
        }

        #endregion PUT Methods

        #region DELETE Methods

        /// <summary>
        /// Deletes a commission of the diocese and its members (soft delete).
        /// </summary>
        /// <remarks>
        /// Purpose: The delete action of the list.
        /// Request Flow: Client API DELETE -> CommissionController.DeleteCommission() -> IMinistryService.DeleteMinistryAsync() -> Database.
        /// Validation Details: None; FeatureAccessFilter checks Read/Write on the feature.
        /// Business Logic: None at the controller level; delegates to the service layer with the kind Commission.
        /// Service Interaction: Calls IMinistryService.DeleteMinistryAsync().
        /// Response Details: Standard ResultArgs with status 200, or 401, 403, 404, 500.
        /// </remarks>
        /// <param name="id">The commission identifier.</param>
        /// <returns>The outcome.</returns>
        /// <response code="200">The commission was deleted.</response>
        /// <response code="403">No write right on the feature.</response>
        /// <response code="404">No such commission in the diocese.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpDelete]
        [ActionName(ApiActionName.Diocese.DeleteCommission)]
        [SwaggerOperation(Summary = DioceseSwaggerOperationDocs.Commission.DeleteCommissionSummary, Description = DioceseSwaggerOperationDocs.Commission.DeleteCommissionDescription)]
        public async Task<IActionResult> DeleteCommission([FromQuery] int id)
        {
            return ApiResultArgs(await service.DeleteMinistryAsync(MinistryKind.Commission, id), APIHttpType.HttpDelete);
        }

        #endregion DELETE Methods
    }
}
