namespace CatholicConnect.Diocese.API.Controllers.News
{
    /// <summary>
    /// API controller for the News screens of the Diocese microservice (menu feature "News"): the diocese items of the signed-in user's diocese, targeted to all or chosen
    /// parishes and to roles, with a banner, a gallery and PDF attachments. Every action needs a signed-in user with the right on the feature: Read Only may read,
    /// Read/Write may also change (and sees the drafts and the expired items). The portal (Diocese) is fixed by this controller and passed to the shared DPCommon service, which refuses a token of the other portal (403).
    /// Service Responsibility:
    /// - INewsService (DPCommon, shared with the Parish portal) applies the business rules, stores the files and returns ResultArgs; the diocese is the signed-in user's
    ///   and, as a Diocese portal user has no parish, every item written here is a diocese item.
    /// </summary>
    [Authorize]
    [FeatureAccess(DioceseFeature.News)]
    [ApiExplorerSettings(GroupName = SwaggerModuleDoc.Diocese)]
    [SwaggerTag(DioceseSwaggerOperationDocs.News.ControllerDescription)]
    public class NewsController(INewsService service): BaseController
    {
        #region GET Methods

        /// <summary>
        /// Returns one page of the diocese items the signed-in user may see.
        /// </summary>
        /// <remarks>
        /// Purpose: The grid of the News page (server-side paging, search, sort and filters).
        /// Request Flow: Client API GET -> NewsController.GetNewsList() -> INewsService.GetListAsync() -> Database.
        /// Validation Details: NewsQueryDTOValidator runs before the action; FeatureAccessFilter checks the right on the feature.
        /// Business Logic: None at the controller level; passes the portal Diocese and delegates to the service layer.
        /// Service Interaction: Calls INewsService.GetListAsync().
        /// Response Details: Standard ResultArgs holding a PagedResult of NewsListResult with status 200, or 400, 401, 403, 500.
        /// </remarks>
        /// <param name="query">The paging, search, sort and filters.</param>
        /// <returns>The page and the total count.</returns>
        /// <response code="200">The page.</response>
        /// <response code="400">The query values are invalid.</response>
        /// <response code="403">No right on the feature.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpGet]
        [ActionName(ApiActionName.Diocese.GetNewsList)]
        [SwaggerOperation(Summary = DioceseSwaggerOperationDocs.News.GetNewsListSummary, Description = DioceseSwaggerOperationDocs.News.GetNewsListDescription)]
        public async Task<IActionResult> GetNewsList([FromQuery] NewsQueryDTO query)
        {
            return ApiResultArgs(await service.GetListAsync(NewsPortal.Diocese, query), APIHttpType.HttpGet);
        }

        /// <summary>
        /// Returns one diocese item the signed-in user may see with its parishes, roles, tags and files.
        /// </summary>
        /// <remarks>
        /// Purpose: Fill the edit form and the view page.
        /// Request Flow: Client API GET -> NewsController.GetNewsById() -> INewsService.GetByIdAsync() -> Database.
        /// Validation Details: FeatureAccessFilter checks the right on the feature.
        /// Business Logic: None at the controller level; passes the portal Diocese and delegates to the service layer.
        /// Service Interaction: Calls INewsService.GetByIdAsync().
        /// Response Details: Standard ResultArgs holding a NewsDetailResult with status 200, or 401, 403, 404, 500.
        /// </remarks>
        /// <param name="id">The item identifier.</param>
        /// <returns>The item.</returns>
        /// <response code="200">The item.</response>
        /// <response code="403">No right on the feature.</response>
        /// <response code="404">No such item the caller may see.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpGet]
        [ActionName(ApiActionName.Diocese.GetNewsById)]
        [SwaggerOperation(Summary = DioceseSwaggerOperationDocs.News.GetNewsByIdSummary, Description = DioceseSwaggerOperationDocs.News.GetNewsByIdDescription)]
        public async Task<IActionResult> GetNewsById([FromQuery] int id)
        {
            return ApiResultArgs(await service.GetByIdAsync(NewsPortal.Diocese, id), APIHttpType.HttpGet);
        }

