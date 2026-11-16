namespace CatholicConnect.Parish.API.Controllers.Institution
{
    /// <summary>
    /// API controller for the Institutions screens of the Parish microservice (menu feature "Institutions"): the schools, hospitals and similar bodies of the signed-in user's parish. Every action needs a signed-in user with the right on the feature: Read Only may read, Read/Write may also change.
    /// Service Responsibility:
    /// - IInstitutionService applies the business rules and returns ResultArgs; the parish is the signed-in user's, never a value of the request (the legacy
    ///   InstitutionController was anonymous and deleted by bare ids).
    /// </summary>
    [Authorize]
    [FeatureAccess(ParishFeature.Institutions)]
    [ApiExplorerSettings(GroupName = SwaggerModuleDoc.Parish)]
    [SwaggerTag(ParishSwaggerOperationDocs.Institution.ControllerDescription)]
    public class InstitutionController(IInstitutionService service): BaseController
    {
        #region GET Methods

        /// <summary>
        /// Returns one page of the institutions of the parish.
        /// </summary>
        /// <remarks>
        /// Purpose: The Institutions grid (server-side paging, search and sort).
        /// Request Flow: Client API GET -> InstitutionController.GetInstitutions() -> IInstitutionService.GetInstitutionListAsync() -> Database.
        /// Validation Details: InstitutionQueryDTOValidator runs before the action; FeatureAccessFilter checks the right on the feature.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls IInstitutionService.GetInstitutionListAsync().
        /// Response Details: Standard ResultArgs holding a PagedResult of InstitutionListResult with status 200, or 400, 401, 403, 500.
        /// </remarks>
        /// <param name="query">The paging, search and sort values.</param>
        /// <returns>The page and the total count.</returns>
        /// <response code="200">The page.</response>
        /// <response code="400">The query values are invalid.</response>
        /// <response code="403">No right on the feature.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpGet]
        [ActionName(ApiActionName.Parish.GetInstitutions)]
        [SwaggerOperation(Summary = ParishSwaggerOperationDocs.Institution.GetInstitutionsSummary, Description = ParishSwaggerOperationDocs.Institution.GetInstitutionsDescription)]
        public async Task<IActionResult> GetInstitutions([FromQuery] InstitutionQueryDTO query)
        {
            return ApiResultArgs(await service.GetInstitutionListAsync(query), APIHttpType.HttpGet);
        }

        /// <summary>
        /// Returns one institution of the parish.
        /// </summary>
        /// <remarks>
        /// Purpose: Fill the edit form.
        /// Request Flow: Client API GET -> InstitutionController.GetInstitution() -> IInstitutionService.GetInstitutionByIdAsync() -> Database.
        /// Validation Details: FeatureAccessFilter checks the right on the feature.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls IInstitutionService.GetInstitutionByIdAsync().
        /// Response Details: Standard ResultArgs holding an InstitutionResult with status 200, or 401, 403, 404, 500.
        /// </remarks>
        /// <param name="id">The institution identifier.</param>
        /// <returns>The institution.</returns>
        /// <response code="200">The institution.</response>
        /// <response code="403">No right on the feature.</response>
        /// <response code="404">No such institution in the parish.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpGet]
        [ActionName(ApiActionName.Parish.GetInstitution)]
        [SwaggerOperation(Summary = ParishSwaggerOperationDocs.Institution.GetInstitutionSummary, Description = ParishSwaggerOperationDocs.Institution.GetInstitutionDescription)]
        public async Task<IActionResult> GetInstitution([FromQuery] int id)
        {
            return ApiResultArgs(await service.GetInstitutionByIdAsync(id), APIHttpType.HttpGet);
        }

        /// <summary>
        /// Returns the lists of the institution form and of the office bearer dialog.
        /// </summary>
        /// <remarks>
        /// Purpose: Fill the Country, State, Role and Member Type selects.
        /// Request Flow: Client API GET -> InstitutionController.GetInstitutionOptions() -> IInstitutionService.GetOptionsAsync() -> Database.
        /// Validation Details: FeatureAccessFilter checks the right on the feature.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls IInstitutionService.GetOptionsAsync().
        /// Response Details: Standard ResultArgs holding an InstitutionOptionsResult with status 200, or 401, 403, 500.
        /// </remarks>
        /// <returns>The lists.</returns>
        /// <response code="200">The lists.</response>
        /// <response code="403">No right on the feature.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpGet]
        [ActionName(ApiActionName.Parish.GetInstitutionOptions)]
        [SwaggerOperation(Summary = ParishSwaggerOperationDocs.Institution.GetInstitutionOptionsSummary, Description = ParishSwaggerOperationDocs.Institution.GetInstitutionOptionsDescription)]
        public async Task<IActionResult> GetInstitutionOptions()
        {
            return ApiResultArgs(await service.GetOptionsAsync(), APIHttpType.HttpGet);
        }

        #endregion GET Methods

        #region POST Methods

        /// <summary>
        /// Adds an institution to the parish.
        /// </summary>
        /// <remarks>
        /// Purpose: The Save button of the add form.
        /// Request Flow: Client API POST -> InstitutionController.SaveInstitution() -> IInstitutionService.AddInstitutionAsync() -> Database.
        /// Validation Details: InstitutionDTOValidator runs before the action; FeatureAccessFilter checks the Read/Write right on the feature.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls IInstitutionService.AddInstitutionAsync().
        /// Response Details: Standard ResultArgs holding the new identifier with status 201, or 400, 401, 403, 404, 409, 422, 500.
        /// </remarks>
        /// <param name="input">The form.</param>
        /// <returns>The new identifier.</returns>
        /// <response code="201">Saved.</response>
        /// <response code="400">A value is invalid.</response>
        /// <response code="403">No right to change the feature.</response>
        /// <response code="409">The code or the e-mail is used.</response>
        /// <response code="422">The state does not fit the country.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpPost]
        [ActionName(ApiActionName.Parish.SaveInstitution)]
        [SwaggerOperation(Summary = ParishSwaggerOperationDocs.Institution.SaveInstitutionSummary, Description = ParishSwaggerOperationDocs.Institution.SaveInstitutionDescription)]
        public async Task<IActionResult> SaveInstitution([FromBody] InstitutionDTO input)
        {
            return ApiResultArgs(await service.AddInstitutionAsync(input), APIHttpType.HttpPost);
        }

        #endregion POST Methods

        #region PUT Methods

        /// <summary>
        /// Updates an institution of the parish.
        /// </summary>
        /// <remarks>
        /// Purpose: The Save button of the edit form.
        /// Request Flow: Client API PUT -> InstitutionController.UpdateInstitution() -> IInstitutionService.UpdateInstitutionAsync() -> Database.
        /// Validation Details: InstitutionUpdateDTOValidator runs before the action; FeatureAccessFilter checks the Read/Write right on the feature.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls IInstitutionService.UpdateInstitutionAsync().
        /// Response Details: Standard ResultArgs with status 200, or 400, 401, 403, 404, 409, 422, 500.
        /// </remarks>
        /// <param name="input">The form with the identifier.</param>
        /// <returns>The outcome.</returns>
        /// <response code="200">Updated.</response>
        /// <response code="400">A value is invalid.</response>
        /// <response code="403">No right to change the feature.</response>
        /// <response code="404">No such institution in the parish.</response>
        /// <response code="409">The code or the e-mail is used.</response>
        /// <response code="422">The state does not fit the country.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpPut]
        [ActionName(ApiActionName.Parish.UpdateInstitution)]
        [SwaggerOperation(Summary = ParishSwaggerOperationDocs.Institution.UpdateInstitutionSummary, Description = ParishSwaggerOperationDocs.Institution.UpdateInstitutionDescription)]
        public async Task<IActionResult> UpdateInstitution([FromBody] InstitutionUpdateDTO input)
        {
            return ApiResultArgs(await service.UpdateInstitutionAsync(input), APIHttpType.HttpPut);
        }

        #endregion PUT Methods

        #region DELETE Methods

        /// <summary>
        /// Deletes an institution of the parish with its office bearers.
        /// </summary>
        /// <remarks>
        /// Purpose: The delete action of the grid.
        /// Request Flow: Client API DELETE -> InstitutionController.DeleteInstitution() -> IInstitutionService.DeleteInstitutionAsync() -> Database.
        /// Validation Details: FeatureAccessFilter checks the Read/Write right on the feature.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls IInstitutionService.DeleteInstitutionAsync().
        /// Response Details: Standard ResultArgs with status 200, or 401, 403, 404, 500.
        /// </remarks>
        /// <param name="id">The institution identifier.</param>
        /// <returns>The outcome.</returns>
        /// <response code="200">Deleted.</response>
        /// <response code="403">No right to change the feature.</response>
        /// <response code="404">No such institution in the parish.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpDelete]
        [ActionName(ApiActionName.Parish.DeleteInstitution)]
        [SwaggerOperation(Summary = ParishSwaggerOperationDocs.Institution.DeleteInstitutionSummary, Description = ParishSwaggerOperationDocs.Institution.DeleteInstitutionDescription)]
        public async Task<IActionResult> DeleteInstitution([FromQuery] int id)
        {
            return ApiResultArgs(await service.DeleteInstitutionAsync(id), APIHttpType.HttpDelete);
        }

        #endregion DELETE Methods
    }
}
