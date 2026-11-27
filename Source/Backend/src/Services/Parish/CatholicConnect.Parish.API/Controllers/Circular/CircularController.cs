namespace CatholicConnect.Parish.API.Controllers.Circular
{
    /// <summary>
    /// API controller for the Circulars screens of the Parish microservice (menu feature "Circulars", feature 116, under Communication): the circulars of the signed-in user's
    /// parish (numbered per year, with one PDF and attachments, targeted to roles, withdrawn and republished, superseded by a later circular, never acknowledged) and, read
    /// only, the diocese circulars targeted to the parish and to one of the user's roles, which the parish acknowledges once when the diocese requires it. Every action needs a
    /// signed-in user with the right on the feature: Read Only may read, Read/Write may also change the parish's own circulars (and sees their drafts and expired ones) and
    /// acknowledges. The portal (Parish) is fixed by this controller and passed to the shared DPCommon service, which refuses a token of the other portal (403).
    /// Service Responsibility:
    /// - ICircularService (DPCommon, shared with the Diocese portal) applies the business rules, stores the files and returns ResultArgs; the diocese and the parish are the
    ///   signed-in user's. The acknowledgment report is a Diocese portal action and has no action here.
    /// </summary>
    [Authorize]
    [FeatureAccess(ParishFeature.Circulars)]
    [ApiExplorerSettings(GroupName = SwaggerModuleDoc.Parish)]
    [SwaggerTag(ParishSwaggerOperationDocs.Circular.ControllerDescription)]
    public class CircularController(ICircularService service): BaseController
    {
        #region GET Methods

        /// <summary>
        /// Returns one page of the circulars the signed-in user may see.
        /// </summary>
        /// <remarks>
        /// Purpose: The grid of the Circulars page (server-side paging, search, sort and filters).
        /// Request Flow: Client API GET -> CircularController.GetCircularList() -> ICircularService.GetListAsync() -> Database.
        /// Validation Details: CircularQueryDTOValidator runs before the action; FeatureAccessFilter checks the right on the Circulars feature.
        /// Business Logic: None at the controller level; passes the portal Parish and delegates to the service layer.
        /// Service Interaction: Calls ICircularService.GetListAsync().
        /// Response Details: Standard ResultArgs holding a PagedResult of CircularListResult with status 200, or 400, 401, 403, 500.
        /// </remarks>
        /// <param name="query">The paging, search, sort and filters.</param>
        /// <returns>The page and the total count.</returns>
        /// <response code="200">The page.</response>
        /// <response code="400">The query values are invalid.</response>
        /// <response code="403">No right on the feature.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpGet]
        [ActionName(ApiActionName.Parish.GetCircularList)]
        [SwaggerOperation(Summary = ParishSwaggerOperationDocs.Circular.GetCircularListSummary, Description = ParishSwaggerOperationDocs.Circular.GetCircularListDescription)]
        public async Task<IActionResult> GetCircularList([FromQuery] CircularQueryDTO query)
        {
            return ApiResultArgs(await service.GetListAsync(CircularPortal.Parish, query), APIHttpType.HttpGet);
        }

        /// <summary>
        /// Returns one circular the signed-in user may see with its roles, files and the acknowledgment of the parish.
        /// </summary>
        /// <remarks>
        /// Purpose: Fill the edit form and the view page.
        /// Request Flow: Client API GET -> CircularController.GetCircularById() -> ICircularService.GetByIdAsync() -> Database.
        /// Validation Details: FeatureAccessFilter checks the right on the Circulars feature.
        /// Business Logic: None at the controller level; passes the portal Parish and delegates to the service layer.
        /// Service Interaction: Calls ICircularService.GetByIdAsync().
        /// Response Details: Standard ResultArgs holding a CircularDetailResult with status 200, or 401, 403, 404, 500.
        /// </remarks>
        /// <param name="id">The circular identifier.</param>
        /// <returns>The circular.</returns>
        /// <response code="200">The circular.</response>
        /// <response code="403">No right on the feature.</response>
        /// <response code="404">No such circular the caller may see.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpGet]
        [ActionName(ApiActionName.Parish.GetCircularById)]
        [SwaggerOperation(Summary = ParishSwaggerOperationDocs.Circular.GetCircularByIdSummary, Description = ParishSwaggerOperationDocs.Circular.GetCircularByIdDescription)]
        public async Task<IActionResult> GetCircularById([FromQuery] int id)
        {
            return ApiResultArgs(await service.GetByIdAsync(CircularPortal.Parish, id), APIHttpType.HttpGet);
        }

        /// <summary>
        /// Returns the categories, the issuers, the languages, the roles (and no parishes) the circular form offers.
        /// </summary>
        /// <remarks>
        /// Purpose: Fill the selects of the form and the filters of the list.
        /// Request Flow: Client API GET -> CircularController.GetCircularOptions() -> ICircularService.GetOptionsAsync() -> Database.
        /// Validation Details: FeatureAccessFilter checks the right on the Circulars feature.
        /// Business Logic: None at the controller level; passes the portal Parish and delegates to the service layer.
        /// Service Interaction: Calls ICircularService.GetOptionsAsync().
        /// Response Details: Standard ResultArgs holding a CircularOptionsResult with status 200, or 401, 403, 500.
        /// </remarks>
        /// <returns>The lists.</returns>
        /// <response code="200">The lists.</response>
        /// <response code="403">No right on the feature.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpGet]
        [ActionName(ApiActionName.Parish.GetCircularOptions)]
        [SwaggerOperation(Summary = ParishSwaggerOperationDocs.Circular.GetCircularOptionsSummary, Description = ParishSwaggerOperationDocs.Circular.GetCircularOptionsDescription)]
        public async Task<IActionResult> GetCircularOptions()
        {
            return ApiResultArgs(await service.GetOptionsAsync(CircularPortal.Parish), APIHttpType.HttpGet);
        }

        /// <summary>
        /// Returns at most 20 parish circulars the edited (or a new) circular can supersede.
        /// </summary>
        /// <remarks>
        /// Purpose: Fill the searchable Supersedes select of the form.
        /// Request Flow: Client API GET -> CircularController.GetSupersedeOptions() -> ICircularService.GetSupersedeOptionsAsync() -> Database.
        /// Validation Details: CircularSupersedeQueryDTOValidator runs before the action; FeatureAccessFilter checks the right on the Circulars feature.
        /// Business Logic: None at the controller level; passes the portal Parish and delegates to the service layer.
        /// Service Interaction: Calls ICircularService.GetSupersedeOptionsAsync().
        /// Response Details: Standard ResultArgs holding a list of CircularSupersedeOptionResult with status 200, or 400, 401, 403, 500.
        /// </remarks>
        /// <param name="query">The search and the circular being edited.</param>
        /// <returns>The circulars.</returns>
        /// <response code="200">The circulars (none without Read/Write).</response>
        /// <response code="400">The query values are invalid.</response>
        /// <response code="403">No right on the feature.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpGet]
        [ActionName(ApiActionName.Parish.GetSupersedeOptions)]
        [SwaggerOperation(Summary = ParishSwaggerOperationDocs.Circular.GetSupersedeOptionsSummary, Description = ParishSwaggerOperationDocs.Circular.GetSupersedeOptionsDescription)]
        public async Task<IActionResult> GetSupersedeOptions([FromQuery] CircularSupersedeQueryDTO query)
        {
            return ApiResultArgs(await service.GetSupersedeOptionsAsync(CircularPortal.Parish, query), APIHttpType.HttpGet);
        }

        /// <summary>
        /// Returns the circular file (the PDF) of a circular the signed-in user may see.
        /// </summary>
        /// <remarks>
        /// Purpose: The Open Circular button of the view (the PDF is saved under its original name); the browser never receives a file path.
        /// Request Flow: Client API GET -> CircularController.GetCircularFile() -> ICircularService.GetCircularFileAsync() -> Database and file folder.
        /// Validation Details: FeatureAccessFilter checks the right on the Circulars feature.
        /// Business Logic: None at the controller level; passes the portal Parish and delegates to the service layer.
        /// Service Interaction: Calls ICircularService.GetCircularFileAsync().
        /// Response Details: The PDF with status 200, or the ResultArgs envelope with 401, 403, 404, 500.
        /// </remarks>
        /// <param name="circularId">The circular identifier.</param>
        /// <returns>The file.</returns>
        /// <response code="200">The file.</response>
        /// <response code="403">No right on the feature.</response>
        /// <response code="404">No circular file, or no such circular the caller may see.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpGet]
        [ActionName(ApiActionName.Parish.GetCircularFile)]
        [SwaggerOperation(Summary = ParishSwaggerOperationDocs.Circular.GetCircularFileSummary, Description = ParishSwaggerOperationDocs.Circular.GetCircularFileDescription)]
        public async Task<IActionResult> GetCircularFile([FromQuery] int circularId)
        {
            return ApiFileResultArgs(await service.GetCircularFileAsync(CircularPortal.Parish, circularId), APIHttpType.HttpGet);
        }

        /// <summary>
        /// Returns an attachment of a circular the signed-in user may see.
        /// </summary>
        /// <remarks>
        /// Purpose: Open or download an attachment from the view (a PDF downloads, an image inline); the browser never receives a file path.
        /// Request Flow: Client API GET -> CircularController.GetAttachment() -> ICircularService.GetAttachmentAsync() -> Database and file folder.
        /// Validation Details: FeatureAccessFilter checks the right on the Circulars feature.
        /// Business Logic: None at the controller level; passes the portal Parish and delegates to the service layer.
        /// Service Interaction: Calls ICircularService.GetAttachmentAsync().
        /// Response Details: The file with status 200, or the ResultArgs envelope with 401, 403, 404, 500.
        /// </remarks>
        /// <param name="circularId">The circular identifier.</param>
        /// <param name="fileId">The attachment identifier.</param>
        /// <returns>The file.</returns>
        /// <response code="200">The file.</response>
        /// <response code="403">No right on the feature.</response>
        /// <response code="404">No such attachment, or no such circular the caller may see.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpGet]
        [ActionName(ApiActionName.Parish.GetAttachment)]
        [SwaggerOperation(Summary = ParishSwaggerOperationDocs.Circular.GetAttachmentSummary, Description = ParishSwaggerOperationDocs.Circular.GetAttachmentDescription)]
        public async Task<IActionResult> GetAttachment([FromQuery] int circularId, [FromQuery] int fileId)
        {
            return ApiFileResultArgs(await service.GetAttachmentAsync(CircularPortal.Parish, circularId, fileId), APIHttpType.HttpGet);
        }

        #endregion GET Methods

        #region POST Methods

        /// <summary>
        /// Adds a circular.
        /// </summary>
        /// <remarks>
        /// Purpose: The Save button of the add form.
        /// Request Flow: Client API POST -> CircularController.SaveCircular() -> ICircularService.AddAsync() -> Database.
        /// Validation Details: CircularDTOValidator runs before the action; FeatureAccessFilter checks the Read/Write right on the Circulars feature.
        /// Business Logic: None at the controller level; passes the portal Parish and delegates to the service layer.
        /// Service Interaction: Calls ICircularService.AddAsync().
        /// Response Details: Standard ResultArgs holding the new identifier with status 201, or 400, 401, 403, 409, 422, 500.
        /// </remarks>
        /// <param name="input">The form.</param>
        /// <returns>The new identifier.</returns>
        /// <response code="201">Saved.</response>
        /// <response code="400">A value is invalid.</response>
        /// <response code="403">No right to change the feature.</response>
        /// <response code="409">The circular number is already used.</response>
        /// <response code="422">A list value is not offered, the circular cannot be superseded, or a Published circular has no file yet.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpPost]
        [ActionName(ApiActionName.Parish.SaveCircular)]
        [SwaggerOperation(Summary = ParishSwaggerOperationDocs.Circular.SaveCircularSummary, Description = ParishSwaggerOperationDocs.Circular.SaveCircularDescription)]
        public async Task<IActionResult> SaveCircular([FromBody] CircularDTO input)
        {
            return ApiResultArgs(await service.AddAsync(CircularPortal.Parish, input), APIHttpType.HttpPost);
        }

        /// <summary>
        /// Stores the circular file (a PDF) of a parish circular, replacing the previous one.
        /// </summary>
        /// <remarks>
        /// Purpose: The Upload button of the circular file card on the edit form.
        /// Request Flow: Client API POST -> CircularController.UploadCircularFile() -> ICircularService.UploadCircularFileAsync() -> Database and file folder.
        /// Validation Details: CircularFileUploadDTOValidator runs before the action; FeatureAccessFilter checks the Read/Write right on the Circulars feature.
        /// Business Logic: None at the controller level; passes the portal Parish and delegates to the service layer.
        /// Service Interaction: Calls ICircularService.UploadCircularFileAsync().
        /// Response Details: Standard ResultArgs holding the new file identifier with status 201, or 400, 401, 403, 404, 500.
        /// </remarks>
        /// <param name="input">The circular and the file.</param>
        /// <returns>The new file identifier.</returns>
        /// <response code="201">Uploaded.</response>
        /// <response code="400">No file, too large, or not a PDF.</response>
        /// <response code="403">No right to change the feature.</response>
        /// <response code="404">No such circular in the scope.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpPost]
        [ActionName(ApiActionName.Parish.UploadCircularFile)]
        [SwaggerOperation(Summary = ParishSwaggerOperationDocs.Circular.UploadCircularFileSummary, Description = ParishSwaggerOperationDocs.Circular.UploadCircularFileDescription)]
        public async Task<IActionResult> UploadCircularFile([FromForm] CircularFileUploadDTO input)
        {
            return ApiResultArgs(await service.UploadCircularFileAsync(CircularPortal.Parish, input), APIHttpType.HttpPost);
        }

        /// <summary>
        /// Stores an attachment (a PDF, PNG or JPEG) of a circular.
        /// </summary>
        /// <remarks>
        /// Purpose: The Upload button of the attachments card on the edit form.
        /// Request Flow: Client API POST -> CircularController.UploadAttachment() -> ICircularService.UploadAttachmentAsync() -> Database and file folder.
        /// Validation Details: CircularAttachmentUploadDTOValidator runs before the action; FeatureAccessFilter checks the Read/Write right on the Circulars feature.
        /// Business Logic: None at the controller level; passes the portal Parish and delegates to the service layer.
        /// Service Interaction: Calls ICircularService.UploadAttachmentAsync().
        /// Response Details: Standard ResultArgs holding the new file identifier with status 201, or 400, 401, 403, 404, 500.
        /// </remarks>
        /// <param name="input">The circular and the file.</param>
        /// <returns>The new file identifier.</returns>
        /// <response code="201">Uploaded.</response>
        /// <response code="400">No file, too large, not a PDF, PNG or JPEG, or already 10 attachments.</response>
        /// <response code="403">No right to change the feature.</response>
        /// <response code="404">No such circular in the scope.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpPost]
        [ActionName(ApiActionName.Parish.UploadAttachment)]
        [SwaggerOperation(Summary = ParishSwaggerOperationDocs.Circular.UploadAttachmentSummary, Description = ParishSwaggerOperationDocs.Circular.UploadAttachmentDescription)]
        public async Task<IActionResult> UploadAttachment([FromForm] CircularAttachmentUploadDTO input)
        {
            return ApiResultArgs(await service.UploadAttachmentAsync(CircularPortal.Parish, input), APIHttpType.HttpPost);
        }

        /// <summary>
        /// Records that the signed-in user's parish acknowledged a circular.
        /// </summary>
        /// <remarks>
        /// Purpose: The Acknowledge button of the view page (behind a ConfirmDialog).
        /// Request Flow: Client API POST -> CircularController.AcknowledgeCircular() -> ICircularService.AcknowledgeAsync() -> Database.
        /// Validation Details: CircularIdDTOValidator runs before the action; FeatureAccessFilter checks the Read/Write right on the Circulars feature (a Read Only user is
        /// refused with 403).
        /// Business Logic: None at the controller level; passes the portal Parish and delegates to the service layer.
        /// Service Interaction: Calls ICircularService.AcknowledgeAsync().
        /// Response Details: Standard ResultArgs with status 200, or 400, 401, 403, 404, 409, 422, 500.
        /// </remarks>
        /// <param name="input">The circular.</param>
        /// <returns>The outcome.</returns>
        /// <response code="200">Acknowledged.</response>
        /// <response code="400">A value is invalid.</response>
        /// <response code="403">No right to change the feature.</response>
        /// <response code="404">No such circular the caller may see.</response>
        /// <response code="409">The parish has already acknowledged the circular.</response>
        /// <response code="422">The circular cannot be acknowledged (a parish circular, no acknowledgment required, or withdrawn).</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpPost]
        [ActionName(ApiActionName.Parish.AcknowledgeCircular)]
        [SwaggerOperation(Summary = ParishSwaggerOperationDocs.Circular.AcknowledgeCircularSummary, Description = ParishSwaggerOperationDocs.Circular.AcknowledgeCircularDescription)]
        public async Task<IActionResult> AcknowledgeCircular([FromBody] CircularIdDTO input)
        {
            return ApiResultArgs(await service.AcknowledgeAsync(CircularPortal.Parish, input), APIHttpType.HttpPost);
        }
        #endregion POST Methods

        #region PUT Methods

        /// <summary>
        /// Updates a circular.
        /// </summary>
        /// <remarks>
        /// Purpose: The Save button of the edit form.
        /// Request Flow: Client API PUT -> CircularController.UpdateCircular() -> ICircularService.UpdateAsync() -> Database.
        /// Validation Details: CircularUpdateDTOValidator runs before the action; FeatureAccessFilter checks the Read/Write right on the Circulars feature.
        /// Business Logic: None at the controller level; passes the portal Parish and delegates to the service layer.
        /// Service Interaction: Calls ICircularService.UpdateAsync().
        /// Response Details: Standard ResultArgs with status 200, or 400, 401, 403, 404, 409, 422, 500.
        /// </remarks>
        /// <param name="input">The form with the identifier.</param>
        /// <returns>The outcome.</returns>
        /// <response code="200">Updated.</response>
        /// <response code="400">A value is invalid.</response>
        /// <response code="403">No right to change the feature.</response>
        /// <response code="404">No such circular in the scope.</response>
        /// <response code="409">The circular number is already used.</response>
        /// <response code="422">A list value is not offered, the circular cannot be superseded, or a Published circular has no file yet.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpPut]
        [ActionName(ApiActionName.Parish.UpdateCircular)]
        [SwaggerOperation(Summary = ParishSwaggerOperationDocs.Circular.UpdateCircularSummary, Description = ParishSwaggerOperationDocs.Circular.UpdateCircularDescription)]
        public async Task<IActionResult> UpdateCircular([FromBody] CircularUpdateDTO input)
        {
            return ApiResultArgs(await service.UpdateAsync(CircularPortal.Parish, input), APIHttpType.HttpPut);
        }

        /// <summary>
        /// Withdraws a Published parish circular or republishes a Withdrawn one.
        /// </summary>
        /// <remarks>
        /// Purpose: The Withdraw and Republish actions of the list and the view.
        /// Request Flow: Client API PUT -> CircularController.SetCircularStatus() -> ICircularService.SetStatusAsync() -> Database.
        /// Validation Details: CircularStatusDTOValidator runs before the action; FeatureAccessFilter checks the Read/Write right on the Circulars feature.
        /// Business Logic: None at the controller level; passes the portal Parish and delegates to the service layer.
        /// Service Interaction: Calls ICircularService.SetStatusAsync().
        /// Response Details: Standard ResultArgs with status 200, or 400, 401, 403, 404, 422, 500.
        /// </remarks>
        /// <param name="input">The circular and the new status.</param>
        /// <returns>The outcome.</returns>
        /// <response code="200">Updated.</response>
        /// <response code="400">A value is invalid.</response>
        /// <response code="403">No right to change the feature.</response>
        /// <response code="404">No such circular in the scope.</response>
        /// <response code="422">Not a withdraw of a Published circular or a republish of a Withdrawn one, or no circular file to republish.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpPut]
        [ActionName(ApiActionName.Parish.SetCircularStatus)]
        [SwaggerOperation(Summary = ParishSwaggerOperationDocs.Circular.SetCircularStatusSummary, Description = ParishSwaggerOperationDocs.Circular.SetCircularStatusDescription)]
        public async Task<IActionResult> SetCircularStatus([FromBody] CircularStatusDTO input)
        {
            return ApiResultArgs(await service.SetStatusAsync(CircularPortal.Parish, input), APIHttpType.HttpPut);
        }

        #endregion PUT Methods

        #region DELETE Methods

        /// <summary>
        /// Deletes a circular.
        /// </summary>
        /// <remarks>
        /// Purpose: The delete action of the grid.
        /// Request Flow: Client API DELETE -> CircularController.DeleteCircular() -> ICircularService.DeleteAsync() -> Database.
        /// Validation Details: FeatureAccessFilter checks the Read/Write right on the Circulars feature.
        /// Business Logic: None at the controller level; passes the portal Parish and delegates to the service layer.
        /// Service Interaction: Calls ICircularService.DeleteAsync().
        /// Response Details: Standard ResultArgs with status 200, or 401, 403, 404, 500.
        /// </remarks>
        /// <param name="id">The circular identifier.</param>
        /// <returns>The outcome.</returns>
        /// <response code="200">Deleted.</response>
        /// <response code="403">No right to change the feature.</response>
        /// <response code="404">No such circular in the scope.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpDelete]
        [ActionName(ApiActionName.Parish.DeleteCircular)]
        [SwaggerOperation(Summary = ParishSwaggerOperationDocs.Circular.DeleteCircularSummary, Description = ParishSwaggerOperationDocs.Circular.DeleteCircularDescription)]
        public async Task<IActionResult> DeleteCircular([FromQuery] int id)
        {
            return ApiResultArgs(await service.DeleteAsync(CircularPortal.Parish, id), APIHttpType.HttpDelete);
        }

        /// <summary>
        /// Removes the circular file of a Draft parish circular.
        /// </summary>
        /// <remarks>
        /// Purpose: The remove action of the circular file card on the edit form.
        /// Request Flow: Client API DELETE -> CircularController.DeleteCircularFile() -> ICircularService.DeleteCircularFileAsync() -> Database and file folder.
        /// Validation Details: FeatureAccessFilter checks the Read/Write right on the Circulars feature.
        /// Business Logic: None at the controller level; passes the portal Parish and delegates to the service layer.
        /// Service Interaction: Calls ICircularService.DeleteCircularFileAsync().
        /// Response Details: Standard ResultArgs with status 200, or 401, 403, 404, 422, 500.
        /// </remarks>
        /// <param name="circularId">The circular identifier.</param>
        /// <returns>The outcome.</returns>
        /// <response code="200">Deleted.</response>
        /// <response code="403">No right to change the feature.</response>
        /// <response code="404">No circular file, or no such circular in the scope.</response>
        /// <response code="422">The circular is Published or Withdrawn: its file can be replaced, not removed.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpDelete]
        [ActionName(ApiActionName.Parish.DeleteCircularFile)]
        [SwaggerOperation(Summary = ParishSwaggerOperationDocs.Circular.DeleteCircularFileSummary, Description = ParishSwaggerOperationDocs.Circular.DeleteCircularFileDescription)]
        public async Task<IActionResult> DeleteCircularFile([FromQuery] int circularId)
        {
            return ApiResultArgs(await service.DeleteCircularFileAsync(CircularPortal.Parish, circularId), APIHttpType.HttpDelete);
        }

        /// <summary>
        /// Removes an attachment of a circular.
        /// </summary>
        /// <remarks>
        /// Purpose: The remove action of an attachment on the edit form.
        /// Request Flow: Client API DELETE -> CircularController.DeleteAttachment() -> ICircularService.DeleteAttachmentAsync() -> Database and file folder.
        /// Validation Details: FeatureAccessFilter checks the Read/Write right on the Circulars feature.
        /// Business Logic: None at the controller level; passes the portal Parish and delegates to the service layer.
        /// Service Interaction: Calls ICircularService.DeleteAttachmentAsync().
        /// Response Details: Standard ResultArgs with status 200, or 401, 403, 404, 500.
        /// </remarks>
        /// <param name="circularId">The circular identifier.</param>
        /// <param name="fileId">The attachment identifier.</param>
        /// <returns>The outcome.</returns>
        /// <response code="200">Deleted.</response>
        /// <response code="403">No right to change the feature.</response>
        /// <response code="404">No such attachment, or no such circular in the scope.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpDelete]
        [ActionName(ApiActionName.Parish.DeleteAttachment)]
        [SwaggerOperation(Summary = ParishSwaggerOperationDocs.Circular.DeleteAttachmentSummary, Description = ParishSwaggerOperationDocs.Circular.DeleteAttachmentDescription)]
        public async Task<IActionResult> DeleteAttachment([FromQuery] int circularId, [FromQuery] int fileId)
        {
            return ApiResultArgs(await service.DeleteAttachmentAsync(CircularPortal.Parish, circularId, fileId), APIHttpType.HttpDelete);
        }

        #endregion DELETE Methods
    }
}
