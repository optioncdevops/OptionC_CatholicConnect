namespace CatholicConnect.ParishAcutis.API.Controllers.User
{
    /// <summary>
    /// API controller for the Acutis user administration of the ParishAcutis microservice (menu feature "User Details").
    /// Every action needs a signed-in user with the right on the feature: Read Only may read, Read/Write may also change.
    /// Service Responsibility:
    /// - IUserService applies the business rules and returns ResultArgs; the creator and updater are the signed-in user, never a value of the request.
    /// </summary>
    [Authorize]
    [FeatureAccess(ParishAcutisFeature.UserDetails)]
    [ApiExplorerSettings(GroupName = SwaggerModuleDoc.ParishAcutis)]
    [SwaggerTag(ParishAcutisSwaggerOperationDocs.User.ControllerDescription)]
    public class UserController(IUserService service): BaseController
    {
        #region GET Methods

        /// <summary>
        /// Returns one page of the Acutis users.
        /// </summary>
        /// <remarks>
        /// Purpose: The user list (server-side paging, search and sort).
        /// Request Flow: Client API GET -> UserController.GetUsers() -> IUserService.GetUserListAsync() -> Database.
        /// Validation Details: UserQueryDTOValidator runs before the action; FeatureAccessFilter checks the right on the feature.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls IUserService.GetUserListAsync().
        /// Response Details: Standard ResultArgs holding a PagedResult of UserBaseResult with status 200, or 400, 401, 403, 500.
        /// </remarks>
        /// <param name="query">Paging, search and sort values.</param>
        /// <returns>The page and the total count.</returns>
        /// <response code="200">The page.</response>
        /// <response code="400">The query values are invalid.</response>
        /// <response code="403">No right on the feature.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpGet]
        [ActionName(ApiActionName.ParishAcutis.GetUsers)]
        [SwaggerOperation(Summary = ParishAcutisSwaggerOperationDocs.User.GetUsersSummary, Description = ParishAcutisSwaggerOperationDocs.User.GetUsersDescription)]
        public async Task<IActionResult> GetUsers([FromQuery] UserQueryDTO query)
        {
            return ApiResultArgs(await service.GetUserListAsync(query), APIHttpType.HttpGet);
        }

        /// <summary>
        /// Returns one Acutis user.
        /// </summary>
        /// <remarks>
        /// Purpose: Fill the user edit form.
        /// Request Flow: Client API GET -> UserController.GetUser() -> IUserService.GetUserByIdAsync() -> Database.
        /// Validation Details: FeatureAccessFilter checks the right on the feature.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls IUserService.GetUserByIdAsync().
        /// Response Details: Standard ResultArgs holding a UserResult with status 200, or 401, 403, 404, 500.
        /// </remarks>
        /// <param name="id">The user identifier.</param>
        /// <returns>The user.</returns>
        /// <response code="200">The user.</response>
        /// <response code="403">No right on the feature.</response>
        /// <response code="404">No such user.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpGet]
        [ActionName(ApiActionName.ParishAcutis.GetUser)]
        [SwaggerOperation(Summary = ParishAcutisSwaggerOperationDocs.User.GetUserSummary, Description = ParishAcutisSwaggerOperationDocs.User.GetUserDescription)]
        public async Task<IActionResult> GetUser([FromQuery] int id)
        {
            return ApiResultArgs(await service.GetUserByIdAsync(id), APIHttpType.HttpGet);
        }

        /// <summary>
        /// Returns the roles an Acutis user can have.
        /// </summary>
        /// <remarks>
        /// Purpose: Fill the role select of the user form.
        /// Request Flow: Client API GET -> UserController.GetRoles() -> IUserService.GetRoleListAsync() -> Database.
        /// Validation Details: FeatureAccessFilter checks the right on the feature.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls IUserService.GetRoleListAsync().
        /// Response Details: Standard ResultArgs holding a list of RoleResult with status 200, or 401, 403, 500.
        /// </remarks>
        /// <returns>The roles.</returns>
        /// <response code="200">The roles.</response>
        /// <response code="403">No right on the feature.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpGet]
        [ActionName(ApiActionName.ParishAcutis.GetRoles)]
        [SwaggerOperation(Summary = ParishAcutisSwaggerOperationDocs.User.GetRolesSummary, Description = ParishAcutisSwaggerOperationDocs.User.GetRolesDescription)]
        public async Task<IActionResult> GetRoles()
        {
            return ApiResultArgs(await service.GetRoleListAsync(), APIHttpType.HttpGet);
        }

        /// <summary>
        /// Returns the photo of an Acutis user as an image file.
        /// </summary>
        /// <remarks>
        /// Purpose: Show the photo on the user form and list; the browser never receives a file path.
        /// Request Flow: Client API GET -> UserController.GetPhoto() -> IUserService.GetUserPhotoAsync() -> Database and file folder.
        /// Validation Details: FeatureAccessFilter checks the right on the feature.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls IUserService.GetUserPhotoAsync().
        /// Response Details: The image file (image/png or image/jpeg) with status 200, or the ResultArgs envelope with 401, 403, 404, 500.
        /// </remarks>
        /// <param name="id">The user identifier.</param>
        /// <returns>The image file.</returns>
        /// <response code="200">The image file.</response>
        /// <response code="403">No right on the feature.</response>
        /// <response code="404">No such user, or the user has no photo.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpGet]
        [ActionName(ApiActionName.ParishAcutis.GetPhoto)]
        [SwaggerOperation(Summary = ParishAcutisSwaggerOperationDocs.User.GetPhotoSummary, Description = ParishAcutisSwaggerOperationDocs.User.GetPhotoDescription)]
        public async Task<IActionResult> GetPhoto([FromQuery] int id)
        {
            return ApiFileResultArgs(await service.GetUserPhotoAsync(id), APIHttpType.HttpGet);
        }

        #endregion GET Methods

        #region POST Methods

        /// <summary>
        /// Adds an Acutis user.
        /// </summary>
        /// <remarks>
        /// Purpose: The Save button of the add form (multipart/form-data with the optional photo).
        /// Request Flow: Client API POST -> UserController.SaveUser() -> IUserService.AddUserAsync() -> Database.
        /// Validation Details: UserDTOValidator runs before the action; FeatureAccessFilter checks Read/Write on the feature.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls IUserService.AddUserAsync().
        /// Response Details: Standard ResultArgs holding the new id with status 201, or 400, 401, 403, 409, 422, 500.
        /// </remarks>
        /// <param name="input">The values of the new user.</param>
        /// <returns>The new identifier.</returns>
        /// <response code="201">Created.</response>
        /// <response code="400">The form is invalid.</response>
        /// <response code="403">No Read/Write right on the feature.</response>
        /// <response code="409">The e-mail is already used.</response>
        /// <response code="422">The role is not an Acutis role, or the country or state is not valid.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpPost]
        [ActionName(ApiActionName.ParishAcutis.SaveUser)]
        [SwaggerOperation(Summary = ParishAcutisSwaggerOperationDocs.User.SaveUserSummary, Description = ParishAcutisSwaggerOperationDocs.User.SaveUserDescription)]
        public async Task<IActionResult> SaveUser([FromForm] UserDTO input)
        {
            return ApiResultArgs(await service.AddUserAsync(input), APIHttpType.HttpPost);
        }

        #endregion POST Methods

        #region PUT Methods

        /// <summary>
        /// Saves the changes to an Acutis user.
        /// </summary>
        /// <remarks>
        /// Purpose: The Save button of the edit form (multipart/form-data with the optional photo).
        /// Request Flow: Client API PUT -> UserController.UpdateUser() -> IUserService.UpdateUserAsync() -> Database.
        /// Validation Details: UserUpdateDTOValidator runs before the action; FeatureAccessFilter checks Read/Write on the feature.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls IUserService.UpdateUserAsync().
        /// Response Details: Standard ResultArgs with status 200, or 400, 401, 403, 404, 409, 422, 500.
        /// </remarks>
        /// <param name="input">The identifier and the new values.</param>
        /// <returns>The outcome.</returns>
        /// <response code="200">Updated.</response>
        /// <response code="400">The form is invalid.</response>
        /// <response code="403">No Read/Write right on the feature.</response>
        /// <response code="404">No such user.</response>
        /// <response code="409">The e-mail is already used, or the last active Acutis Admin would be deactivated or changed.</response>
        /// <response code="422">The role is not an Acutis role, or the country or state is not valid.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpPut]
        [ActionName(ApiActionName.ParishAcutis.UpdateUser)]
        [SwaggerOperation(Summary = ParishAcutisSwaggerOperationDocs.User.UpdateUserSummary, Description = ParishAcutisSwaggerOperationDocs.User.UpdateUserDescription)]
        public async Task<IActionResult> UpdateUser([FromForm] UserUpdateDTO input)
        {
            return ApiResultArgs(await service.UpdateUserAsync(input), APIHttpType.HttpPut);
        }

        /// <summary>
        /// Activates or deactivates an Acutis user.
        /// </summary>
        /// <remarks>
        /// Purpose: The Active / Deactivate action of the user grid.
        /// Request Flow: Client API PUT -> UserController.UpdateUserStatus() -> IUserService.UpdateUserStatusAsync() -> Database.
        /// Validation Details: UserStatusDTOValidator runs before the action; FeatureAccessFilter checks Read/Write on the feature.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls IUserService.UpdateUserStatusAsync().
        /// Response Details: Standard ResultArgs with status 200, or 400, 401, 403, 404, 409, 500.
        /// </remarks>
        /// <param name="input">The identifier and the new state.</param>
        /// <returns>The outcome.</returns>
        /// <response code="200">Activated or deactivated.</response>
        /// <response code="400">The request is invalid.</response>
        /// <response code="403">No Read/Write right on the feature, or the account is an Acutis Admin and the caller is not.</response>
        /// <response code="404">No such user.</response>
        /// <response code="409">The user is the signed-in user or the last active Acutis Admin.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpPut]
        [ActionName(ApiActionName.ParishAcutis.UpdateUserStatus)]
        [SwaggerOperation(Summary = ParishAcutisSwaggerOperationDocs.User.UpdateUserStatusSummary, Description = ParishAcutisSwaggerOperationDocs.User.UpdateUserStatusDescription)]
        public async Task<IActionResult> UpdateUserStatus([FromBody] UserStatusDTO input)
        {
            return ApiResultArgs(await service.UpdateUserStatusAsync(input), APIHttpType.HttpPut);
        }

        /// <summary>
        /// Sets a new password of an Acutis user.
        /// </summary>
        /// <remarks>
        /// Purpose: The Change Password popup of the user grid.
        /// Request Flow: Client API PUT -> UserController.ResetUserPassword() -> IUserService.ResetUserPasswordAsync() -> Database.
        /// Validation Details: UserPasswordDTOValidator runs before the action; FeatureAccessFilter checks Read/Write on the feature.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls IUserService.ResetUserPasswordAsync().
        /// Response Details: Standard ResultArgs with status 200, or 400, 401, 403, 404, 409, 500.
        /// </remarks>
        /// <param name="input">The identifier and the new password typed twice.</param>
        /// <returns>The outcome.</returns>
        /// <response code="200">Password changed.</response>
        /// <response code="400">The password does not meet the rules or the two entries differ.</response>
        /// <response code="403">No Read/Write right on the feature, or the account is an Acutis Admin and the caller is not.</response>
        /// <response code="404">No such user.</response>
        /// <response code="409">The user is the signed-in user (the profile page changes the own password).</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpPut]
        [ActionName(ApiActionName.ParishAcutis.ResetUserPassword)]
        [SwaggerOperation(Summary = ParishAcutisSwaggerOperationDocs.User.ResetUserPasswordSummary, Description = ParishAcutisSwaggerOperationDocs.User.ResetUserPasswordDescription)]
        public async Task<IActionResult> ResetUserPassword([FromBody] UserPasswordDTO input)
        {
            return ApiResultArgs(await service.ResetUserPasswordAsync(input), APIHttpType.HttpPut);
        }

        #endregion PUT Methods

        #region DELETE Methods

        /// <summary>
        /// Deletes an Acutis user.
        /// </summary>
        /// <remarks>
        /// Purpose: The delete action of the list.
        /// Request Flow: Client API DELETE -> UserController.DeleteUser() -> IUserService.DeleteUserAsync() -> Database.
        /// Validation Details: FeatureAccessFilter checks Read/Write on the feature.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls IUserService.DeleteUserAsync().
        /// Response Details: Standard ResultArgs with status 200, or 401, 403, 404, 409, 500.
        /// </remarks>
        /// <param name="id">The user identifier.</param>
        /// <returns>The outcome.</returns>
        /// <response code="200">Deleted.</response>
        /// <response code="403">No Read/Write right on the feature.</response>
        /// <response code="404">No such user.</response>
        /// <response code="409">The user is the signed-in user or the last active Acutis Admin.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpDelete]
        [ActionName(ApiActionName.ParishAcutis.DeleteUser)]
        [SwaggerOperation(Summary = ParishAcutisSwaggerOperationDocs.User.DeleteUserSummary, Description = ParishAcutisSwaggerOperationDocs.User.DeleteUserDescription)]
        public async Task<IActionResult> DeleteUser([FromQuery] int id)
        {
            return ApiResultArgs(await service.DeleteUserAsync(id), APIHttpType.HttpDelete);
        }

        #endregion DELETE Methods
    }
}
