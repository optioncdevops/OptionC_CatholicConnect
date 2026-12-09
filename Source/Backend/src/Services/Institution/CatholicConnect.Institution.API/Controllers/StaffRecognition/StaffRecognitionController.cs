namespace CatholicConnect.Institution.API.Controllers.StaffRecognition
{
    /// <summary>
    /// API controller of the Role History and Recognition tabs of Staff Details in the Institution portal (Institutions phase IN5). Every action needs an Institution token for
    /// an institution and the Staff right (feature 3; GET needs View or Manage, any other verb needs Manage); the institution comes from the token, never from the request.
    /// Service Responsibility:
    /// - IStaffRecognitionService reads the service record (role history, years of service, milestone suggestions) and the awards of a person, writes the awards and returns
    ///   ResultArgs.
    /// </summary>
    [Authorize]
    [FeatureAccess(InstitutionFeature.Staff)]
    [ApiExplorerSettings(GroupName = SwaggerModuleDoc.Institution)]
    [SwaggerTag(InstitutionSwaggerOperationDocs.StaffRecognition.ControllerDescription)]
    public class StaffRecognitionController(IStaffRecognitionService service): BaseController
    {
        #region GET Methods

        /// <summary>
        /// Returns the role history, the years of service and the milestone suggestions of the person of a staff row.
        /// </summary>
        /// <remarks>
        /// Purpose: The Role History tab and the milestone suggestions of the Recognition tab.
        /// Request Flow: Client API GET -> StaffRecognitionController.GetServiceRecord() -> IStaffRecognitionService.GetServiceRecordAsync() -> Database.
        /// Validation Details: None; FeatureAccessFilter checks the Staff right first.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls IStaffRecognitionService.GetServiceRecordAsync().
        /// Response Details: Standard ResultArgs holding a StaffServiceRecordResult with status 200, or 401, 403, 404, 500.
        /// </remarks>
        /// <param name="staffId">Any live staff row of the person.</param>
        /// <returns>The service record.</returns>
        /// <response code="200">The service record.</response>
        /// <response code="401">No valid Institution token, or the access was switched off.</response>
        /// <response code="403">No right on Staff.</response>
        /// <response code="404">Not a staff row of the institution.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpGet]
        [ActionName(ApiActionName.Institution.GetServiceRecord)]
        [SwaggerOperation(Summary = InstitutionSwaggerOperationDocs.StaffRecognition.GetServiceRecordSummary, Description = InstitutionSwaggerOperationDocs.StaffRecognition.GetServiceRecordDescription)]
        public async Task<IActionResult> GetServiceRecord([FromQuery] int staffId)
        {
            return ApiResultArgs(await service.GetServiceRecordAsync(staffId), APIHttpType.HttpGet);
        }

        /// <summary>
        /// Returns one page of a person's recognitions.
        /// </summary>
        /// <remarks>
        /// Purpose: The list of the Recognition tab.
        /// Request Flow: Client API GET -> StaffRecognitionController.GetStaffRecognitions() -> IStaffRecognitionService.GetListAsync() -> Database.
        /// Validation Details: StaffRecognitionQueryDTOValidator runs before the action; FeatureAccessFilter checks the Staff right first.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls IStaffRecognitionService.GetListAsync().
        /// Response Details: Standard ResultArgs holding a PagedResult of StaffRecognitionResult with status 200, or 400, 401, 403, 500.
        /// </remarks>
        /// <param name="query">The person's staff row, paging, search and sort.</param>
        /// <returns>The page.</returns>
        /// <response code="200">The page.</response>
        /// <response code="400">The query is invalid.</response>
        /// <response code="401">No valid Institution token, or the access was switched off.</response>
        /// <response code="403">No right on Staff.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpGet]
        [ActionName(ApiActionName.Institution.GetStaffRecognitions)]
        [SwaggerOperation(Summary = InstitutionSwaggerOperationDocs.StaffRecognition.GetStaffRecognitionsSummary, Description = InstitutionSwaggerOperationDocs.StaffRecognition.GetStaffRecognitionsDescription)]
        public async Task<IActionResult> GetStaffRecognitions([FromQuery] StaffRecognitionQueryDTO query)
        {
            return ApiResultArgs(await service.GetListAsync(query), APIHttpType.HttpGet);
        }

        /// <summary>
        /// Returns one recognition with its note.
        /// </summary>
        /// <remarks>
        /// Purpose: The edit dialog of a recognition.
        /// Request Flow: Client API GET -> StaffRecognitionController.GetStaffRecognitionById() -> IStaffRecognitionService.GetByIdAsync() -> Database.
        /// Validation Details: None; FeatureAccessFilter checks the Staff right first.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls IStaffRecognitionService.GetByIdAsync().
        /// Response Details: Standard ResultArgs holding a StaffRecognitionDetailResult with status 200, or 401, 403, 404, 500.
        /// </remarks>
        /// <param name="id">The award identifier.</param>
        /// <returns>The award.</returns>
        /// <response code="200">The award.</response>
        /// <response code="401">No valid Institution token, or the access was switched off.</response>
        /// <response code="403">No right on Staff.</response>
        /// <response code="404">Not an award of the institution.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpGet]
        [ActionName(ApiActionName.Institution.GetStaffRecognitionById)]
        [SwaggerOperation(Summary = InstitutionSwaggerOperationDocs.StaffRecognition.GetStaffRecognitionByIdSummary, Description = InstitutionSwaggerOperationDocs.StaffRecognition.GetStaffRecognitionByIdDescription)]
        public async Task<IActionResult> GetStaffRecognitionById([FromQuery] int id)
        {
            return ApiResultArgs(await service.GetByIdAsync(id), APIHttpType.HttpGet);
        }

        #endregion GET Methods

        #region POST Methods

        /// <summary>
        /// Adds a recognition, or confirms a suggested milestone.
        /// </summary>
        /// <remarks>
        /// Purpose: The Save button of a new recognition and the Confirm of a milestone suggestion.
        /// Request Flow: Client API POST -> StaffRecognitionController.SaveStaffRecognition() -> IStaffRecognitionService.AddAsync() -> Database.
        /// Validation Details: StaffRecognitionDTOValidator runs before the action; FeatureAccessFilter checks the Staff right (Manage) first.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls IStaffRecognitionService.AddAsync().
        /// Response Details: Standard ResultArgs with status 201 and the new identifier, or 400, 401, 403, 404, 409, 500.
        /// </remarks>
        /// <param name="input">The staff row and the fields.</param>
        /// <returns>The outcome.</returns>
        /// <response code="201">Saved.</response>
        /// <response code="400">The body is invalid.</response>
        /// <response code="401">No valid Institution token, or the access was switched off.</response>
        /// <response code="403">No Manage right on Staff.</response>
        /// <response code="404">Not a staff row of the institution.</response>
        /// <response code="409">The milestone was already awarded to the person.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpPost]
        [ActionName(ApiActionName.Institution.SaveStaffRecognition)]
        [SwaggerOperation(Summary = InstitutionSwaggerOperationDocs.StaffRecognition.SaveStaffRecognitionSummary, Description = InstitutionSwaggerOperationDocs.StaffRecognition.SaveStaffRecognitionDescription)]
        public async Task<IActionResult> SaveStaffRecognition([FromBody] StaffRecognitionDTO input)
        {
            return ApiResultArgs(await service.AddAsync(input), APIHttpType.HttpPost);
        }

        #endregion POST Methods

        #region PUT Methods

        /// <summary>
        /// Changes a recognition.
        /// </summary>
        /// <remarks>
        /// Purpose: The Save button of an existing recognition.
        /// Request Flow: Client API PUT -> StaffRecognitionController.UpdateStaffRecognition() -> IStaffRecognitionService.UpdateAsync() -> Database.
        /// Validation Details: StaffRecognitionUpdateDTOValidator runs before the action; FeatureAccessFilter checks the Staff right (Manage) first.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls IStaffRecognitionService.UpdateAsync().
        /// Response Details: Standard ResultArgs with status 200, or 400, 401, 403, 404, 409, 500.
        /// </remarks>
        /// <param name="input">The award and the fields.</param>
        /// <returns>The outcome.</returns>
        /// <response code="200">Updated.</response>
        /// <response code="400">The body is invalid.</response>
        /// <response code="401">No valid Institution token, or the access was switched off.</response>
        /// <response code="403">No Manage right on Staff.</response>
        /// <response code="404">Not an award of the institution.</response>
        /// <response code="409">The milestone was already awarded to the person.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpPut]
        [ActionName(ApiActionName.Institution.UpdateStaffRecognition)]
        [SwaggerOperation(Summary = InstitutionSwaggerOperationDocs.StaffRecognition.UpdateStaffRecognitionSummary, Description = InstitutionSwaggerOperationDocs.StaffRecognition.UpdateStaffRecognitionDescription)]
        public async Task<IActionResult> UpdateStaffRecognition([FromBody] StaffRecognitionUpdateDTO input)
        {
            return ApiResultArgs(await service.UpdateAsync(input), APIHttpType.HttpPut);
        }

        #endregion PUT Methods

        #region DELETE Methods

        /// <summary>
        /// Deletes a recognition.
        /// </summary>
        /// <remarks>
        /// Purpose: The Delete action of the Recognition tab.
        /// Request Flow: Client API DELETE -> StaffRecognitionController.DeleteStaffRecognition() -> IStaffRecognitionService.DeleteAsync() -> Database.
        /// Validation Details: None; FeatureAccessFilter checks the Staff right (Manage) first.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls IStaffRecognitionService.DeleteAsync().
        /// Response Details: Standard ResultArgs with status 200, or 401, 403, 404, 500.
        /// </remarks>
        /// <param name="id">The award identifier.</param>
        /// <returns>The outcome.</returns>
        /// <response code="200">Deleted.</response>
        /// <response code="401">No valid Institution token, or the access was switched off.</response>
        /// <response code="403">No Manage right on Staff.</response>
        /// <response code="404">Not an award of the institution.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpDelete]
        [ActionName(ApiActionName.Institution.DeleteStaffRecognition)]
        [SwaggerOperation(Summary = InstitutionSwaggerOperationDocs.StaffRecognition.DeleteStaffRecognitionSummary, Description = InstitutionSwaggerOperationDocs.StaffRecognition.DeleteStaffRecognitionDescription)]
        public async Task<IActionResult> DeleteStaffRecognition([FromQuery] int id)
        {
            return ApiResultArgs(await service.DeleteAsync(id), APIHttpType.HttpDelete);
        }

        #endregion DELETE Methods
    }
}
