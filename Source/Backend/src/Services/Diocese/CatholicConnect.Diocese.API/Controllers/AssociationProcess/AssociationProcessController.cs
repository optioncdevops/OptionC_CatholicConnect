namespace CatholicConnect.Diocese.API.Controllers.AssociationProcess
{
    /// <summary>
    /// API controller for the process tracking of an association of the signed-in user's diocese in the Diocese microservice (menu feature "Associations").
    /// Service Responsibility:
    /// - IAssociationProcessService applies the business rules and returns ResultArgs; every action is limited to the user's diocese.
    /// </summary>
    [Authorize]
    [FeatureAccess(DioceseFeature.Associations)]
    [ApiExplorerSettings(GroupName = SwaggerModuleDoc.Diocese)]
    [SwaggerTag(DioceseSwaggerOperationDocs.AssociationProcess.ControllerDescription)]
    public class AssociationProcessController(IAssociationProcessService service): BaseController
    {
        #region GET Methods

        /// <summary>
        /// Returns the processes of an association.
        /// </summary>
        /// <remarks>
        /// Purpose: Fill the process tab of an association.
        /// Request Flow: Client API GET -> AssociationProcessController.GetAssociationProcesses() -> IAssociationProcessService.GetProcessesAsync() -> Database.
        /// Validation Details: None; FeatureAccessFilter checks the right on the feature.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls IAssociationProcessService.GetProcessesAsync().
        /// Response Details: Standard ResultArgs holding the list of AssociationProcessResult with status 200, or 401, 403, 500.
        /// </remarks>
        /// <param name="associationId">The association identifier.</param>
        /// <returns>The processes, the active one first.</returns>
        /// <response code="200">The processes.</response>
        /// <response code="403">No right on the feature.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpGet]
        [ActionName(ApiActionName.Diocese.GetAssociationProcesses)]
        [SwaggerOperation(Summary = DioceseSwaggerOperationDocs.AssociationProcess.GetAssociationProcessesSummary, Description = DioceseSwaggerOperationDocs.AssociationProcess.GetAssociationProcessesDescription)]
        public async Task<IActionResult> GetAssociationProcesses([FromQuery] int associationId)
        {
            return ApiResultArgs(await service.GetProcessesAsync(associationId), APIHttpType.HttpGet);
        }

        #endregion GET Methods

        #region POST Methods

        /// <summary>
        /// Adds a process to an association.
        /// </summary>
        /// <remarks>
        /// Purpose: The Save button of the add process form.
        /// Request Flow: Client API POST -> AssociationProcessController.SaveAssociationProcess() -> IAssociationProcessService.AddProcessAsync() -> Database.
        /// Validation Details: AssociationProcessDTOValidator runs before the action; FeatureAccessFilter checks Read/Write on the feature.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls IAssociationProcessService.AddProcessAsync().
        /// Response Details: Standard ResultArgs holding the new id with status 201, or 400, 401, 403, 404, 409, 500.
        /// </remarks>
        /// <param name="input">The values of the new process.</param>
        /// <returns>The new identifier.</returns>
        /// <response code="201">The process was added.</response>
        /// <response code="400">The body is invalid.</response>
        /// <response code="403">No write right on the feature.</response>
        /// <response code="404">No such association in the diocese.</response>
        /// <response code="409">The title exists in the association.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpPost]
        [ActionName(ApiActionName.Diocese.SaveAssociationProcess)]
        [SwaggerOperation(Summary = DioceseSwaggerOperationDocs.AssociationProcess.SaveAssociationProcessSummary, Description = DioceseSwaggerOperationDocs.AssociationProcess.SaveAssociationProcessDescription)]
        public async Task<IActionResult> SaveAssociationProcess([FromBody] AssociationProcessDTO input)
        {
            return ApiResultArgs(await service.AddProcessAsync(input), APIHttpType.HttpPost);
        }

        #endregion POST Methods

        #region PUT Methods

        /// <summary>
        /// Updates the title and the description of a process.
        /// </summary>
        /// <remarks>
        /// Purpose: The Save button of the edit process form.
        /// Request Flow: Client API PUT -> AssociationProcessController.UpdateAssociationProcess() -> IAssociationProcessService.UpdateProcessAsync() -> Database.
        /// Validation Details: AssociationProcessUpdateDTOValidator runs before the action; FeatureAccessFilter checks Read/Write on the feature.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls IAssociationProcessService.UpdateProcessAsync().
        /// Response Details: Standard ResultArgs with status 200, or 400, 401, 403, 404, 409, 500.
        /// </remarks>
        /// <param name="input">The identifier and the new values.</param>
        /// <returns>The outcome.</returns>
        /// <response code="200">The process was updated.</response>
        /// <response code="400">The body is invalid.</response>
        /// <response code="403">No write right on the feature.</response>
        /// <response code="404">No such process in the diocese.</response>
        /// <response code="409">The title exists in the association.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpPut]
        [ActionName(ApiActionName.Diocese.UpdateAssociationProcess)]
        [SwaggerOperation(Summary = DioceseSwaggerOperationDocs.AssociationProcess.UpdateAssociationProcessSummary, Description = DioceseSwaggerOperationDocs.AssociationProcess.UpdateAssociationProcessDescription)]
        public async Task<IActionResult> UpdateAssociationProcess([FromBody] AssociationProcessUpdateDTO input)
        {
            return ApiResultArgs(await service.UpdateProcessAsync(input), APIHttpType.HttpPut);
        }

        /// <summary>
        /// Makes a process the active one of its association.
        /// </summary>
        /// <remarks>
        /// Purpose: The Active button of a process.
        /// Request Flow: Client API PUT -> AssociationProcessController.ActivateAssociationProcess() -> IAssociationProcessService.ActivateProcessAsync() -> Database.
        /// Validation Details: AssociationProcessSwitchDTOValidator runs before the action; FeatureAccessFilter checks Read/Write on the feature.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls IAssociationProcessService.ActivateProcessAsync().
        /// Response Details: Standard ResultArgs with status 200, or 400, 401, 403, 404, 500.
        /// </remarks>
        /// <param name="input">The association and the process.</param>
        /// <returns>The outcome.</returns>
        /// <response code="200">The process is now the active one.</response>
        /// <response code="400">The body is invalid.</response>
        /// <response code="403">No write right on the feature.</response>
        /// <response code="404">No such process in the diocese.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpPut]
        [ActionName(ApiActionName.Diocese.ActivateAssociationProcess)]
        [SwaggerOperation(Summary = DioceseSwaggerOperationDocs.AssociationProcess.ActivateAssociationProcessSummary, Description = DioceseSwaggerOperationDocs.AssociationProcess.ActivateAssociationProcessDescription)]
        public async Task<IActionResult> ActivateAssociationProcess([FromBody] AssociationProcessSwitchDTO input)
        {
            return ApiResultArgs(await service.ActivateProcessAsync(input), APIHttpType.HttpPut);
        }

        /// <summary>
        /// Switches a process off.
        /// </summary>
        /// <remarks>
        /// Purpose: The In Active button of a process.
        /// Request Flow: Client API PUT -> AssociationProcessController.DeactivateAssociationProcess() -> IAssociationProcessService.DeactivateProcessAsync() -> Database.
        /// Validation Details: AssociationProcessSwitchDTOValidator runs before the action; FeatureAccessFilter checks Read/Write on the feature.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls IAssociationProcessService.DeactivateProcessAsync().
        /// Response Details: Standard ResultArgs with status 200, or 400, 401, 403, 404, 500.
        /// </remarks>
        /// <param name="input">The association and the process.</param>
        /// <returns>The outcome.</returns>
        /// <response code="200">The process is switched off.</response>
        /// <response code="400">The body is invalid.</response>
        /// <response code="403">No write right on the feature.</response>
        /// <response code="404">No such process in the diocese.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpPut]
        [ActionName(ApiActionName.Diocese.DeactivateAssociationProcess)]
        [SwaggerOperation(Summary = DioceseSwaggerOperationDocs.AssociationProcess.DeactivateAssociationProcessSummary, Description = DioceseSwaggerOperationDocs.AssociationProcess.DeactivateAssociationProcessDescription)]
        public async Task<IActionResult> DeactivateAssociationProcess([FromBody] AssociationProcessSwitchDTO input)
        {
            return ApiResultArgs(await service.DeactivateProcessAsync(input), APIHttpType.HttpPut);
        }

        #endregion PUT Methods

        #region DELETE Methods

        /// <summary>
        /// Deletes a process that is not the active one.
        /// </summary>
        /// <remarks>
        /// Purpose: The delete action of a process card.
        /// Request Flow: Client API DELETE -> AssociationProcessController.DeleteAssociationProcess() -> IAssociationProcessService.DeleteProcessAsync() -> Database.
        /// Validation Details: None; FeatureAccessFilter checks Read/Write on the feature.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls IAssociationProcessService.DeleteProcessAsync().
        /// Response Details: Standard ResultArgs with status 200, or 401, 403, 404, 422, 500.
        /// </remarks>
        /// <param name="associationId">The association identifier.</param>
        /// <param name="id">The process identifier.</param>
        /// <returns>The outcome.</returns>
        /// <response code="200">The process was deleted.</response>
        /// <response code="403">No write right on the feature.</response>
        /// <response code="404">No such process in the diocese.</response>
        /// <response code="422">The process is the active one.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpDelete]
        [ActionName(ApiActionName.Diocese.DeleteAssociationProcess)]
        [SwaggerOperation(Summary = DioceseSwaggerOperationDocs.AssociationProcess.DeleteAssociationProcessSummary, Description = DioceseSwaggerOperationDocs.AssociationProcess.DeleteAssociationProcessDescription)]
        public async Task<IActionResult> DeleteAssociationProcess([FromQuery] int associationId, [FromQuery] int id)
        {
            return ApiResultArgs(await service.DeleteProcessAsync(associationId, id), APIHttpType.HttpDelete);
        }

        #endregion DELETE Methods
    }
}
