namespace CatholicConnect.Parish.API.Controllers.StaffNote
{
    /// <summary>
    /// API controller for the Notes card of the staff form of the Parish microservice (part of the menu feature "Staff"): the dated notes on a staff member of the
    /// signed-in user's parish. Every action needs a signed-in user with the right on the feature: Read Only may read, Read/Write may also change.
    /// Service Responsibility:
    /// - IStaffNoteService applies the business rules and returns ResultArgs; the parish is the signed-in user's, never a value of the request.
    /// </summary>
    [Authorize]
    [FeatureAccess(ParishFeature.Staff)]
    [ApiExplorerSettings(GroupName = SwaggerModuleDoc.Parish)]
    [SwaggerTag(ParishSwaggerOperationDocs.StaffNote.ControllerDescription)]
    public class StaffNoteController(IStaffNoteService service): BaseController
    {
        #region GET Methods

        /// <summary>
        /// Returns the notes of a staff member of the parish, latest first.
        /// </summary>
        /// <remarks>
        /// Purpose: Fill the Notes card of the staff form.
        /// Request Flow: Client API GET -> StaffNoteController.GetNotes() -> IStaffNoteService.GetNotesAsync() -> Database.
        /// Validation Details: FeatureAccessFilter checks the right on the feature.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls IStaffNoteService.GetNotesAsync().
        /// Response Details: Standard ResultArgs holding a list of StaffNoteResult with status 200, or 401, 403, 500.
        /// </remarks>
        /// <param name="staffId">The staff member identifier.</param>
        /// <returns>The notes.</returns>
        /// <response code="200">The notes.</response>
        /// <response code="403">No right on the feature.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpGet]
        [ActionName(ApiActionName.Parish.GetNotes)]
        [SwaggerOperation(Summary = ParishSwaggerOperationDocs.StaffNote.GetNotesSummary, Description = ParishSwaggerOperationDocs.StaffNote.GetNotesDescription)]
        public async Task<IActionResult> GetNotes([FromQuery] int staffId)
        {
            return ApiResultArgs(await service.GetNotesAsync(staffId), APIHttpType.HttpGet);
        }

        /// <summary>
        /// Returns one note of a staff member of the parish.
        /// </summary>
        /// <remarks>
        /// Purpose: Fill the edit dialog.
        /// Request Flow: Client API GET -> StaffNoteController.GetNote() -> IStaffNoteService.GetNoteByIdAsync() -> Database.
        /// Validation Details: FeatureAccessFilter checks the right on the feature.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls IStaffNoteService.GetNoteByIdAsync().
        /// Response Details: Standard ResultArgs holding a StaffNoteResult with status 200, or 401, 403, 404, 500.
        /// </remarks>
        /// <param name="id">The note identifier.</param>
        /// <returns>The note.</returns>
        /// <response code="200">The note.</response>
        /// <response code="403">No right on the feature.</response>
        /// <response code="404">No such note in the parish.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpGet]
        [ActionName(ApiActionName.Parish.GetNote)]
        [SwaggerOperation(Summary = ParishSwaggerOperationDocs.StaffNote.GetNoteSummary, Description = ParishSwaggerOperationDocs.StaffNote.GetNoteDescription)]
        public async Task<IActionResult> GetNote([FromQuery] int id)
        {
            return ApiResultArgs(await service.GetNoteByIdAsync(id), APIHttpType.HttpGet);
        }

        #endregion GET Methods

        #region POST Methods

