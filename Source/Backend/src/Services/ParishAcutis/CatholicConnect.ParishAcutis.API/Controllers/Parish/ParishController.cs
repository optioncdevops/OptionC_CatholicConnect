namespace CatholicConnect.ParishAcutis.API.Controllers.Parish
{
    /// <summary>
    /// API controller for the cross-diocese parish administration of the ParishAcutis microservice (menu feature "Parish").
    /// Every action needs a signed-in user with the right on the feature: Read Only may read, Read/Write may also change.
    /// Service Responsibility:
    /// - IParishService applies the business rules and returns ResultArgs; the creator and updater are the signed-in user, never a value of the request,
    ///   and the administrator account is addressed through the parish, never by a user id of the request.
    /// </summary>
    [Authorize]
    [FeatureAccess(ParishAcutisFeature.Parish)]
    [ApiExplorerSettings(GroupName = SwaggerModuleDoc.ParishAcutis)]
    [SwaggerTag(ParishAcutisSwaggerOperationDocs.Parish.ControllerDescription)]
    public class ParishController(IParishService service, ILoginTransferService loginTransferService): BaseController
    {
        #region GET Methods

        /// <summary>
        /// Returns one page of the main parishes of every diocese.
        /// </summary>
        /// <remarks>
        /// Purpose: The parish list (server-side paging, search, sort and diocese filter).
        /// Request Flow: Client API GET -> ParishController.GetParishes() -> IParishService.GetParishListAsync() -> Database.
        /// Validation Details: ParishQueryDTOValidator runs before the action; FeatureAccessFilter checks the right on the feature.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls IParishService.GetParishListAsync().
        /// Response Details: Standard ResultArgs holding a PagedResult of ParishListResult with status 200, or 400, 401, 403, 500.
        /// </remarks>
        /// <param name="query">Paging, search, sort and filter values.</param>
        /// <returns>The page and the total count.</returns>
        /// <response code="200">The page.</response>
        /// <response code="400">The query values are invalid.</response>
        /// <response code="403">No right on the feature.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpGet]
        [ActionName(ApiActionName.ParishAcutis.GetParishes)]
        [SwaggerOperation(Summary = ParishAcutisSwaggerOperationDocs.Parish.GetParishesSummary, Description = ParishAcutisSwaggerOperationDocs.Parish.GetParishesDescription)]
        public async Task<IActionResult> GetParishes([FromQuery] ParishQueryDTO query)
        {
            return ApiResultArgs(await service.GetParishListAsync(query), APIHttpType.HttpGet);
        }

        /// <summary>
        /// Returns one parish with its administrator.
        /// </summary>
        /// <remarks>
        /// Purpose: Fill the parish edit form.
        /// Request Flow: Client API GET -> ParishController.GetParish() -> IParishService.GetParishByIdAsync() -> Database.
        /// Validation Details: FeatureAccessFilter checks the right on the feature.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls IParishService.GetParishByIdAsync().
        /// Response Details: Standard ResultArgs holding a ParishResult with status 200, or 401, 403, 404, 500. Never a password or a hash.
        /// </remarks>
        /// <param name="id">The parish identifier.</param>
        /// <returns>The parish.</returns>
        /// <response code="200">The parish.</response>
        /// <response code="403">No right on the feature.</response>
        /// <response code="404">No such parish.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpGet]
        [ActionName(ApiActionName.ParishAcutis.GetParish)]
        [SwaggerOperation(Summary = ParishAcutisSwaggerOperationDocs.Parish.GetParishSummary, Description = ParishAcutisSwaggerOperationDocs.Parish.GetParishDescription)]
        public async Task<IActionResult> GetParish([FromQuery] int id)
        {
            return ApiResultArgs(await service.GetParishByIdAsync(id), APIHttpType.HttpGet);
        }

        /// <summary>
        /// Returns the lists of the parish form.
        /// </summary>
        /// <remarks>
        /// Purpose: Fill the diocese, country, state, pastor and clergy selects of the parish form.
        /// Request Flow: Client API GET -> ParishController.GetParishOptions() -> IParishService.GetParishOptionsAsync() -> Database.
        /// Validation Details: FeatureAccessFilter checks the right on the feature.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls IParishService.GetParishOptionsAsync().
        /// Response Details: Standard ResultArgs holding a ParishOptionsResult with status 200, or 401, 403, 500.
        /// </remarks>
        /// <param name="dioceseId">The diocese whose pastors and clergy are listed (optional).</param>
        /// <returns>The form lists.</returns>
        /// <response code="200">The lists.</response>
        /// <response code="403">No right on the feature.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpGet]
        [ActionName(ApiActionName.ParishAcutis.GetParishOptions)]
        [SwaggerOperation(Summary = ParishAcutisSwaggerOperationDocs.Parish.GetParishOptionsSummary, Description = ParishAcutisSwaggerOperationDocs.Parish.GetParishOptionsDescription)]
        public async Task<IActionResult> GetParishOptions([FromQuery] int? dioceseId)
        {
            return ApiResultArgs(await service.GetParishOptionsAsync(dioceseId), APIHttpType.HttpGet);
        }

        /// <summary>
        /// Returns one page of the users of a parish.
        /// </summary>
        /// <remarks>
        /// Purpose: The Parish Users list (server-side paging, search and sort).
        /// Request Flow: Client API GET -> ParishController.GetParishUsers() -> IParishService.GetParishUsersAsync() -> Database.
        /// Validation Details: ParishUserQueryDTOValidator runs before the action; FeatureAccessFilter checks the right on the feature.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls IParishService.GetParishUsersAsync().
        /// Response Details: Standard ResultArgs holding a ParishUserPageResult with status 200, or 400, 401, 403, 404, 500. Never a password column.
        /// </remarks>
        /// <param name="query">The parish, paging, search and sort values.</param>
        /// <returns>The page and the total count.</returns>
        /// <response code="200">The page.</response>
        /// <response code="400">The query values are invalid.</response>
        /// <response code="403">No right on the feature.</response>
        /// <response code="404">No such parish.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpGet]
        [ActionName(ApiActionName.ParishAcutis.GetParishUsers)]
        [SwaggerOperation(Summary = ParishAcutisSwaggerOperationDocs.Parish.GetParishUsersSummary, Description = ParishAcutisSwaggerOperationDocs.Parish.GetParishUsersDescription)]
        public async Task<IActionResult> GetParishUsers([FromQuery] ParishUserQueryDTO query)
        {
            return ApiResultArgs(await service.GetParishUsersAsync(query), APIHttpType.HttpGet);
        }

        /// <summary>
        /// Returns the logo of a parish as an image file.
        /// </summary>
        /// <remarks>
        /// Purpose: Show the logo on the parish form and list; the browser never receives a file path.
        /// Request Flow: Client API GET -> ParishController.GetLogo() -> IParishService.GetParishLogoAsync() -> Database and file folder.
        /// Validation Details: FeatureAccessFilter checks the right on the feature.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls IParishService.GetParishLogoAsync().
        /// Response Details: The image file (image/png or image/jpeg) with status 200, or the ResultArgs envelope with 401, 403, 404, 500.
        /// </remarks>
        /// <param name="id">The parish identifier.</param>
        /// <returns>The image file.</returns>
        /// <response code="200">The image file.</response>
        /// <response code="403">No right on the feature.</response>
        /// <response code="404">No such parish, or the parish has no logo.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpGet]
        [ActionName(ApiActionName.ParishAcutis.GetLogo)]
        [SwaggerOperation(Summary = ParishAcutisSwaggerOperationDocs.Parish.GetLogoSummary, Description = ParishAcutisSwaggerOperationDocs.Parish.GetLogoDescription)]
        public async Task<IActionResult> GetLogo([FromQuery] int id)
        {
            return ApiFileResultArgs(await service.GetParishLogoAsync(id), APIHttpType.HttpGet);
        }

        #endregion GET Methods

        #region POST Methods

        /// <summary>
        /// Adds a parish with its administrator account.
        /// </summary>
        /// <remarks>
        /// Purpose: The Save button of the add form (multipart/form-data with the optional logo).
        /// Request Flow: Client API POST -> ParishController.SaveParish() -> IParishService.AddParishAsync() -> Database.
        /// Validation Details: ParishDTOValidator runs before the action; FeatureAccessFilter checks Read/Write on the feature.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls IParishService.AddParishAsync().
        /// Response Details: Standard ResultArgs holding the new id with status 201, or 400, 401, 403, 409, 422, 500.
        /// </remarks>
        /// <param name="input">The values of the new parish and its administrator.</param>
        /// <returns>The new identifier.</returns>
        /// <response code="201">Created.</response>
        /// <response code="400">The form is invalid.</response>
        /// <response code="403">No Read/Write right on the feature.</response>
        /// <response code="409">The code, the parish e-mail or the administrator e-mail is already used.</response>
        /// <response code="422">The diocese, country, state, parish priest, pastors or clergy is not valid.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpPost]
        [ActionName(ApiActionName.ParishAcutis.SaveParish)]
        [SwaggerOperation(Summary = ParishAcutisSwaggerOperationDocs.Parish.SaveParishSummary, Description = ParishAcutisSwaggerOperationDocs.Parish.SaveParishDescription)]
        public async Task<IActionResult> SaveParish([FromForm] ParishDTO input)
        {
            return ApiResultArgs(await service.AddParishAsync(input), APIHttpType.HttpPost);
        }

        /// <summary>
        /// Creates the one-time transfer that signs the Acutis administrator in as the administrator of a parish.
        /// </summary>
        /// <remarks>
        /// Purpose: The Sign In action of the parish grid.
        /// Request Flow: Client API POST -> ParishController.CreateLoginTransfer() -> ILoginTransferService.CreateTransferAsync() -> Database.
        /// Validation Details: FeatureAccessFilter checks Read/Write on the feature (a Read Only role is refused).
        /// Business Logic: None at the controller level; delegates to the service layer. The creator is the signed-in user, never a value of the request.
        /// Service Interaction: Calls ILoginTransferService.CreateTransferAsync().
        /// Response Details: Standard ResultArgs holding a LoginTransferCreatedResult (transferId, portalUrl) with status 200, or 401, 403, 404, 409, 500.
        /// </remarks>
        /// <param name="id">The parish identifier.</param>
        /// <returns>The transfer.</returns>
        /// <response code="200">The transfer was created; open portalUrl with ?transferId= and transferId within two minutes.</response>
        /// <response code="403">No Read/Write right on the feature.</response>
        /// <response code="404">No such parish.</response>
        /// <response code="409">The parish has no administrator account, or the administrator cannot sign in.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpPost]
        [ActionName(ApiActionName.ParishAcutis.CreateLoginTransfer)]
        [SwaggerOperation(Summary = ParishAcutisSwaggerOperationDocs.Parish.CreateLoginTransferSummary, Description = ParishAcutisSwaggerOperationDocs.Parish.CreateLoginTransferDescription)]
        public async Task<IActionResult> CreateLoginTransfer([FromQuery] int id)
        {
            return ApiResultArgs(await loginTransferService.CreateTransferAsync(LoginTransferPortal.Parish, id), APIHttpType.HttpPost);
        }

        /// <summary>
        /// Creates the one-time transfer that signs the Acutis administrator in as one chosen user of a parish.
        /// </summary>
        /// <remarks>
        /// Purpose: The Sign In action of the Parish Users page.
        /// Request Flow: Client API POST -> ParishController.CreateUserLoginTransfer() -> ILoginTransferService.CreateUserTransferAsync() -> Database.
        /// Validation Details: FeatureAccessFilter checks Read/Write on the feature (a Read Only role is refused).
        /// Business Logic: None at the controller level; delegates to the service layer. The creator is the signed-in user, never a value of the request; the procedure checks that the user is one of the parish's users.
        /// Service Interaction: Calls ILoginTransferService.CreateUserTransferAsync().
        /// Response Details: Standard ResultArgs holding a LoginTransferCreatedResult (transferId, portalUrl) with status 200, or 400, 401, 403, 404, 409, 500.
        /// </remarks>
        /// <param name="id">The parish identifier.</param>
        /// <param name="userId">The identifier of the user of the parish to sign in as.</param>
        /// <returns>The transfer.</returns>
        /// <response code="200">The transfer was created; open portalUrl with ?transferId= and transferId within two minutes.</response>
        /// <response code="400">An identifier below 1.</response>
        /// <response code="403">No Read/Write right on the feature.</response>
        /// <response code="404">No such parish, or the user is not one of its users.</response>
        /// <response code="409">The user cannot sign in (inactive, locked, or without Parish portal access).</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpPost]
        [ActionName(ApiActionName.ParishAcutis.CreateUserLoginTransfer)]
        [SwaggerOperation(Summary = ParishAcutisSwaggerOperationDocs.Parish.CreateUserLoginTransferSummary, Description = ParishAcutisSwaggerOperationDocs.Parish.CreateUserLoginTransferDescription)]
        public async Task<IActionResult> CreateUserLoginTransfer([FromQuery] int id, [FromQuery] int userId)
        {
            return ApiResultArgs(await loginTransferService.CreateUserTransferAsync(LoginTransferPortal.Parish, id, userId), APIHttpType.HttpPost);
        }

        #endregion POST Methods

        #region PUT Methods

        /// <summary>
        /// Saves the changes to a parish and its administrator account.
        /// </summary>
        /// <remarks>
        /// Purpose: The Save button of the edit form (multipart/form-data with the optional logo).
        /// Request Flow: Client API PUT -> ParishController.UpdateParish() -> IParishService.UpdateParishAsync() -> Database.
        /// Validation Details: ParishUpdateDTOValidator runs before the action; FeatureAccessFilter checks Read/Write on the feature.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls IParishService.UpdateParishAsync().
        /// Response Details: Standard ResultArgs with status 200, or 400, 401, 403, 404, 409, 422, 500.
        /// </remarks>
        /// <param name="input">The identifier and the new values.</param>
        /// <returns>The outcome.</returns>
        /// <response code="200">Updated.</response>
        /// <response code="400">The form is invalid.</response>
        /// <response code="403">No Read/Write right on the feature.</response>
        /// <response code="404">No such parish.</response>
        /// <response code="409">The code, the parish e-mail or the administrator e-mail is already used.</response>
        /// <response code="422">The country or state is not valid, or a password is needed to create the administrator account.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpPut]
        [ActionName(ApiActionName.ParishAcutis.UpdateParish)]
        [SwaggerOperation(Summary = ParishAcutisSwaggerOperationDocs.Parish.UpdateParishSummary, Description = ParishAcutisSwaggerOperationDocs.Parish.UpdateParishDescription)]
        public async Task<IActionResult> UpdateParish([FromForm] ParishUpdateDTO input)
        {
            return ApiResultArgs(await service.UpdateParishAsync(input), APIHttpType.HttpPut);
        }

        #endregion PUT Methods

        #region DELETE Methods

        /// <summary>
        /// Deletes a parish and its administrator account.
        /// </summary>
        /// <remarks>
        /// Purpose: The delete action of the list.
        /// Request Flow: Client API DELETE -> ParishController.DeleteParish() -> IParishService.DeleteParishAsync() -> Database.
        /// Validation Details: FeatureAccessFilter checks Read/Write on the feature.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls IParishService.DeleteParishAsync().
        /// Response Details: Standard ResultArgs with status 200, or 401, 403, 404, 409, 500.
        /// </remarks>
        /// <param name="id">The parish identifier.</param>
        /// <returns>The outcome.</returns>
        /// <response code="200">Deleted.</response>
        /// <response code="403">No Read/Write right on the feature.</response>
        /// <response code="404">No such parish.</response>
        /// <response code="409">The parish still has mission parishes, a pastor or clergy, other users, or families or members.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpDelete]
        [ActionName(ApiActionName.ParishAcutis.DeleteParish)]
        [SwaggerOperation(Summary = ParishAcutisSwaggerOperationDocs.Parish.DeleteParishSummary, Description = ParishAcutisSwaggerOperationDocs.Parish.DeleteParishDescription)]
        public async Task<IActionResult> DeleteParish([FromQuery] int id)
        {
            return ApiResultArgs(await service.DeleteParishAsync(id), APIHttpType.HttpDelete);
        }

        #endregion DELETE Methods
    }
}
