namespace CatholicConnect.Diocese.API.Controllers.Newsletter
{
    /// <summary>
    /// API controller for the Newsletter screens of the Diocese microservice (menu feature "Newsletter"): the diocese newsletters of the signed-in user's diocese, issues of a
    /// publication given as a file or an external link, with a cover, one current issue per publication, targeted to all or chosen parishes and to roles. Every action needs a
    /// signed-in user with the right on the feature: Read Only may read, Read/Write may also change (and sees the drafts and the expired newsletters). The portal (Diocese) is
    /// fixed by this controller and passed to the shared DPCommon service, which refuses a token of the other portal (403).
    /// Service Responsibility:
    /// - INewsletterService (DPCommon, shared with the Parish portal) applies the business rules, stores the files and returns ResultArgs; the diocese is the signed-in user's
    ///   and, as a Diocese portal user has no parish, every newsletter written here is a diocese newsletter.
    /// </summary>
    [Authorize]
    [FeatureAccess(DioceseFeature.Newsletter)]
    [ApiExplorerSettings(GroupName = SwaggerModuleDoc.Diocese)]
    [SwaggerTag(DioceseSwaggerOperationDocs.Newsletter.ControllerDescription)]
    public class NewsletterController(INewsletterService service): BaseController
    {
        #region GET Methods

        /// <summary>
        /// Returns one page of the diocese newsletters the signed-in user may see.
        /// </summary>
        /// <remarks>
        /// Purpose: The archive grid and the Current Issues strip of the Newsletter page (server-side paging, search, sort and filters).
        /// Request Flow: Client API GET -> NewsletterController.GetNewsletterList() -> INewsletterService.GetListAsync() -> Database.
        /// Validation Details: NewsletterQueryDTOValidator runs before the action; FeatureAccessFilter checks the right on the Newsletter feature.
        /// Business Logic: None at the controller level; passes the portal Diocese and delegates to the service layer.
        /// Service Interaction: Calls INewsletterService.GetListAsync().
        /// Response Details: Standard ResultArgs holding a PagedResult of NewsletterListResult with status 200, or 400, 401, 403, 500.
        /// </remarks>
        /// <param name="query">The paging, search, sort and filters.</param>
        /// <returns>The page and the total count.</returns>
        /// <response code="200">The page.</response>
        /// <response code="400">The query values are invalid.</response>
        /// <response code="403">No right on the feature.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpGet]
        [ActionName(ApiActionName.Diocese.GetNewsletterList)]
        [SwaggerOperation(Summary = DioceseSwaggerOperationDocs.Newsletter.GetNewsletterListSummary, Description = DioceseSwaggerOperationDocs.Newsletter.GetNewsletterListDescription)]
        public async Task<IActionResult> GetNewsletterList([FromQuery] NewsletterQueryDTO query)
        {
            return ApiResultArgs(await service.GetListAsync(NewsletterPortal.Diocese, query), APIHttpType.HttpGet);
        }

        /// <summary>
        /// Returns one diocese newsletter the signed-in user may see with its parishes, roles and issue file.
        /// </summary>
        /// <remarks>
        /// Purpose: Fill the edit form and the view page.
        /// Request Flow: Client API GET -> NewsletterController.GetNewsletterById() -> INewsletterService.GetByIdAsync() -> Database.
        /// Validation Details: FeatureAccessFilter checks the right on the Newsletter feature.
        /// Business Logic: None at the controller level; passes the portal Diocese and delegates to the service layer.
        /// Service Interaction: Calls INewsletterService.GetByIdAsync().
        /// Response Details: Standard ResultArgs holding a NewsletterDetailResult with status 200, or 401, 403, 404, 500.
        /// </remarks>
        /// <param name="id">The newsletter identifier.</param>
        /// <returns>The newsletter.</returns>
        /// <response code="200">The newsletter.</response>
        /// <response code="403">No right on the feature.</response>
        /// <response code="404">No such newsletter the caller may see.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpGet]
        [ActionName(ApiActionName.Diocese.GetNewsletterById)]
        [SwaggerOperation(Summary = DioceseSwaggerOperationDocs.Newsletter.GetNewsletterByIdSummary, Description = DioceseSwaggerOperationDocs.Newsletter.GetNewsletterByIdDescription)]
        public async Task<IActionResult> GetNewsletterById([FromQuery] int id)
        {
            return ApiResultArgs(await service.GetByIdAsync(NewsletterPortal.Diocese, id), APIHttpType.HttpGet);
        }