        /// <summary>
        /// Returns the categories, the roles and the parishes the news form offers.
        /// </summary>
        /// <remarks>
        /// Purpose: Fill the selects of the form and the filters of the list.
        /// Request Flow: Client API GET -> NewsController.GetNewsOptions() -> INewsService.GetOptionsAsync() -> Database.
        /// Validation Details: FeatureAccessFilter checks the right on the feature.
        /// Business Logic: None at the controller level; passes the portal Diocese and delegates to the service layer.
        /// Service Interaction: Calls INewsService.GetOptionsAsync().
        /// Response Details: Standard ResultArgs holding a NewsOptionsResult with status 200, or 401, 403, 500.
        /// </remarks>
        /// <returns>The lists.</returns>
        /// <response code="200">The lists.</response>
        /// <response code="403">No right on the feature.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpGet]
        [ActionName(ApiActionName.Diocese.GetNewsOptions)]
        [SwaggerOperation(Summary = DioceseSwaggerOperationDocs.News.GetNewsOptionsSummary, Description = DioceseSwaggerOperationDocs.News.GetNewsOptionsDescription)]
        public async Task<IActionResult> GetNewsOptions()
        {
            return ApiResultArgs(await service.GetOptionsAsync(NewsPortal.Diocese), APIHttpType.HttpGet);
        }

        /// <summary>
        /// Returns the banner of a diocese item the signed-in user may see as an image file.
        /// </summary>
        /// <remarks>
        /// Purpose: Show the banner; the browser never receives a file path.
        /// Request Flow: Client API GET -> NewsController.GetBanner() -> INewsService.GetBannerAsync() -> Database and file folder.
        /// Validation Details: FeatureAccessFilter checks the right on the feature.
        /// Business Logic: None at the controller level; passes the portal Diocese and delegates to the service layer.
        /// Service Interaction: Calls INewsService.GetBannerAsync().
        /// Response Details: The image file (image/png or image/jpeg) with status 200, or the ResultArgs envelope with 401, 403, 404, 500.
        /// </remarks>
        /// <param name="newsId">The item identifier.</param>
        /// <returns>The image.</returns>
        /// <response code="200">The image.</response>
        /// <response code="403">No right on the feature.</response>
        /// <response code="404">No banner, or no such item the caller may see.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpGet]
        [ActionName(ApiActionName.Diocese.GetBanner)]
        [SwaggerOperation(Summary = DioceseSwaggerOperationDocs.News.GetBannerSummary, Description = DioceseSwaggerOperationDocs.News.GetBannerDescription)]
        public async Task<IActionResult> GetBanner([FromQuery] int newsId)
        {
            return ApiFileResultArgs(await service.GetBannerAsync(NewsPortal.Diocese, newsId), APIHttpType.HttpGet);
        }

        /// <summary>
        /// Returns a gallery image or attachment of a diocese item the signed-in user may see.
        /// </summary>
        /// <remarks>
        /// Purpose: Show a gallery image or download an attachment; the browser never receives a file path.
        /// Request Flow: Client API GET -> NewsController.GetFile() -> INewsService.GetFileAsync() -> Database and file folder.
        /// Validation Details: FeatureAccessFilter checks the right on the feature.
        /// Business Logic: None at the controller level; passes the portal Diocese and delegates to the service layer.
        /// Service Interaction: Calls INewsService.GetFileAsync().
        /// Response Details: The file with status 200, or the ResultArgs envelope with 401, 403, 404, 500.
        /// </remarks>
        /// <param name="newsId">The item identifier.</param>
        /// <param name="fileId">The file identifier.</param>
        /// <returns>The file.</returns>
        /// <response code="200">The file.</response>
        /// <response code="403">No right on the feature.</response>
        /// <response code="404">No such file of an item the caller may see.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpGet]
        [ActionName(ApiActionName.Diocese.GetFile)]
        [SwaggerOperation(Summary = DioceseSwaggerOperationDocs.News.GetFileSummary, Description = DioceseSwaggerOperationDocs.News.GetFileDescription)]
        public async Task<IActionResult> GetFile([FromQuery] int newsId, [FromQuery] int fileId)
        {
            return ApiFileResultArgs(await service.GetFileAsync(NewsPortal.Diocese, newsId, fileId), APIHttpType.HttpGet);
        }

        #endregion GET Methods

        #region POST Methods

