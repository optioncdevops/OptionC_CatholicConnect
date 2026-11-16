namespace CatholicConnect.Parish.API.Controllers.Newsletter
{
    /// <summary>
    /// API controller for the newsletters of the Parish microservice (menu "Newsletters", feature 20, decision P57): a name, the days and one PDF, JPEG or PNG
    /// file per newsletter, stored under the service file root and served through this controller only. Every action needs a signed-in user with the right on
    /// the feature: Read Only may read, Read/Write may also change.
    /// Service Responsibility:
    /// - INewsletterService applies the business rules, checks and stores the files and returns ResultArgs; the parish and the user are the token's.
    /// </summary>
    [Authorize]
    [FeatureAccess(ParishFeature.Newsletters)]
    [ApiExplorerSettings(GroupName = SwaggerModuleDoc.Parish)]
    [SwaggerTag(ParishSwaggerOperationDocs.Newsletter.ControllerDescription)]
    public class NewsletterController(INewsletterService service): BaseController
    {
        #region GET Methods

        /// <summary>
        /// Returns one page of the newsletters of the parish.
        /// </summary>
        /// <remarks>
        /// Purpose: The Newsletters grid (server-side paging, search, sort, the optional range).
        /// Request Flow: Client API GET -> NewsletterController.GetNewsletters() -> INewsletterService.GetNewslettersAsync() -> Database.
        /// Validation Details: NewsletterQueryDTOValidator runs before the action; FeatureAccessFilter checks the right on the feature.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls INewsletterService.GetNewslettersAsync().
        /// Response Details: Standard ResultArgs holding a PagedResult of NewsletterResult with status 200, or 400, 401, 403, 500.
        /// </remarks>
        /// <param name="query">The paging, search, sort values and the optional range.</param>
        /// <returns>The page and the total count.</returns>
        /// <response code="200">The page.</response>
        /// <response code="400">The query values are invalid.</response>
        /// <response code="403">No right on the feature.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpGet]
        [ActionName(ApiActionName.Parish.GetNewsletters)]
        [SwaggerOperation(Summary = ParishSwaggerOperationDocs.Newsletter.GetNewslettersSummary, Description = ParishSwaggerOperationDocs.Newsletter.GetNewslettersDescription)]
        public async Task<IActionResult> GetNewsletters([FromQuery] NewsletterQueryDTO query)
        {
            return ApiResultArgs(await service.GetNewslettersAsync(query), APIHttpType.HttpGet);
        }

        /// <summary>
        /// Returns one newsletter.
        /// </summary>
        /// <remarks>
        /// Purpose: The edit dialog.
        /// Request Flow: Client API GET -> NewsletterController.GetNewsletter() -> INewsletterService.GetNewsletterAsync() -> Database.
        /// Validation Details: FeatureAccessFilter checks the right on the feature.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls INewsletterService.GetNewsletterAsync().
        /// Response Details: Standard ResultArgs holding NewsletterResult with status 200, or 401, 403, 404, 500.
        /// </remarks>
        /// <param name="id">The newsletter identifier.</param>
        /// <returns>The newsletter.</returns>
        /// <response code="200">The newsletter.</response>
        /// <response code="403">No right on the feature.</response>
        /// <response code="404">No such newsletter in the parish.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpGet]
        [ActionName(ApiActionName.Parish.GetNewsletter)]
        [SwaggerOperation(Summary = ParishSwaggerOperationDocs.Newsletter.GetNewsletterSummary, Description = ParishSwaggerOperationDocs.Newsletter.GetNewsletterDescription)]
        public async Task<IActionResult> GetNewsletter([FromQuery] int id)
        {
            return ApiResultArgs(await service.GetNewsletterAsync(id), APIHttpType.HttpGet);
        }

        /// <summary>
        /// Returns the file of one newsletter.
        /// </summary>
        /// <remarks>
        /// Purpose: Open or save the file of a newsletter; the browser never receives a file path.
        /// Request Flow: Client API GET -> NewsletterController.GetNewsletterFile() -> INewsletterService.GetNewsletterFileAsync() -> Database and file folder.
        /// Validation Details: FeatureAccessFilter checks the right on the feature.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls INewsletterService.GetNewsletterFileAsync().
        /// Response Details: The file (application/pdf, image/jpeg or image/png) with status 200, or the ResultArgs envelope with 401, 403, 404, 500.
        /// </remarks>
        /// <param name="id">The newsletter identifier.</param>
        /// <returns>The file.</returns>
        /// <response code="200">The file.</response>
        /// <response code="403">No right on the feature.</response>
        /// <response code="404">No such newsletter in the parish, or its file is missing.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpGet]
        [ActionName(ApiActionName.Parish.GetNewsletterFile)]
        [SwaggerOperation(Summary = ParishSwaggerOperationDocs.Newsletter.GetNewsletterFileSummary, Description = ParishSwaggerOperationDocs.Newsletter.GetNewsletterFileDescription)]
        public async Task<IActionResult> GetNewsletterFile([FromQuery] int id)
        {
            return ApiFileResultArgs(await service.GetNewsletterFileAsync(id), APIHttpType.HttpGet);
        }

        #endregion GET Methods

        #region POST Methods

        /// <summary>
        /// Adds a newsletter with its file.
        /// </summary>
        /// <remarks>
        /// Purpose: Save the add dialog.
        /// Request Flow: Client API POST (multipart) -> NewsletterController.SaveNewsletter() -> INewsletterService.AddNewsletterAsync() -> File folder and Database.
        /// Validation Details: NewsletterDTOValidator runs before the action; FeatureAccessFilter checks Read/Write on the feature.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls INewsletterService.AddNewsletterAsync().
        /// Response Details: Standard ResultArgs holding the new id with status 201, or 400, 401, 403, 404, 409, 422, 500.
        /// </remarks>
        /// <param name="input">The form with the file.</param>
        /// <returns>The outcome and the new identifier.</returns>
        /// <response code="201">Saved.</response>
        /// <response code="400">The form is invalid: no file, too large, or not a PDF, JPEG or PNG extension.</response>
        /// <response code="403">No Read/Write right on the feature.</response>
        /// <response code="404">The parish is gone.</response>
        /// <response code="409">The name exists in the parish.</response>
        /// <response code="422">The file is not a PDF, JPEG or PNG file by its content.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpPost]
        [ActionName(ApiActionName.Parish.SaveNewsletter)]
        [SwaggerOperation(Summary = ParishSwaggerOperationDocs.Newsletter.SaveNewsletterSummary, Description = ParishSwaggerOperationDocs.Newsletter.SaveNewsletterDescription)]
        public async Task<IActionResult> SaveNewsletter([FromForm] NewsletterDTO input)
        {
            return ApiResultArgs(await service.AddNewsletterAsync(input), APIHttpType.HttpPost);
        }

        #endregion POST Methods

        #region PUT Methods

        /// <summary>
        /// Updates a newsletter, and replaces its file when a new one is sent.
        /// </summary>
        /// <remarks>
        /// Purpose: Save the edit dialog.
        /// Request Flow: Client API PUT (multipart) -> NewsletterController.UpdateNewsletter() -> INewsletterService.UpdateNewsletterAsync() -> File folder and Database.
        /// Validation Details: NewsletterUpdateDTOValidator runs before the action; FeatureAccessFilter checks Read/Write on the feature.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls INewsletterService.UpdateNewsletterAsync().
        /// Response Details: Standard ResultArgs with status 200, or 400, 401, 403, 404, 409, 422, 500.
        /// </remarks>
        /// <param name="input">The form with the identifier and the optional file.</param>
        /// <returns>The outcome.</returns>
        /// <response code="200">Updated.</response>
        /// <response code="400">The form is invalid.</response>
        /// <response code="403">No Read/Write right on the feature.</response>
        /// <response code="404">No such newsletter in the parish.</response>
        /// <response code="409">The name exists in the parish.</response>
        /// <response code="422">The new file is not a PDF, JPEG or PNG file by its content.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpPut]
        [ActionName(ApiActionName.Parish.UpdateNewsletter)]
        [SwaggerOperation(Summary = ParishSwaggerOperationDocs.Newsletter.UpdateNewsletterSummary, Description = ParishSwaggerOperationDocs.Newsletter.UpdateNewsletterDescription)]
        public async Task<IActionResult> UpdateNewsletter([FromForm] NewsletterUpdateDTO input)
        {
            return ApiResultArgs(await service.UpdateNewsletterAsync(input), APIHttpType.HttpPut);
        }

        #endregion PUT Methods

        #region DELETE Methods

        /// <summary>
        /// Deletes a newsletter.
        /// </summary>
        /// <remarks>
        /// Purpose: The delete action of the grid.
        /// Request Flow: Client API DELETE -> NewsletterController.DeleteNewsletter() -> INewsletterService.DeleteNewsletterAsync() -> Database.
        /// Validation Details: FeatureAccessFilter checks Read/Write on the feature.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls INewsletterService.DeleteNewsletterAsync().
        /// Response Details: Standard ResultArgs with status 200, or 401, 403, 404, 500.
        /// </remarks>
        /// <param name="id">The newsletter identifier.</param>
        /// <returns>The outcome.</returns>
        /// <response code="200">Deleted.</response>
        /// <response code="403">No Read/Write right on the feature.</response>
        /// <response code="404">No such newsletter in the parish.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpDelete]
        [ActionName(ApiActionName.Parish.DeleteNewsletter)]
        [SwaggerOperation(Summary = ParishSwaggerOperationDocs.Newsletter.DeleteNewsletterSummary, Description = ParishSwaggerOperationDocs.Newsletter.DeleteNewsletterDescription)]
        public async Task<IActionResult> DeleteNewsletter([FromQuery] int id)
        {
            return ApiResultArgs(await service.DeleteNewsletterAsync(id), APIHttpType.HttpDelete);
        }

        #endregion DELETE Methods
    }
}