        /// <summary>
        /// Returns the publications, the roles and the parishes the newsletter form offers.
        /// </summary>
        /// <remarks>
        /// Purpose: Fill the selects of the form and the Publication filter of the list.
        /// Request Flow: Client API GET -> NewsletterController.GetNewsletterOptions() -> INewsletterService.GetOptionsAsync() -> Database.
        /// Validation Details: FeatureAccessFilter checks the right on the Newsletter feature.
        /// Business Logic: None at the controller level; passes the portal Diocese and delegates to the service layer.
        /// Service Interaction: Calls INewsletterService.GetOptionsAsync().
        /// Response Details: Standard ResultArgs holding a NewsletterOptionsResult with status 200, or 401, 403, 500.
        /// </remarks>
        /// <returns>The lists.</returns>
        /// <response code="200">The lists.</response>
        /// <response code="403">No right on the feature.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpGet]
        [ActionName(ApiActionName.Diocese.GetNewsletterOptions)]
        [SwaggerOperation(Summary = DioceseSwaggerOperationDocs.Newsletter.GetNewsletterOptionsSummary, Description = DioceseSwaggerOperationDocs.Newsletter.GetNewsletterOptionsDescription)]
        public async Task<IActionResult> GetNewsletterOptions()
        {
            return ApiResultArgs(await service.GetOptionsAsync(NewsletterPortal.Diocese), APIHttpType.HttpGet);
        }

        /// <summary>
        /// Returns the cover of a diocese newsletter the signed-in user may see as an image file.
        /// </summary>
        /// <remarks>
        /// Purpose: Show the cover; the browser never receives a file path.
        /// Request Flow: Client API GET -> NewsletterController.GetCover() -> INewsletterService.GetCoverAsync() -> Database and file folder.
        /// Validation Details: FeatureAccessFilter checks the right on the Newsletter feature.
        /// Business Logic: None at the controller level; passes the portal Diocese and delegates to the service layer.
        /// Service Interaction: Calls INewsletterService.GetCoverAsync().
        /// Response Details: The image file (image/png or image/jpeg) with status 200, or the ResultArgs envelope with 401, 403, 404, 500.
        /// </remarks>
        /// <param name="newsletterId">The newsletter identifier.</param>
        /// <returns>The image.</returns>
        /// <response code="200">The image.</response>
        /// <response code="403">No right on the feature.</response>
        /// <response code="404">No cover, or no such newsletter the caller may see.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpGet]
        [ActionName(ApiActionName.Diocese.GetCover)]
        [SwaggerOperation(Summary = DioceseSwaggerOperationDocs.Newsletter.GetCoverSummary, Description = DioceseSwaggerOperationDocs.Newsletter.GetCoverDescription)]
        public async Task<IActionResult> GetCover([FromQuery] int newsletterId)
        {
            return ApiFileResultArgs(await service.GetCoverAsync(NewsletterPortal.Diocese, newsletterId), APIHttpType.HttpGet);
        }

        /// <summary>
        /// Returns the issue file of a diocese newsletter the signed-in user may see.
        /// </summary>
        /// <remarks>
        /// Purpose: The Open button of a File newsletter (a PDF downloads or opens in a new tab, an image inline); the browser never receives a file path.
        /// Request Flow: Client API GET -> NewsletterController.GetIssueFile() -> INewsletterService.GetIssueFileAsync() -> Database and file folder.
        /// Validation Details: FeatureAccessFilter checks the right on the Newsletter feature.
        /// Business Logic: None at the controller level; passes the portal Diocese and delegates to the service layer.
        /// Service Interaction: Calls INewsletterService.GetIssueFileAsync().
        /// Response Details: The file with status 200, or the ResultArgs envelope with 401, 403, 404, 500.
        /// </remarks>
        /// <param name="newsletterId">The newsletter identifier.</param>
        /// <returns>The file.</returns>
        /// <response code="200">The file.</response>
        /// <response code="403">No right on the feature.</response>
        /// <response code="404">No issue file, or no such newsletter the caller may see.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpGet]
        [ActionName(ApiActionName.Diocese.GetIssueFile)]
        [SwaggerOperation(Summary = DioceseSwaggerOperationDocs.Newsletter.GetIssueFileSummary, Description = DioceseSwaggerOperationDocs.Newsletter.GetIssueFileDescription)]
        public async Task<IActionResult> GetIssueFile([FromQuery] int newsletterId)
        {
            return ApiFileResultArgs(await service.GetIssueFileAsync(NewsletterPortal.Diocese, newsletterId), APIHttpType.HttpGet);
        }

