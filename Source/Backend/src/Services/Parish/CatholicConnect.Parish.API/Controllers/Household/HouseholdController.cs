namespace CatholicConnect.Parish.API.Controllers.Household
{
    /// <summary>
    /// API controller for the households of the Parish microservice (menu feature 303 "Households" under People, script 852): the list, the add and edit
    /// form, the details page and its actions (Associate Family, Remove Family Association, Change Head Of Household, Activate, Deactivate, Delete). Every action
    /// needs a signed-in user with the right on the feature: Read Only may read, Read/Write may also change. A Member (role 10) holds no right by default and is
    /// refused by the service on every change.
    /// Service Responsibility:
    /// - IHouseholdService applies the business rules and returns ResultArgs; the parish and the user are the signed-in user's, never values of the request.
    /// </summary>
    [Authorize]
    [FeatureAccess(ParishFeature.Households)]
    [ApiExplorerSettings(GroupName = SwaggerModuleDoc.Parish)]
    [SwaggerTag(ParishSwaggerOperationDocs.Household.ControllerDescription)]
    public class HouseholdController(IHouseholdService service): BaseController
    {
        #region GET Methods

        /// <summary>
        /// Returns one page of the households of the parish.
        /// </summary>
        /// <remarks>
        /// Purpose: Fill the household grid.
        /// Request Flow: Client API GET -> HouseholdController.GetHouseholds() -> IHouseholdService.GetHouseholdsAsync() -> Database.
        /// Validation Details: HouseholdQueryDTOValidator runs before the action; FeatureAccessFilter checks the right on the feature.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls IHouseholdService.GetHouseholdsAsync().
        /// Response Details: Standard ResultArgs holding a PagedResult of HouseholdListResult with status 200, or 400, 401, 403, 500.
        /// </remarks>
        /// <param name="query">The paging, search, sort and status filter.</param>
        /// <returns>The page.</returns>
        /// <response code="200">The page.</response>
        /// <response code="400">The query is invalid.</response>
        /// <response code="403">No right on the feature.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpGet]
        [ActionName(ApiActionName.Parish.GetHouseholds)]
        [SwaggerOperation(Summary = ParishSwaggerOperationDocs.Household.GetHouseholdsSummary, Description = ParishSwaggerOperationDocs.Household.GetHouseholdsDescription)]
        public async Task<IActionResult> GetHouseholds([FromQuery] HouseholdQueryDTO query)
        {
            return ApiResultArgs(await service.GetHouseholdsAsync(query), APIHttpType.HttpGet);
        }

        /// <summary>
        /// Returns a household of the parish with its families, members and history.
        /// </summary>
        /// <remarks>
        /// Purpose: Fill the details page and the edit form.
        /// Request Flow: Client API GET -> HouseholdController.GetHousehold() -> IHouseholdService.GetHouseholdAsync() -> Database.
        /// Validation Details: FeatureAccessFilter checks the right on the feature.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls IHouseholdService.GetHouseholdAsync().
        /// Response Details: Standard ResultArgs holding a HouseholdDetailResult with status 200, or 401, 403, 404, 500.
        /// </remarks>
        /// <param name="id">The household identifier.</param>
        /// <returns>The details.</returns>
        /// <response code="200">The details.</response>
        /// <response code="403">No right on the feature.</response>
        /// <response code="404">No such household in the parish.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpGet]
        [ActionName(ApiActionName.Parish.GetHousehold)]
        [SwaggerOperation(Summary = ParishSwaggerOperationDocs.Household.GetHouseholdSummary, Description = ParishSwaggerOperationDocs.Household.GetHouseholdDescription)]
        public async Task<IActionResult> GetHousehold([FromQuery] int id)
        {
            return ApiResultArgs(await service.GetHouseholdAsync(id), APIHttpType.HttpGet);
        }

        /// <summary>
        /// Returns the lists of the household form.
        /// </summary>
        /// <remarks>
        /// Purpose: Fill the country and state selects of the household form.
        /// Request Flow: Client API GET -> HouseholdController.GetHouseholdOptions() -> IHouseholdService.GetOptionsAsync() -> Database.
        /// Validation Details: FeatureAccessFilter checks the right on the feature.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls IHouseholdService.GetOptionsAsync().
        /// Response Details: Standard ResultArgs holding a HouseholdOptionsResult with status 200, or 401, 403, 500.
        /// </remarks>
        /// <returns>The lists.</returns>
        /// <response code="200">The lists.</response>
        /// <response code="403">No right on the feature.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpGet]
        [ActionName(ApiActionName.Parish.GetHouseholdOptions)]
        [SwaggerOperation(Summary = ParishSwaggerOperationDocs.Household.GetHouseholdOptionsSummary, Description = ParishSwaggerOperationDocs.Household.GetHouseholdOptionsDescription)]
        public async Task<IActionResult> GetHouseholdOptions()
        {
            return ApiResultArgs(await service.GetOptionsAsync(), APIHttpType.HttpGet);
        }

        /// <summary>
        /// Returns one page of the families of the parish that may join a household.
        /// </summary>
        /// <remarks>
        /// Purpose: Fill the families picker of the add form and of the Associate Family dialog.
        /// Request Flow: Client API GET -> HouseholdController.GetHouseholdFamilyChoices() -> IHouseholdService.GetFamilyChoicesAsync() -> Database.
        /// Validation Details: HouseholdFamilyChoiceQueryDTOValidator runs before the action; FeatureAccessFilter checks the right on the feature.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls IHouseholdService.GetFamilyChoicesAsync().
        /// Response Details: Standard ResultArgs holding a PagedResult of HouseholdFamilyChoiceResult with status 200, or 400, 401, 403, 500.
        /// </remarks>
        /// <param name="query">The paging and search.</param>
        /// <returns>The page.</returns>
        /// <response code="200">The page.</response>
        /// <response code="400">The query is invalid.</response>
        /// <response code="403">No right on the feature.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpGet]
        [ActionName(ApiActionName.Parish.GetHouseholdFamilyChoices)]
        [SwaggerOperation(Summary = ParishSwaggerOperationDocs.Household.GetHouseholdFamilyChoicesSummary, Description = ParishSwaggerOperationDocs.Household.GetHouseholdFamilyChoicesDescription)]
        public async Task<IActionResult> GetHouseholdFamilyChoices([FromQuery] HouseholdFamilyChoiceQueryDTO query)
        {
            return ApiResultArgs(await service.GetFamilyChoicesAsync(query), APIHttpType.HttpGet);
        }

        /// <summary>
        /// Returns the members who may become Head of Household.
        /// </summary>
        /// <remarks>
        /// Purpose: Fill the Head Of Household select of the add form and of the Change Head Of Household dialog.
        /// Request Flow: Client API GET -> HouseholdController.GetHouseholdHeadCandidates() -> IHouseholdService.GetHeadCandidatesAsync() -> Database.
        /// Validation Details: HouseholdHeadCandidateQueryDTOValidator runs before the action; FeatureAccessFilter checks the right on the feature.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls IHouseholdService.GetHeadCandidatesAsync().
        /// Response Details: Standard ResultArgs holding a list of HouseholdHeadCandidateResult with status 200, or 400, 401, 403, 500.
        /// </remarks>
        /// <param name="query">The household (optional) and the families chosen in the form (repeated familyIds).</param>
        /// <returns>The eligible members.</returns>
        /// <response code="200">The eligible members.</response>
        /// <response code="400">The query is invalid.</response>
        /// <response code="403">No right on the feature.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpGet]
        [ActionName(ApiActionName.Parish.GetHouseholdHeadCandidates)]
        [SwaggerOperation(Summary = ParishSwaggerOperationDocs.Household.GetHouseholdHeadCandidatesSummary, Description = ParishSwaggerOperationDocs.Household.GetHouseholdHeadCandidatesDescription)]
        public async Task<IActionResult> GetHouseholdHeadCandidates([FromQuery] HouseholdHeadCandidateQueryDTO query)
        {
            return ApiResultArgs(await service.GetHeadCandidatesAsync(query), APIHttpType.HttpGet);
        }

        #endregion GET Methods

        #region POST Methods

        /// <summary>
        /// Adds a household to the parish.
        /// </summary>
        /// <remarks>
        /// Purpose: The Save button of the add form.
        /// Request Flow: Client API POST -> HouseholdController.SaveHousehold() -> IHouseholdService.AddHouseholdAsync() -> Database.
        /// Validation Details: HouseholdDTOValidator runs before the action; FeatureAccessFilter checks Read/Write on the feature.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls IHouseholdService.AddHouseholdAsync().
        /// Response Details: Standard ResultArgs holding the new identifier with status 201, or 400, 401, 403, 422, 500.
        /// </remarks>
        /// <param name="input">The add form.</param>
        /// <returns>The outcome.</returns>
        /// <response code="201">Saved.</response>
        /// <response code="400">The form is invalid.</response>
        /// <response code="403">No Read/Write right on the feature.</response>
        /// <response code="422">A family is not available, the head is not eligible or the state is not valid.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpPost]
        [ActionName(ApiActionName.Parish.SaveHousehold)]
        [SwaggerOperation(Summary = ParishSwaggerOperationDocs.Household.SaveHouseholdSummary, Description = ParishSwaggerOperationDocs.Household.SaveHouseholdDescription)]
        public async Task<IActionResult> SaveHousehold([FromBody] HouseholdDTO input)
        {
            return ApiResultArgs(await service.AddHouseholdAsync(input), APIHttpType.HttpPost);
        }

        /// <summary>
        /// Adds a family to a household of the parish.
        /// </summary>
        /// <remarks>
        /// Purpose: The Save button of the Associate Family dialog.
        /// Request Flow: Client API POST -> HouseholdController.AssociateHouseholdFamily() -> IHouseholdService.AssociateFamilyAsync() -> Database.
        /// Validation Details: HouseholdFamilyDTOValidator runs before the action; FeatureAccessFilter checks Read/Write on the feature.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls IHouseholdService.AssociateFamilyAsync().
        /// Response Details: Standard ResultArgs with status 200, or 400, 401, 403, 404, 422, 500.
        /// </remarks>
        /// <param name="input">The household and the family.</param>
        /// <returns>The outcome.</returns>
        /// <response code="200">Saved.</response>
        /// <response code="400">The form is invalid.</response>
        /// <response code="403">No Read/Write right on the feature.</response>
        /// <response code="404">No such household in the parish.</response>
        /// <response code="422">The household is inactive or the family is not available.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpPost]
        [ActionName(ApiActionName.Parish.AssociateHouseholdFamily)]
        [SwaggerOperation(Summary = ParishSwaggerOperationDocs.Household.AssociateHouseholdFamilySummary, Description = ParishSwaggerOperationDocs.Household.AssociateHouseholdFamilyDescription)]
        public async Task<IActionResult> AssociateHouseholdFamily([FromBody] HouseholdFamilyDTO input)
        {
            return ApiResultArgs(await service.AssociateFamilyAsync(input), APIHttpType.HttpPost);
        }

        /// <summary>
        /// Removes a family from a household of the parish.
        /// </summary>
        /// <remarks>
        /// Purpose: The Save button of the Remove Family Association dialog.
        /// Request Flow: Client API POST -> HouseholdController.RemoveHouseholdFamily() -> IHouseholdService.RemoveFamilyAsync() -> Database.
        /// Validation Details: HouseholdFamilyRemoveDTOValidator runs before the action; FeatureAccessFilter checks Read/Write on the feature.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls IHouseholdService.RemoveFamilyAsync().
        /// Response Details: Standard ResultArgs with status 200, or 400, 401, 403, 404, 422, 500.
        /// </remarks>
        /// <param name="input">The household, the family and the reason.</param>
        /// <returns>The outcome.</returns>
        /// <response code="200">Removed.</response>
        /// <response code="400">The form is invalid.</response>
        /// <response code="403">No Read/Write right on the feature.</response>
        /// <response code="404">No such household in the parish, or the family is not in it.</response>
        /// <response code="422">The family is the family of the Head of Household.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpPost]
        [ActionName(ApiActionName.Parish.RemoveHouseholdFamily)]
        [SwaggerOperation(Summary = ParishSwaggerOperationDocs.Household.RemoveHouseholdFamilySummary, Description = ParishSwaggerOperationDocs.Household.RemoveHouseholdFamilyDescription)]
        public async Task<IActionResult> RemoveHouseholdFamily([FromBody] HouseholdFamilyRemoveDTO input)
        {
            return ApiResultArgs(await service.RemoveFamilyAsync(input), APIHttpType.HttpPost);
        }

        /// <summary>
        /// Makes an eligible member the Head of Household.
        /// </summary>
        /// <remarks>
        /// Purpose: The Save button of the Change Head Of Household dialog.
        /// Request Flow: Client API POST -> HouseholdController.ChangeHouseholdHead() -> IHouseholdService.ChangeHeadAsync() -> Database.
        /// Validation Details: HouseholdHeadChangeDTOValidator runs before the action; FeatureAccessFilter checks Read/Write on the feature.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls IHouseholdService.ChangeHeadAsync().
        /// Response Details: Standard ResultArgs with status 200, or 400, 401, 403, 404, 422, 500.
        /// </remarks>
        /// <param name="input">The household and the new head.</param>
        /// <returns>The outcome.</returns>
        /// <response code="200">Changed.</response>
        /// <response code="400">The form is invalid.</response>
        /// <response code="403">No Read/Write right on the feature.</response>
        /// <response code="404">No such household in the parish.</response>
        /// <response code="422">The household is inactive, or the member is not eligible or is already the head.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpPost]
        [ActionName(ApiActionName.Parish.ChangeHouseholdHead)]
        [SwaggerOperation(Summary = ParishSwaggerOperationDocs.Household.ChangeHouseholdHeadSummary, Description = ParishSwaggerOperationDocs.Household.ChangeHouseholdHeadDescription)]
        public async Task<IActionResult> ChangeHouseholdHead([FromBody] HouseholdHeadChangeDTO input)
        {
            return ApiResultArgs(await service.ChangeHeadAsync(input), APIHttpType.HttpPost);
        }

        #endregion POST Methods

        #region PUT Methods

        /// <summary>
        /// Changes the name and the address of a household of the parish.
        /// </summary>
        /// <remarks>
        /// Purpose: The Save button of the edit form.
        /// Request Flow: Client API PUT -> HouseholdController.UpdateHousehold() -> IHouseholdService.UpdateHouseholdAsync() -> Database.
        /// Validation Details: HouseholdUpdateDTOValidator runs before the action; FeatureAccessFilter checks Read/Write on the feature.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls IHouseholdService.UpdateHouseholdAsync().
        /// Response Details: Standard ResultArgs with status 200, or 400, 401, 403, 404, 422, 500.
        /// </remarks>
        /// <param name="input">The edit form.</param>
        /// <returns>The outcome.</returns>
        /// <response code="200">Updated.</response>
        /// <response code="400">The form is invalid.</response>
        /// <response code="403">No Read/Write right on the feature.</response>
        /// <response code="404">No such household in the parish.</response>
        /// <response code="422">The household is inactive or the state is not valid.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpPut]
        [ActionName(ApiActionName.Parish.UpdateHousehold)]
        [SwaggerOperation(Summary = ParishSwaggerOperationDocs.Household.UpdateHouseholdSummary, Description = ParishSwaggerOperationDocs.Household.UpdateHouseholdDescription)]
        public async Task<IActionResult> UpdateHousehold([FromBody] HouseholdUpdateDTO input)
        {
            return ApiResultArgs(await service.UpdateHouseholdAsync(input), APIHttpType.HttpPut);
        }

        /// <summary>
        /// Activates or deactivates a household of the parish.
        /// </summary>
        /// <remarks>
        /// Purpose: The Activate and Deactivate actions of the list and the details page.
        /// Request Flow: Client API PUT -> HouseholdController.SetHouseholdStatus() -> IHouseholdService.SetStatusAsync() -> Database.
        /// Validation Details: HouseholdStatusDTOValidator runs before the action; FeatureAccessFilter checks Read/Write on the feature.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls IHouseholdService.SetStatusAsync().
        /// Response Details: Standard ResultArgs with status 200, or 400, 401, 403, 404, 409 (deactivating a household that has families), 500.
        /// </remarks>
        /// <param name="input">The household and the new status.</param>
        /// <returns>The outcome.</returns>
        /// <response code="200">Updated.</response>
        /// <response code="400">The form is invalid.</response>
        /// <response code="403">No Read/Write right on the feature.</response>
        /// <response code="404">No such household in the parish.</response>
        /// <response code="409">The household has families, so it cannot be deactivated.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpPut]
        [ActionName(ApiActionName.Parish.SetHouseholdStatus)]
        [SwaggerOperation(Summary = ParishSwaggerOperationDocs.Household.SetHouseholdStatusSummary, Description = ParishSwaggerOperationDocs.Household.SetHouseholdStatusDescription)]
        public async Task<IActionResult> SetHouseholdStatus([FromBody] HouseholdStatusDTO input)
        {
            return ApiResultArgs(await service.SetStatusAsync(input), APIHttpType.HttpPut);
        }

        #endregion PUT Methods

        #region DELETE Methods

        /// <summary>
        /// Deletes a household of the parish that has no families.
        /// </summary>
        /// <remarks>
        /// Purpose: The Delete action of the list and the details page.
        /// Request Flow: Client API DELETE -> HouseholdController.DeleteHousehold() -> IHouseholdService.DeleteHouseholdAsync() -> Database.
        /// Validation Details: FeatureAccessFilter checks Read/Write on the feature.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls IHouseholdService.DeleteHouseholdAsync().
        /// Response Details: Standard ResultArgs with status 200, or 401, 403, 404, 409, 500.
        /// </remarks>
        /// <param name="id">The household identifier.</param>
        /// <returns>The outcome.</returns>
        /// <response code="200">Deleted.</response>
        /// <response code="403">No Read/Write right on the feature.</response>
        /// <response code="404">No such household in the parish.</response>
        /// <response code="409">The household still has families.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpDelete]
        [ActionName(ApiActionName.Parish.DeleteHousehold)]
        [SwaggerOperation(Summary = ParishSwaggerOperationDocs.Household.DeleteHouseholdSummary, Description = ParishSwaggerOperationDocs.Household.DeleteHouseholdDescription)]
        public async Task<IActionResult> DeleteHousehold([FromQuery] int id)
        {
            return ApiResultArgs(await service.DeleteHouseholdAsync(id), APIHttpType.HttpDelete);
        }

        #endregion DELETE Methods
    }
}
