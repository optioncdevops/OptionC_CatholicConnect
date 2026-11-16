namespace CatholicConnect.Diocese.API.Controllers.Association
{
    /// <summary>
    /// API controller for the associations of the signed-in user's diocese in the Diocese microservice (menu feature "Associations").
    /// Service Responsibility:
    /// - IMinistryService applies the business rules for the kind Association and returns ResultArgs; every action is limited to the user's diocese.
    /// </summary>
    [Authorize]
    [FeatureAccess(DioceseFeature.Associations)]
    [ApiExplorerSettings(GroupName = SwaggerModuleDoc.Diocese)]
    [SwaggerTag(DioceseSwaggerOperationDocs.Association.ControllerDescription)]
    public class AssociationController(IMinistryService service): BaseController
    {
        #region GET Methods

        /// <summary>
        /// Returns one page of the diocese's associations.
        /// </summary>
        /// <remarks>
        /// Purpose: The association list (server-side paging, search and sort).
        /// Request Flow: Client API GET -> AssociationController.GetAssociations() -> IMinistryService.GetMinistryListAsync() -> Database.
        /// Validation Details: MinistryQueryDTOValidator runs before the action; FeatureAccessFilter checks the right on the feature.
        /// Business Logic: None at the controller level; delegates to the service layer with the kind Association.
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
        [ActionName(ApiActionName.Diocese.GetAssociations)]
        [SwaggerOperation(Summary = DioceseSwaggerOperationDocs.Association.GetAssociationsSummary, Description = DioceseSwaggerOperationDocs.Association.GetAssociationsDescription)]
        public async Task<IActionResult> GetAssociations([FromQuery] MinistryQueryDTO query)
        {
            return ApiResultArgs(await service.GetMinistryListAsync(MinistryKind.Association, query), APIHttpType.HttpGet);
        }

        /// <summary>
        /// Returns one association of the diocese with its members.
        /// </summary>
        /// <remarks>
        /// Purpose: Fill the association edit form.
        /// Request Flow: Client API GET -> AssociationController.GetAssociation() -> IMinistryService.GetMinistryByIdAsync() -> Database.
        /// Validation Details: None; FeatureAccessFilter checks the right on the feature.
        /// Business Logic: None at the controller level; delegates to the service layer with the kind Association.
        /// Service Interaction: Calls IMinistryService.GetMinistryByIdAsync().
        /// Response Details: Standard ResultArgs holding a MinistryResult with status 200, or 401, 403, 404, 500.
        /// </remarks>
        /// <param name="id">The association identifier.</param>
        /// <returns>The association and its members.</returns>
        /// <response code="200">The association.</response>
        /// <response code="403">No right on the feature.</response>
        /// <response code="404">No such association in the diocese.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpGet]
        [ActionName(ApiActionName.Diocese.GetAssociation)]
        [SwaggerOperation(Summary = DioceseSwaggerOperationDocs.Association.GetAssociationSummary, Description = DioceseSwaggerOperationDocs.Association.GetAssociationDescription)]
        public async Task<IActionResult> GetAssociation([FromQuery] int id)
        {
            return ApiResultArgs(await service.GetMinistryByIdAsync(MinistryKind.Association, id), APIHttpType.HttpGet);
        }

        /// <summary>
        /// Returns the lists of the association member form.
        /// </summary>
        /// <remarks>
        /// Purpose: Fill the office-bearer role list and search the people a member may be chosen from.
        /// Request Flow: Client API GET -> AssociationController.GetAssociationOptions() -> IMinistryService.GetMinistryOptionsAsync() -> Database.
        /// Validation Details: MinistryPersonQueryDTOValidator runs before the action; FeatureAccessFilter checks the right on the feature.
        /// Business Logic: None at the controller level; delegates to the service layer with the kind Association.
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
        [ActionName(ApiActionName.Diocese.GetAssociationOptions)]
        [SwaggerOperation(Summary = DioceseSwaggerOperationDocs.Association.GetAssociationOptionsSummary, Description = DioceseSwaggerOperationDocs.Association.GetAssociationOptionsDescription)]
        public async Task<IActionResult> GetAssociationOptions([FromQuery] MinistryPersonQueryDTO query)
        {
            return ApiResultArgs(await service.GetMinistryOptionsAsync(MinistryKind.Association, query), APIHttpType.HttpGet);
        }

        #endregion GET Methods

        #region POST Methods

        /// <summary>
        /// Adds a association to the diocese with its first members.
        /// </summary>
        /// <remarks>
        /// Purpose: The Save button of the add form.
        /// Request Flow: Client API POST -> AssociationController.SaveAssociation() -> IMinistryService.AddMinistryAsync() -> Database.
        /// Validation Details: MinistryDTOValidator runs before the action; FeatureAccessFilter checks Read/Write on the feature.
        /// Business Logic: None at the controller level; delegates to the service layer with the kind Association.
        /// Service Interaction: Calls IMinistryService.AddMinistryAsync().
        /// Response Details: Standard ResultArgs holding the new id with status 201, or 400, 401, 403, 409, 422, 500.
        /// </remarks>
        /// <param name="input">The values of the new association and its members.</param>
        /// <returns>The new identifier.</returns>
        /// <response code="201">The association was added.</response>
        /// <response code="400">The body is invalid.</response>
        /// <response code="403">No write right on the feature.</response>
        /// <response code="409">The name exists.</response>
        /// <response code="422">A member breaks a rule.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpPost]
        [ActionName(ApiActionName.Diocese.SaveAssociation)]
        [SwaggerOperation(Summary = DioceseSwaggerOperationDocs.Association.SaveAssociationSummary, Description = DioceseSwaggerOperationDocs.Association.SaveAssociationDescription)]
        public async Task<IActionResult> SaveAssociation([FromBody] MinistryDTO input)
        {
            return ApiResultArgs(await service.AddMinistryAsync(MinistryKind.Association, input), APIHttpType.HttpPost);
        }

        #endregion POST Methods

        #region PUT Methods

        /// <summary>
        /// Updates a association of the diocese and its members.
        /// </summary>
        /// <remarks>
        /// Purpose: The Save button of the edit form.
        /// Request Flow: Client API PUT -> AssociationController.UpdateAssociation() -> IMinistryService.UpdateMinistryAsync() -> Database.
        /// Validation Details: MinistryUpdateDTOValidator runs before the action; FeatureAccessFilter checks Read/Write on the feature.
        /// Business Logic: None at the controller level; delegates to the service layer with the kind Association.
        /// Service Interaction: Calls IMinistryService.UpdateMinistryAsync().
        /// Response Details: Standard ResultArgs with status 200, or 400, 401, 403, 404, 409, 422, 500.
        /// </remarks>
        /// <param name="input">The identifier, the new values and the member list.</param>
        /// <returns>The outcome.</returns>
        /// <response code="200">The association was updated.</response>
        /// <response code="400">The body is invalid.</response>
        /// <response code="403">No write right on the feature.</response>
        /// <response code="404">No such association in the diocese.</response>
        /// <response code="409">The name exists.</response>
        /// <response code="422">A member breaks a rule.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpPut]
        [ActionName(ApiActionName.Diocese.UpdateAssociation)]
        [SwaggerOperation(Summary = DioceseSwaggerOperationDocs.Association.UpdateAssociationSummary, Description = DioceseSwaggerOperationDocs.Association.UpdateAssociationDescription)]
        public async Task<IActionResult> UpdateAssociation([FromBody] MinistryUpdateDTO input)
        {
            return ApiResultArgs(await service.UpdateMinistryAsync(MinistryKind.Association, input), APIHttpType.HttpPut);
        }

        #endregion PUT Methods

        #region DELETE Methods

        /// <summary>
        /// Deletes a association of the diocese and its members (soft delete).
        /// </summary>
        /// <remarks>
        /// Purpose: The delete action of the list.
        /// Request Flow: Client API DELETE -> AssociationController.DeleteAssociation() -> IMinistryService.DeleteMinistryAsync() -> Database.
        /// Validation Details: None; FeatureAccessFilter checks Read/Write on the feature.
        /// Business Logic: None at the controller level; delegates to the service layer with the kind Association.
        /// Service Interaction: Calls IMinistryService.DeleteMinistryAsync().
        /// Response Details: Standard ResultArgs with status 200, or 401, 403, 404, 500.
        /// </remarks>
        /// <param name="id">The association identifier.</param>
        /// <returns>The outcome.</returns>
        /// <response code="200">The association was deleted.</response>
        /// <response code="403">No write right on the feature.</response>
        /// <response code="404">No such association in the diocese.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpDelete]
        [ActionName(ApiActionName.Diocese.DeleteAssociation)]
        [SwaggerOperation(Summary = DioceseSwaggerOperationDocs.Association.DeleteAssociationSummary, Description = DioceseSwaggerOperationDocs.Association.DeleteAssociationDescription)]
        public async Task<IActionResult> DeleteAssociation([FromQuery] int id)
        {
            return ApiResultArgs(await service.DeleteMinistryAsync(MinistryKind.Association, id), APIHttpType.HttpDelete);
        }

        #endregion DELETE Methods
    }
}
