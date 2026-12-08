namespace CatholicConnect.Diocese.API.Controllers.Institution
{
    /// <summary>
    /// API controller for the institution register of the Diocese portal (menu Institutions, feature 73, phase IN0). The diocese reads every institution of the diocese and changes only the ones it owns (Diocese and Independent Catholic, decision IN6).
    /// Service Responsibility:
    /// - IInstitutionService (DPCommon) applies the business rules and returns ResultArgs; the diocese and the user are the token's, never a value of the request.
    /// </summary>
    /// <param name="service">The service of the controller.</param>
    /// <param name="invitationService">The service of the Institution portal access of the Admin (DPCommon, security review IN2).</param>
    [Authorize]
    [FeatureAccess(DioceseFeature.Institutions)]
    [ApiExplorerSettings(GroupName = SwaggerModuleDoc.Diocese)]
    [SwaggerTag(DioceseSwaggerOperationDocs.Institution.ControllerDescription)]
    public class InstitutionController(IInstitutionService service, IInstitutionInvitationService invitationService): BaseController
    {
        #region GET Methods

        /// <summary>
        /// Returns one page of the institutions of the signed-in user's diocese (server-side paging, search by name or code prefix, sort by name, type, owner, parish, establishedOn or status, optional owner kind, type and status filters).
        /// </summary>
        /// <remarks>
        /// Purpose: The Institutions list.
        /// Request Flow: Client API GET -> InstitutionController.GetInstitutions() -> IInstitutionService.GetListAsync() -> Database.
        /// Validation Details: The validator of the input runs before the action; FeatureAccessFilter checks the right on the Institutions menu entry.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls IInstitutionService.GetListAsync().
        /// Response Details: Standard ResultArgs with status 200, 400, 401, 403, 500.
        /// </remarks>
        /// <param name="query">The paging, search, sort, owner kind, type and status filters.</param>
        /// <returns>The outcome of the action.</returns>
        /// <response code="200">The page.</response>
        /// <response code="400">The query values are invalid.</response>
        /// <response code="403">No right on the menu entry.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpGet]
        [ActionName(ApiActionName.Diocese.GetInstitutions)]
        [SwaggerOperation(Summary = DioceseSwaggerOperationDocs.Institution.GetInstitutionsSummary, Description = DioceseSwaggerOperationDocs.Institution.GetInstitutionsDescription)]
        public async Task<IActionResult> GetInstitutions([FromQuery] InstitutionQueryDTO query)
        {
            return ApiResultArgs(await service.GetListAsync(query), APIHttpType.HttpGet);
        }

        /// <summary>
        /// Returns one institution of the signed-in user's diocese with its owner, parish, address, counts and whether the diocese may change it.
        /// </summary>
        /// <remarks>
        /// Purpose: The Institution Details page and the Edit Institution form.
        /// Request Flow: Client API GET -> InstitutionController.GetInstitution() -> IInstitutionService.GetByIdAsync() -> Database.
        /// Validation Details: FeatureAccessFilter checks the right on the Institutions menu entry.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls IInstitutionService.GetByIdAsync().
        /// Response Details: Standard ResultArgs with status 200, 401, 403, 404, 500.
        /// </remarks>
        /// <param name="id">The institution identifier.</param>
        /// <returns>The outcome of the action.</returns>
        /// <response code="200">The institution.</response>
        /// <response code="403">No right on the menu entry.</response>
        /// <response code="404">No such institution in the diocese.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpGet]
        [ActionName(ApiActionName.Diocese.GetInstitution)]
        [SwaggerOperation(Summary = DioceseSwaggerOperationDocs.Institution.GetInstitutionSummary, Description = DioceseSwaggerOperationDocs.Institution.GetInstitutionDescription)]
        public async Task<IActionResult> GetInstitution([FromQuery] int id)
        {
            return ApiResultArgs(await service.GetByIdAsync(id), APIHttpType.HttpGet);
        }

        /// <summary>
        /// Returns the active institution types, the live parishes of the signed-in user's diocese, the job role categories and the document types.
        /// </summary>
        /// <remarks>
        /// Purpose: The selects of the institution form and the filters of the list.
        /// Request Flow: Client API GET -> InstitutionController.GetInstitutionOptions() -> IInstitutionService.GetOptionsAsync() -> Database.
        /// Validation Details: FeatureAccessFilter checks the right on the Institutions menu entry.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls IInstitutionService.GetOptionsAsync().
        /// Response Details: Standard ResultArgs with status 200, 401, 403, 500.
        /// </remarks>
        /// <returns>The outcome of the action.</returns>
        /// <response code="200">The lists.</response>
        /// <response code="403">No right on the menu entry.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpGet]
        [ActionName(ApiActionName.Diocese.GetInstitutionOptions)]
        [SwaggerOperation(Summary = DioceseSwaggerOperationDocs.Institution.GetInstitutionOptionsSummary, Description = DioceseSwaggerOperationDocs.Institution.GetInstitutionOptionsDescription)]
        public async Task<IActionResult> GetInstitutionOptions()
        {
            return ApiResultArgs(await service.GetOptionsAsync(), APIHttpType.HttpGet);
        }

        /// <summary>
        /// Returns at most ten live institutions of the signed-in user's diocese whose name is the same as or similar to the name typed (St / Saint, punctuation and spaces ignored).
        /// </summary>
        /// <remarks>
        /// Purpose: The similar-name warning of the institution form (decision IN26).
        /// Request Flow: Client API GET -> InstitutionController.GetSimilarInstitutions() -> IInstitutionService.GetSimilarAsync() -> Database.
        /// Validation Details: The validator of the input runs before the action; FeatureAccessFilter checks the right on the Institutions menu entry.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls IInstitutionService.GetSimilarAsync().
        /// Response Details: Standard ResultArgs with status 200, 400, 401, 403, 500.
        /// </remarks>
        /// <param name="query">The name and the institution being edited.</param>
        /// <returns>The outcome of the action.</returns>
        /// <response code="200">The institutions.</response>
        /// <response code="400">The name is missing or too long.</response>
        /// <response code="403">No right on the menu entry.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpGet]
        [ActionName(ApiActionName.Diocese.GetSimilarInstitutions)]
        [SwaggerOperation(Summary = DioceseSwaggerOperationDocs.Institution.GetSimilarInstitutionsSummary, Description = DioceseSwaggerOperationDocs.Institution.GetSimilarInstitutionsDescription)]
        public async Task<IActionResult> GetSimilarInstitutions([FromQuery] InstitutionSimilarQueryDTO query)
        {
            return ApiResultArgs(await service.GetSimilarAsync(query), APIHttpType.HttpGet);
        }

        /// <summary>
        /// Returns the current administrators of an institution of the signed-in user's diocese and whether their sign-in account exists yet.
        /// </summary>
        /// <remarks>
        /// Purpose: The Administrators tab of the Institution Details page.
        /// Request Flow: Client API GET -> InstitutionController.GetInstitutionAdministrators() -> IInstitutionService.GetAdministratorsAsync() -> Database.
        /// Validation Details: FeatureAccessFilter checks the right on the Institutions menu entry.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls IInstitutionService.GetAdministratorsAsync().
        /// Response Details: Standard ResultArgs with status 200, 401, 403, 500.
        /// </remarks>
        /// <param name="id">The institution identifier.</param>
        /// <returns>The outcome of the action.</returns>
        /// <response code="200">The administrators.</response>
        /// <response code="403">No right on the menu entry.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpGet]
        [ActionName(ApiActionName.Diocese.GetInstitutionAdministrators)]
        [SwaggerOperation(Summary = DioceseSwaggerOperationDocs.Institution.GetInstitutionAdministratorsSummary, Description = DioceseSwaggerOperationDocs.Institution.GetInstitutionAdministratorsDescription)]
        public async Task<IActionResult> GetInstitutionAdministrators([FromQuery] int id)
        {
            return ApiResultArgs(await service.GetAdministratorsAsync(id), APIHttpType.HttpGet);
        }

        #endregion GET Methods

        #region POST Methods

        /// <summary>
        /// Adds an institution owned by the signed-in user's diocese or an Independent Catholic one, with the starter job roles of its type and, when given, its first administrator.
        /// </summary>
        /// <remarks>
        /// Purpose: The Save button of the Add Institution page.
        /// Request Flow: Client API POST -> InstitutionController.SaveInstitution() -> IInstitutionService.AddAsync() -> Database.
        /// Validation Details: The validator of the input runs before the action; FeatureAccessFilter checks the right on the Institutions menu entry.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls IInstitutionService.AddAsync().
        /// Response Details: Standard ResultArgs with status 201, 400, 401, 403, 409, 422, 500.
        /// </remarks>
        /// <param name="input">The owner fields and the first Admin.</param>
        /// <returns>The outcome of the action.</returns>
        /// <response code="201">Saved.</response>
        /// <response code="400">The form values are invalid.</response>
        /// <response code="403">No Read/Write right on the menu entry.</response>
        /// <response code="409">The name is used in the diocese.</response>
        /// <response code="422">The type or the parish is not valid.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpPost]
        [ActionName(ApiActionName.Diocese.SaveInstitution)]
        [SwaggerOperation(Summary = DioceseSwaggerOperationDocs.Institution.SaveInstitutionSummary, Description = DioceseSwaggerOperationDocs.Institution.SaveInstitutionDescription)]
        public async Task<IActionResult> SaveInstitution([FromBody] InstitutionDTO input)
        {
            return ApiResultArgs(await service.AddAsync(input), APIHttpType.HttpPost);
        }

        #endregion POST Methods

        #region PUT Methods

        /// <summary>
        /// Updates the owner fields of an institution the signed-in user's diocese owns; the institution's own fields are kept by the institution.
        /// </summary>
        /// <remarks>
        /// Purpose: The Save button of the Edit Institution page.
        /// Request Flow: Client API PUT -> InstitutionController.UpdateInstitution() -> IInstitutionService.UpdateAsync() -> Database.
        /// Validation Details: The validator of the input runs before the action; FeatureAccessFilter checks the right on the Institutions menu entry.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls IInstitutionService.UpdateAsync().
        /// Response Details: Standard ResultArgs with status 200, 400, 401, 403, 404, 409, 422, 500.
        /// </remarks>
        /// <param name="input">The institution and its owner fields.</param>
        /// <returns>The outcome of the action.</returns>
        /// <response code="200">Updated.</response>
        /// <response code="400">The form values are invalid.</response>
        /// <response code="403">The institution is owned by a parish or a congregation.</response>
        /// <response code="403">No Read/Write right on the menu entry.</response>
        /// <response code="404">No such institution in the diocese.</response>
        /// <response code="409">The name is used in the diocese.</response>
        /// <response code="422">The type or the parish is not valid.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpPut]
        [ActionName(ApiActionName.Diocese.UpdateInstitution)]
        [SwaggerOperation(Summary = DioceseSwaggerOperationDocs.Institution.UpdateInstitutionSummary, Description = DioceseSwaggerOperationDocs.Institution.UpdateInstitutionDescription)]
        public async Task<IActionResult> UpdateInstitution([FromBody] InstitutionUpdateDTO input)
        {
            return ApiResultArgs(await service.UpdateAsync(input), APIHttpType.HttpPut);
        }

        /// <summary>
        /// Closes an institution the signed-in user's diocese owns, with the closing date and reason; it stays in the register as closed.
        /// </summary>
        /// <remarks>
        /// Purpose: The Close Institution dialog (decision IN21).
        /// Request Flow: Client API PUT -> InstitutionController.CloseInstitution() -> IInstitutionService.CloseAsync() -> Database.
        /// Validation Details: The validator of the input runs before the action; FeatureAccessFilter checks the right on the Institutions menu entry.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls IInstitutionService.CloseAsync().
        /// Response Details: Standard ResultArgs with status 200, 400, 401, 403, 404, 409, 500.
        /// </remarks>
        /// <param name="input">The institution, the date and the reason.</param>
        /// <returns>The outcome of the action.</returns>
        /// <response code="200">Closed.</response>
        /// <response code="400">The values are invalid.</response>
        /// <response code="403">The institution is owned by a parish or a congregation.</response>
        /// <response code="403">No Read/Write right on the menu entry.</response>
        /// <response code="404">No such institution in the diocese.</response>
        /// <response code="409">Already closed.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpPut]
        [ActionName(ApiActionName.Diocese.CloseInstitution)]
        [SwaggerOperation(Summary = DioceseSwaggerOperationDocs.Institution.CloseInstitutionSummary, Description = DioceseSwaggerOperationDocs.Institution.CloseInstitutionDescription)]
        public async Task<IActionResult> CloseInstitution([FromBody] InstitutionCloseDTO input)
        {
            return ApiResultArgs(await service.CloseAsync(input), APIHttpType.HttpPut);
        }

        /// <summary>
        /// Reopens a closed institution the signed-in user's diocese owns.
        /// </summary>
        /// <remarks>
        /// Purpose: The Reopen action of the Institution Details page.
        /// Request Flow: Client API PUT -> InstitutionController.ReopenInstitution() -> IInstitutionService.ReopenAsync() -> Database.
        /// Validation Details: FeatureAccessFilter checks the right on the Institutions menu entry.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls IInstitutionService.ReopenAsync().
        /// Response Details: Standard ResultArgs with status 200, 401, 403, 404, 409, 500.
        /// </remarks>
        /// <param name="id">The institution identifier.</param>
        /// <returns>The outcome of the action.</returns>
        /// <response code="200">Reopened.</response>
        /// <response code="403">The institution is owned by a parish or a congregation.</response>
        /// <response code="403">No Read/Write right on the menu entry.</response>
        /// <response code="404">No such institution in the diocese.</response>
        /// <response code="409">Not closed.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpPut]
        [ActionName(ApiActionName.Diocese.ReopenInstitution)]
        [SwaggerOperation(Summary = DioceseSwaggerOperationDocs.Institution.ReopenInstitutionSummary, Description = DioceseSwaggerOperationDocs.Institution.ReopenInstitutionDescription)]
        public async Task<IActionResult> ReopenInstitution([FromQuery] int id)
        {
            return ApiResultArgs(await service.ReopenAsync(id), APIHttpType.HttpPut);
        }

        /// <summary>
        /// Revokes the Institution portal access of the current administrators (no staffId) or of one staff member of an institution the signed-in user's diocese owns.
        /// </summary>
        /// <remarks>
        /// Purpose: The Revoke Access action of the Administrators tab of the Institution Details page (security review, IN2).
        /// Request Flow: Client API PUT -> InstitutionController.RevokeInstitutionAdministrator() -> IInstitutionInvitationService.RevokeAdminAsync() -> Database.
        /// Validation Details: The validator of the input runs before the action; FeatureAccessFilter checks the right on the Institutions menu entry.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls IInstitutionInvitationService.RevokeAdminAsync().
        /// Response Details: Standard ResultArgs with status 200, 400, 401, 403, 404, 409, 500.
        /// </remarks>
        /// <param name="input">The institution and the optional staff row.</param>
        /// <returns>The outcome of the action.</returns>
        /// <response code="200">Revoked.</response>
        /// <response code="400">The values are invalid.</response>
        /// <response code="403">The institution belongs to another owner, or no Read/Write right on the menu entry.</response>
        /// <response code="404">No such institution.</response>
        /// <response code="409">The person has no Institution portal access.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpPut]
        [ActionName(ApiActionName.Diocese.RevokeInstitutionAdministrator)]
        [SwaggerOperation(Summary = DioceseSwaggerOperationDocs.Institution.RevokeInstitutionAdministratorSummary, Description = DioceseSwaggerOperationDocs.Institution.RevokeInstitutionAdministratorDescription)]
        public async Task<IActionResult> RevokeInstitutionAdministrator([FromBody] InstitutionAdministratorRevokeDTO input)
        {
            return ApiResultArgs(await invitationService.RevokeAdminAsync(input), APIHttpType.HttpPut);
        }

        /// <summary>
        /// Names a new administrator of an open institution the signed-in user's diocese owns: the current administrators lose the access and are ended, the new one is added and invited.
        /// </summary>
        /// <remarks>
        /// Purpose: The Replace Admin action of the Administrators tab of the Institution Details page (security review, IN2).
        /// Request Flow: Client API PUT -> InstitutionController.ReplaceInstitutionAdministrator() -> IInstitutionInvitationService.ReplaceAdminAsync() -> Database.
        /// Validation Details: The validator of the input runs before the action; FeatureAccessFilter checks the right on the Institutions menu entry.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls IInstitutionInvitationService.ReplaceAdminAsync().
        /// Response Details: Standard ResultArgs with status 200, 400, 401, 403, 404, 409, 500.
        /// </remarks>
        /// <param name="input">The institution and the new administrator.</param>
        /// <returns>The outcome of the action.</returns>
        /// <response code="200">Updated; the new administrator is invited.</response>
        /// <response code="400">The values are invalid.</response>
        /// <response code="403">The institution belongs to another owner, or no Read/Write right on the menu entry.</response>
        /// <response code="404">No such institution.</response>
        /// <response code="409">The institution is closed, or the person already holds the job role there.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpPut]
        [ActionName(ApiActionName.Diocese.ReplaceInstitutionAdministrator)]
        [SwaggerOperation(Summary = DioceseSwaggerOperationDocs.Institution.ReplaceInstitutionAdministratorSummary, Description = DioceseSwaggerOperationDocs.Institution.ReplaceInstitutionAdministratorDescription)]
        public async Task<IActionResult> ReplaceInstitutionAdministrator([FromBody] InstitutionAdministratorReplaceDTO input)
        {
            return ApiResultArgs(await invitationService.ReplaceAdminAsync(input), APIHttpType.HttpPut);
        }

        #endregion PUT Methods

        #region DELETE Methods

        /// <summary>
        /// Deletes an institution the signed-in user's diocese owns and that has no current staff other than its administrator (an institution with staff is closed instead).
        /// </summary>
        /// <remarks>
        /// Purpose: The Delete action of the Institutions list.
        /// Request Flow: Client API DELETE -> InstitutionController.DeleteInstitution() -> IInstitutionService.DeleteAsync() -> Database.
        /// Validation Details: FeatureAccessFilter checks the right on the Institutions menu entry.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls IInstitutionService.DeleteAsync().
        /// Response Details: Standard ResultArgs with status 200, 401, 403, 404, 409, 500.
        /// </remarks>
        /// <param name="id">The institution identifier.</param>
        /// <returns>The outcome of the action.</returns>
        /// <response code="200">Deleted.</response>
        /// <response code="403">The institution is owned by a parish or a congregation.</response>
        /// <response code="403">No Read/Write right on the menu entry.</response>
        /// <response code="404">No such institution in the diocese.</response>
        /// <response code="409">The institution has current staff.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpDelete]
        [ActionName(ApiActionName.Diocese.DeleteInstitution)]
        [SwaggerOperation(Summary = DioceseSwaggerOperationDocs.Institution.DeleteInstitutionSummary, Description = DioceseSwaggerOperationDocs.Institution.DeleteInstitutionDescription)]
        public async Task<IActionResult> DeleteInstitution([FromQuery] int id)
        {
            return ApiResultArgs(await service.DeleteAsync(id), APIHttpType.HttpDelete);
        }

        #endregion DELETE Methods
    }
}
