namespace CatholicConnect.Diocese.API.Controllers.Circular
{
    /// <summary>
    /// API controller for the Circulars screens of the Diocese microservice (menu feature "Circulars", feature 62): the diocese circulars of the signed-in user's diocese,
    /// numbered per year, with one PDF and attachments, targeted to all or chosen parishes and to roles, withdrawn and republished, superseded by a later circular, and the
    /// acknowledgment report of a circular that the target parishes must acknowledge. Every action needs a signed-in user with the right on the feature: Read Only may read,
    /// Read/Write may also change (and sees the drafts and the expired circulars) and reads the report. The portal (Diocese) is fixed by this controller and passed to the shared
    /// DPCommon service, which refuses a token of the other portal (403).
    /// Service Responsibility:
    /// - ICircularService (DPCommon, shared with the Parish portal) applies the business rules, stores the files and returns ResultArgs; the diocese is the signed-in user's
    ///   and, as a Diocese portal user has no parish, every circular written here is a diocese circular. Acknowledging is a Parish portal action and has no action here.
    /// </summary>
    [Authorize]
    [FeatureAccess(DioceseFeature.Circulars)]
    [ApiExplorerSettings(GroupName = SwaggerModuleDoc.Diocese)]
    [SwaggerTag(DioceseSwaggerOperationDocs.Circular.ControllerDescription)]
    public class CircularController(ICircularService service): BaseController
    {
        #region GET Methods

        /// <summary>
        /// Returns one page of the diocese circulars the signed-in user may see.
        /// </summary>
        /// <remarks>
        /// Purpose: The grid of the Circulars page (server-side paging, search, sort and filters).
        /// Request Flow: Client API GET -> CircularController.GetCircularList() -> ICircularService.GetListAsync() -> Database.
        /// Validation Details: CircularQueryDTOValidator runs before the action; FeatureAccessFilter checks the right on the Circulars feature.
        /// Business Logic: None at the controller level; passes the portal Diocese and delegates to the service layer.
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
        [ActionName(ApiActionName.Diocese.GetCircularList)]
        [SwaggerOperation(Summary = DioceseSwaggerOperationDocs.Circular.GetCircularListSummary, Description = DioceseSwaggerOperationDocs.Circular.GetCircularListDescription)]
        public async Task<IActionResult> GetCircularList([FromQuery] CircularQueryDTO query)
        {
            return ApiResultArgs(await service.GetListAsync(CircularPortal.Diocese, query), APIHttpType.HttpGet);
        }

        /// <summary>
        /// Returns one diocese circular the signed-in user may see with its parishes, roles, files and, for a manager, the acknowledgment summary.
        /// </summary>
        /// <remarks>
        /// Purpose: Fill the edit form and the view page.
        /// Request Flow: Client API GET -> CircularController.GetCircularById() -> ICircularService.GetByIdAsync() -> Database.
        /// Validation Details: FeatureAccessFilter checks the right on the Circulars feature.
        /// Business Logic: None at the controller level; passes the portal Diocese and delegates to the service layer.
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
        [ActionName(ApiActionName.Diocese.GetCircularById)]
        [SwaggerOperation(Summary = DioceseSwaggerOperationDocs.Circular.GetCircularByIdSummary, Description = DioceseSwaggerOperationDocs.Circular.GetCircularByIdDescription)]
        public async Task<IActionResult> GetCircularById([FromQuery] int id)
        {
            return ApiResultArgs(await service.GetByIdAsync(CircularPortal.Diocese, id), APIHttpType.HttpGet);
        }

        /// <summary>
        /// Returns the categories, the issuers, the languages, the roles and the parishes the circular form offers.
        /// </summary>
        /// <remarks>
        /// Purpose: Fill the selects of the form and the filters of the list.
        /// Request Flow: Client API GET -> CircularController.GetCircularOptions() -> ICircularService.GetOptionsAsync() -> Database.
        /// Validation Details: FeatureAccessFilter checks the right on the Circulars feature.
        /// Business Logic: None at the controller level; passes the portal Diocese and delegates to the service layer.
        /// Service Interaction: Calls ICircularService.GetOptionsAsync().
        /// Response Details: Standard ResultArgs holding a CircularOptionsResult with status 200, or 401, 403, 500.
        /// </remarks>
        /// <returns>The lists.</returns>
        /// <response code="200">The lists.</response>
        /// <response code="403">No right on the feature.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpGet]
        [ActionName(ApiActionName.Diocese.GetCircularOptions)]
        [SwaggerOperation(Summary = DioceseSwaggerOperationDocs.Circular.GetCircularOptionsSummary, Description = DioceseSwaggerOperationDocs.Circular.GetCircularOptionsDescription)]
        public async Task<IActionResult> GetCircularOptions()
        {
            return ApiResultArgs(await service.GetOptionsAsync(CircularPortal.Diocese), APIHttpType.HttpGet);
        }