        /// <summary>
        /// Adds a diocese item.
        /// </summary>
        /// <remarks>
        /// Purpose: The Save button of the add form.
        /// Request Flow: Client API POST -> NewsController.SaveNews() -> INewsService.AddAsync() -> Database.
        /// Validation Details: NewsDTOValidator runs before the action; FeatureAccessFilter checks the Read/Write right on the feature.
        /// Business Logic: None at the controller level; passes the portal Diocese and delegates to the service layer.
        /// Service Interaction: Calls INewsService.AddAsync().
        /// Response Details: Standard ResultArgs holding the new identifier with status 201, or 400, 401, 403, 422, 500.
        /// </remarks>
        /// <param name="input">The form.</param>
        /// <returns>The new identifier.</returns>
        /// <response code="201">Saved.</response>
        /// <response code="400">A value is invalid.</response>
        /// <response code="403">No right to change the feature.</response>
        /// <response code="422">The category, the type, a role or a parish is not offered.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpPost]
        [ActionName(ApiActionName.Diocese.SaveNews)]
        [SwaggerOperation(Summary = DioceseSwaggerOperationDocs.News.SaveNewsSummary, Description = DioceseSwaggerOperationDocs.News.SaveNewsDescription)]
        public async Task<IActionResult> SaveNews([FromBody] NewsDTO input)
        {
            return ApiResultArgs(await service.AddAsync(NewsPortal.Diocese, input), APIHttpType.HttpPost);
        }

        /// <summary>
        /// Stores the banner of a diocese item, replacing the previous one.
        /// </summary>
        /// <remarks>
        /// Purpose: The Upload Banner button of the edit form.
        /// Request Flow: Client API POST -> NewsController.UploadBanner() -> INewsService.UploadBannerAsync() -> Database and file folder.
        /// Validation Details: NewsBannerUploadDTOValidator runs before the action; FeatureAccessFilter checks the Read/Write right on the feature.
        /// Business Logic: None at the controller level; passes the portal Diocese and delegates to the service layer.
        /// Service Interaction: Calls INewsService.UploadBannerAsync().
        /// Response Details: Standard ResultArgs with status 200, or 400, 401, 403, 404, 500.
        /// </remarks>
        /// <param name="input">The item and the image.</param>
        /// <returns>The outcome.</returns>
        /// <response code="200">Uploaded.</response>
        /// <response code="400">No image, too large, or not a PNG or JPEG.</response>
        /// <response code="403">No right to change the feature.</response>
        /// <response code="404">No such item in the scope.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpPost]
        [ActionName(ApiActionName.Diocese.UploadBanner)]
        [SwaggerOperation(Summary = DioceseSwaggerOperationDocs.News.UploadBannerSummary, Description = DioceseSwaggerOperationDocs.News.UploadBannerDescription)]
        public async Task<IActionResult> UploadBanner([FromForm] NewsBannerUploadDTO input)
        {
            return ApiResultArgs(await service.UploadBannerAsync(NewsPortal.Diocese, input), APIHttpType.HttpPost);
        }

        /// <summary>
        /// Stores a gallery image or attachment of a diocese item.
        /// </summary>
        /// <remarks>
        /// Purpose: The Upload buttons of the gallery and the attachments on the edit form.
        /// Request Flow: Client API POST -> NewsController.UploadFile() -> INewsService.UploadFileAsync() -> Database and file folder.
        /// Validation Details: NewsFileUploadDTOValidator runs before the action; FeatureAccessFilter checks the Read/Write right on the feature.
        /// Business Logic: None at the controller level; passes the portal Diocese and delegates to the service layer.
        /// Service Interaction: Calls INewsService.UploadFileAsync().
        /// Response Details: Standard ResultArgs holding the new file identifier with status 201, or 400, 401, 403, 404, 500.
        /// </remarks>
        /// <param name="input">The item, the kind and the file.</param>
        /// <returns>The new file identifier.</returns>
        /// <response code="201">Uploaded.</response>
        /// <response code="400">No file, a wrong type or size, or the kind is full.</response>
        /// <response code="403">No right to change the feature.</response>
        /// <response code="404">No such item in the scope.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpPost]
        [ActionName(ApiActionName.Diocese.UploadFile)]
        [SwaggerOperation(Summary = DioceseSwaggerOperationDocs.News.UploadFileSummary, Description = DioceseSwaggerOperationDocs.News.UploadFileDescription)]
        public async Task<IActionResult> UploadFile([FromForm] NewsFileUploadDTO input)
        {
            return ApiResultArgs(await service.UploadFileAsync(NewsPortal.Diocese, input), APIHttpType.HttpPost);
        }

