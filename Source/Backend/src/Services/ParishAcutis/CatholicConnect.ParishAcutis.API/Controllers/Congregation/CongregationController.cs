namespace CatholicConnect.ParishAcutis.API.Controllers.Congregation
{
    /// <summary>
    /// API controller of the global congregation master of the Acutis portal (menu feature "Congregations", Religious Congregations decision RC2).
    /// Every action needs a signed-in user with the right on the feature: Read Only may read, Read/Write may also change.
    /// Service Responsibility:
    /// - ICongregationService applies the business rules and returns ResultArgs; the creator and updater are the signed-in user, never a value of the request.
    /// </summary>
    [Authorize]
    [FeatureAccess(ParishAcutisFeature.Congregations)]
    [ApiExplorerSettings(GroupName = SwaggerModuleDoc.ParishAcutis)]
    [SwaggerTag(ParishAcutisSwaggerOperationDocs.Congregation.ControllerDescription)]
    public class CongregationController(ICongregationService service): BaseController
    {
        #region GET Methods

        /// <summary>
        /// Returns one page of the congregation master.
        /// </summary>
        /// <remarks>
        /// Purpose: The Congregations list (server-side paging, search, sort, type, right and active filters).
        /// Request Flow: Client API GET -> CongregationController.GetCongregations() -> ICongregationService.GetCongregationListAsync() -> Database.
        /// Validation Details: CongregationQueryDTOValidator runs before the action; FeatureAccessFilter checks the right on the feature.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls ICongregationService.GetCongregationListAsync().
        /// Response Details: Standard ResultArgs holding a PagedResult of CongregationListResult with status 200, or 400, 401, 403, 500.
        /// </remarks>
        /// <param name="query">Paging, search, sort and filter values.</param>
        /// <returns>The page and the total count.</returns>
        /// <response code="200">The page.</response>
        /// <response code="400">The query values are invalid.</response>
        /// <response code="403">No right on the feature.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpGet]
        [ActionName(ApiActionName.ParishAcutis.GetCongregations)]
        [SwaggerOperation(Summary = ParishAcutisSwaggerOperationDocs.Congregation.GetCongregationsSummary, Description = ParishAcutisSwaggerOperationDocs.Congregation.GetCongregationsDescription)]
        public async Task<IActionResult> GetCongregations([FromQuery] CongregationQueryDTO query)
        {
            return ApiResultArgs(await service.GetCongregationListAsync(query), APIHttpType.HttpGet);
        }

        /// <summary>
        /// Returns one congregation.
        /// </summary>
        /// <remarks>
        /// Purpose: Fill the congregation form.
        /// Request Flow: Client API GET -> CongregationController.GetCongregation() -> ICongregationService.GetCongregationByIdAsync() -> Database.
        /// Validation Details: FeatureAccessFilter checks the right on the feature.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls ICongregationService.GetCongregationByIdAsync().
        /// Response Details: Standard ResultArgs holding a CongregationResult with status 200, or 401, 403, 404, 500.
        /// </remarks>
        /// <param name="id">The congregation identifier.</param>
        /// <returns>The congregation.</returns>
        /// <response code="200">The congregation.</response>
        /// <response code="403">No right on the feature.</response>
        /// <response code="404">No such congregation.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpGet]
        [ActionName(ApiActionName.ParishAcutis.GetCongregation)]
        [SwaggerOperation(Summary = ParishAcutisSwaggerOperationDocs.Congregation.GetCongregationSummary, Description = ParishAcutisSwaggerOperationDocs.Congregation.GetCongregationDescription)]
        public async Task<IActionResult> GetCongregation([FromQuery] int id)
        {
            return ApiResultArgs(await service.GetCongregationByIdAsync(id), APIHttpType.HttpGet);
        }

        /// <summary>
        /// Returns the matching active congregations and the live dioceses.
        /// </summary>
        /// <remarks>
        /// Purpose: The Link To Existing picker and the home diocese select.
        /// Request Flow: Client API GET -> CongregationController.GetCongregationOptions() -> ICongregationService.GetCongregationOptionsAsync() -> Database.
        /// Validation Details: CongregationOptionQueryDTOValidator runs before the action; FeatureAccessFilter checks the right on the feature.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls ICongregationService.GetCongregationOptionsAsync().
        /// Response Details: Standard ResultArgs holding a CongregationOptionsResult with status 200, or 400, 401, 403, 500.
        /// </remarks>
        /// <param name="query">The type, the search text and the page size.</param>
        /// <returns>The two lists.</returns>
        /// <response code="200">The lists.</response>
        /// <response code="400">The query values are invalid.</response>
        /// <response code="403">No right on the feature.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpGet]
        [ActionName(ApiActionName.ParishAcutis.GetCongregationOptions)]
        [SwaggerOperation(Summary = ParishAcutisSwaggerOperationDocs.Congregation.GetCongregationOptionsSummary, Description = ParishAcutisSwaggerOperationDocs.Congregation.GetCongregationOptionsDescription)]
        public async Task<IActionResult> GetCongregationOptions([FromQuery] CongregationOptionQueryDTO query)
        {
            return ApiResultArgs(await service.GetCongregationOptionsAsync(query), APIHttpType.HttpGet);
        }

        /// <summary>
        /// Returns the logo of a congregation as an image file.
        /// </summary>
        /// <remarks>
        /// Purpose: Show the logo on the congregation form; the browser never receives a file path.
        /// Request Flow: Client API GET -> CongregationController.GetCongregationLogo() -> ICongregationService.GetCongregationLogoAsync() -> Database and file folder.
        /// Validation Details: FeatureAccessFilter checks the right on the feature.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls ICongregationService.GetCongregationLogoAsync().
        /// Response Details: The image file (image/png or image/jpeg) with status 200, or the ResultArgs envelope with 401, 403, 404, 500.
        /// </remarks>
        /// <param name="id">The congregation identifier.</param>
        /// <returns>The image file.</returns>
        /// <response code="200">The image file.</response>
        /// <response code="403">No right on the feature.</response>
        /// <response code="404">No such congregation, or the congregation has no logo.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpGet]
        [ActionName(ApiActionName.ParishAcutis.GetCongregationLogo)]
        [SwaggerOperation(Summary = ParishAcutisSwaggerOperationDocs.Congregation.GetCongregationLogoSummary, Description = ParishAcutisSwaggerOperationDocs.Congregation.GetCongregationLogoDescription)]
        public async Task<IActionResult> GetCongregationLogo([FromQuery] int id)
        {
            return ApiFileResultArgs(await service.GetCongregationLogoAsync(id), APIHttpType.HttpGet);
        }

        #endregion GET Methods

        #region POST Methods

        /// <summary>
        /// Adds a congregation to the master.
        /// </summary>
        /// <remarks>
        /// Purpose: The Save button of the add form.
        /// Request Flow: Client API POST -> CongregationController.SaveCongregation() -> ICongregationService.AddCongregationAsync() -> Database.
        /// Validation Details: CongregationDTOValidator runs before the action; FeatureAccessFilter checks Read/Write on the feature.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls ICongregationService.AddCongregationAsync().
        /// Response Details: Standard ResultArgs holding the new id with status 201, or 400, 401, 403, 409, 422, 500.
        /// </remarks>
        /// <param name="input">The values of the new congregation.</param>
        /// <returns>The new identifier.</returns>
        /// <response code="201">Created.</response>
        /// <response code="400">The form is invalid.</response>
        /// <response code="403">No Read/Write right on the feature.</response>
        /// <response code="409">A congregation of the same type has this name.</response>
        /// <response code="422">The home diocese or the generalate country is not valid.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpPost]
        [ActionName(ApiActionName.ParishAcutis.SaveCongregation)]
        [SwaggerOperation(Summary = ParishAcutisSwaggerOperationDocs.Congregation.SaveCongregationSummary, Description = ParishAcutisSwaggerOperationDocs.Congregation.SaveCongregationDescription)]
        public async Task<IActionResult> SaveCongregation([FromBody] CongregationDTO input)
        {
            return ApiResultArgs(await service.AddCongregationAsync(input), APIHttpType.HttpPost);
        }

        #endregion POST Methods

        #region PUT Methods

        /// <summary>
        /// Saves the changes to a congregation.
        /// </summary>
        /// <remarks>
        /// Purpose: The Save button of the edit form.
        /// Request Flow: Client API PUT -> CongregationController.UpdateCongregation() -> ICongregationService.UpdateCongregationAsync() -> Database.
        /// Validation Details: CongregationUpdateDTOValidator runs before the action; FeatureAccessFilter checks Read/Write on the feature.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls ICongregationService.UpdateCongregationAsync().
        /// Response Details: Standard ResultArgs with status 200, or 400, 401, 403, 404, 409, 422, 500.
        /// </remarks>
        /// <param name="input">The identifier and the new values.</param>
        /// <returns>The outcome.</returns>
        /// <response code="200">Updated.</response>
        /// <response code="400">The form is invalid.</response>
        /// <response code="403">No Read/Write right on the feature.</response>
        /// <response code="404">No such congregation.</response>
        /// <response code="409">The name is used in the type, or the type cannot change while the congregation is present in a diocese.</response>
        /// <response code="422">The home diocese or the generalate country is not valid.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpPut]
        [ActionName(ApiActionName.ParishAcutis.UpdateCongregation)]
        [SwaggerOperation(Summary = ParishAcutisSwaggerOperationDocs.Congregation.UpdateCongregationSummary, Description = ParishAcutisSwaggerOperationDocs.Congregation.UpdateCongregationDescription)]
        public async Task<IActionResult> UpdateCongregation([FromBody] CongregationUpdateDTO input)
        {
            return ApiResultArgs(await service.UpdateCongregationAsync(input), APIHttpType.HttpPut);
        }

        /// <summary>
        /// Uploads the logo of a congregation.
        /// </summary>
        /// <remarks>
        /// Purpose: The logo upload of the form (multipart/form-data).
        /// Request Flow: Client API PUT (multipart) -> CongregationController.SaveCongregationLogo() -> ICongregationService.SaveCongregationLogoAsync() -> File folder and Database.
        /// Validation Details: CongregationLogoDTOValidator runs before the action (PNG or JPEG by signature and extension, at most 1 MB); FeatureAccessFilter checks Read/Write on the feature.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls ICongregationService.SaveCongregationLogoAsync().
        /// Response Details: Standard ResultArgs with status 200, or 400, 401, 403, 404, 500.
        /// </remarks>
        /// <param name="input">The congregation and the image.</param>
        /// <returns>The outcome.</returns>
        /// <response code="200">Stored.</response>
        /// <response code="400">No image, or not a PNG or JPEG of at most 1 MB.</response>
        /// <response code="403">No Read/Write right on the feature.</response>
        /// <response code="404">No such congregation.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpPut]
        [ActionName(ApiActionName.ParishAcutis.SaveCongregationLogo)]
        [SwaggerOperation(Summary = ParishAcutisSwaggerOperationDocs.Congregation.SaveCongregationLogoSummary, Description = ParishAcutisSwaggerOperationDocs.Congregation.SaveCongregationLogoDescription)]
        public async Task<IActionResult> SaveCongregationLogo([FromForm] CongregationLogoDTO input)
        {
            return ApiResultArgs(await service.SaveCongregationLogoAsync(input), APIHttpType.HttpPut);
        }

        #endregion PUT Methods

        #region DELETE Methods

        /// <summary>
        /// Deletes a congregation of the master.
        /// </summary>
        /// <remarks>
        /// Purpose: The delete action of the list.
        /// Request Flow: Client API DELETE -> CongregationController.DeleteCongregation() -> ICongregationService.DeleteCongregationAsync() -> Database.
        /// Validation Details: FeatureAccessFilter checks Read/Write on the feature.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls ICongregationService.DeleteCongregationAsync().
        /// Response Details: Standard ResultArgs with status 200, or 401, 403, 404, 409, 500.
        /// </remarks>
        /// <param name="id">The congregation identifier.</param>
        /// <returns>The outcome.</returns>
        /// <response code="200">Deleted.</response>
        /// <response code="403">No Read/Write right on the feature.</response>
        /// <response code="404">No such congregation.</response>
        /// <response code="409">A diocese or a province uses the congregation.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpDelete]
        [ActionName(ApiActionName.ParishAcutis.DeleteCongregation)]
        [SwaggerOperation(Summary = ParishAcutisSwaggerOperationDocs.Congregation.DeleteCongregationSummary, Description = ParishAcutisSwaggerOperationDocs.Congregation.DeleteCongregationDescription)]
        public async Task<IActionResult> DeleteCongregation([FromQuery] int id)
        {
            return ApiResultArgs(await service.DeleteCongregationAsync(id), APIHttpType.HttpDelete);
        }

        /// <summary>
        /// Removes the logo of a congregation.
        /// </summary>
        /// <remarks>
        /// Purpose: The logo removal of the form.
        /// Request Flow: Client API DELETE -> CongregationController.DeleteCongregationLogo() -> ICongregationService.DeleteCongregationLogoAsync() -> Database and file folder.
        /// Validation Details: FeatureAccessFilter checks Read/Write on the feature.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls ICongregationService.DeleteCongregationLogoAsync().
        /// Response Details: Standard ResultArgs with status 200, or 401, 403, 404, 500.
        /// </remarks>
        /// <param name="id">The congregation identifier.</param>
        /// <returns>The outcome.</returns>
        /// <response code="200">Removed.</response>
        /// <response code="403">No Read/Write right on the feature.</response>
        /// <response code="404">No such congregation, or it has no logo.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpDelete]
        [ActionName(ApiActionName.ParishAcutis.DeleteCongregationLogo)]
        [SwaggerOperation(Summary = ParishAcutisSwaggerOperationDocs.Congregation.DeleteCongregationLogoSummary, Description = ParishAcutisSwaggerOperationDocs.Congregation.DeleteCongregationLogoDescription)]
        public async Task<IActionResult> DeleteCongregationLogo([FromQuery] int id)
        {
            return ApiResultArgs(await service.DeleteCongregationLogoAsync(id), APIHttpType.HttpDelete);
        }

        #endregion DELETE Methods
    }
}