        /// <summary>
        /// Returns at most 20 diocese circulars the edited (or a new) circular can supersede.
        /// </summary>
        /// <remarks>
        /// Purpose: Fill the searchable Supersedes select of the form.
        /// Request Flow: Client API GET -> CircularController.GetSupersedeOptions() -> ICircularService.GetSupersedeOptionsAsync() -> Database.
        /// Validation Details: CircularSupersedeQueryDTOValidator runs before the action; FeatureAccessFilter checks the right on the Circulars feature.
        /// Business Logic: None at the controller level; passes the portal Diocese and delegates to the service layer.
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
        [ActionName(ApiActionName.Diocese.GetSupersedeOptions)]
        [SwaggerOperation(Summary = DioceseSwaggerOperationDocs.Circular.GetSupersedeOptionsSummary, Description = DioceseSwaggerOperationDocs.Circular.GetSupersedeOptionsDescription)]
        public async Task<IActionResult> GetSupersedeOptions([FromQuery] CircularSupersedeQueryDTO query)
        {
            return ApiResultArgs(await service.GetSupersedeOptionsAsync(CircularPortal.Diocese, query), APIHttpType.HttpGet);
        }

        /// <summary>
        /// Returns the circular file (the PDF) of a diocese circular the signed-in user may see.
        /// </summary>
        /// <remarks>
        /// Purpose: The Open Circular button of the view (the PDF is saved under its original name); the browser never receives a file path.
        /// Request Flow: Client API GET -> CircularController.GetCircularFile() -> ICircularService.GetCircularFileAsync() -> Database and file folder.
        /// Validation Details: FeatureAccessFilter checks the right on the Circulars feature.
        /// Business Logic: None at the controller level; passes the portal Diocese and delegates to the service layer.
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
        [ActionName(ApiActionName.Diocese.GetCircularFile)]
        [SwaggerOperation(Summary = DioceseSwaggerOperationDocs.Circular.GetCircularFileSummary, Description = DioceseSwaggerOperationDocs.Circular.GetCircularFileDescription)]
        public async Task<IActionResult> GetCircularFile([FromQuery] int circularId)
        {
            return ApiFileResultArgs(await service.GetCircularFileAsync(CircularPortal.Diocese, circularId), APIHttpType.HttpGet);
        }

        /// <summary>
        /// Returns an attachment of a diocese circular the signed-in user may see.
        /// </summary>
        /// <remarks>
        /// Purpose: Open or download an attachment from the view (a PDF downloads, an image inline); the browser never receives a file path.
        /// Request Flow: Client API GET -> CircularController.GetAttachment() -> ICircularService.GetAttachmentAsync() -> Database and file folder.
        /// Validation Details: FeatureAccessFilter checks the right on the Circulars feature.
        /// Business Logic: None at the controller level; passes the portal Diocese and delegates to the service layer.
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
        [ActionName(ApiActionName.Diocese.GetAttachment)]
        [SwaggerOperation(Summary = DioceseSwaggerOperationDocs.Circular.GetAttachmentSummary, Description = DioceseSwaggerOperationDocs.Circular.GetAttachmentDescription)]
        public async Task<IActionResult> GetAttachment([FromQuery] int circularId, [FromQuery] int fileId)
        {
            return ApiFileResultArgs(await service.GetAttachmentAsync(CircularPortal.Diocese, circularId, fileId), APIHttpType.HttpGet);
        }

        /// <summary>
        /// Returns the acknowledgment report of a diocese circular: the summary counts and one page of the target parishes.
        /// </summary>
        /// <remarks>
        /// Purpose: The acknowledgment report page (summary tiles and grid).
        /// Request Flow: Client API GET -> CircularController.GetAcknowledgmentReport() -> ICircularService.GetAcknowledgmentReportAsync() -> Database.
        /// Validation Details: CircularAcknowledgmentQueryDTOValidator runs before the action; FeatureAccessFilter checks the right on the Circulars feature; the service reads
        /// the report for a Read/Write user only.
        /// Business Logic: None at the controller level; passes the portal Diocese and delegates to the service layer.
        /// Service Interaction: Calls ICircularService.GetAcknowledgmentReportAsync().
        /// Response Details: Standard ResultArgs holding a CircularAcknowledgmentReportResult with status 200, or 400, 401, 403, 404, 500.
        /// </remarks>
        /// <param name="query">The circular, the paging, search, sort and status filter.</param>
        /// <returns>The report.</returns>
        /// <response code="200">The report.</response>
        /// <response code="400">The query values are invalid.</response>
        /// <response code="403">No right on the feature, or Read Only.</response>
        /// <response code="404">No such diocese circular requiring acknowledgment.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpGet]
        [ActionName(ApiActionName.Diocese.GetAcknowledgmentReport)]
        [SwaggerOperation(Summary = DioceseSwaggerOperationDocs.Circular.GetAcknowledgmentReportSummary, Description = DioceseSwaggerOperationDocs.Circular.GetAcknowledgmentReportDescription)]
        public async Task<IActionResult> GetAcknowledgmentReport([FromQuery] CircularAcknowledgmentQueryDTO query)
        {
            return ApiResultArgs(await service.GetAcknowledgmentReportAsync(CircularPortal.Diocese, query), APIHttpType.HttpGet);
        }