        /// <summary>
        /// Converts a finished, published event of the signed-in user's scope into a draft news item: a diocese event (a draft diocese item).
        /// </summary>
        /// <remarks>
        /// Purpose: The Convert button of the Convert To News dialog on the events list (Past) and the event view page.
        /// Request Flow: Client API POST -> NewsController.ConvertEventToNews() -> INewsService.ConvertEventAsync() -> Database and file folder.
        /// Validation Details: NewsConvertEventDTOValidator runs before the action; FeatureAccessFilter checks the Read/Write right on the News feature; the service also needs Read/Write on the Events feature.
        /// Business Logic: None at the controller level; passes the portal Diocese and delegates to the service layer.
        /// Service Interaction: Calls INewsService.ConvertEventAsync().
        /// Response Details: Standard ResultArgs holding the new news identifier with status 201; the existing news identifier with status 409 when the event was already
        /// converted; or 400, 401, 403, 404, 422, 500.
        /// </remarks>
        /// <param name="input">The event and the news category.</param>
        /// <returns>The news item identifier.</returns>
        /// <response code="201">Converted.</response>
        /// <response code="400">A value is invalid.</response>
        /// <response code="403">No right to change the News or the Events feature.</response>
        /// <response code="404">No such event in the scope.</response>
        /// <response code="409">The event was already converted; the existing news identifier is returned.</response>
        /// <response code="422">The event is not published or not finished, or the category is not offered.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpPost]
        [ActionName(ApiActionName.Diocese.ConvertEventToNews)]
        [SwaggerOperation(Summary = DioceseSwaggerOperationDocs.News.ConvertEventToNewsSummary, Description = DioceseSwaggerOperationDocs.News.ConvertEventToNewsDescription)]
        public async Task<IActionResult> ConvertEventToNews([FromBody] NewsConvertEventDTO input)
        {
            return ApiResultArgs(await service.ConvertEventAsync(NewsPortal.Diocese, input), APIHttpType.HttpPost);
        }

        #endregion POST Methods

        #region PUT Methods

        /// <summary>
        /// Updates a diocese item.
        /// </summary>
        /// <remarks>
        /// Purpose: The Save button of the edit form.
        /// Request Flow: Client API PUT -> NewsController.UpdateNews() -> INewsService.UpdateAsync() -> Database.
        /// Validation Details: NewsUpdateDTOValidator runs before the action; FeatureAccessFilter checks the Read/Write right on the feature.
        /// Business Logic: None at the controller level; passes the portal Diocese and delegates to the service layer.
        /// Service Interaction: Calls INewsService.UpdateAsync().
        /// Response Details: Standard ResultArgs with status 200, or 400, 401, 403, 404, 422, 500.
        /// </remarks>
        /// <param name="input">The form with the identifier.</param>
        /// <returns>The outcome.</returns>
        /// <response code="200">Updated.</response>
        /// <response code="400">A value is invalid.</response>
        /// <response code="403">No right to change the feature.</response>
        /// <response code="404">No such item in the scope.</response>
        /// <response code="422">The category, the type, a role or a parish is not offered.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpPut]
        [ActionName(ApiActionName.Diocese.UpdateNews)]
        [SwaggerOperation(Summary = DioceseSwaggerOperationDocs.News.UpdateNewsSummary, Description = DioceseSwaggerOperationDocs.News.UpdateNewsDescription)]
        public async Task<IActionResult> UpdateNews([FromBody] NewsUpdateDTO input)
        {
            return ApiResultArgs(await service.UpdateAsync(NewsPortal.Diocese, input), APIHttpType.HttpPut);
        }

        #endregion PUT Methods

        #region DELETE Methods

