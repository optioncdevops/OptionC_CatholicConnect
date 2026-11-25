namespace CatholicConnect.Diocese.API.Controllers.Congregation
{
    /// <summary>
    /// The shared actions of the absence controllers of the Religious Men and Religious Women Congregations menus (decisions RC8 and RC11). Each derived controller fixes
    /// the type and carries its own menu feature (71 or 72).
    /// Service Responsibility:
    /// - ICongregationAbsenceService (DPCommon) applies the business rules and returns ResultArgs; the diocese and the user are the token's, the type the controller's.
    /// </summary>
    /// <param name="service">The congregation absence service.</param>
    /// <param name="type">The type of the derived controller.</param>
    public abstract class CongregationAbsenceControllerBase(ICongregationAbsenceService service, CongregationType type): BaseController
    {
        #region GET Methods

        /// <summary>
        /// Returns one page of the absences of a congregation (every member) or of one member, of the type in the signed-in user's diocese.
        /// </summary>
        /// <remarks>
        /// Purpose: The Away And Abroad tab of Congregation Details and of Member Details.
        /// Request Flow: Client API GET -> {Men|Women}CongregationAbsenceController.GetAbsences() -> ICongregationAbsenceService.GetListAsync() -> Database.
        /// Validation Details: CongregationAbsenceQueryDTOValidator runs before the action; FeatureAccessFilter checks the right on the menu entry of the type.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls ICongregationAbsenceService.GetListAsync() with the type.
        /// Response Details: Standard ResultArgs holding a PagedResult of CongregationAbsenceListResult with status 200, or 400, 401, 403, 500.
        /// </remarks>
        /// <param name="query">The presence or the member, paging, search, sort and the status filter.</param>
        /// <returns>The page and the total count.</returns>
        /// <response code="200">The page.</response>
        /// <response code="400">The query values are invalid.</response>
        /// <response code="403">No right on the menu entry.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpGet]
        [ActionName(ApiActionName.Diocese.GetAbsences)]
        [SwaggerOperation(Summary = DioceseSwaggerOperationDocs.CongregationAbsence.GetAbsencesSummary, Description = DioceseSwaggerOperationDocs.CongregationAbsence.GetAbsencesDescription)]
        public async Task<IActionResult> GetAbsences([FromQuery] CongregationAbsenceQueryDTO query)
        {
            return ApiResultArgs(await service.GetListAsync(type, query), APIHttpType.HttpGet);
        }

        /// <summary>
        /// Returns one absence of a member of a congregation of the type in the signed-in user's diocese.
        /// </summary>
        /// <remarks>
        /// Purpose: The Edit Absence dialog.
        /// Request Flow: Client API GET -> {Men|Women}CongregationAbsenceController.GetAbsence() -> ICongregationAbsenceService.GetByIdAsync() -> Database.
        /// Validation Details: FeatureAccessFilter checks the right on the menu entry of the type.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls ICongregationAbsenceService.GetByIdAsync() with the type.
        /// Response Details: Standard ResultArgs holding a CongregationAbsenceDetailResult with status 200, or 401, 403, 404, 500.
        /// </remarks>
        /// <param name="id">The absence identifier.</param>
        /// <returns>The absence.</returns>
        /// <response code="200">The absence.</response>
        /// <response code="403">No right on the menu entry.</response>
        /// <response code="404">No such absence of the type in the diocese.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpGet]
        [ActionName(ApiActionName.Diocese.GetAbsence)]
        [SwaggerOperation(Summary = DioceseSwaggerOperationDocs.CongregationAbsence.GetAbsenceSummary, Description = DioceseSwaggerOperationDocs.CongregationAbsence.GetAbsenceDescription)]
        public async Task<IActionResult> GetAbsence([FromQuery] int id)
        {
            return ApiResultArgs(await service.GetByIdAsync(type, id), APIHttpType.HttpGet);
        }

        /// <summary>
        /// Returns the purposes, the countries and the country of the signed-in user's diocese.
        /// </summary>
        /// <remarks>
        /// Purpose: The Purpose and Country selects of the absence dialog.
        /// Request Flow: Client API GET -> {Men|Women}CongregationAbsenceController.GetAbsenceOptions() -> ICongregationAbsenceService.GetOptionsAsync() -> Database.
        /// Validation Details: FeatureAccessFilter checks the right on the menu entry of the type.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls ICongregationAbsenceService.GetOptionsAsync() with the type.
        /// Response Details: Standard ResultArgs holding a CongregationAbsenceOptionsResult with status 200, or 401, 403, 500.
        /// </remarks>
        /// <returns>The options.</returns>
        /// <response code="200">The options.</response>
        /// <response code="403">No right on the menu entry.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpGet]
        [ActionName(ApiActionName.Diocese.GetAbsenceOptions)]
        [SwaggerOperation(Summary = DioceseSwaggerOperationDocs.CongregationAbsence.GetAbsenceOptionsSummary, Description = DioceseSwaggerOperationDocs.CongregationAbsence.GetAbsenceOptionsDescription)]
        public async Task<IActionResult> GetAbsenceOptions()
        {
            return ApiResultArgs(await service.GetOptionsAsync(type), APIHttpType.HttpGet);
        }

        #endregion GET Methods

        #region POST Methods

        /// <summary>
        /// Adds an absence to a member of a congregation of the type in the signed-in user's diocese.
        /// </summary>
        /// <remarks>
        /// Purpose: The Save button of the Add Absence dialog.
        /// Request Flow: Client API POST -> {Men|Women}CongregationAbsenceController.SaveAbsence() -> ICongregationAbsenceService.AddAsync() -> Database.
        /// Validation Details: CongregationAbsenceDTOValidator runs before the action; FeatureAccessFilter checks the Read/Write right on the menu entry of the type.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls ICongregationAbsenceService.AddAsync() with the type.
        /// Response Details: Standard ResultArgs holding the new identifier with status 201, or 400, 401, 403, 404, 409, 422, 500.
        /// </remarks>
        /// <param name="input">The member and the absence fields.</param>
        /// <returns>The new identifier.</returns>
        /// <response code="201">Saved.</response>
        /// <response code="400">A value is invalid.</response>
        /// <response code="403">No right to change the menu entry.</response>
        /// <response code="404">No such member of the type in the diocese.</response>
        /// <response code="409">The absence overlaps another absence of the member.</response>
        /// <response code="422">The purpose or the country is not valid.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpPost]
        [ActionName(ApiActionName.Diocese.SaveAbsence)]
        [SwaggerOperation(Summary = DioceseSwaggerOperationDocs.CongregationAbsence.SaveAbsenceSummary, Description = DioceseSwaggerOperationDocs.CongregationAbsence.SaveAbsenceDescription)]
        public async Task<IActionResult> SaveAbsence([FromBody] CongregationAbsenceDTO input)
        {
            return ApiResultArgs(await service.AddAsync(type, input), APIHttpType.HttpPost);
        }

        #endregion POST Methods

        #region PUT Methods

        /// <summary>
        /// Updates an absence of a member of a congregation of the type in the signed-in user's diocese.
        /// </summary>
        /// <remarks>
        /// Purpose: The Save button of the Edit Absence dialog.
        /// Request Flow: Client API PUT -> {Men|Women}CongregationAbsenceController.UpdateAbsence() -> ICongregationAbsenceService.UpdateAsync() -> Database.
        /// Validation Details: CongregationAbsenceUpdateDTOValidator runs before the action; FeatureAccessFilter checks the Read/Write right on the menu entry of the type.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls ICongregationAbsenceService.UpdateAsync() with the type.
        /// Response Details: Standard ResultArgs with status 200, or 400, 401, 403, 404, 409, 422, 500.
        /// </remarks>
        /// <param name="input">The absence and its fields.</param>
        /// <returns>The outcome.</returns>
        /// <response code="200">Updated.</response>
        /// <response code="400">A value is invalid.</response>
        /// <response code="403">No right to change the menu entry.</response>
        /// <response code="404">No such absence of the type in the diocese.</response>
        /// <response code="409">The absence overlaps another absence of the member.</response>
        /// <response code="422">The purpose or the country is not valid.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpPut]
        [ActionName(ApiActionName.Diocese.UpdateAbsence)]
        [SwaggerOperation(Summary = DioceseSwaggerOperationDocs.CongregationAbsence.UpdateAbsenceSummary, Description = DioceseSwaggerOperationDocs.CongregationAbsence.UpdateAbsenceDescription)]
        public async Task<IActionResult> UpdateAbsence([FromBody] CongregationAbsenceUpdateDTO input)
        {
            return ApiResultArgs(await service.UpdateAsync(type, input), APIHttpType.HttpPut);
        }

        /// <summary>
        /// Records the return of an absence of a member of a congregation of the type in the signed-in user's diocese.
        /// </summary>
        /// <remarks>
        /// Purpose: The Save button of the Record Return dialog.
        /// Request Flow: Client API PUT -> {Men|Women}CongregationAbsenceController.RecordReturn() -> ICongregationAbsenceService.RecordReturnAsync() -> Database.
        /// Validation Details: CongregationAbsenceReturnDTOValidator runs before the action; FeatureAccessFilter checks the Read/Write right on the menu entry of the type.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls ICongregationAbsenceService.RecordReturnAsync() with the type.
        /// Response Details: Standard ResultArgs with status 200, or 400, 401, 403, 404, 409, 500.
        /// </remarks>
        /// <param name="input">The absence and its return date.</param>
        /// <returns>The outcome.</returns>
        /// <response code="200">Recorded.</response>
        /// <response code="400">The return date is missing, in the future or before the start.</response>
        /// <response code="403">No right to change the menu entry.</response>
        /// <response code="404">No such absence of the type in the diocese.</response>
        /// <response code="409">The return was already recorded, or it overlaps a later absence.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpPut]
        [ActionName(ApiActionName.Diocese.RecordReturn)]
        [SwaggerOperation(Summary = DioceseSwaggerOperationDocs.CongregationAbsence.RecordReturnSummary, Description = DioceseSwaggerOperationDocs.CongregationAbsence.RecordReturnDescription)]
        public async Task<IActionResult> RecordReturn([FromBody] CongregationAbsenceReturnDTO input)
        {
            return ApiResultArgs(await service.RecordReturnAsync(type, input), APIHttpType.HttpPut);
        }

        #endregion PUT Methods

        #region DELETE Methods

        /// <summary>
        /// Deletes an absence of a member of a congregation of the type in the signed-in user's diocese.
        /// </summary>
        /// <remarks>
        /// Purpose: The Delete action of the Away And Abroad tabs (an absence entered by mistake).
        /// Request Flow: Client API DELETE -> {Men|Women}CongregationAbsenceController.DeleteAbsence() -> ICongregationAbsenceService.DeleteAsync() -> Database.
        /// Validation Details: FeatureAccessFilter checks the Read/Write right on the menu entry of the type.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls ICongregationAbsenceService.DeleteAsync() with the type.
        /// Response Details: Standard ResultArgs with status 200, or 401, 403, 404, 500.
        /// </remarks>
        /// <param name="id">The absence identifier.</param>
        /// <returns>The outcome.</returns>
        /// <response code="200">Deleted.</response>
        /// <response code="403">No right to change the menu entry.</response>
        /// <response code="404">No such absence of the type in the diocese.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpDelete]
        [ActionName(ApiActionName.Diocese.DeleteAbsence)]
        [SwaggerOperation(Summary = DioceseSwaggerOperationDocs.CongregationAbsence.DeleteAbsenceSummary, Description = DioceseSwaggerOperationDocs.CongregationAbsence.DeleteAbsenceDescription)]
        public async Task<IActionResult> DeleteAbsence([FromQuery] int id)
        {
            return ApiResultArgs(await service.DeleteAsync(type, id), APIHttpType.HttpDelete);
        }

        #endregion DELETE Methods
    }
}
