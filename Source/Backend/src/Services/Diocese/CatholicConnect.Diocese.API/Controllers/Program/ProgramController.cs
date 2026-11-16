namespace CatholicConnect.Diocese.API.Controllers.Program
{
    /// <summary>
    /// API controller for the programs of the signed-in user's diocese in the Diocese microservice (menu feature "Programs").
    /// Service Responsibility:
    /// - IProgramService applies the business rules and returns ResultArgs; every action is limited to the user's diocese.
    /// </summary>
    [Authorize]
    [FeatureAccess(DioceseFeature.Programs)]
    [ApiExplorerSettings(GroupName = SwaggerModuleDoc.Diocese)]
    [SwaggerTag(DioceseSwaggerOperationDocs.Program.ControllerDescription)]
    public class ProgramController(IProgramService service): BaseController
    {
        #region GET Methods

        /// <summary>
        /// Returns one page of the diocese's programs.
        /// </summary>
        /// <remarks>
        /// Purpose: The program list (server-side paging, search and sort).
        /// Request Flow: Client API GET -> ProgramController.GetPrograms() -> IProgramService.GetProgramListAsync() -> Database.
        /// Validation Details: ProgramQueryDTOValidator runs before the action; FeatureAccessFilter checks the right on the feature.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls IProgramService.GetProgramListAsync().
        /// Response Details: Standard ResultArgs holding a PagedResult of ProgramSummaryResult with status 200, or 400, 401, 403, 500.
        /// </remarks>
        /// <param name="query">Paging, search and sort values.</param>
        /// <returns>The page and the total count.</returns>
        /// <response code="200">The page.</response>
        /// <response code="400">The query values are invalid.</response>
        /// <response code="403">No right on the feature.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpGet]
        [ActionName(ApiActionName.Diocese.GetPrograms)]
        [SwaggerOperation(Summary = DioceseSwaggerOperationDocs.Program.GetProgramsSummary, Description = DioceseSwaggerOperationDocs.Program.GetProgramsDescription)]
        public async Task<IActionResult> GetPrograms([FromQuery] ProgramQueryDTO query)
        {
            return ApiResultArgs(await service.GetProgramListAsync(query), APIHttpType.HttpGet);
        }

        /// <summary>
        /// Returns one program of the diocese.
        /// </summary>
        /// <remarks>
        /// Purpose: Fill the program edit form.
        /// Request Flow: Client API GET -> ProgramController.GetProgram() -> IProgramService.GetProgramByIdAsync() -> Database.
        /// Validation Details: None; FeatureAccessFilter checks the right on the feature.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls IProgramService.GetProgramByIdAsync().
        /// Response Details: Standard ResultArgs holding a ProgramResult with status 200, or 401, 403, 404, 500.
        /// </remarks>
        /// <param name="id">The program identifier.</param>
        /// <returns>The program.</returns>
        /// <response code="200">The program.</response>
        /// <response code="403">No right on the feature.</response>
        /// <response code="404">No such program in the diocese.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpGet]
        [ActionName(ApiActionName.Diocese.GetProgram)]
        [SwaggerOperation(Summary = DioceseSwaggerOperationDocs.Program.GetProgramSummary, Description = DioceseSwaggerOperationDocs.Program.GetProgramDescription)]
        public async Task<IActionResult> GetProgram([FromQuery] int id)
        {
            return ApiResultArgs(await service.GetProgramByIdAsync(id), APIHttpType.HttpGet);
        }

        #endregion GET Methods

        #region POST Methods

        /// <summary>
        /// Adds a program to the diocese.
        /// </summary>
        /// <remarks>
        /// Purpose: Save the add form.
        /// Request Flow: Client API POST -> ProgramController.SaveProgram() -> IProgramService.AddProgramAsync() -> Database.
        /// Validation Details: ProgramDTOValidator runs before the action; FeatureAccessFilter checks Read/Write on the feature.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls IProgramService.AddProgramAsync().
        /// Response Details: Standard ResultArgs holding the new id with status 201, or 400, 401, 403, 409, 500.
        /// </remarks>
        /// <param name="input">The values of the new program.</param>
        /// <returns>The outcome.</returns>
        /// <response code="201">Created.</response>
        /// <response code="400">The body is invalid.</response>
        /// <response code="403">No Read/Write right on the feature.</response>
        /// <response code="409">A program with the same name exists.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpPost]
        [ActionName(ApiActionName.Diocese.SaveProgram)]
        [SwaggerOperation(Summary = DioceseSwaggerOperationDocs.Program.SaveProgramSummary, Description = DioceseSwaggerOperationDocs.Program.SaveProgramDescription)]
        public async Task<IActionResult> SaveProgram([FromBody] ProgramDTO input)
        {
            return ApiResultArgs(await service.AddProgramAsync(input), APIHttpType.HttpPost);
        }

        #endregion POST Methods

        #region PUT Methods

        /// <summary>
        /// Updates a program of the diocese.
        /// </summary>
        /// <remarks>
        /// Purpose: Save the edit form.
        /// Request Flow: Client API PUT -> ProgramController.UpdateProgram() -> IProgramService.UpdateProgramAsync() -> Database.
        /// Validation Details: ProgramUpdateDTOValidator runs before the action; FeatureAccessFilter checks Read/Write on the feature.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls IProgramService.UpdateProgramAsync().
        /// Response Details: Standard ResultArgs with status 200, or 400, 401, 403, 404, 409, 500.
        /// </remarks>
        /// <param name="input">The identifier and the new values.</param>
        /// <returns>The outcome.</returns>
        /// <response code="200">Updated.</response>
        /// <response code="400">The body is invalid.</response>
        /// <response code="403">No Read/Write right on the feature.</response>
        /// <response code="404">No such program in the diocese.</response>
        /// <response code="409">A program with the same name exists.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpPut]
        [ActionName(ApiActionName.Diocese.UpdateProgram)]
        [SwaggerOperation(Summary = DioceseSwaggerOperationDocs.Program.UpdateProgramSummary, Description = DioceseSwaggerOperationDocs.Program.UpdateProgramDescription)]
        public async Task<IActionResult> UpdateProgram([FromBody] ProgramUpdateDTO input)
        {
            return ApiResultArgs(await service.UpdateProgramAsync(input), APIHttpType.HttpPut);
        }

        #endregion PUT Methods

        #region DELETE Methods

        /// <summary>
        /// Deletes a program of the diocese unless it has activities.
        /// </summary>
        /// <remarks>
        /// Purpose: The delete action of the list.
        /// Request Flow: Client API DELETE -> ProgramController.DeleteProgram() -> IProgramService.DeleteProgramAsync() -> Database.
        /// Validation Details: None; FeatureAccessFilter checks Read/Write on the feature.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls IProgramService.DeleteProgramAsync().
        /// Response Details: Standard ResultArgs with status 200, or 401, 403, 404, 409, 500.
        /// </remarks>
        /// <param name="id">The program identifier.</param>
        /// <returns>The outcome.</returns>
        /// <response code="200">Deleted.</response>
        /// <response code="403">No Read/Write right on the feature.</response>
        /// <response code="404">No such program in the diocese.</response>
        /// <response code="409">The program still has activities.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpDelete]
        [ActionName(ApiActionName.Diocese.DeleteProgram)]
        [SwaggerOperation(Summary = DioceseSwaggerOperationDocs.Program.DeleteProgramSummary, Description = DioceseSwaggerOperationDocs.Program.DeleteProgramDescription)]
        public async Task<IActionResult> DeleteProgram([FromQuery] int id)
        {
            return ApiResultArgs(await service.DeleteProgramAsync(id), APIHttpType.HttpDelete);
        }

        #endregion DELETE Methods
    }
}
