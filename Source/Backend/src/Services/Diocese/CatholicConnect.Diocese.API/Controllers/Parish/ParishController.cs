namespace CatholicConnect.Diocese.API.Controllers.Parish
{
    /// <summary>
    /// API controller for the parishes of the signed-in user's diocese in the Diocese microservice (menu feature "Parish").
    /// Service Responsibility:
    /// - IParishService applies the business rules and returns ResultArgs; every action is limited to the user's diocese.
    /// </summary>
    [Authorize]
    [FeatureAccess(DioceseFeature.Parish)]
    [ApiExplorerSettings(GroupName = SwaggerModuleDoc.Diocese)]
    [SwaggerTag(DioceseSwaggerOperationDocs.Parish.ControllerDescription)]
    public class ParishController(IParishService service): BaseController
    {
        #region GET Methods

        /// <summary>
        /// Returns one page of the diocese's parishes.
        /// </summary>
        /// <remarks>
        /// Purpose: The parish list (server-side paging, search and sort).
        /// Request Flow: Client API GET -> ParishController.GetParishes() -> IParishService.GetParishListAsync() -> Database.
        /// Validation Details: ParishQueryDTOValidator runs before the action; FeatureAccessFilter checks the right on the feature.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls IParishService.GetParishListAsync().
        /// Response Details: Standard ResultArgs holding a PagedResult of ParishBaseResult with status 200, or 400, 401, 403, 500.
        /// </remarks>
        /// <param name="query">Paging, search and sort values.</param>
        /// <returns>The page and the total count.</returns>
        /// <response code="200">The page.</response>
        /// <response code="400">The query values are invalid.</response>
        /// <response code="403">No right on the feature.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpGet]
        [ActionName(ApiActionName.Diocese.GetParishes)]
        [SwaggerOperation(Summary = DioceseSwaggerOperationDocs.Parish.GetParishesSummary, Description = DioceseSwaggerOperationDocs.Parish.GetParishesDescription)]
        public async Task<IActionResult> GetParishes([FromQuery] ParishQueryDTO query)
        {
            return ApiResultArgs(await service.GetParishListAsync(query), APIHttpType.HttpGet);
        }

        /// <summary>
        /// Returns one parish of the diocese.
        /// </summary>
        /// <remarks>
        /// Purpose: Fill the parish edit form.
        /// Request Flow: Client API GET -> ParishController.GetParish() -> IParishService.GetParishByIdAsync() -> Database.
        /// Validation Details: None; FeatureAccessFilter checks the right on the feature.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls IParishService.GetParishByIdAsync().
        /// Response Details: Standard ResultArgs holding a ParishResult with status 200, or 401, 403, 404, 500.
        /// </remarks>
        /// <param name="id">The parish identifier.</param>
        /// <returns>The parish.</returns>
        /// <response code="200">The parish.</response>
        /// <response code="403">No right on the feature.</response>
        /// <response code="404">No such parish in the diocese.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpGet]
        [ActionName(ApiActionName.Diocese.GetParish)]
        [SwaggerOperation(Summary = DioceseSwaggerOperationDocs.Parish.GetParishSummary, Description = DioceseSwaggerOperationDocs.Parish.GetParishDescription)]
        public async Task<IActionResult> GetParish([FromQuery] int id)
        {
            return ApiResultArgs(await service.GetParishByIdAsync(id), APIHttpType.HttpGet);
        }

        /// <summary>
        /// Returns the lists of the parish form.
        /// </summary>
        /// <remarks>
        /// Purpose: Fill the vicariate, pastor, clergy, country and state lists and tell the form whether the Id is typed.
        /// Request Flow: Client API GET -> ParishController.GetParishOptions() -> IParishService.GetParishOptionsAsync() -> Database.
        /// Validation Details: None; FeatureAccessFilter checks the right on the feature.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls IParishService.GetParishOptionsAsync().
        /// Response Details: Standard ResultArgs holding a ParishOptionsResult with status 200, or 401, 403, 500.
        /// </remarks>
        /// <returns>The lists of the form.</returns>
        /// <response code="200">The lists.</response>
        /// <response code="403">No right on the feature.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpGet]
        [ActionName(ApiActionName.Diocese.GetParishOptions)]
        [SwaggerOperation(Summary = DioceseSwaggerOperationDocs.Parish.GetParishOptionsSummary, Description = DioceseSwaggerOperationDocs.Parish.GetParishOptionsDescription)]
        public async Task<IActionResult> GetParishOptions()
        {
            return ApiResultArgs(await service.GetParishOptionsAsync(), APIHttpType.HttpGet);
        }

        /// <summary>
        /// Returns the logo of a parish of the diocese as an image file.
        /// </summary>
        /// <remarks>
        /// Purpose: Show the logo on the Edit Parish form; the browser never receives a file path.
        /// Request Flow: Client API GET -> ParishController.GetParishLogo() -> IParishService.GetParishLogoAsync() -> Database and file folder.
        /// Validation Details: None; FeatureAccessFilter checks the right on the feature.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls IParishService.GetParishLogoAsync().
        /// Response Details: The image file (image/png or image/jpeg) with status 200, or the ResultArgs envelope with 400, 401, 404, 500.
        /// </remarks>
        /// <param name="id">The parish identifier.</param>
        /// <returns>The image.</returns>
        /// <response code="200">The image.</response>
        /// <response code="404">No such parish in the diocese, or no logo.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpGet]
        [ActionName(ApiActionName.Diocese.GetParishLogo)]
        [SwaggerOperation(Summary = DioceseSwaggerOperationDocs.Parish.GetParishLogoSummary, Description = DioceseSwaggerOperationDocs.Parish.GetParishLogoDescription)]
        public async Task<IActionResult> GetParishLogo([FromQuery] int id)
        {
            return ApiFileResultArgs(await service.GetParishLogoAsync(id), APIHttpType.HttpGet);
        }

        #endregion GET Methods

        #region POST Methods

        /// <summary>
        /// Adds a parish to the diocese.
        /// </summary>
        /// <remarks>
        /// Purpose: The Save button of the add form.
        /// Request Flow: Client API POST -> ParishController.SaveParish() -> IParishService.AddParishAsync() -> Database.
        /// Validation Details: ParishDTOValidator runs before the action; FeatureAccessFilter checks Read/Write on the feature.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls IParishService.AddParishAsync().
        /// Response Details: Standard ResultArgs holding the new id with status 201, or 400, 401, 403, 409, 422, 500.
        /// </remarks>
        /// <param name="input">The values of the new parish.</param>
        /// <returns>The new identifier.</returns>
        /// <response code="201">Created.</response>
        /// <response code="400">The body is invalid.</response>
        /// <response code="403">No Read/Write right on the feature.</response>
        /// <response code="409">The id or e-mail of the parish, or the administrator's login e-mail, is already used.</response>
        /// <response code="422">The id is missing, or the vicariate, state, pastor or clergy is not valid.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpPost]
        [ActionName(ApiActionName.Diocese.SaveParish)]
        [SwaggerOperation(Summary = DioceseSwaggerOperationDocs.Parish.SaveParishSummary, Description = DioceseSwaggerOperationDocs.Parish.SaveParishDescription)]
        public async Task<IActionResult> SaveParish([FromBody] ParishDTO input)
        {
            return ApiResultArgs(await service.AddParishAsync(input), APIHttpType.HttpPost);
        }

        #endregion POST Methods

        #region PUT Methods

        /// <summary>
        /// Saves the changes to a parish of the diocese.
        /// </summary>
        /// <remarks>
        /// Purpose: The Save button of the edit form.
        /// Request Flow: Client API PUT -> ParishController.UpdateParish() -> IParishService.UpdateParishAsync() -> Database.
        /// Validation Details: ParishUpdateDTOValidator runs before the action; FeatureAccessFilter checks Read/Write on the feature.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls IParishService.UpdateParishAsync().
        /// Response Details: Standard ResultArgs with status 200, or 400, 401, 403, 404, 409, 422, 500.
        /// </remarks>
        /// <param name="input">The identifier and the new values.</param>
        /// <returns>The outcome.</returns>
        /// <response code="200">Updated.</response>
        /// <response code="400">The body is invalid.</response>
        /// <response code="403">No Read/Write right on the feature.</response>
        /// <response code="404">No such parish in the diocese.</response>
        /// <response code="409">The e-mail of the parish or the administrator's login e-mail is already used.</response>
        /// <response code="422">The vicariate or state is not valid, or a new administrator has no password.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpPut]
        [ActionName(ApiActionName.Diocese.UpdateParish)]
        [SwaggerOperation(Summary = DioceseSwaggerOperationDocs.Parish.UpdateParishSummary, Description = DioceseSwaggerOperationDocs.Parish.UpdateParishDescription)]
        public async Task<IActionResult> UpdateParish([FromBody] ParishUpdateDTO input)
        {
            return ApiResultArgs(await service.UpdateParishAsync(input), APIHttpType.HttpPut);
        }

        /// <summary>
        /// Uploads the logo of a parish of the diocese.
        /// </summary>
        /// <remarks>
        /// Purpose: The logo upload of the Add and Edit Parish form (sent after the parish is saved).
        /// Request Flow: Client API PUT (multipart) -> ParishController.SaveParishLogo() -> IParishService.SaveParishLogoAsync() -> File folder and Database.
        /// Validation Details: ParishLogoDTOValidator runs before the action (PNG or JPEG by signature and extension, at most 1 MB); FeatureAccessFilter checks Read/Write on the feature.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls IParishService.SaveParishLogoAsync().
        /// Response Details: Standard ResultArgs with status 200, or 400, 401, 404, 500.
        /// </remarks>
        /// <param name="input">The parish and the logo image.</param>
        /// <returns>The outcome.</returns>
        /// <response code="200">Uploaded.</response>
        /// <response code="400">No image, too large, or not a PNG or JPEG.</response>
        /// <response code="404">No such parish in the diocese.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpPut]
        [ActionName(ApiActionName.Diocese.SaveParishLogo)]
        [SwaggerOperation(Summary = DioceseSwaggerOperationDocs.Parish.SaveParishLogoSummary, Description = DioceseSwaggerOperationDocs.Parish.SaveParishLogoDescription)]
        public async Task<IActionResult> SaveParishLogo([FromForm] ParishLogoDTO input)
        {
            return ApiResultArgs(await service.SaveParishLogoAsync(input), APIHttpType.HttpPut);
        }

        #endregion PUT Methods

        #region DELETE Methods

        /// <summary>
        /// Deletes a parish of the diocese.
        /// </summary>
        /// <remarks>
        /// Purpose: The delete action of the list.
        /// Request Flow: Client API DELETE -> ParishController.DeleteParish() -> IParishService.DeleteParishAsync() -> Database.
        /// Validation Details: None; FeatureAccessFilter checks Read/Write on the feature.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls IParishService.DeleteParishAsync().
        /// Response Details: Standard ResultArgs with status 200, or 401, 403, 404, 500.
        /// </remarks>
        /// <param name="id">The parish identifier.</param>
        /// <returns>The outcome.</returns>
        /// <response code="200">Deleted.</response>
        /// <response code="403">No Read/Write right on the feature.</response>
        /// <response code="404">No such parish in the diocese.</response>
        /// <response code="409">The parish has mission parishes.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpDelete]
        [ActionName(ApiActionName.Diocese.DeleteParish)]
        [SwaggerOperation(Summary = DioceseSwaggerOperationDocs.Parish.DeleteParishSummary, Description = DioceseSwaggerOperationDocs.Parish.DeleteParishDescription)]
        public async Task<IActionResult> DeleteParish([FromQuery] int id)
        {
            return ApiResultArgs(await service.DeleteParishAsync(id), APIHttpType.HttpDelete);
        }

        /// <summary>
        /// Removes the logo of a parish of the diocese.
        /// </summary>
        /// <remarks>
        /// Purpose: The remove logo action of the Edit Parish form.
        /// Request Flow: Client API DELETE -> ParishController.DeleteParishLogo() -> IParishService.DeleteParishLogoAsync() -> Database and file folder.
        /// Validation Details: None; FeatureAccessFilter checks Read/Write on the feature.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls IParishService.DeleteParishLogoAsync().
        /// Response Details: Standard ResultArgs with status 200, or 400, 401, 404, 500.
        /// </remarks>
        /// <param name="id">The parish identifier.</param>
        /// <returns>The outcome.</returns>
        /// <response code="200">Removed.</response>
        /// <response code="404">No such parish in the diocese, or no logo.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpDelete]
        [ActionName(ApiActionName.Diocese.DeleteParishLogo)]
        [SwaggerOperation(Summary = DioceseSwaggerOperationDocs.Parish.DeleteParishLogoSummary, Description = DioceseSwaggerOperationDocs.Parish.DeleteParishLogoDescription)]
        public async Task<IActionResult> DeleteParishLogo([FromQuery] int id)
        {
            return ApiResultArgs(await service.DeleteParishLogoAsync(id), APIHttpType.HttpDelete);
        }

        #endregion DELETE Methods
    }
}