        /// <summary>
        /// Deletes a diocese item.
        /// </summary>
        /// <remarks>
        /// Purpose: The delete action of the grid.
        /// Request Flow: Client API DELETE -> NewsController.DeleteNews() -> INewsService.DeleteAsync() -> Database.
        /// Validation Details: FeatureAccessFilter checks the Read/Write right on the feature.
        /// Business Logic: None at the controller level; passes the portal Diocese and delegates to the service layer.
        /// Service Interaction: Calls INewsService.DeleteAsync().
        /// Response Details: Standard ResultArgs with status 200, or 401, 403, 404, 500.
        /// </remarks>
        /// <param name="id">The item identifier.</param>
        /// <returns>The outcome.</returns>
        /// <response code="200">Deleted.</response>
        /// <response code="403">No right to change the feature.</response>
        /// <response code="404">No such item in the scope.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpDelete]
        [ActionName(ApiActionName.Diocese.DeleteNews)]
        [SwaggerOperation(Summary = DioceseSwaggerOperationDocs.News.DeleteNewsSummary, Description = DioceseSwaggerOperationDocs.News.DeleteNewsDescription)]
        public async Task<IActionResult> DeleteNews([FromQuery] int id)
        {
            return ApiResultArgs(await service.DeleteAsync(NewsPortal.Diocese, id), APIHttpType.HttpDelete);
        }

        /// <summary>
        /// Removes the banner of a diocese item.
        /// </summary>
        /// <remarks>
        /// Purpose: The Remove Banner button of the edit form.
        /// Request Flow: Client API DELETE -> NewsController.RemoveBanner() -> INewsService.RemoveBannerAsync() -> Database and file folder.
        /// Validation Details: FeatureAccessFilter checks the Read/Write right on the feature.
        /// Business Logic: None at the controller level; passes the portal Diocese and delegates to the service layer.
        /// Service Interaction: Calls INewsService.RemoveBannerAsync().
        /// Response Details: Standard ResultArgs with status 200, or 401, 403, 404, 500.
        /// </remarks>
        /// <param name="newsId">The item identifier.</param>
        /// <returns>The outcome.</returns>
        /// <response code="200">Removed.</response>
        /// <response code="403">No right to change the feature.</response>
        /// <response code="404">No banner, or no such item in the scope.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpDelete]
        [ActionName(ApiActionName.Diocese.RemoveBanner)]
        [SwaggerOperation(Summary = DioceseSwaggerOperationDocs.News.RemoveBannerSummary, Description = DioceseSwaggerOperationDocs.News.RemoveBannerDescription)]
        public async Task<IActionResult> RemoveBanner([FromQuery] int newsId)
        {
            return ApiResultArgs(await service.RemoveBannerAsync(NewsPortal.Diocese, newsId), APIHttpType.HttpDelete);
        }

        /// <summary>
        /// Removes a gallery image or attachment of a diocese item.
        /// </summary>
        /// <remarks>
        /// Purpose: The remove action of a file on the edit form.
        /// Request Flow: Client API DELETE -> NewsController.DeleteFile() -> INewsService.DeleteFileAsync() -> Database and file folder.
        /// Validation Details: FeatureAccessFilter checks the Read/Write right on the feature.
        /// Business Logic: None at the controller level; passes the portal Diocese and delegates to the service layer.
        /// Service Interaction: Calls INewsService.DeleteFileAsync().
        /// Response Details: Standard ResultArgs with status 200, or 401, 403, 404, 500.
        /// </remarks>
        /// <param name="newsId">The item identifier.</param>
        /// <param name="fileId">The file identifier.</param>
        /// <returns>The outcome.</returns>
        /// <response code="200">Deleted.</response>
        /// <response code="403">No right to change the feature.</response>
        /// <response code="404">No such file of an item in the scope.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpDelete]
        [ActionName(ApiActionName.Diocese.DeleteFile)]
        [SwaggerOperation(Summary = DioceseSwaggerOperationDocs.News.DeleteFileSummary, Description = DioceseSwaggerOperationDocs.News.DeleteFileDescription)]
        public async Task<IActionResult> DeleteFile([FromQuery] int newsId, [FromQuery] int fileId)
        {
            return ApiResultArgs(await service.DeleteFileAsync(NewsPortal.Diocese, newsId, fileId), APIHttpType.HttpDelete);
        }

        #endregion DELETE Methods
    }
}