        #endregion GET Methods

        #region POST Methods

        /// <summary>
        /// Adds a diocese newsletter.
        /// </summary>
        /// <remarks>
        /// Purpose: The Save button of the add form.
        /// Request Flow: Client API POST -> NewsletterController.SaveNewsletter() -> INewsletterService.AddAsync() -> Database.
        /// Validation Details: NewsletterDTOValidator runs before the action; FeatureAccessFilter checks the Read/Write right on the Newsletter feature.
        /// Business Logic: None at the controller level; passes the portal Diocese and delegates to the service layer.
        /// Service Interaction: Calls INewsletterService.AddAsync().
        /// Response Details: Standard ResultArgs holding the new identifier with status 201, or 400, 401, 403, 422, 500.
        /// </remarks>
        /// <param name="input">The form.</param>
        /// <returns>The new identifier.</returns>
        /// <response code="201">Saved.</response>
        /// <response code="400">A value is invalid.</response>
        /// <response code="403">No right to change the feature.</response>
        /// <response code="422">The publication, a role or a parish is not offered, or a Published File newsletter has no file yet.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpPost]
        [ActionName(ApiActionName.Diocese.SaveNewsletter)]
        [SwaggerOperation(Summary = DioceseSwaggerOperationDocs.Newsletter.SaveNewsletterSummary, Description = DioceseSwaggerOperationDocs.Newsletter.SaveNewsletterDescription)]
        public async Task<IActionResult> SaveNewsletter([FromBody] NewsletterDTO input)
        {
            return ApiResultArgs(await service.AddAsync(NewsletterPortal.Diocese, input), APIHttpType.HttpPost);
        }

        /// <summary>
        /// Stores the cover of a diocese newsletter, replacing the previous one.
        /// </summary>
        /// <remarks>
        /// Purpose: The Upload Cover button of the edit form.
        /// Request Flow: Client API POST -> NewsletterController.UploadCover() -> INewsletterService.UploadCoverAsync() -> Database and file folder.
        /// Validation Details: NewsletterCoverUploadDTOValidator runs before the action; FeatureAccessFilter checks the Read/Write right on the Newsletter feature.
        /// Business Logic: None at the controller level; passes the portal Diocese and delegates to the service layer.
        /// Service Interaction: Calls INewsletterService.UploadCoverAsync().
        /// Response Details: Standard ResultArgs with status 200, or 400, 401, 403, 404, 500.
        /// </remarks>
        /// <param name="input">The newsletter and the image.</param>
        /// <returns>The outcome.</returns>
        /// <response code="200">Uploaded.</response>
        /// <response code="400">No image, too large, or not a PNG or JPEG.</response>
        /// <response code="403">No right to change the feature.</response>
        /// <response code="404">No such newsletter in the scope.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpPost]
        [ActionName(ApiActionName.Diocese.UploadCover)]
        [SwaggerOperation(Summary = DioceseSwaggerOperationDocs.Newsletter.UploadCoverSummary, Description = DioceseSwaggerOperationDocs.Newsletter.UploadCoverDescription)]
        public async Task<IActionResult> UploadCover([FromForm] NewsletterCoverUploadDTO input)
        {
            return ApiResultArgs(await service.UploadCoverAsync(NewsletterPortal.Diocese, input), APIHttpType.HttpPost);
        }

        /// <summary>
        /// Stores the issue file of a diocese newsletter, replacing the previous one.
        /// </summary>
        /// <remarks>
        /// Purpose: The Upload button of the issue file card on the edit form.
        /// Request Flow: Client API POST -> NewsletterController.UploadIssueFile() -> INewsletterService.UploadIssueFileAsync() -> Database and file folder.
        /// Validation Details: NewsletterIssueFileUploadDTOValidator runs before the action; FeatureAccessFilter checks the Read/Write right on the Newsletter feature.
        /// Business Logic: None at the controller level; passes the portal Diocese and delegates to the service layer.
        /// Service Interaction: Calls INewsletterService.UploadIssueFileAsync().
        /// Response Details: Standard ResultArgs holding the new file identifier with status 201, or 400, 401, 403, 404, 500.
        /// </remarks>
        /// <param name="input">The newsletter and the file.</param>
        /// <returns>The new file identifier.</returns>
        /// <response code="201">Uploaded.</response>
        /// <response code="400">No file, too large, or not a PDF, PNG or JPEG.</response>
        /// <response code="403">No right to change the feature.</response>
        /// <response code="404">No such newsletter in the scope.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpPost]
        [ActionName(ApiActionName.Diocese.UploadIssueFile)]
        [SwaggerOperation(Summary = DioceseSwaggerOperationDocs.Newsletter.UploadIssueFileSummary, Description = DioceseSwaggerOperationDocs.Newsletter.UploadIssueFileDescription)]
        public async Task<IActionResult> UploadIssueFile([FromForm] NewsletterIssueFileUploadDTO input)
        {
            return ApiResultArgs(await service.UploadIssueFileAsync(NewsletterPortal.Diocese, input), APIHttpType.HttpPost);
        }

