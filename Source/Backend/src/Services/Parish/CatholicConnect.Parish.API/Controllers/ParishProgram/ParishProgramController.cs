namespace CatholicConnect.Parish.API.Controllers.ParishProgram
{
    /// <summary>
    /// API controller for the programs of the Parish microservice (menu Programs, feature 106; the controller is not named Program because the Data Acquisition
    /// list of study programs owns that name).
    /// Service Responsibility:
    /// - IParishProgramService applies the business rules and returns ResultArgs; the parish and the user are the token's.
    /// </summary>
    /// <param name="service">The program service.</param>
    [Authorize]
    [FeatureAccess(ParishFeature.Programs)]
    [ApiExplorerSettings(GroupName = SwaggerModuleDoc.Parish)]
    [SwaggerTag(ParishSwaggerOperationDocs.ParishProgram.ControllerDescription)]
    public class ParishProgramController(IParishProgramService service): BaseController
    {
        #region GET Methods

        /// <summary>
        /// Returns one page of the programs.
        /// </summary>
        /// <remarks>
        /// Purpose: The Programs grid (server-side paging, search and sort).
        /// Request Flow: Client API GET -> ParishProgramController.GetPrograms() -> IParishProgramService.GetProgramsAsync() -> Database.
        /// Validation Details: ParishProgramQueryDTOValidator runs before the action; FeatureAccessFilter checks the right on Programs.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls IParishProgramService.GetProgramsAsync().
        /// Response Details: Standard ResultArgs holding a PagedResult of ParishProgramListResult with status 200, or 400, 401, 403, 500.
        /// </remarks>
        /// <param name="query">The paging, search and sort values.</param>
        /// <returns>The page and the total count.</returns>
        /// <response code="200">The page.</response>
        /// <response code="400">The query values are invalid.</response>
        /// <response code="403">No right on Programs.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpGet]
        [ActionName(ApiActionName.Parish.GetPrograms)]
        [SwaggerOperation(Summary = ParishSwaggerOperationDocs.ParishProgram.GetProgramsSummary, Description = ParishSwaggerOperationDocs.ParishProgram.GetProgramsDescription)]
        public async Task<IActionResult> GetPrograms([FromQuery] ParishProgramQueryDTO query)
        {
            return ApiResultArgs(await service.GetProgramsAsync(query), APIHttpType.HttpGet);
        }

        /// <summary>
        /// Returns one program.
        /// </summary>
        /// <remarks>
        /// Purpose: The edit form.
        /// Request Flow: Client API GET -> ParishProgramController.GetProgram() -> IParishProgramService.GetProgramAsync() -> Database.
        /// Validation Details: FeatureAccessFilter checks the right on Programs.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls IParishProgramService.GetProgramAsync().
        /// Response Details: Standard ResultArgs holding ParishProgramResult with status 200, or 401, 403, 404, 500.
        /// </remarks>
        /// <param name="id">The program identifier.</param>
        /// <returns>The program.</returns>
        /// <response code="200">The program.</response>
        /// <response code="403">No right on Programs.</response>
        /// <response code="404">No such program in the parish.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpGet]
        [ActionName(ApiActionName.Parish.GetProgram)]
        [SwaggerOperation(Summary = ParishSwaggerOperationDocs.ParishProgram.GetProgramSummary, Description = ParishSwaggerOperationDocs.ParishProgram.GetProgramDescription)]
        public async Task<IActionResult> GetProgram([FromQuery] int id)
        {
            return ApiResultArgs(await service.GetProgramAsync(id), APIHttpType.HttpGet);
        }

        #endregion GET Methods

        #region POST Methods

        /// <summary>
        /// Adds a program.
        /// </summary>
        /// <remarks>
        /// Purpose: Save the add form.
        /// Request Flow: Client API POST -> ParishProgramController.SaveProgram() -> IParishProgramService.AddProgramAsync() -> Database.
        /// Validation Details: ParishProgramDTOValidator runs before the action; FeatureAccessFilter checks the Read/Write right on Programs.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls IParishProgramService.AddProgramAsync().
        /// Response Details: Standard ResultArgs holding the new id with status 201, or 400, 401, 403, 404, 409, 500.
        /// </remarks>
        /// <param name="input">The form.</param>
        /// <returns>The outcome and the new identifier.</returns>
        /// <response code="201">Saved.</response>
        /// <response code="400">The form is invalid.</response>
        /// <response code="403">No Read/Write right on Programs.</response>
        /// <response code="409">The name exists in the parish.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpPost]
        [ActionName(ApiActionName.Parish.SaveProgram)]
        [SwaggerOperation(Summary = ParishSwaggerOperationDocs.ParishProgram.SaveProgramSummary, Description = ParishSwaggerOperationDocs.ParishProgram.SaveProgramDescription)]
        public async Task<IActionResult> SaveProgram([FromBody] ParishProgramDTO input)
        {
            return ApiResultArgs(await service.AddProgramAsync(input), APIHttpType.HttpPost);
        }

        #endregion POST Methods

        #region PUT Methods

        /// <summary>
        /// Updates a program.
        /// </summary>
        /// <remarks>
        /// Purpose: Save the edit form.
        /// Request Flow: Client API PUT -> ParishProgramController.UpdateProgram() -> IParishProgramService.UpdateProgramAsync() -> Database.
        /// Validation Details: ParishProgramUpdateDTOValidator runs before the action; FeatureAccessFilter checks the Read/Write right on Programs.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls IParishProgramService.UpdateProgramAsync().
        /// Response Details: Standard ResultArgs with status 200, or 400, 401, 403, 404, 409, 500.
        /// </remarks>
        /// <param name="input">The form with the identifier.</param>
        /// <returns>The outcome.</returns>
        /// <response code="200">Updated.</response>
        /// <response code="400">The form is invalid.</response>
        /// <response code="403">No Read/Write right on Programs.</response>
        /// <response code="404">No such program in the parish.</response>
        /// <response code="409">The name exists in the parish.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpPut]
        [ActionName(ApiActionName.Parish.UpdateProgram)]
        [SwaggerOperation(Summary = ParishSwaggerOperationDocs.ParishProgram.UpdateProgramSummary, Description = ParishSwaggerOperationDocs.ParishProgram.UpdateProgramDescription)]
        public async Task<IActionResult> UpdateProgram([FromBody] ParishProgramUpdateDTO input)
        {
            return ApiResultArgs(await service.UpdateProgramAsync(input), APIHttpType.HttpPut);
        }

        #endregion PUT Methods

        #region DELETE Methods

        /// <summary>
        /// Deletes a program.
        /// </summary>
        /// <remarks>
        /// Purpose: The delete action of the grid.
        /// Request Flow: Client API DELETE -> ParishProgramController.DeleteProgram() -> IParishProgramService.DeleteProgramAsync() -> Database.
        /// Validation Details: FeatureAccessFilter checks the Read/Write right on Programs.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls IParishProgramService.DeleteProgramAsync().
        /// Response Details: Standard ResultArgs with status 200, or 401, 403, 404, 500.
        /// </remarks>
        /// <param name="id">The program identifier.</param>
        /// <returns>The outcome.</returns>
        /// <response code="200">Deleted.</response>
        /// <response code="403">No Read/Write right on Programs.</response>
        /// <response code="404">No such program in the parish.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpDelete]
        [ActionName(ApiActionName.Parish.DeleteProgram)]
        [SwaggerOperation(Summary = ParishSwaggerOperationDocs.ParishProgram.DeleteProgramSummary, Description = ParishSwaggerOperationDocs.ParishProgram.DeleteProgramDescription)]
        public async Task<IActionResult> DeleteProgram([FromQuery] int id)
        {
            return ApiResultArgs(await service.DeleteProgramAsync(id), APIHttpType.HttpDelete);
        }

        #endregion DELETE Methods
    }
}
