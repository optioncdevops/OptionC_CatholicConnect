namespace CatholicConnect.Parish.API.Controllers.Newsletter
{
    /// <summary>
    /// API controller for the Newsletter screens of the Parish microservice (menu feature "Newsletters", feature 20, which keeps its id, route and rights; it replaces the
    /// earlier Parish newsletters, decision P57, whose rows were migrated by script 163): the newsletters of the signed-in user's parish, issues of a publication given as a
    /// file or an external link, with a cover, one current issue per publication, and, read only, the diocese newsletters targeted to the parish and to one of the user's roles.
    /// Every action needs a signed-in user with the right on the feature: Read Only may read, Read/Write may also change the parish's own newsletters (and sees their drafts and
    /// expired ones). The portal (Parish) is fixed by this controller and passed to the shared DPCommon service, which refuses a token of the other portal (403).
    /// Service Responsibility:
    /// - INewsletterService (DPCommon, shared with the Diocese portal) applies the business rules, stores the files and returns ResultArgs; the diocese and the parish are the
    ///   signed-in user's, so every newsletter written here is a newsletter of that parish; All Parishes and the target parishes of a request are ignored.
    /// </summary>
    [Authorize]
    [FeatureAccess(ParishFeature.Newsletters)]
    [ApiExplorerSettings(GroupName = SwaggerModuleDoc.Parish)]
    [SwaggerTag(ParishSwaggerOperationDocs.Newsletter.ControllerDescription)]
    public class NewsletterController(INewsletterService service): BaseController
    {
        #region GET Methods

        /// <summary>
        /// Returns one page of the newsletters of the parish and the diocese newsletters the signed-in user may see.
        /// </summary>
        /// <remarks>
        /// Purpose: The archive grid and the Current Issues strip of the Newsletter page (server-side paging, search, sort and filters).
        /// Request Flow: Client API GET -> NewsletterController.GetNewsletterList() -> INewsletterService.GetListAsync() -> Database.
        /// Validation Details: NewsletterQueryDTOValidator runs before the action; FeatureAccessFilter checks the right on the Newsletter feature.
        /// Business Logic: None at the controller level; passes the portal Parish and delegates to the service layer.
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
        [ActionName(ApiActionName.Parish.GetNewsletterList)]
        [SwaggerOperation(Summary = ParishSwaggerOperationDocs.Newsletter.GetNewsletterListSummary, Description = ParishSwaggerOperationDocs.Newsletter.GetNewsletterListDescription)]
        public async Task<IActionResult> GetNewsletterList([FromQuery] NewsletterQueryDTO query)
        {
            return ApiResultArgs(await service.GetListAsync(NewsletterPortal.Parish, query), APIHttpType.HttpGet);
        }

        /// <summary>
        /// Returns one newsletter the signed-in user may see with its parishes, roles and issue file.
        /// </summary>
        /// <remarks>
        /// Purpose: Fill the edit form and the view page.
        /// Request Flow: Client API GET -> NewsletterController.GetNewsletterById() -> INewsletterService.GetByIdAsync() -> Database.
        /// Validation Details: FeatureAccessFilter checks the right on the Newsletter feature.
        /// Business Logic: None at the controller level; passes the portal Parish and delegates to the service layer.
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
        [ActionName(ApiActionName.Parish.GetNewsletterById)]
        [SwaggerOperation(Summary = ParishSwaggerOperationDocs.Newsletter.GetNewsletterByIdSummary, Description = ParishSwaggerOperationDocs.Newsletter.GetNewsletterByIdDescription)]
        public async Task<IActionResult> GetNewsletterById([FromQuery] int id)
        {
            return ApiResultArgs(await service.GetByIdAsync(NewsletterPortal.Parish, id), APIHttpType.HttpGet);
        }

        /// <summary>
        /// Returns the publications, the roles and (empty in this portal) the parishes the newsletter form offers.
        /// </summary>
        /// <remarks>
        /// Purpose: Fill the selects of the form and the Publication filter of the list.
        /// Request Flow: Client API GET -> NewsletterController.GetNewsletterOptions() -> INewsletterService.GetOptionsAsync() -> Database.
        /// Validation Details: FeatureAccessFilter checks the right on the Newsletter feature.
        /// Business Logic: None at the controller level; passes the portal Parish and delegates to the service layer.
        /// Service Interaction: Calls INewsletterService.GetOptionsAsync().
        /// Response Details: Standard ResultArgs holding a NewsletterOptionsResult with status 200, or 401, 403, 500.
        /// </remarks>
        /// <returns>The lists.</returns>
        /// <response code="200">The lists.</response>
        /// <response code="403">No right on the feature.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpGet]
        [ActionName(ApiActionName.Parish.GetNewsletterOptions)]
        [SwaggerOperation(Summary = ParishSwaggerOperationDocs.Newsletter.GetNewsletterOptionsSummary, Description = ParishSwaggerOperationDocs.Newsletter.GetNewsletterOptionsDescription)]
        public async Task<IActionResult> GetNewsletterOptions()
        {
            return ApiResultArgs(await service.GetOptionsAsync(NewsletterPortal.Parish), APIHttpType.HttpGet);
        }

        /// <summary>
        /// Returns the cover of a parish newsletter the signed-in user may see as an image file.
        /// </summary>
        /// <remarks>
        /// Purpose: Show the cover; the browser never receives a file path.
        /// Request Flow: Client API GET -> NewsletterController.GetCover() -> INewsletterService.GetCoverAsync() -> Database and file folder.
        /// Validation Details: FeatureAccessFilter checks the right on the Newsletter feature.
        /// Business Logic: None at the controller level; passes the portal Parish and delegates to the service layer.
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
        [ActionName(ApiActionName.Parish.GetCover)]
        [SwaggerOperation(Summary = ParishSwaggerOperationDocs.Newsletter.GetCoverSummary, Description = ParishSwaggerOperationDocs.Newsletter.GetCoverDescription)]
        public async Task<IActionResult> GetCover([FromQuery] int newsletterId)
        {
            return ApiFileResultArgs(await service.GetCoverAsync(NewsletterPortal.Parish, newsletterId), APIHttpType.HttpGet);
        }

        /// <summary>
        /// Returns the issue file of a parish newsletter the signed-in user may see.
        /// </summary>
        /// <remarks>
        /// Purpose: The Open button of a File newsletter (a PDF downloads or opens in a new tab, an image inline); the browser never receives a file path.
        /// Request Flow: Client API GET -> NewsletterController.GetIssueFile() -> INewsletterService.GetIssueFileAsync() -> Database and file folder.
        /// Validation Details: FeatureAccessFilter checks the right on the Newsletter feature.
        /// Business Logic: None at the controller level; passes the portal Parish and delegates to the service layer.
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
        [ActionName(ApiActionName.Parish.GetIssueFile)]
        [SwaggerOperation(Summary = ParishSwaggerOperationDocs.Newsletter.GetIssueFileSummary, Description = ParishSwaggerOperationDocs.Newsletter.GetIssueFileDescription)]
        public async Task<IActionResult> GetIssueFile([FromQuery] int newsletterId)
        {
            return ApiFileResultArgs(await service.GetIssueFileAsync(NewsletterPortal.Parish, newsletterId), APIHttpType.HttpGet);
        }

        #endregion GET Methods

        #region POST Methods

        /// <summary>
        /// Adds a parish newsletter.
        /// </summary>
        /// <remarks>
        /// Purpose: The Save button of the add form.
        /// Request Flow: Client API POST -> NewsletterController.SaveNewsletter() -> INewsletterService.AddAsync() -> Database.
        /// Validation Details: NewsletterDTOValidator runs before the action; FeatureAccessFilter checks the Read/Write right on the Newsletter feature.
        /// Business Logic: None at the controller level; passes the portal Parish and delegates to the service layer.
        /// Service Interaction: Calls INewsletterService.AddAsync().
        /// Response Details: Standard ResultArgs holding the new identifier with status 201, or 400, 401, 403, 422, 500.
        /// </remarks>
        /// <param name="input">The form.</param>
        /// <returns>The new identifier.</returns>
        /// <response code="201">Saved.</response>
        /// <response code="400">A value is invalid.</response>
        /// <response code="403">No right to change the feature.</response>
        /// <response code="422">The publication or a role is not offered, or a Published File newsletter has no file yet.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpPost]
        [ActionName(ApiActionName.Parish.SaveNewsletter)]
        [SwaggerOperation(Summary = ParishSwaggerOperationDocs.Newsletter.SaveNewsletterSummary, Description = ParishSwaggerOperationDocs.Newsletter.SaveNewsletterDescription)]
        public async Task<IActionResult> SaveNewsletter([FromBody] NewsletterDTO input)
        {
            return ApiResultArgs(await service.AddAsync(NewsletterPortal.Parish, input), APIHttpType.HttpPost);
        }

        /// <summary>
        /// Stores the cover of a parish newsletter, replacing the previous one.
        /// </summary>
        /// <remarks>
        /// Purpose: The Upload Cover button of the edit form.
        /// Request Flow: Client API POST -> NewsletterController.UploadCover() -> INewsletterService.UploadCoverAsync() -> Database and file folder.
        /// Validation Details: NewsletterCoverUploadDTOValidator runs before the action; FeatureAccessFilter checks the Read/Write right on the Newsletter feature.
        /// Business Logic: None at the controller level; passes the portal Parish and delegates to the service layer.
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
        [ActionName(ApiActionName.Parish.UploadCover)]
        [SwaggerOperation(Summary = ParishSwaggerOperationDocs.Newsletter.UploadCoverSummary, Description = ParishSwaggerOperationDocs.Newsletter.UploadCoverDescription)]
        public async Task<IActionResult> UploadCover([FromForm] NewsletterCoverUploadDTO input)
        {
            return ApiResultArgs(await service.UploadCoverAsync(NewsletterPortal.Parish, input), APIHttpType.HttpPost);
        }

        /// <summary>
        /// Stores the issue file of a parish newsletter, replacing the previous one.
        /// </summary>
        /// <remarks>
        /// Purpose: The Upload button of the issue file card on the edit form.
        /// Request Flow: Client API POST -> NewsletterController.UploadIssueFile() -> INewsletterService.UploadIssueFileAsync() -> Database and file folder.
        /// Validation Details: NewsletterIssueFileUploadDTOValidator runs before the action; FeatureAccessFilter checks the Read/Write right on the Newsletter feature.
        /// Business Logic: None at the controller level; passes the portal Parish and delegates to the service layer.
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
        [ActionName(ApiActionName.Parish.UploadIssueFile)]
        [SwaggerOperation(Summary = ParishSwaggerOperationDocs.Newsletter.UploadIssueFileSummary, Description = ParishSwaggerOperationDocs.Newsletter.UploadIssueFileDescription)]
        public async Task<IActionResult> UploadIssueFile([FromForm] NewsletterIssueFileUploadDTO input)
        {
            return ApiResultArgs(await service.UploadIssueFileAsync(NewsletterPortal.Parish, input), APIHttpType.HttpPost);
        }

        #endregion POST Methods

        #region PUT Methods

        /// <summary>
        /// Updates a parish newsletter.
        /// </summary>
        /// <remarks>
        /// Purpose: The Save button of the edit form.
        /// Request Flow: Client API PUT -> NewsletterController.UpdateNewsletter() -> INewsletterService.UpdateAsync() -> Database.
        /// Validation Details: NewsletterUpdateDTOValidator runs before the action; FeatureAccessFilter checks the Read/Write right on the Newsletter feature.
        /// Business Logic: None at the controller level; passes the portal Parish and delegates to the service layer.
        /// Service Interaction: Calls INewsletterService.UpdateAsync().
        /// Response Details: Standard ResultArgs with status 200, or 400, 401, 403, 404, 422, 500.
        /// </remarks>
        /// <param name="input">The form with the identifier.</param>
        /// <returns>The outcome.</returns>
        /// <response code="200">Updated.</response>
        /// <response code="400">A value is invalid.</response>
        /// <response code="403">No right to change the feature.</response>
        /// <response code="404">No such newsletter in the scope.</response>
        /// <response code="422">The publication or a role is not offered, or a Published File newsletter has no file yet.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpPut]
        [ActionName(ApiActionName.Parish.UpdateNewsletter)]
        [SwaggerOperation(Summary = ParishSwaggerOperationDocs.Newsletter.UpdateNewsletterSummary, Description = ParishSwaggerOperationDocs.Newsletter.UpdateNewsletterDescription)]
        public async Task<IActionResult> UpdateNewsletter([FromBody] NewsletterUpdateDTO input)
        {
            return ApiResultArgs(await service.UpdateAsync(NewsletterPortal.Parish, input), APIHttpType.HttpPut);
        }

        /// <summary>
        /// Makes a parish newsletter the current issue of its publication, or not current.
        /// </summary>
        /// <remarks>
        /// Purpose: The Current Issue switch of the list and the view.
        /// Request Flow: Client API PUT -> NewsletterController.SetCurrentNewsletter() -> INewsletterService.SetCurrentAsync() -> Database.
        /// Validation Details: NewsletterCurrentDTOValidator runs before the action; FeatureAccessFilter checks the Read/Write right on the Newsletter feature.
        /// Business Logic: None at the controller level; passes the portal Parish and delegates to the service layer.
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
        [ActionName(ApiActionName.Parish.SetCurrentNewsletter)]
        [SwaggerOperation(Summary = ParishSwaggerOperationDocs.Newsletter.SetCurrentNewsletterSummary, Description = ParishSwaggerOperationDocs.Newsletter.SetCurrentNewsletterDescription)]
        public async Task<IActionResult> SetCurrentNewsletter([FromBody] NewsletterCurrentDTO input)
        {
            return ApiResultArgs(await service.SetCurrentAsync(NewsletterPortal.Parish, input), APIHttpType.HttpPut);
        }

        #endregion PUT Methods

        #region DELETE Methods

        /// <summary>
        /// Deletes a parish newsletter.
        /// </summary>
        /// <remarks>
        /// Purpose: The delete action of the grid.
        /// Request Flow: Client API DELETE -> NewsletterController.DeleteNewsletter() -> INewsletterService.DeleteAsync() -> Database.
        /// Validation Details: FeatureAccessFilter checks the Read/Write right on the Newsletter feature.
        /// Business Logic: None at the controller level; passes the portal Parish and delegates to the service layer.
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
        [ActionName(ApiActionName.Parish.DeleteNewsletter)]
        [SwaggerOperation(Summary = ParishSwaggerOperationDocs.Newsletter.DeleteNewsletterSummary, Description = ParishSwaggerOperationDocs.Newsletter.DeleteNewsletterDescription)]
        public async Task<IActionResult> DeleteNewsletter([FromQuery] int id)
        {
            return ApiResultArgs(await service.DeleteAsync(NewsletterPortal.Parish, id), APIHttpType.HttpDelete);
        }

        /// <summary>
        /// Removes the cover of a parish newsletter.
        /// </summary>
        /// <remarks>
        /// Purpose: The Remove Cover button of the edit form.
        /// Request Flow: Client API DELETE -> NewsletterController.RemoveCover() -> INewsletterService.RemoveCoverAsync() -> Database and file folder.
        /// Validation Details: FeatureAccessFilter checks the Read/Write right on the Newsletter feature.
        /// Business Logic: None at the controller level; passes the portal Parish and delegates to the service layer.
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
        [ActionName(ApiActionName.Parish.RemoveCover)]
        [SwaggerOperation(Summary = ParishSwaggerOperationDocs.Newsletter.RemoveCoverSummary, Description = ParishSwaggerOperationDocs.Newsletter.RemoveCoverDescription)]
        public async Task<IActionResult> RemoveCover([FromQuery] int newsletterId)
        {
            return ApiResultArgs(await service.RemoveCoverAsync(NewsletterPortal.Parish, newsletterId), APIHttpType.HttpDelete);
        }

        /// <summary>
        /// Removes the issue file of a parish newsletter that is not a published File newsletter.
        /// </summary>
        /// <remarks>
        /// Purpose: The remove action of the issue file card on the edit form.
        /// Request Flow: Client API DELETE -> NewsletterController.DeleteIssueFile() -> INewsletterService.DeleteIssueFileAsync() -> Database and file folder.
        /// Validation Details: FeatureAccessFilter checks the Read/Write right on the Newsletter feature.
        /// Business Logic: None at the controller level; passes the portal Parish and delegates to the service layer.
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
        [ActionName(ApiActionName.Parish.DeleteIssueFile)]
        [SwaggerOperation(Summary = ParishSwaggerOperationDocs.Newsletter.DeleteIssueFileSummary, Description = ParishSwaggerOperationDocs.Newsletter.DeleteIssueFileDescription)]
        public async Task<IActionResult> DeleteIssueFile([FromQuery] int newsletterId)
        {
            return ApiResultArgs(await service.DeleteIssueFileAsync(NewsletterPortal.Parish, newsletterId), APIHttpType.HttpDelete);
        }

        #endregion DELETE Methods
    }
}
