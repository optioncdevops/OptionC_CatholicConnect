namespace CatholicConnect.Diocese.API.Controllers.CongregationPortal
{
    /// <summary>
    /// API controller of the away and abroad records of the Congregation portal (Religious Congregations RC7). Every action needs a Congregation token and an active
    /// congregation account, checked fresh by CongregationAccessFilter; the scope comes from the token (a Local Superior: the current residents of the house).
    /// Service Responsibility:
    /// - IPortalAbsenceService applies the rules and returns ResultArgs.
    /// </summary>
    [Authorize(AuthenticationSchemes = CongregationAuthentication.Scheme)]
    [CongregationAccess]
    [ApiExplorerSettings(GroupName = SwaggerModuleDoc.Diocese)]
    [SwaggerTag(DioceseSwaggerOperationDocs.PortalAbsence.ControllerDescription)]
    public class PortalAbsenceController(IPortalAbsenceService service): BaseController
    {
        #region GET Methods

        /// <summary>
        /// Returns one page of the absences in the account's scope.
        /// </summary>
        /// <remarks>
        /// Purpose: The Away And Abroad page and the tab of Member Details.
        /// Request Flow: Client API GET -> PortalAbsenceController.GetAbsences() -> IPortalAbsenceService.GetAbsenceListAsync() -> Database.
        /// Validation Details: PortalAbsenceQueryDTOValidator runs before the action; CongregationAccessFilter checks the account.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls IPortalAbsenceService.GetAbsenceListAsync().
        /// Response Details: Standard ResultArgs holding a PagedResult of PortalAbsenceResult with status 200, or 400, 401, 500.
        /// </remarks>
        /// <param name="query">The paging, search, sort and filter values.</param>
        /// <returns>The outcome.</returns>
        /// <response code="200">The page.</response>
        /// <response code="400">The query values are invalid.</response>
        /// <response code="401">No valid Congregation token, or the account is no longer active.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpGet]
        [ActionName(ApiActionName.Diocese.GetAbsences)]
        [SwaggerOperation(Summary = DioceseSwaggerOperationDocs.PortalAbsence.GetAbsencesSummary, Description = DioceseSwaggerOperationDocs.PortalAbsence.GetAbsencesDescription)]
        public async Task<IActionResult> GetAbsences([FromQuery] PortalAbsenceQueryDTO query)
        {
            return ApiResultArgs(await service.GetAbsenceListAsync(query), APIHttpType.HttpGet);
        }

        /// <summary>
        /// Returns one absence in scope.
        /// </summary>
        /// <remarks>
        /// Purpose: Fill the Edit Absence dialog.
        /// Request Flow: Client API GET -> PortalAbsenceController.GetAbsence() -> IPortalAbsenceService.GetAbsenceByIdAsync() -> Database.
        /// Validation Details: CongregationAccessFilter checks the account.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls IPortalAbsenceService.GetAbsenceByIdAsync().
        /// Response Details: Standard ResultArgs holding a PortalAbsenceResult with status 200, or 401, 404, 500.
        /// </remarks>
        /// <param name="id">The absence identifier.</param>
        /// <returns>The outcome.</returns>
        /// <response code="200">The absence.</response>
        /// <response code="401">No valid Congregation token, or the account is no longer active.</response>
        /// <response code="404">No such absence in scope.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpGet]
        [ActionName(ApiActionName.Diocese.GetAbsence)]
        [SwaggerOperation(Summary = DioceseSwaggerOperationDocs.PortalAbsence.GetAbsenceSummary, Description = DioceseSwaggerOperationDocs.PortalAbsence.GetAbsenceDescription)]
        public async Task<IActionResult> GetAbsence([FromQuery] int id)
        {
            return ApiResultArgs(await service.GetAbsenceByIdAsync(id), APIHttpType.HttpGet);
        }

        /// <summary>
        /// Returns the purposes, the countries and the country of a presence's diocese.
        /// </summary>
        /// <remarks>
        /// Purpose: The selects of the absence dialog.
        /// Request Flow: Client API GET -> PortalAbsenceController.GetAbsenceOptions() -> IPortalAbsenceService.GetAbsenceOptionsAsync() -> Database.
        /// Validation Details: PortalAbsenceOptionQueryDTOValidator runs before the action; CongregationAccessFilter checks the account.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls IPortalAbsenceService.GetAbsenceOptionsAsync().
        /// Response Details: Standard ResultArgs holding a CongregationAbsenceOptionsResult with status 200, or 400, 401, 500.
        /// </remarks>
        /// <param name="query">The optional presence.</param>
        /// <returns>The outcome.</returns>
        /// <response code="200">The options.</response>
        /// <response code="400">The query values are invalid.</response>
        /// <response code="401">No valid Congregation token, or the account is no longer active.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpGet]
        [ActionName(ApiActionName.Diocese.GetAbsenceOptions)]
        [SwaggerOperation(Summary = DioceseSwaggerOperationDocs.PortalAbsence.GetAbsenceOptionsSummary, Description = DioceseSwaggerOperationDocs.PortalAbsence.GetAbsenceOptionsDescription)]
        public async Task<IActionResult> GetAbsenceOptions([FromQuery] PortalAbsenceOptionQueryDTO query)
        {
            return ApiResultArgs(await service.GetAbsenceOptionsAsync(query), APIHttpType.HttpGet);
        }

        #endregion GET Methods

        #region POST Methods

        /// <summary>
        /// Records an absence of a member in scope.
        /// </summary>
        /// <remarks>
        /// Purpose: The Add Absence dialog.
        /// Request Flow: Client API POST -> PortalAbsenceController.SaveAbsence() -> IPortalAbsenceService.AddAbsenceAsync() -> Database.
        /// Validation Details: CongregationAbsenceDTOValidator runs before the action; CongregationAccessFilter checks the account.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls IPortalAbsenceService.AddAbsenceAsync().
        /// Response Details: Standard ResultArgs holding the new id with status 201, or 400, 401, 404, 409, 422, 500.
        /// </remarks>
        /// <param name="input">The member and the absence fields.</param>
        /// <returns>The outcome.</returns>
        /// <response code="201">Created.</response>
        /// <response code="400">The form is invalid.</response>
        /// <response code="401">No valid Congregation token, or the account is no longer active.</response>
        /// <response code="404">No such member in scope.</response>
        /// <response code="409">The absence overlaps another one.</response>
        /// <response code="422">The purpose or the country is not valid.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpPost]
        [ActionName(ApiActionName.Diocese.SaveAbsence)]
        [SwaggerOperation(Summary = DioceseSwaggerOperationDocs.PortalAbsence.SaveAbsenceSummary, Description = DioceseSwaggerOperationDocs.PortalAbsence.SaveAbsenceDescription)]
        public async Task<IActionResult> SaveAbsence([FromBody] CongregationAbsenceDTO input)
        {
            return ApiResultArgs(await service.AddAbsenceAsync(input), APIHttpType.HttpPost);
        }

        #endregion POST Methods

        #region PUT Methods

        /// <summary>
        /// Updates an absence in scope.
        /// </summary>
        /// <remarks>
        /// Purpose: The Edit Absence dialog.
        /// Request Flow: Client API PUT -> PortalAbsenceController.UpdateAbsence() -> IPortalAbsenceService.UpdateAbsenceAsync() -> Database.
        /// Validation Details: CongregationAbsenceUpdateDTOValidator runs before the action; CongregationAccessFilter checks the account.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls IPortalAbsenceService.UpdateAbsenceAsync().
        /// Response Details: Standard ResultArgs holding status 200, or 400, 401, 404, 409, 422, 500.
        /// </remarks>
        /// <param name="input">The absence and its new fields.</param>
        /// <returns>The outcome.</returns>
        /// <response code="200">Updated.</response>
        /// <response code="400">The form is invalid.</response>
        /// <response code="401">No valid Congregation token, or the account is no longer active.</response>
        /// <response code="404">No such absence in scope.</response>
        /// <response code="409">The absence overlaps another one.</response>
        /// <response code="422">The purpose or the country is not valid.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpPut]
        [ActionName(ApiActionName.Diocese.UpdateAbsence)]
        [SwaggerOperation(Summary = DioceseSwaggerOperationDocs.PortalAbsence.UpdateAbsenceSummary, Description = DioceseSwaggerOperationDocs.PortalAbsence.UpdateAbsenceDescription)]
        public async Task<IActionResult> UpdateAbsence([FromBody] CongregationAbsenceUpdateDTO input)
        {
            return ApiResultArgs(await service.UpdateAbsenceAsync(input), APIHttpType.HttpPut);
        }

        /// <summary>
        /// Records the return of an absence in scope.
        /// </summary>
        /// <remarks>
        /// Purpose: The Record Return dialog.
        /// Request Flow: Client API PUT -> PortalAbsenceController.RecordReturn() -> IPortalAbsenceService.RecordReturnAsync() -> Database.
        /// Validation Details: CongregationAbsenceReturnDTOValidator runs before the action; CongregationAccessFilter checks the account.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls IPortalAbsenceService.RecordReturnAsync().
        /// Response Details: Standard ResultArgs holding status 200, or 400, 401, 404, 409, 500.
        /// </remarks>
        /// <param name="input">The absence and the return date.</param>
        /// <returns>The outcome.</returns>
        /// <response code="200">Return recorded.</response>
        /// <response code="400">The body is invalid.</response>
        /// <response code="401">No valid Congregation token, or the account is no longer active.</response>
        /// <response code="404">No such absence in scope.</response>
        /// <response code="409">The return is already recorded.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpPut]
        [ActionName(ApiActionName.Diocese.RecordReturn)]
        [SwaggerOperation(Summary = DioceseSwaggerOperationDocs.PortalAbsence.RecordReturnSummary, Description = DioceseSwaggerOperationDocs.PortalAbsence.RecordReturnDescription)]
        public async Task<IActionResult> RecordReturn([FromBody] CongregationAbsenceReturnDTO input)
        {
            return ApiResultArgs(await service.RecordReturnAsync(input), APIHttpType.HttpPut);
        }

        #endregion PUT Methods

        #region DELETE Methods

        /// <summary>
        /// Deletes an absence in scope.
        /// </summary>
        /// <remarks>
        /// Purpose: The Delete action of the absence rows.
        /// Request Flow: Client API DELETE -> PortalAbsenceController.DeleteAbsence() -> IPortalAbsenceService.DeleteAbsenceAsync() -> Database.
        /// Validation Details: CongregationAccessFilter checks the account.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls IPortalAbsenceService.DeleteAbsenceAsync().
        /// Response Details: Standard ResultArgs holding status 200, or 401, 404, 500.
        /// </remarks>
        /// <param name="id">The absence identifier.</param>
        /// <returns>The outcome.</returns>
        /// <response code="200">Deleted.</response>
        /// <response code="401">No valid Congregation token, or the account is no longer active.</response>
        /// <response code="404">No such absence in scope.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpDelete]
        [ActionName(ApiActionName.Diocese.DeleteAbsence)]
        [SwaggerOperation(Summary = DioceseSwaggerOperationDocs.PortalAbsence.DeleteAbsenceSummary, Description = DioceseSwaggerOperationDocs.PortalAbsence.DeleteAbsenceDescription)]
        public async Task<IActionResult> DeleteAbsence([FromQuery] int id)
        {
            return ApiResultArgs(await service.DeleteAbsenceAsync(id), APIHttpType.HttpDelete);
        }

        #endregion DELETE Methods
    }
}