        /// <summary>
        /// Adds a note on a staff member of the parish.
        /// </summary>
        /// <remarks>
        /// Purpose: The Save button of the add dialog.
        /// Request Flow: Client API POST -> StaffNoteController.SaveNote() -> IStaffNoteService.AddNoteAsync() -> Database.
        /// Validation Details: StaffNoteDTOValidator runs before the action; FeatureAccessFilter checks Read/Write on the feature.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls IStaffNoteService.AddNoteAsync().
        /// Response Details: Standard ResultArgs holding the new id with status 201, or 400, 401, 403, 409, 422, 500.
        /// </remarks>
        /// <param name="input">The form.</param>
        /// <returns>The new identifier.</returns>
        /// <response code="201">Created.</response>
        /// <response code="400">The form is invalid.</response>
        /// <response code="403">No Read/Write right on the feature.</response>
        /// <response code="409">The same note exists on the same date.</response>
        /// <response code="422">The staff member is not one of the parish.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpPost]
        [ActionName(ApiActionName.Parish.SaveNote)]
        [SwaggerOperation(Summary = ParishSwaggerOperationDocs.StaffNote.SaveNoteSummary, Description = ParishSwaggerOperationDocs.StaffNote.SaveNoteDescription)]
        public async Task<IActionResult> SaveNote([FromBody] StaffNoteDTO input)
        {
            return ApiResultArgs(await service.AddNoteAsync(input), APIHttpType.HttpPost);
        }

        #endregion POST Methods

        #region PUT Methods

        /// <summary>
        /// Updates a note of a staff member of the parish.
        /// </summary>
        /// <remarks>
        /// Purpose: The Save button of the edit dialog; the staff member never changes.
        /// Request Flow: Client API PUT -> StaffNoteController.UpdateNote() -> IStaffNoteService.UpdateNoteAsync() -> Database.
        /// Validation Details: StaffNoteUpdateDTOValidator runs before the action; FeatureAccessFilter checks Read/Write on the feature.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls IStaffNoteService.UpdateNoteAsync().
        /// Response Details: Standard ResultArgs with status 200, or 400, 401, 403, 404, 409, 500.
        /// </remarks>
        /// <param name="input">The form with the identifier.</param>
        /// <returns>The outcome.</returns>
        /// <response code="200">Updated.</response>
        /// <response code="400">The form is invalid.</response>
        /// <response code="403">No Read/Write right on the feature.</response>
        /// <response code="404">No such note in the parish.</response>
        /// <response code="409">The same note exists on the same date.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpPut]
        [ActionName(ApiActionName.Parish.UpdateNote)]
        [SwaggerOperation(Summary = ParishSwaggerOperationDocs.StaffNote.UpdateNoteSummary, Description = ParishSwaggerOperationDocs.StaffNote.UpdateNoteDescription)]
        public async Task<IActionResult> UpdateNote([FromBody] StaffNoteUpdateDTO input)
        {
            return ApiResultArgs(await service.UpdateNoteAsync(input), APIHttpType.HttpPut);
        }

        #endregion PUT Methods

        #region DELETE Methods

        /// <summary>
        /// Deletes a note of a staff member of the parish.
        /// </summary>
        /// <remarks>
        /// Purpose: The delete action of the Notes card.
        /// Request Flow: Client API DELETE -> StaffNoteController.DeleteNote() -> IStaffNoteService.DeleteNoteAsync() -> Database.
        /// Validation Details: FeatureAccessFilter checks Read/Write on the feature.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls IStaffNoteService.DeleteNoteAsync().
        /// Response Details: Standard ResultArgs with status 200, or 401, 403, 404, 500.
        /// </remarks>
        /// <param name="id">The note identifier.</param>
        /// <returns>The outcome.</returns>
        /// <response code="200">Deleted.</response>
        /// <response code="403">No Read/Write right on the feature.</response>
        /// <response code="404">No such note in the parish.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpDelete]
        [ActionName(ApiActionName.Parish.DeleteNote)]
        [SwaggerOperation(Summary = ParishSwaggerOperationDocs.StaffNote.DeleteNoteSummary, Description = ParishSwaggerOperationDocs.StaffNote.DeleteNoteDescription)]
        public async Task<IActionResult> DeleteNote([FromQuery] int id)
        {
            return ApiResultArgs(await service.DeleteNoteAsync(id), APIHttpType.HttpDelete);
        }

        #endregion DELETE Methods
    }
}
