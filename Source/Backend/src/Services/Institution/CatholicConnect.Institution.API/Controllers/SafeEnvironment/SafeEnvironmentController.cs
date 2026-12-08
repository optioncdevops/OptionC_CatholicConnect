namespace CatholicConnect.Institution.API.Controllers.SafeEnvironment
{
    /// <summary>
    /// API controller of the Safe Environment tab of Staff Details in the Institution portal (Institutions phase IN5). Every action needs an Institution token for an institution
    /// and the Safe Environment right (feature 11, given by the Admin on the Access tab; FeatureAccessFilter: GET needs View or Manage, any other verb needs Manage); the
    /// institution comes from the token, never from the request.
    /// Service Responsibility:
    /// - ISafeEnvironmentService reads, adds, changes and deletes the safe-environment record of a person, serves its copy and returns ResultArgs.
    /// </summary>
    [Authorize]
    [FeatureAccess(InstitutionFeature.SafeEnvironment)]
    [ApiExplorerSettings(GroupName = SwaggerModuleDoc.Institution)]
    [SwaggerTag(InstitutionSwaggerOperationDocs.SafeEnvironment.ControllerDescription)]
    public class SafeEnvironmentController(ISafeEnvironmentService service): BaseController
    {
        #region GET Methods

        /// <summary>
        /// Returns the safe-environment record and status of the person of a staff row.
        /// </summary>
        /// <remarks>
        /// Purpose: The Safe Environment tab of Staff Details.
        /// Request Flow: Client API GET -> SafeEnvironmentController.GetSafeEnvironment() -> ISafeEnvironmentService.GetAsync() -> Database.
        /// Validation Details: None; FeatureAccessFilter checks the Safe Environment right first.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls ISafeEnvironmentService.GetAsync().
        /// Response Details: Standard ResultArgs holding a SafeEnvironmentResult with status 200, or 401, 403, 404, 500.
        /// </remarks>
        /// <param name="staffId">Any live staff row of the person.</param>
        /// <returns>The record and status.</returns>
        /// <response code="200">The record and status (Id null when the person has no record yet).</response>
        /// <response code="401">No valid Institution token, or the access was switched off.</response>
        /// <response code="403">No right on Safe Environment.</response>
        /// <response code="404">Not a staff row of the institution.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpGet]
        [ActionName(ApiActionName.Institution.GetSafeEnvironment)]
        [SwaggerOperation(Summary = InstitutionSwaggerOperationDocs.SafeEnvironment.GetSafeEnvironmentSummary, Description = InstitutionSwaggerOperationDocs.SafeEnvironment.GetSafeEnvironmentDescription)]
        public async Task<IActionResult> GetSafeEnvironment([FromQuery] int staffId)
        {
            return ApiResultArgs(await service.GetAsync(staffId), APIHttpType.HttpGet);
        }

        /// <summary>
        /// Returns the copy of a safe-environment record.
        /// </summary>
        /// <remarks>
        /// Purpose: The Download action of the tab, through an authorized call (the file folder is never a web folder).
        /// Request Flow: Client API GET -> SafeEnvironmentController.GetSafeEnvironmentFile() -> ISafeEnvironmentService.GetFileAsync() -> Database and file folder.
        /// Validation Details: None; FeatureAccessFilter checks the Safe Environment right first.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls ISafeEnvironmentService.GetFileAsync().
        /// Response Details: The file with status 200, or the ResultArgs envelope with 401, 403, 404, 500.
        /// </remarks>
        /// <param name="id">The record identifier.</param>
        /// <returns>The file.</returns>
        /// <response code="200">The file.</response>
        /// <response code="401">No valid Institution token, or the access was switched off.</response>
        /// <response code="403">No right on Safe Environment.</response>
        /// <response code="404">Not a record of the institution, no copy, or the file is missing.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpGet]
        [ActionName(ApiActionName.Institution.GetSafeEnvironmentFile)]
        [SwaggerOperation(Summary = InstitutionSwaggerOperationDocs.SafeEnvironment.GetSafeEnvironmentFileSummary, Description = InstitutionSwaggerOperationDocs.SafeEnvironment.GetSafeEnvironmentFileDescription)]
        public async Task<IActionResult> GetSafeEnvironmentFile([FromQuery] int id)
        {
            return ApiFileResultArgs(await service.GetFileAsync(id), APIHttpType.HttpGet);
        }

        #endregion GET Methods

        #region POST Methods

        /// <summary>
        /// Adds the safe-environment record of a person.
        /// </summary>
        /// <remarks>
        /// Purpose: The Save button of a new record (multipart: the fields and an optional copy).
        /// Request Flow: Client API POST -> SafeEnvironmentController.SaveSafeEnvironment() -> ISafeEnvironmentService.AddAsync() -> file folder and Database.
        /// Validation Details: SafeEnvironmentDTOValidator runs before the action; FeatureAccessFilter checks the Safe Environment right (Manage) first.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls ISafeEnvironmentService.AddAsync().
        /// Response Details: Standard ResultArgs with status 201 and the new identifier, or 400, 401, 403, 404, 409, 422, 500.
        /// </remarks>
        /// <param name="input">The staff row, the fields and the copy.</param>
        /// <returns>The outcome.</returns>
        /// <response code="201">Saved.</response>
        /// <response code="400">The form or the copy is invalid.</response>
        /// <response code="401">No valid Institution token, or the access was switched off.</response>
        /// <response code="403">No Manage right on Safe Environment.</response>
        /// <response code="404">Not a staff row of the institution.</response>
        /// <response code="409">The person already has a record.</response>
        /// <response code="422">The renewal date is before the training date.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpPost]
        [ActionName(ApiActionName.Institution.SaveSafeEnvironment)]
        [SwaggerOperation(Summary = InstitutionSwaggerOperationDocs.SafeEnvironment.SaveSafeEnvironmentSummary, Description = InstitutionSwaggerOperationDocs.SafeEnvironment.SaveSafeEnvironmentDescription)]
        public async Task<IActionResult> SaveSafeEnvironment([FromForm] SafeEnvironmentDTO input)
        {
            return ApiResultArgs(await service.AddAsync(input), APIHttpType.HttpPost);
        }

        #endregion POST Methods

        #region PUT Methods

        /// <summary>
        /// Changes a safe-environment record.
        /// </summary>
        /// <remarks>
        /// Purpose: The Save button of an existing record (multipart: the fields, an optional new copy, RemoveFile).
        /// Request Flow: Client API PUT -> SafeEnvironmentController.UpdateSafeEnvironment() -> ISafeEnvironmentService.UpdateAsync() -> file folder and Database.
        /// Validation Details: SafeEnvironmentUpdateDTOValidator runs before the action; FeatureAccessFilter checks the Safe Environment right (Manage) first.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls ISafeEnvironmentService.UpdateAsync().
        /// Response Details: Standard ResultArgs with status 200, or 400, 401, 403, 404, 422, 500.
        /// </remarks>
        /// <param name="input">The record, the fields, a new copy or RemoveFile.</param>
        /// <returns>The outcome.</returns>
        /// <response code="200">Updated.</response>
        /// <response code="400">The form or the copy is invalid.</response>
        /// <response code="401">No valid Institution token, or the access was switched off.</response>
        /// <response code="403">No Manage right on Safe Environment.</response>
        /// <response code="404">Not a record of the institution.</response>
        /// <response code="422">The renewal date is before the training date.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpPut]
        [ActionName(ApiActionName.Institution.UpdateSafeEnvironment)]
        [SwaggerOperation(Summary = InstitutionSwaggerOperationDocs.SafeEnvironment.UpdateSafeEnvironmentSummary, Description = InstitutionSwaggerOperationDocs.SafeEnvironment.UpdateSafeEnvironmentDescription)]
        public async Task<IActionResult> UpdateSafeEnvironment([FromForm] SafeEnvironmentUpdateDTO input)
        {
            return ApiResultArgs(await service.UpdateAsync(input), APIHttpType.HttpPut);
        }

        #endregion PUT Methods

        #region DELETE Methods

        /// <summary>
        /// Deletes a safe-environment record and its copy.
        /// </summary>
        /// <remarks>
        /// Purpose: The Delete action of the tab.
        /// Request Flow: Client API DELETE -> SafeEnvironmentController.DeleteSafeEnvironment() -> ISafeEnvironmentService.DeleteAsync() -> Database and file folder.
        /// Validation Details: None; FeatureAccessFilter checks the Safe Environment right (Manage) first.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls ISafeEnvironmentService.DeleteAsync().
        /// Response Details: Standard ResultArgs with status 200, or 401, 403, 404, 500.
        /// </remarks>
        /// <param name="id">The record identifier.</param>
        /// <returns>The outcome.</returns>
        /// <response code="200">Deleted.</response>
        /// <response code="401">No valid Institution token, or the access was switched off.</response>
        /// <response code="403">No Manage right on Safe Environment.</response>
        /// <response code="404">Not a record of the institution.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpDelete]
        [ActionName(ApiActionName.Institution.DeleteSafeEnvironment)]
        [SwaggerOperation(Summary = InstitutionSwaggerOperationDocs.SafeEnvironment.DeleteSafeEnvironmentSummary, Description = InstitutionSwaggerOperationDocs.SafeEnvironment.DeleteSafeEnvironmentDescription)]
        public async Task<IActionResult> DeleteSafeEnvironment([FromQuery] int id)
        {
            return ApiResultArgs(await service.DeleteAsync(id), APIHttpType.HttpDelete);
        }

        #endregion DELETE Methods
    }
}
