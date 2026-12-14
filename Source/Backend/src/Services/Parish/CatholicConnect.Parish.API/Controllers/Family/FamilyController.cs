namespace CatholicConnect.Parish.API.Controllers.Family
{
    /// <summary>
    /// API controller for the Families screens of the Parish microservice (menu feature "Families"): the families of the signed-in user's parish with their
    /// members, the bulk edit included. Every action needs a signed-in user with the right on the feature: Read Only may read, Read/Write may also change.
    /// Service Responsibility:
    /// - IFamilyService applies the business rules and returns ResultArgs; the parish and the caller are the signed-in user's, never values of the request.
    /// </summary>
    [Authorize]
    [FeatureAccess(ParishFeature.Families)]
    [ApiExplorerSettings(GroupName = SwaggerModuleDoc.Parish)]
    [SwaggerTag(ParishSwaggerOperationDocs.Family.ControllerDescription)]
    public class FamilyController(IFamilyService service): BaseController
    {
        #region GET Methods

        /// <summary>
        /// Returns one page of the families of the parish.
        /// </summary>
        /// <remarks>
        /// Purpose: The grid (server-side paging, search and sort); a Member sees the own family only.
        /// Request Flow: Client API GET -> FamilyController.GetFamilies() -> IFamilyService.GetFamilyListAsync() -> Database.
        /// Validation Details: FamilyQueryDTOValidator runs before the action; FeatureAccessFilter checks the right on the feature.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls IFamilyService.GetFamilyListAsync().
        /// Response Details: Standard ResultArgs holding a PagedResult of FamilyBaseResult with status 200, or 400, 401, 403, 500.
        /// </remarks>
        /// <param name="query">The paging, search and sort values.</param>
        /// <returns>The page and the total count.</returns>
        /// <response code="200">The page.</response>
        /// <response code="400">The query values are invalid.</response>
        /// <response code="403">No right on the feature.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpGet]
        [ActionName(ApiActionName.Parish.GetFamilies)]
        [SwaggerOperation(Summary = ParishSwaggerOperationDocs.Family.GetFamiliesSummary, Description = ParishSwaggerOperationDocs.Family.GetFamiliesDescription)]
        public async Task<IActionResult> GetFamilies([FromQuery] FamilyQueryDTO query)
        {
            return ApiResultArgs(await service.GetFamilyListAsync(query), APIHttpType.HttpGet);
        }

        /// <summary>
        /// Returns one family of the parish with its members.
        /// </summary>
        /// <remarks>
        /// Purpose: Fill the edit form and the members card.
        /// Request Flow: Client API GET -> FamilyController.GetFamily() -> IFamilyService.GetFamilyByIdAsync() -> Database.
        /// Validation Details: FeatureAccessFilter checks the right on the feature.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls IFamilyService.GetFamilyByIdAsync().
        /// Response Details: Standard ResultArgs holding a FamilyDetailResult with status 200, or 401, 403, 404, 500.
        /// </remarks>
        /// <param name="id">The family identifier.</param>
        /// <returns>The family and its members.</returns>
        /// <response code="200">The family.</response>
        /// <response code="403">No right on the feature.</response>
        /// <response code="404">No such family in the parish.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpGet]
        [ActionName(ApiActionName.Parish.GetFamily)]
        [SwaggerOperation(Summary = ParishSwaggerOperationDocs.Family.GetFamilySummary, Description = ParishSwaggerOperationDocs.Family.GetFamilyDescription)]
        public async Task<IActionResult> GetFamily([FromQuery] int id)
        {
            return ApiResultArgs(await service.GetFamilyByIdAsync(id), APIHttpType.HttpGet);
        }

        /// <summary>
        /// Returns the lists of the family form.
        /// </summary>
        /// <remarks>
        /// Purpose: Fill the Mission Parish, Country and State selects, the code setting and the selects of the Add Member dialog.
        /// Request Flow: Client API GET -> FamilyController.GetFamilyOptions() -> IFamilyService.GetOptionsAsync() -> Database.
        /// Validation Details: FeatureAccessFilter checks the right on the feature.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls IFamilyService.GetOptionsAsync().
        /// Response Details: Standard ResultArgs holding a FamilyOptionsResult with status 200, or 401, 403, 500.
        /// </remarks>
        /// <returns>The lists.</returns>
        /// <response code="200">The lists.</response>
        /// <response code="403">No right on the feature.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpGet]
        [ActionName(ApiActionName.Parish.GetFamilyOptions)]
        [SwaggerOperation(Summary = ParishSwaggerOperationDocs.Family.GetFamilyOptionsSummary, Description = ParishSwaggerOperationDocs.Family.GetFamilyOptionsDescription)]
        public async Task<IActionResult> GetFamilyOptions()
        {
            return ApiResultArgs(await service.GetOptionsAsync(), APIHttpType.HttpGet);
        }

        /// <summary>
        /// Returns one page of the active households of the parish.
        /// </summary>
        /// <remarks>
        /// Purpose: Fill the Household select of the Add Family form when Create As Household is not ticked.
        /// Request Flow: Client API GET -> FamilyController.GetFamilyHouseholds() -> IFamilyService.GetHouseholdsAsync() -> Database.
        /// Validation Details: FeatureAccessFilter requires Read/Write on the feature, as Add Family does (the list only feeds that form, so a role with read
        /// only, such as a Member granted Families read, cannot page through the parish's households); FamilyHouseholdQueryDTOValidator checks the paging and search.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls IFamilyService.GetHouseholdsAsync().
        /// Response Details: Standard ResultArgs holding a PagedResult of FamilyHouseholdResult with status 200, or 400, 401, 403, 500.
        /// </remarks>
        /// <param name="query">The paging and search.</param>
        /// <returns>The page.</returns>
        /// <response code="200">The page.</response>
        /// <response code="400">The paging or search is not valid.</response>
        /// <response code="403">No Read/Write right on the feature.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpGet]
        [FeatureAccess(ParishFeature.Families, WriteRequired = true)]
        [ActionName(ApiActionName.Parish.GetFamilyHouseholds)]
        [SwaggerOperation(Summary = ParishSwaggerOperationDocs.Family.GetFamilyHouseholdsSummary, Description = ParishSwaggerOperationDocs.Family.GetFamilyHouseholdsDescription)]
        public async Task<IActionResult> GetFamilyHouseholds([FromQuery] FamilyHouseholdQueryDTO query)
        {
            return ApiResultArgs(await service.GetHouseholdsAsync(query), APIHttpType.HttpGet);
        }

        #endregion GET Methods

        #region POST Methods

        /// <summary>
        /// Adds a family with its first members.
        /// </summary>
        /// <remarks>
        /// Purpose: The Save button of the add form.
        /// Request Flow: Client API POST -> FamilyController.SaveFamily() -> IFamilyService.AddFamilyAsync() -> Database.
        /// Validation Details: FamilyDTOValidator runs before the action; FeatureAccessFilter checks Read/Write on the feature.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls IFamilyService.AddFamilyAsync().
        /// Response Details: Standard ResultArgs holding the new id with status 201, or 400, 401, 403, 404, 409, 422, 500.
        /// </remarks>
        /// <param name="input">The form with the members.</param>
        /// <returns>The new identifier.</returns>
        /// <response code="201">Created.</response>
        /// <response code="400">The form is invalid.</response>
        /// <response code="403">No Read/Write right on the feature.</response>
        /// <response code="404">The parish no longer exists.</response>
        /// <response code="409">The family code, e-mail, a member code or a sign-in e-mail is already used.</response>
        /// <response code="422">A code is missing, the mission parish, state or sign-in data is not valid, or no member was sent.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpPost]
        [ActionName(ApiActionName.Parish.SaveFamily)]
        [SwaggerOperation(Summary = ParishSwaggerOperationDocs.Family.SaveFamilySummary, Description = ParishSwaggerOperationDocs.Family.SaveFamilyDescription)]
        public async Task<IActionResult> SaveFamily([FromBody] FamilyDTO input)
        {
            return ApiResultArgs(await service.AddFamilyAsync(input), APIHttpType.HttpPost);
        }

        #endregion POST Methods

        #region PUT Methods

        /// <summary>
        /// Updates a family of the parish.
        /// </summary>
        /// <remarks>
        /// Purpose: The Save button of the edit form.
        /// Request Flow: Client API PUT -> FamilyController.UpdateFamily() -> IFamilyService.UpdateFamilyAsync() -> Database.
        /// Validation Details: FamilyUpdateDTOValidator runs before the action; FeatureAccessFilter checks Read/Write on the feature.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls IFamilyService.UpdateFamilyAsync().
        /// Response Details: Standard ResultArgs with status 200, or 400, 401, 403, 404, 409, 422, 500.
        /// </remarks>
        /// <param name="input">The form with the identifier.</param>
        /// <returns>The outcome.</returns>
        /// <response code="200">Updated.</response>
        /// <response code="400">The form is invalid.</response>
        /// <response code="403">No Read/Write right on the feature.</response>
        /// <response code="404">No such family in the parish.</response>
        /// <response code="409">The e-mail is used by another family.</response>
        /// <response code="422">The mission parish, state or head is not valid.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpPut]
        [ActionName(ApiActionName.Parish.UpdateFamily)]
        [SwaggerOperation(Summary = ParishSwaggerOperationDocs.Family.UpdateFamilySummary, Description = ParishSwaggerOperationDocs.Family.UpdateFamilyDescription)]
        public async Task<IActionResult> UpdateFamily([FromBody] FamilyUpdateDTO input)
        {
            return ApiResultArgs(await service.UpdateFamilyAsync(input), APIHttpType.HttpPut);
        }

        /// <summary>
        /// Changes the filled fields of several families of the parish.
        /// </summary>
        /// <remarks>
        /// Purpose: The Save button of the bulk edit.
        /// Request Flow: Client API PUT -> FamilyController.BulkUpdateFamilies() -> IFamilyService.BulkUpdateAsync() -> Database.
        /// Validation Details: FamilyBulkUpdateDTOValidator runs before the action; FeatureAccessFilter checks Read/Write on the feature.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls IFamilyService.BulkUpdateAsync().
        /// Response Details: Standard ResultArgs holding the number of families changed with status 200, or 400, 401, 403, 422, 500.
        /// </remarks>
        /// <param name="input">The families and the fields.</param>
        /// <returns>The number of families changed.</returns>
        /// <response code="200">Updated.</response>
        /// <response code="400">The form is invalid.</response>
        /// <response code="403">No Read/Write right on the feature.</response>
        /// <response code="422">The mission parish or state is not valid.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpPut]
        [ActionName(ApiActionName.Parish.BulkUpdateFamilies)]
        [SwaggerOperation(Summary = ParishSwaggerOperationDocs.Family.BulkUpdateFamiliesSummary, Description = ParishSwaggerOperationDocs.Family.BulkUpdateFamiliesDescription)]
        public async Task<IActionResult> BulkUpdateFamilies([FromBody] FamilyBulkUpdateDTO input)
        {
            return ApiResultArgs(await service.BulkUpdateAsync(input), APIHttpType.HttpPut);
        }

        #endregion PUT Methods

        #region DELETE Methods

        /// <summary>
        /// Deletes a family of the parish that has no live member.
        /// </summary>
        /// <remarks>
        /// Purpose: The delete action of the grid.
        /// Request Flow: Client API DELETE -> FamilyController.DeleteFamily() -> IFamilyService.DeleteFamilyAsync() -> Database.
        /// Validation Details: FeatureAccessFilter checks Read/Write on the feature.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls IFamilyService.DeleteFamilyAsync().
        /// Response Details: Standard ResultArgs with status 200, or 401, 403, 404, 409, 500.
        /// </remarks>
        /// <param name="id">The family identifier.</param>
        /// <returns>The outcome.</returns>
        /// <response code="200">Deleted.</response>
        /// <response code="403">No Read/Write right on the feature.</response>
        /// <response code="404">No such family in the parish.</response>
        /// <response code="409">The family still has live members.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpDelete]
        [ActionName(ApiActionName.Parish.DeleteFamily)]
        [SwaggerOperation(Summary = ParishSwaggerOperationDocs.Family.DeleteFamilySummary, Description = ParishSwaggerOperationDocs.Family.DeleteFamilyDescription)]
        public async Task<IActionResult> DeleteFamily([FromQuery] int id)
        {
            return ApiResultArgs(await service.DeleteFamilyAsync(id), APIHttpType.HttpDelete);
        }

        #endregion DELETE Methods
    }
}
