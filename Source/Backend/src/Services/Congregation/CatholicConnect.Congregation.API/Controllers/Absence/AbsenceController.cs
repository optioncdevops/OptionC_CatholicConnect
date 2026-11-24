namespace CatholicConnect.Congregation.API.Controllers.Absence
{
    /// <summary>
    /// API controller of the away and abroad records of the Congregation portal (Religious Congregations RC7). Every action needs a Congregation token and an active
    /// congregation account, checked fresh by FeatureAccessFilter; the scope comes from the token (a Local Superior: the current residents of the house).
    /// Service Responsibility:
    /// - IAbsenceService applies the rules and returns ResultArgs.
    /// </summary>
    [Authorize]
    [FeatureAccess(CongregationFeature.AwayAndAbroad)]
    [ApiExplorerSettings(GroupName = SwaggerModuleDoc.Congregation)]
    [SwaggerTag(CongregationSwaggerOperationDocs.Absence.ControllerDescription)]
    public class AbsenceController(IAbsenceService service): BaseController
    {
        #region GET Methods

        /// <summary>
        /// Returns one page of the absences in the account's scope.
        /// </summary>
        /// <remarks>
        /// Purpose: The Away And Abroad page and the tab of Member Details.
        /// Request Flow: Client API GET -> AbsenceController.GetAbsences() -> IAbsenceService.GetAbsenceListAsync() -> Database.
        /// Validation Details: AbsenceQueryDTOValidator runs before the action; FeatureAccessFilter checks the account.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls IAbsenceService.GetAbsenceListAsync().
        /// Response Details: Standard ResultArgs holding a PagedResult of AbsenceResult with status 200, or 400, 401, 500.
        /// </remarks>
        /// <param name="query">The paging, search, sort and filter values.</param>
        /// <returns>The outcome.</returns>
        /// <response code="200">The page.</response>
        /// <response code="400">The query values are invalid.</response>
        /// <response code="401">No valid Congregation token, or the account is no longer active.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpGet]
        [ActionName(ApiActionName.Congregation.GetAbsences)]
        [SwaggerOperation(Summary = CongregationSwaggerOperationDocs.Absence.GetAbsencesSummary, Description = CongregationSwaggerOperationDocs.Absence.GetAbsencesDescription)]
        public async Task<IActionResult> GetAbsences([FromQuery] AbsenceQueryDTO query)
        {
            return ApiResultArgs(await service.GetAbsenceListAsync(query), APIHttpType.HttpGet);
        }

        /// <summary>
        /// Returns one absence in scope.
        /// </summary>
        /// <remarks>
        /// Purpose: Fill the Edit Absence dialog.
        /// Request Flow: Client API GET -> AbsenceController.GetAbsence() -> IAbsenceService.GetAbsenceByIdAsync() -> Database.
        /// Validation Details: FeatureAccessFilter checks the account.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls IAbsenceService.GetAbsenceByIdAsync().
        /// Response Details: Standard ResultArgs holding a AbsenceResult with status 200, or 401, 404, 500.
        /// </remarks>
        /// <param name="id">The absence identifier.</param>
        /// <returns>The outcome.</returns>
        /// <response code="200">The absence.</response>
        /// <response code="401">No valid Congregation token, or the account is no longer active.</response>
        /// <response code="404">No such absence in scope.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpGet]
        [ActionName(ApiActionName.Congregation.GetAbsence)]
        [SwaggerOperation(Summary = CongregationSwaggerOperationDocs.Absence.GetAbsenceSummary, Description = CongregationSwaggerOperationDocs.Absence.GetAbsenceDescription)]
        public async Task<IActionResult> GetAbsence([FromQuery] int id)
        {
            return ApiResultArgs(await service.GetAbsenceByIdAsync(id), APIHttpType.HttpGet);
        }

        /// <summary>
        /// Returns the purposes, the countries and the country of a presence's diocese.
        /// </summary>
        /// <remarks>
        /// Purpose: The selects of the absence dialog.
        /// Request Flow: Client API GET -> AbsenceController.GetAbsenceOptions() -> IAbsenceService.GetAbsenceOptionsAsync() -> Database.
        /// Validation Details: AbsenceOptionQueryDTOValidator runs before the action; FeatureAccessFilter checks the account.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls IAbsenceService.GetAbsenceOptionsAsync().
        /// Response Details: Standard ResultArgs holding a CongregationAbsenceOptionsResult with status 200, or 400, 401, 500.
        /// </remarks>
        /// <param name="query">The optional presence.</param>
        /// <returns>The outcome.</returns>
        /// <response code="200">The options.</response>
        /// <response code="400">The query values are invalid.</response>
        /// <response code="401">No valid Congregation token, or the account is no longer active.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpGet]
        [ActionName(ApiActionName.Congregation.GetAbsenceOptions)]
        [SwaggerOperation(Summary = CongregationSwaggerOperationDocs.Absence.GetAbsenceOptionsSummary, Description = CongregationSwaggerOperationDocs.Absence.GetAbsenceOptionsDescription)]
        public async Task<IActionResult> GetAbsenceOptions([FromQuery] AbsenceOptionQueryDTO query)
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
        /// Request Flow: Client API POST -> AbsenceController.SaveAbsence() -> IAbsenceService.AddAbsenceAsync() -> Database.
        /// Validation Details: CongregationAbsenceDTOValidator runs before the action; FeatureAccessFilter checks the account.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls IAbsenceService.AddAbsenceAsync().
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
        [ActionName(ApiActionName.Congregation.SaveAbsence)]
        [SwaggerOperation(Summary = CongregationSwaggerOperationDocs.Absence.SaveAbsenceSummary, Description = CongregationSwaggerOperationDocs.Absence.SaveAbsenceDescription)]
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
        /// Request Flow: Client API PUT -> AbsenceController.UpdateAbsence() -> IAbsenceService.UpdateAbsenceAsync() -> Database.
        /// Validation Details: CongregationAbsenceUpdateDTOValidator runs before the action; FeatureAccessFilter checks the account.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls IAbsenceService.UpdateAbsenceAsync().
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
        [ActionName(ApiActionName.Congregation.UpdateAbsence)]
        [SwaggerOperation(Summary = CongregationSwaggerOperationDocs.Absence.UpdateAbsenceSummary, Description = CongregationSwaggerOperationDocs.Absence.UpdateAbsenceDescription)]
        public async Task<IActionResult> UpdateAbsence([FromBody] CongregationAbsenceUpdateDTO input)
        {
            return ApiResultArgs(await service.UpdateAbsenceAsync(input), APIHttpType.HttpPut);
        }

        /// <summary>
        /// Records the return of an absence in scope.
        /// </summary>
        /// <remarks>
        /// Purpose: The Record Return dialog.
        /// Request Flow: Client API PUT -> AbsenceController.RecordReturn() -> IAbsenceService.RecordReturnAsync() -> Database.
        /// Validation Details: CongregationAbsenceReturnDTOValidator runs before the action; FeatureAccessFilter checks the account.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls IAbsenceService.RecordReturnAsync().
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
        [ActionName(ApiActionName.Congregation.RecordReturn)]
        [SwaggerOperation(Summary = CongregationSwaggerOperationDocs.Absence.RecordReturnSummary, Description = CongregationSwaggerOperationDocs.Absence.RecordReturnDescription)]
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
        /// Request Flow: Client API DELETE -> AbsenceController.DeleteAbsence() -> IAbsenceService.DeleteAbsenceAsync() -> Database.
        /// Validation Details: FeatureAccessFilter checks the account.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls IAbsenceService.DeleteAbsenceAsync().
        /// Response Details: Standard ResultArgs holding status 200, or 401, 404, 500.
        /// </remarks>
        /// <param name="id">The absence identifier.</param>
        /// <returns>The outcome.</returns>
        /// <response code="200">Deleted.</response>
        /// <response code="401">No valid Congregation token, or the account is no longer active.</response>
        /// <response code="404">No such absence in scope.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpDelete]
        [ActionName(ApiActionName.Congregation.DeleteAbsence)]
        [SwaggerOperation(Summary = CongregationSwaggerOperationDocs.Absence.DeleteAbsenceSummary, Description = CongregationSwaggerOperationDocs.Absence.DeleteAbsenceDescription)]
        public async Task<IActionResult> DeleteAbsence([FromQuery] int id)
        {
            return ApiResultArgs(await service.DeleteAbsenceAsync(id), APIHttpType.HttpDelete);
        }

        #endregion DELETE Methods
    }
}
