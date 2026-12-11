namespace CatholicConnect.Parish.API.Controllers.Institution
{
    /// <summary>
    /// API controller for the supporting parishes of an institution of the Parish portal (menu Institutions, feature 100, decision IN12).
    /// Service Responsibility:
    /// - IInstitutionParishService (DPCommon) applies the business rules and returns ResultArgs; the diocese, the parish and the user are the token's, never a value of the request.
    /// </summary>
    /// <param name="service">The service of the controller.</param>
    [Authorize]
    [FeatureAccess(ParishFeature.Institutions)]
    [ApiExplorerSettings(GroupName = SwaggerModuleDoc.Parish)]
    [SwaggerTag(ParishSwaggerOperationDocs.InstitutionParish.ControllerDescription)]
    public class InstitutionParishController(IInstitutionParishService service): BaseController
    {
        #region GET Methods

        /// <summary>
        /// Returns the current and past supporting parishes of an institution the signed-in user's parish reads, current ones first.
        /// </summary>
        /// <remarks>
        /// Purpose: The Supporting Parishes tab of the Institution Details page.
        /// Request Flow: Client API GET -> InstitutionParishController.GetSupportingParishes() -> IInstitutionParishService.GetListAsync() -> Database.
        /// Validation Details: FeatureAccessFilter checks the right on the Institutions menu entry.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls IInstitutionParishService.GetListAsync().
        /// Response Details: Standard ResultArgs with status 200, 401, 403, 500.
        /// </remarks>
        /// <param name="institutionId">The institution identifier.</param>
        /// <returns>The outcome of the action.</returns>
        /// <response code="200">The links.</response>
        /// <response code="403">No right on the menu entry.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpGet]
        [ActionName(ApiActionName.Parish.GetSupportingParishes)]
        [SwaggerOperation(Summary = ParishSwaggerOperationDocs.InstitutionParish.GetSupportingParishesSummary, Description = ParishSwaggerOperationDocs.InstitutionParish.GetSupportingParishesDescription)]
        public async Task<IActionResult> GetSupportingParishes([FromQuery] int institutionId)
        {
            return ApiResultArgs(await service.GetListAsync(institutionId), APIHttpType.HttpGet);
        }

        #endregion GET Methods

        #region POST Methods

        /// <summary>
        /// Adds a parish of the diocese as a supporting parish of an institution the signed-in user's parish owns.
        /// </summary>
        /// <remarks>
        /// Purpose: The Save button of the Add Supporting Parish dialog.
        /// Request Flow: Client API POST -> InstitutionParishController.SaveSupportingParish() -> IInstitutionParishService.AddAsync() -> Database.
        /// Validation Details: The validator of the input runs before the action; FeatureAccessFilter checks the right on the Institutions menu entry.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls IInstitutionParishService.AddAsync().
        /// Response Details: Standard ResultArgs with status 201, 400, 401, 403, 404, 409, 422, 500.
        /// </remarks>
        /// <param name="input">The institution, the parish, the start date and the notes.</param>
        /// <returns>The outcome of the action.</returns>
        /// <response code="201">Saved.</response>
        /// <response code="400">The values are invalid.</response>
        /// <response code="403">The institution has another owner (the diocese, another parish or a congregation).</response>
        /// <response code="403">No Read/Write right on the menu entry.</response>
        /// <response code="404">No such institution the parish reads.</response>
        /// <response code="409">The parish already supports the institution.</response>
        /// <response code="422">The parish is not valid or owns the institution.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpPost]
        [ActionName(ApiActionName.Parish.SaveSupportingParish)]
        [SwaggerOperation(Summary = ParishSwaggerOperationDocs.InstitutionParish.SaveSupportingParishSummary, Description = ParishSwaggerOperationDocs.InstitutionParish.SaveSupportingParishDescription)]
        public async Task<IActionResult> SaveSupportingParish([FromBody] InstitutionParishDTO input)
        {
            return ApiResultArgs(await service.AddAsync(input), APIHttpType.HttpPost);
        }

        #endregion POST Methods

        #region PUT Methods

        /// <summary>
        /// Ends the support of a parish for an institution the signed-in user's parish owns.
        /// </summary>
        /// <remarks>
        /// Purpose: The End Support dialog of the Supporting Parishes tab.
        /// Request Flow: Client API PUT -> InstitutionParishController.EndSupportingParish() -> IInstitutionParishService.EndAsync() -> Database.
        /// Validation Details: The validator of the input runs before the action; FeatureAccessFilter checks the right on the Institutions menu entry.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls IInstitutionParishService.EndAsync().
        /// Response Details: Standard ResultArgs with status 200, 400, 401, 403, 404, 500.
        /// </remarks>
        /// <param name="input">The link and the end date.</param>
        /// <returns>The outcome of the action.</returns>
        /// <response code="200">Ended.</response>
        /// <response code="400">The values are invalid.</response>
        /// <response code="403">The institution has another owner (the diocese, another parish or a congregation).</response>
        /// <response code="403">No Read/Write right on the menu entry.</response>
        /// <response code="404">No such current link on an institution the parish reads.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpPut]
        [ActionName(ApiActionName.Parish.EndSupportingParish)]
        [SwaggerOperation(Summary = ParishSwaggerOperationDocs.InstitutionParish.EndSupportingParishSummary, Description = ParishSwaggerOperationDocs.InstitutionParish.EndSupportingParishDescription)]
        public async Task<IActionResult> EndSupportingParish([FromBody] InstitutionParishEndDTO input)
        {
            return ApiResultArgs(await service.EndAsync(input), APIHttpType.HttpPut);
        }

        #endregion PUT Methods

        #region DELETE Methods

        /// <summary>
        /// Deletes a supporting parish entered by mistake from an institution the signed-in user's parish owns.
        /// </summary>
        /// <remarks>
        /// Purpose: The Delete action of the Supporting Parishes tab.
        /// Request Flow: Client API DELETE -> InstitutionParishController.DeleteSupportingParish() -> IInstitutionParishService.DeleteAsync() -> Database.
        /// Validation Details: FeatureAccessFilter checks the right on the Institutions menu entry.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls IInstitutionParishService.DeleteAsync().
        /// Response Details: Standard ResultArgs with status 200, 401, 403, 404, 500.
        /// </remarks>
        /// <param name="id">The link identifier.</param>
        /// <returns>The outcome of the action.</returns>
        /// <response code="200">Deleted.</response>
        /// <response code="403">The institution has another owner (the diocese, another parish or a congregation).</response>
        /// <response code="403">No Read/Write right on the menu entry.</response>
        /// <response code="404">No such link on an institution the parish reads.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpDelete]
        [ActionName(ApiActionName.Parish.DeleteSupportingParish)]
        [SwaggerOperation(Summary = ParishSwaggerOperationDocs.InstitutionParish.DeleteSupportingParishSummary, Description = ParishSwaggerOperationDocs.InstitutionParish.DeleteSupportingParishDescription)]
        public async Task<IActionResult> DeleteSupportingParish([FromQuery] int id)
        {
            return ApiResultArgs(await service.DeleteAsync(id), APIHttpType.HttpDelete);
        }

        #endregion DELETE Methods
    }
}