        #endregion GET Methods

        #region POST Methods

        /// <summary>
        /// Adds a diocese circular.
        /// </summary>
        /// <remarks>
        /// Purpose: The Save button of the add form.
        /// Request Flow: Client API POST -> CircularController.SaveCircular() -> ICircularService.AddAsync() -> Database.
        /// Validation Details: CircularDTOValidator runs before the action; FeatureAccessFilter checks the Read/Write right on the Circulars feature.
        /// Business Logic: None at the controller level; passes the portal Diocese and delegates to the service layer.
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
        [ActionName(ApiActionName.Diocese.SaveCircular)]
        [SwaggerOperation(Summary = DioceseSwaggerOperationDocs.Circular.SaveCircularSummary, Description = DioceseSwaggerOperationDocs.Circular.SaveCircularDescription)]
        public async Task<IActionResult> SaveCircular([FromBody] CircularDTO input)
        {
            return ApiResultArgs(await service.AddAsync(CircularPortal.Diocese, input), APIHttpType.HttpPost);
        }

        /// <summary>
        /// Stores the circular file (a PDF) of a diocese circular, replacing the previous one.
        /// </summary>
        /// <remarks>
        /// Purpose: The Upload button of the circular file card on the edit form.
        /// Request Flow: Client API POST -> CircularController.UploadCircularFile() -> ICircularService.UploadCircularFileAsync() -> Database and file folder.
        /// Validation Details: CircularFileUploadDTOValidator runs before the action; FeatureAccessFilter checks the Read/Write right on the Circulars feature.
        /// Business Logic: None at the controller level; passes the portal Diocese and delegates to the service layer.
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
        [ActionName(ApiActionName.Diocese.UploadCircularFile)]
        [SwaggerOperation(Summary = DioceseSwaggerOperationDocs.Circular.UploadCircularFileSummary, Description = DioceseSwaggerOperationDocs.Circular.UploadCircularFileDescription)]
        public async Task<IActionResult> UploadCircularFile([FromForm] CircularFileUploadDTO input)
        {
            return ApiResultArgs(await service.UploadCircularFileAsync(CircularPortal.Diocese, input), APIHttpType.HttpPost);
        }

        /// <summary>
        /// Stores an attachment (a PDF, PNG or JPEG) of a diocese circular.
        /// </summary>
        /// <remarks>
        /// Purpose: The Upload button of the attachments card on the edit form.
        /// Request Flow: Client API POST -> CircularController.UploadAttachment() -> ICircularService.UploadAttachmentAsync() -> Database and file folder.
        /// Validation Details: CircularAttachmentUploadDTOValidator runs before the action; FeatureAccessFilter checks the Read/Write right on the Circulars feature.
        /// Business Logic: None at the controller level; passes the portal Diocese and delegates to the service layer.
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
        [ActionName(ApiActionName.Diocese.UploadAttachment)]
        [SwaggerOperation(Summary = DioceseSwaggerOperationDocs.Circular.UploadAttachmentSummary, Description = DioceseSwaggerOperationDocs.Circular.UploadAttachmentDescription)]
        public async Task<IActionResult> UploadAttachment([FromForm] CircularAttachmentUploadDTO input)
        {
            return ApiResultArgs(await service.UploadAttachmentAsync(CircularPortal.Diocese, input), APIHttpType.HttpPost);
        }

        #endregion POST Methods

        #region PUT Methods

        /// <summary>
        /// Updates a diocese circular.
        /// </summary>
        /// <remarks>
        /// Purpose: The Save button of the edit form.
        /// Request Flow: Client API PUT -> CircularController.UpdateCircular() -> ICircularService.UpdateAsync() -> Database.
        /// Validation Details: CircularUpdateDTOValidator runs before the action; FeatureAccessFilter checks the Read/Write right on the Circulars feature.
        /// Business Logic: None at the controller level; passes the portal Diocese and delegates to the service layer.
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
        [ActionName(ApiActionName.Diocese.UpdateCircular)]
        [SwaggerOperation(Summary = DioceseSwaggerOperationDocs.Circular.UpdateCircularSummary, Description = DioceseSwaggerOperationDocs.Circular.UpdateCircularDescription)]
        public async Task<IActionResult> UpdateCircular([FromBody] CircularUpdateDTO input)
        {
            return ApiResultArgs(await service.UpdateAsync(CircularPortal.Diocese, input), APIHttpType.HttpPut);
        }

