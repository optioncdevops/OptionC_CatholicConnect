namespace CatholicConnect.ParishAcutis.API.Controllers.Diocese
{
    /// <summary>
    /// API controller for the cross-diocese administration of the ParishAcutis microservice (menu feature "Diocese").
    /// Every action needs a signed-in user with the right on the feature: Read Only may read, Read/Write may also change.
    /// Service Responsibility:
    /// - IDioceseService applies the business rules and returns ResultArgs; the creator and updater are the signed-in user, never a value of the
    ///   request, and the administrator account is addressed through the diocese, never by a user id of the request.
    /// </summary>
    [Authorize]
    [FeatureAccess(ParishAcutisFeature.Diocese)]
    [ApiExplorerSettings(GroupName = SwaggerModuleDoc.ParishAcutis)]
    [SwaggerTag(ParishAcutisSwaggerOperationDocs.Diocese.ControllerDescription)]
    public class DioceseController(IDioceseService service, ILoginTransferService loginTransferService): BaseController
    {
        #region GET Methods

        /// <summary>
        /// Returns one page of the dioceses.
        /// </summary>
        /// <remarks>
        /// Purpose: The diocese list (server-side paging, search, sort and closed filter).
        /// Request Flow: Client API GET -> DioceseController.GetDioceses() -> IDioceseService.GetDioceseListAsync() -> Database.
        /// Validation Details: DioceseQueryDTOValidator runs before the action; FeatureAccessFilter checks the right on the feature.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls IDioceseService.GetDioceseListAsync().
        /// Response Details: Standard ResultArgs holding a PagedResult of DioceseListResult with status 200, or 400, 401, 403, 500.
        /// </remarks>
        /// <param name="query">Paging, search, sort and filter values.</param>
        /// <returns>The page and the total count.</returns>
        /// <response code="200">The page.</response>
        /// <response code="400">The query values are invalid.</response>
        /// <response code="403">No right on the feature.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpGet]
        [ActionName(ApiActionName.ParishAcutis.GetDioceses)]
        [SwaggerOperation(Summary = ParishAcutisSwaggerOperationDocs.Diocese.GetDiocesesSummary, Description = ParishAcutisSwaggerOperationDocs.Diocese.GetDiocesesDescription)]
        public async Task<IActionResult> GetDioceses([FromQuery] DioceseQueryDTO query)
        {
            return ApiResultArgs(await service.GetDioceseListAsync(query), APIHttpType.HttpGet);
        }

        /// <summary>
        /// Returns one diocese with its administrator.
        /// </summary>
        /// <remarks>
        /// Purpose: Fill the diocese edit form.
        /// Request Flow: Client API GET -> DioceseController.GetDiocese() -> IDioceseService.GetDioceseByIdAsync() -> Database.
        /// Validation Details: FeatureAccessFilter checks the right on the feature.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls IDioceseService.GetDioceseByIdAsync().
        /// Response Details: Standard ResultArgs holding a DioceseResult with status 200, or 401, 403, 404, 500. Never a password or a hash.
        /// </remarks>
        /// <param name="id">The diocese identifier.</param>
        /// <returns>The diocese.</returns>
        /// <response code="200">The diocese.</response>
        /// <response code="403">No right on the feature.</response>
        /// <response code="404">No such diocese.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpGet]
        [ActionName(ApiActionName.ParishAcutis.GetDiocese)]
        [SwaggerOperation(Summary = ParishAcutisSwaggerOperationDocs.Diocese.GetDioceseSummary, Description = ParishAcutisSwaggerOperationDocs.Diocese.GetDioceseDescription)]
        public async Task<IActionResult> GetDiocese([FromQuery] int id)
        {
            return ApiResultArgs(await service.GetDioceseByIdAsync(id), APIHttpType.HttpGet);
        }

        /// <summary>
        /// Returns the country and state lists of the diocese form.
        /// </summary>
        /// <remarks>
        /// Purpose: Fill the country and state selects of the diocese form.
        /// Request Flow: Client API GET -> DioceseController.GetDioceseOptions() -> IDioceseService.GetDioceseOptionsAsync() -> Database.
        /// Validation Details: FeatureAccessFilter checks the right on the feature.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls IDioceseService.GetDioceseOptionsAsync().
        /// Response Details: Standard ResultArgs holding a DioceseOptionsResult with status 200, or 401, 403, 500.
        /// </remarks>
        /// <returns>The country and state lists.</returns>
        /// <response code="200">The lists.</response>
        /// <response code="403">No right on the feature.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpGet]
        [ActionName(ApiActionName.ParishAcutis.GetDioceseOptions)]
        [SwaggerOperation(Summary = ParishAcutisSwaggerOperationDocs.Diocese.GetDioceseOptionsSummary, Description = ParishAcutisSwaggerOperationDocs.Diocese.GetDioceseOptionsDescription)]
        public async Task<IActionResult> GetDioceseOptions()
        {
            return ApiResultArgs(await service.GetDioceseOptionsAsync(), APIHttpType.HttpGet);
        }

        /// <summary>
        /// Returns one page of the portal users of a diocese.
        /// </summary>
        /// <remarks>
        /// Purpose: The Diocese Users list (server-side paging, search and sort).
        /// Request Flow: Client API GET -> DioceseController.GetDioceseUsers() -> IDioceseService.GetDioceseUsersAsync() -> Database.
        /// Validation Details: DioceseUserQueryDTOValidator runs before the action; FeatureAccessFilter checks the right on the feature.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls IDioceseService.GetDioceseUsersAsync().
        /// Response Details: Standard ResultArgs holding a DioceseUserPageResult with status 200, or 400, 401, 403, 404, 500. Never a password column.
        /// </remarks>
        /// <param name="query">The diocese, paging, search and sort values.</param>
        /// <returns>The page and the total count.</returns>
        /// <response code="200">The page.</response>
        /// <response code="400">The query values are invalid.</response>
        /// <response code="403">No right on the feature.</response>
        /// <response code="404">No such diocese.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpGet]
        [ActionName(ApiActionName.ParishAcutis.GetDioceseUsers)]
        [SwaggerOperation(Summary = ParishAcutisSwaggerOperationDocs.Diocese.GetDioceseUsersSummary, Description = ParishAcutisSwaggerOperationDocs.Diocese.GetDioceseUsersDescription)]
        public async Task<IActionResult> GetDioceseUsers([FromQuery] DioceseUserQueryDTO query)
        {
            return ApiResultArgs(await service.GetDioceseUsersAsync(query), APIHttpType.HttpGet);
        }

        /// <summary>
        /// Returns the logo of a diocese as an image file.
        /// </summary>
        /// <remarks>
        /// Purpose: Show the logo on the diocese form and list; the browser never receives a file path.
        /// Request Flow: Client API GET -> DioceseController.GetLogo() -> IDioceseService.GetDioceseLogoAsync() -> Database and file folder.
        /// Validation Details: FeatureAccessFilter checks the right on the feature.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls IDioceseService.GetDioceseLogoAsync().
        /// Response Details: The image file (image/png or image/jpeg) with status 200, or the ResultArgs envelope with 401, 403, 404, 500.
        /// </remarks>
        /// <param name="id">The diocese identifier.</param>
        /// <returns>The image file.</returns>
        /// <response code="200">The image file.</response>
        /// <response code="403">No right on the feature.</response>
        /// <response code="404">No such diocese, or the diocese has no logo.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpGet]
        [ActionName(ApiActionName.ParishAcutis.GetLogo)]
        [SwaggerOperation(Summary = ParishAcutisSwaggerOperationDocs.Diocese.GetLogoSummary, Description = ParishAcutisSwaggerOperationDocs.Diocese.GetLogoDescription)]
        public async Task<IActionResult> GetLogo([FromQuery] int id)
        {
            return ApiFileResultArgs(await service.GetDioceseLogoAsync(id), APIHttpType.HttpGet);
        }

        #endregion GET Methods

        #region POST Methods

        /// <summary>
        /// Adds a diocese with its administrator account.
        /// </summary>
        /// <remarks>
        /// Purpose: The Save button of the add form (multipart/form-data with the optional logo).
        /// Request Flow: Client API POST -> DioceseController.SaveDiocese() -> IDioceseService.AddDioceseAsync() -> Database.
        /// Validation Details: DioceseDTOValidator runs before the action; FeatureAccessFilter checks Read/Write on the feature.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls IDioceseService.AddDioceseAsync().
        /// Response Details: Standard ResultArgs holding the new id with status 201, or 400, 401, 403, 409, 422, 500.
        /// </remarks>
        /// <param name="input">The values of the new diocese and its administrator.</param>
        /// <returns>The new identifier.</returns>
        /// <response code="201">Created.</response>
        /// <response code="400">The form is invalid.</response>
        /// <response code="403">No Read/Write right on the feature.</response>
        /// <response code="409">The code, the name or the administrator e-mail is already used.</response>
        /// <response code="422">The country or state is not valid.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpPost]
        [ActionName(ApiActionName.ParishAcutis.SaveDiocese)]
        [SwaggerOperation(Summary = ParishAcutisSwaggerOperationDocs.Diocese.SaveDioceseSummary, Description = ParishAcutisSwaggerOperationDocs.Diocese.SaveDioceseDescription)]
        public async Task<IActionResult> SaveDiocese([FromForm] DioceseDTO input)
        {
            return ApiResultArgs(await service.AddDioceseAsync(input), APIHttpType.HttpPost);
        }

        /// <summary>
        /// Creates the one-time transfer that signs the Acutis administrator in as the administrator of a diocese.
        /// </summary>
        /// <remarks>
        /// Purpose: The Sign In action of the diocese grid.
        /// Request Flow: Client API POST -> DioceseController.CreateLoginTransfer() -> ILoginTransferService.CreateTransferAsync() -> Database.
        /// Validation Details: FeatureAccessFilter checks Read/Write on the feature (a Read Only role is refused).
        /// Business Logic: None at the controller level; delegates to the service layer. The creator is the signed-in user, never a value of the request.
        /// Service Interaction: Calls ILoginTransferService.CreateTransferAsync().
        /// Response Details: Standard ResultArgs holding a LoginTransferCreatedResult (transferId, portalUrl) with status 200, or 401, 403, 404, 409, 500.
        /// </remarks>
        /// <param name="id">The diocese identifier.</param>
        /// <returns>The transfer.</returns>
        /// <response code="200">The transfer was created; open portalUrl with ?transferId= and transferId within two minutes.</response>
        /// <response code="403">No Read/Write right on the feature.</response>
        /// <response code="404">No such diocese.</response>
        /// <response code="409">The diocese is closed, has no administrator account, or the administrator cannot sign in.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpPost]
        [ActionName(ApiActionName.ParishAcutis.CreateLoginTransfer)]
        [SwaggerOperation(Summary = ParishAcutisSwaggerOperationDocs.Diocese.CreateLoginTransferSummary, Description = ParishAcutisSwaggerOperationDocs.Diocese.CreateLoginTransferDescription)]
        public async Task<IActionResult> CreateLoginTransfer([FromQuery] int id)
        {
            return ApiResultArgs(await loginTransferService.CreateTransferAsync(LoginTransferPortal.Diocese, id), APIHttpType.HttpPost);
        }

        /// <summary>
        /// Creates the one-time transfer that signs the Acutis administrator in as one chosen user of a diocese.
        /// </summary>
        /// <remarks>
        /// Purpose: The Sign In action of the Diocese Users page.
        /// Request Flow: Client API POST -> DioceseController.CreateUserLoginTransfer() -> ILoginTransferService.CreateUserTransferAsync() -> Database.
        /// Validation Details: FeatureAccessFilter checks Read/Write on the feature (a Read Only role is refused).
        /// Business Logic: None at the controller level; delegates to the service layer. The creator is the signed-in user, never a value of the request; the procedure checks that the user is one of the diocese's users.
        /// Service Interaction: Calls ILoginTransferService.CreateUserTransferAsync().
        /// Response Details: Standard ResultArgs holding a LoginTransferCreatedResult (transferId, portalUrl) with status 200, or 400, 401, 403, 404, 409, 500.
        /// </remarks>
        /// <param name="id">The diocese identifier.</param>
        /// <param name="userId">The identifier of the user of the diocese to sign in as.</param>
        /// <returns>The transfer.</returns>
        /// <response code="200">The transfer was created; open portalUrl with ?transferId= and transferId within two minutes.</response>
        /// <response code="400">An identifier below 1.</response>
        /// <response code="403">No Read/Write right on the feature.</response>
        /// <response code="404">No such diocese, or the user is not one of its users.</response>
        /// <response code="409">The diocese is closed, or the user cannot sign in (inactive, locked).</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpPost]
        [ActionName(ApiActionName.ParishAcutis.CreateUserLoginTransfer)]
        [SwaggerOperation(Summary = ParishAcutisSwaggerOperationDocs.Diocese.CreateUserLoginTransferSummary, Description = ParishAcutisSwaggerOperationDocs.Diocese.CreateUserLoginTransferDescription)]
        public async Task<IActionResult> CreateUserLoginTransfer([FromQuery] int id, [FromQuery] int userId)
        {
            return ApiResultArgs(await loginTransferService.CreateUserTransferAsync(LoginTransferPortal.Diocese, id, userId), APIHttpType.HttpPost);
        }

        #endregion POST Methods

        #region PUT Methods

        /// <summary>
        /// Saves the changes to a diocese and its administrator account.
        /// </summary>
        /// <remarks>
        /// Purpose: The Save button of the edit form (multipart/form-data with the optional logo).
        /// Request Flow: Client API PUT -> DioceseController.UpdateDiocese() -> IDioceseService.UpdateDioceseAsync() -> Database.
        /// Validation Details: DioceseUpdateDTOValidator runs before the action; FeatureAccessFilter checks Read/Write on the feature.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls IDioceseService.UpdateDioceseAsync().
        /// Response Details: Standard ResultArgs with status 200, or 400, 401, 403, 404, 409, 422, 500.
        /// </remarks>
        /// <param name="input">The identifier and the new values.</param>
        /// <returns>The outcome.</returns>
        /// <response code="200">Updated.</response>
        /// <response code="400">The form is invalid.</response>
        /// <response code="403">No Read/Write right on the feature.</response>
        /// <response code="404">No such diocese.</response>
        /// <response code="409">The code, the name or the administrator e-mail is already used.</response>
        /// <response code="422">The country or state is not valid, or a password is needed to create the administrator account.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpPut]
        [ActionName(ApiActionName.ParishAcutis.UpdateDiocese)]
        [SwaggerOperation(Summary = ParishAcutisSwaggerOperationDocs.Diocese.UpdateDioceseSummary, Description = ParishAcutisSwaggerOperationDocs.Diocese.UpdateDioceseDescription)]
        public async Task<IActionResult> UpdateDiocese([FromForm] DioceseUpdateDTO input)
        {
            return ApiResultArgs(await service.UpdateDioceseAsync(input), APIHttpType.HttpPut);
        }

        #endregion PUT Methods

        #region DELETE Methods

        /// <summary>
        /// Deletes a diocese and its administrator account.
        /// </summary>
        /// <remarks>
        /// Purpose: The delete action of the list.
        /// Request Flow: Client API DELETE -> DioceseController.DeleteDiocese() -> IDioceseService.DeleteDioceseAsync() -> Database.
        /// Validation Details: FeatureAccessFilter checks Read/Write on the feature.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls IDioceseService.DeleteDioceseAsync().
        /// Response Details: Standard ResultArgs with status 200, or 401, 403, 404, 409, 500.
        /// </remarks>
        /// <param name="id">The diocese identifier.</param>
        /// <returns>The outcome.</returns>
        /// <response code="200">Deleted.</response>
        /// <response code="403">No Read/Write right on the feature.</response>
        /// <response code="404">No such diocese.</response>
        /// <response code="409">The diocese still has parishes, vicariates, mission parishes or other users.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpDelete]
        [ActionName(ApiActionName.ParishAcutis.DeleteDiocese)]
        [SwaggerOperation(Summary = ParishAcutisSwaggerOperationDocs.Diocese.DeleteDioceseSummary, Description = ParishAcutisSwaggerOperationDocs.Diocese.DeleteDioceseDescription)]
        public async Task<IActionResult> DeleteDiocese([FromQuery] int id)
        {
            return ApiResultArgs(await service.DeleteDioceseAsync(id), APIHttpType.HttpDelete);
        }

        #endregion DELETE Methods
    }
}