        #endregion POST Methods

        #region PUT Methods

        /// <summary>
        /// Updates a diocese newsletter.
        /// </summary>
        /// <remarks>
        /// Purpose: The Save button of the edit form.
        /// Request Flow: Client API PUT -> NewsletterController.UpdateNewsletter() -> INewsletterService.UpdateAsync() -> Database.
        /// Validation Details: NewsletterUpdateDTOValidator runs before the action; FeatureAccessFilter checks the Read/Write right on the Newsletter feature.
        /// Business Logic: None at the controller level; passes the portal Diocese and delegates to the service layer.
        /// Service Interaction: Calls INewsletterService.UpdateAsync().
        /// Response Details: Standard ResultArgs with status 200, or 400, 401, 403, 404, 422, 500.
        /// </remarks>
        /// <param name="input">The form with the identifier.</param>
        /// <returns>The outcome.</returns>
        /// <response code="200">Updated.</response>
        /// <response code="400">A value is invalid.</response>
        /// <response code="403">No right to change the feature.</response>
        /// <response code="404">No such newsletter in the scope.</response>
        /// <response code="422">The publication, a role or a parish is not offered, or a Published File newsletter has no file yet.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpPut]
        [ActionName(ApiActionName.Diocese.UpdateNewsletter)]
        [SwaggerOperation(Summary = DioceseSwaggerOperationDocs.Newsletter.UpdateNewsletterSummary, Description = DioceseSwaggerOperationDocs.Newsletter.UpdateNewsletterDescription)]
        public async Task<IActionResult> UpdateNewsletter([FromBody] NewsletterUpdateDTO input)
        {
            return ApiResultArgs(await service.UpdateAsync(NewsletterPortal.Diocese, input), APIHttpType.HttpPut);
        }

        /// <summary>
        /// Makes a diocese newsletter the current issue of its publication, or not current.
        /// </summary>
        /// <remarks>
        /// Purpose: The Current Issue switch of the list and the view.
        /// Request Flow: Client API PUT -> NewsletterController.SetCurrentNewsletter() -> INewsletterService.SetCurrentAsync() -> Database.
        /// Validation Details: NewsletterCurrentDTOValidator runs before the action; FeatureAccessFilter checks the Read/Write right on the Newsletter feature.
        /// Business Logic: None at the controller level; passes the portal Diocese and delegates to the service layer.
        /// Service Interaction: Calls INewsletterService.SetCurrentAsync().
        /// Response Details: Standard ResultArgs with status 200, or 400, 401, 403, 404, 500.
        /// </remarks>
        /// <param name="input">The newsletter and the flag.</param>
        /// <returns>The outcome.</returns>
        /// <response code="200">Updated.</response>
        /// <response code="400">A value is invalid.</response>
        /// <response code="403">No right to change the feature.</response>
        /// <response code="404">No such newsletter in the scope.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpPut]
        [ActionName(ApiActionName.Diocese.SetCurrentNewsletter)]
        [SwaggerOperation(Summary = DioceseSwaggerOperationDocs.Newsletter.SetCurrentNewsletterSummary, Description = DioceseSwaggerOperationDocs.Newsletter.SetCurrentNewsletterDescription)]
        public async Task<IActionResult> SetCurrentNewsletter([FromBody] NewsletterCurrentDTO input)
        {
            return ApiResultArgs(await service.SetCurrentAsync(NewsletterPortal.Diocese, input), APIHttpType.HttpPut);
        }

        #endregion PUT Methods

        #region DELETE Methods