        /// <summary>
        /// Withdraws a Published diocese circular or republishes a Withdrawn one.
        /// </summary>
        /// <remarks>
        /// Purpose: The Withdraw and Republish actions of the list and the view.
        /// Request Flow: Client API PUT -> CircularController.SetCircularStatus() -> ICircularService.SetStatusAsync() -> Database.
        /// Validation Details: CircularStatusDTOValidator runs before the action; FeatureAccessFilter checks the Read/Write right on the Circulars feature.
        /// Business Logic: None at the controller level; passes the portal Diocese and delegates to the service layer.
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
        [ActionName(ApiActionName.Diocese.SetCircularStatus)]
        [SwaggerOperation(Summary = DioceseSwaggerOperationDocs.Circular.SetCircularStatusSummary, Description = DioceseSwaggerOperationDocs.Circular.SetCircularStatusDescription)]
        public async Task<IActionResult> SetCircularStatus([FromBody] CircularStatusDTO input)
        {
            return ApiResultArgs(await service.SetStatusAsync(CircularPortal.Diocese, input), APIHttpType.HttpPut);
        }

        #endregion PUT Methods

        #region DELETE Methods

        /// <summary>
        /// Deletes a diocese circular.
        /// </summary>
        /// <remarks>
        /// Purpose: The delete action of the grid.
        /// Request Flow: Client API DELETE -> CircularController.DeleteCircular() -> ICircularService.DeleteAsync() -> Database.
        /// Validation Details: FeatureAccessFilter checks the Read/Write right on the Circulars feature.
        /// Business Logic: None at the controller level; passes the portal Diocese and delegates to the service layer.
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
        [ActionName(ApiActionName.Diocese.DeleteCircular)]
        [SwaggerOperation(Summary = DioceseSwaggerOperationDocs.Circular.DeleteCircularSummary, Description = DioceseSwaggerOperationDocs.Circular.DeleteCircularDescription)]
        public async Task<IActionResult> DeleteCircular([FromQuery] int id)
        {
            return ApiResultArgs(await service.DeleteAsync(CircularPortal.Diocese, id), APIHttpType.HttpDelete);
        }

        /// <summary>
        /// Removes the circular file of a Draft diocese circular.
        /// </summary>
        /// <remarks>
        /// Purpose: The remove action of the circular file card on the edit form.
        /// Request Flow: Client API DELETE -> CircularController.DeleteCircularFile() -> ICircularService.DeleteCircularFileAsync() -> Database and file folder.
        /// Validation Details: FeatureAccessFilter checks the Read/Write right on the Circulars feature.
        /// Business Logic: None at the controller level; passes the portal Diocese and delegates to the service layer.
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
        [ActionName(ApiActionName.Diocese.DeleteCircularFile)]
        [SwaggerOperation(Summary = DioceseSwaggerOperationDocs.Circular.DeleteCircularFileSummary, Description = DioceseSwaggerOperationDocs.Circular.DeleteCircularFileDescription)]
        public async Task<IActionResult> DeleteCircularFile([FromQuery] int circularId)
        {
            return ApiResultArgs(await service.DeleteCircularFileAsync(CircularPortal.Diocese, circularId), APIHttpType.HttpDelete);
        }

        /// <summary>
        /// Removes an attachment of a diocese circular.
        /// </summary>
        /// <remarks>
        /// Purpose: The remove action of an attachment on the edit form.
        /// Request Flow: Client API DELETE -> CircularController.DeleteAttachment() -> ICircularService.DeleteAttachmentAsync() -> Database and file folder.
        /// Validation Details: FeatureAccessFilter checks the Read/Write right on the Circulars feature.
        /// Business Logic: None at the controller level; passes the portal Diocese and delegates to the service layer.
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
        [ActionName(ApiActionName.Diocese.DeleteAttachment)]
        [SwaggerOperation(Summary = DioceseSwaggerOperationDocs.Circular.DeleteAttachmentSummary, Description = DioceseSwaggerOperationDocs.Circular.DeleteAttachmentDescription)]
        public async Task<IActionResult> DeleteAttachment([FromQuery] int circularId, [FromQuery] int fileId)
        {
            return ApiResultArgs(await service.DeleteAttachmentAsync(CircularPortal.Diocese, circularId, fileId), APIHttpType.HttpDelete);
        }

        #endregion DELETE Methods
    }
}