        /// <summary>
        /// Deletes a diocese newsletter.
        /// </summary>
        /// <remarks>
        /// Purpose: The delete action of the grid.
        /// Request Flow: Client API DELETE -> NewsletterController.DeleteNewsletter() -> INewsletterService.DeleteAsync() -> Database.
        /// Validation Details: FeatureAccessFilter checks the Read/Write right on the Newsletter feature.
        /// Business Logic: None at the controller level; passes the portal Diocese and delegates to the service layer.
        /// Service Interaction: Calls INewsletterService.DeleteAsync().
        /// Response Details: Standard ResultArgs with status 200, or 401, 403, 404, 500.
        /// </remarks>
        /// <param name="id">The newsletter identifier.</param>
        /// <returns>The outcome.</returns>
        /// <response code="200">Deleted.</response>
        /// <response code="403">No right to change the feature.</response>
        /// <response code="404">No such newsletter in the scope.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpDelete]
        [ActionName(ApiActionName.Diocese.DeleteNewsletter)]
        [SwaggerOperation(Summary = DioceseSwaggerOperationDocs.Newsletter.DeleteNewsletterSummary, Description = DioceseSwaggerOperationDocs.Newsletter.DeleteNewsletterDescription)]
        public async Task<IActionResult> DeleteNewsletter([FromQuery] int id)
        {
            return ApiResultArgs(await service.DeleteAsync(NewsletterPortal.Diocese, id), APIHttpType.HttpDelete);
        }

        /// <summary>
        /// Removes the cover of a diocese newsletter.
        /// </summary>
        /// <remarks>
        /// Purpose: The Remove Cover button of the edit form.
        /// Request Flow: Client API DELETE -> NewsletterController.RemoveCover() -> INewsletterService.RemoveCoverAsync() -> Database and file folder.
        /// Validation Details: FeatureAccessFilter checks the Read/Write right on the Newsletter feature.
        /// Business Logic: None at the controller level; passes the portal Diocese and delegates to the service layer.
        /// Service Interaction: Calls INewsletterService.RemoveCoverAsync().
        /// Response Details: Standard ResultArgs with status 200, or 401, 403, 404, 500.
        /// </remarks>
        /// <param name="newsletterId">The newsletter identifier.</param>
        /// <returns>The outcome.</returns>
        /// <response code="200">Removed.</response>
        /// <response code="403">No right to change the feature.</response>
        /// <response code="404">No cover, or no such newsletter in the scope.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpDelete]
        [ActionName(ApiActionName.Diocese.RemoveCover)]
        [SwaggerOperation(Summary = DioceseSwaggerOperationDocs.Newsletter.RemoveCoverSummary, Description = DioceseSwaggerOperationDocs.Newsletter.RemoveCoverDescription)]
        public async Task<IActionResult> RemoveCover([FromQuery] int newsletterId)
        {
            return ApiResultArgs(await service.RemoveCoverAsync(NewsletterPortal.Diocese, newsletterId), APIHttpType.HttpDelete);
        }

        /// <summary>
        /// Removes the issue file of a diocese newsletter that is not a published File newsletter.
        /// </summary>
        /// <remarks>
        /// Purpose: The remove action of the issue file card on the edit form.
        /// Request Flow: Client API DELETE -> NewsletterController.DeleteIssueFile() -> INewsletterService.DeleteIssueFileAsync() -> Database and file folder.
        /// Validation Details: FeatureAccessFilter checks the Read/Write right on the Newsletter feature.
        /// Business Logic: None at the controller level; passes the portal Diocese and delegates to the service layer.
        /// Service Interaction: Calls INewsletterService.DeleteIssueFileAsync().
        /// Response Details: Standard ResultArgs with status 200, or 401, 403, 404, 422, 500.
        /// </remarks>
        /// <param name="newsletterId">The newsletter identifier.</param>
        /// <returns>The outcome.</returns>
        /// <response code="200">Deleted.</response>
        /// <response code="403">No right to change the feature.</response>
        /// <response code="404">No issue file, or no such newsletter in the scope.</response>
        /// <response code="422">The newsletter is a published File newsletter: its file can be replaced, not removed.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpDelete]
        [ActionName(ApiActionName.Diocese.DeleteIssueFile)]
        [SwaggerOperation(Summary = DioceseSwaggerOperationDocs.Newsletter.DeleteIssueFileSummary, Description = DioceseSwaggerOperationDocs.Newsletter.DeleteIssueFileDescription)]
        public async Task<IActionResult> DeleteIssueFile([FromQuery] int newsletterId)
        {
            return ApiResultArgs(await service.DeleteIssueFileAsync(NewsletterPortal.Diocese, newsletterId), APIHttpType.HttpDelete);
        }

        #endregion DELETE Methods
    }
}
