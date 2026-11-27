namespace CatholicConnect.Event.API.Controllers.User
{
    /// <summary>
    /// API controller for the staff users of the signed-in user's organisation: list, form, add, update, set password and delete. Every action needs a signed-in user with the
    /// right on the Users feature: Read Only may read, Read/Write may also change.
    /// Service Responsibility:
    /// - IUserService applies the business rules and returns ResultArgs; the organisation and the caller are the signed-in user's, never a value of the request; a password is
    ///   never returned.
    /// </summary>
    [Authorize]
    [FeatureAccess(EventFeature.Users)]
    [ApiExplorerSettings(GroupName = SwaggerModuleDoc.Event)]
    [SwaggerTag(EventSwaggerOperationDocs.User.ControllerDescription)]
    public class UserController(IUserService service): BaseController
    {
        #region GET Methods

        /// <summary>
        /// Returns one page of the staff users of the organisation.
        /// </summary>
        /// <remarks>
        /// Purpose: The Users list.
        /// Request Flow: Client API GET -> UserController.GetUsers() -> IUserService.GetUserListAsync() -> Database.
        /// Validation Details: UserQueryDTOValidator runs before the action; FeatureAccessFilter checks the right on the Users feature.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls IUserService.GetUserListAsync().
        /// Response Details: Standard ResultArgs holding a PagedResult of UserResult with status 200, or 400, 401, 403, 500.
        /// </remarks>
        /// <param name="query">The paging, search and sort values.</param>
        /// <returns>The page and the total count.</returns>
        /// <response code="200">The page.</response>
        /// <response code="400">The query values are invalid.</response>
        /// <response code="403">No right on the Users feature.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpGet]
        [ActionName(ApiActionName.Event.GetUsers)]
        [SwaggerOperation(Summary = EventSwaggerOperationDocs.User.GetUsersSummary, Description = EventSwaggerOperationDocs.User.GetUsersDescription)]
        public async Task<IActionResult> GetUsers([FromQuery] UserQueryDTO query)
        {
            return ApiResultArgs(await service.GetUserListAsync(query), APIHttpType.HttpGet);
        }

        /// <summary>
        /// Returns one staff user of the organisation.
        /// </summary>
        /// <remarks>
        /// Purpose: Fill the edit form.
        /// Request Flow: Client API GET -> UserController.GetUserById() -> IUserService.GetUserByIdAsync() -> Database.
        /// Validation Details: FeatureAccessFilter checks the right on the Users feature; an id below 1 answers 400.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls IUserService.GetUserByIdAsync().
        /// Response Details: Standard ResultArgs holding a UserResult with status 200, or 400, 401, 403, 404, 500.
        /// </remarks>
        /// <param name="id">The user identifier.</param>
        /// <returns>The user.</returns>
        /// <response code="200">The user.</response>
        /// <response code="400">The identifier is below 1.</response>
        /// <response code="403">No right on the Users feature.</response>
        /// <response code="404">No such user in the organization.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpGet]
        [ActionName(ApiActionName.Event.GetUserById)]
        [SwaggerOperation(Summary = EventSwaggerOperationDocs.User.GetUserByIdSummary, Description = EventSwaggerOperationDocs.User.GetUserByIdDescription)]
        public async Task<IActionResult> GetUserById([FromQuery] int id)
        {
            return ApiResultArgs(await service.GetUserByIdAsync(id), APIHttpType.HttpGet);
        }

        #endregion GET Methods

        #region POST Methods

        /// <summary>
        /// Adds a staff user.
        /// </summary>
        /// <remarks>
        /// Purpose: Save the add form.
        /// Request Flow: Client API POST -> UserController.SaveUser() -> IUserService.AddUserAsync() -> Database.
        /// Validation Details: UserDTOValidator runs before the action; FeatureAccessFilter checks Read/Write on the Users feature.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls IUserService.AddUserAsync().
        /// Response Details: Standard ResultArgs holding the new id with status 201, or 400, 401, 403, 409, 422, 500.
        /// </remarks>
        /// <param name="input">The user.</param>
        /// <returns>The new user identifier.</returns>
        /// <response code="201">Created.</response>
        /// <response code="400">The form values are invalid.</response>
        /// <response code="403">No Read/Write right on the Users feature.</response>
        /// <response code="409">An account already uses this e-mail.</response>
        /// <response code="422">A value cannot be saved.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpPost]
        [ActionName(ApiActionName.Event.SaveUser)]
        [SwaggerOperation(Summary = EventSwaggerOperationDocs.User.SaveUserSummary, Description = EventSwaggerOperationDocs.User.SaveUserDescription)]
        public async Task<IActionResult> SaveUser([FromBody] UserDTO input)
        {
            return ApiResultArgs(await service.AddUserAsync(input), APIHttpType.HttpPost);
        }

        #endregion POST Methods

        #region PUT Methods

        /// <summary>
        /// Updates the name, the phone and the role of a staff user.
        /// </summary>
        /// <remarks>
        /// Purpose: Save the edit form.
        /// Request Flow: Client API PUT -> UserController.UpdateUser() -> IUserService.UpdateUserAsync() -> Database.
        /// Validation Details: UserBaseDTOValidator runs before the action; FeatureAccessFilter checks Read/Write on the Users feature; an id below 1 answers 400.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls IUserService.UpdateUserAsync().
        /// Response Details: Standard ResultArgs with status 200, or 400, 401, 403, 404, 422, 500.
        /// </remarks>
        /// <param name="id">The user identifier.</param>
        /// <param name="input">The name, the phone and the role.</param>
        /// <returns>The outcome.</returns>
        /// <response code="200">Updated.</response>
        /// <response code="400">The form values or the identifier are invalid.</response>
        /// <response code="403">No Read/Write right on the Users feature, or the user belongs to another organization.</response>
        /// <response code="404">No such user in the organization.</response>
        /// <response code="409">The caller changes his own role, or the last Event Manager would lose the role.</response>
        /// <response code="422">A value cannot be saved, or the role is not one of the organization.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpPut]
        [ActionName(ApiActionName.Event.UpdateUser)]
        [SwaggerOperation(Summary = EventSwaggerOperationDocs.User.UpdateUserSummary, Description = EventSwaggerOperationDocs.User.UpdateUserDescription)]
        public async Task<IActionResult> UpdateUser([FromQuery] int id, [FromBody] UserBaseDTO input)
        {
            return ApiResultArgs(await service.UpdateUserAsync(id, input), APIHttpType.HttpPut);
        }

        /// <summary>
        /// Sets the password of a staff user.
        /// </summary>
        /// <remarks>
        /// Purpose: The Set Password dialog.
        /// Request Flow: Client API PUT -> UserController.SetUserPassword() -> IUserService.SetUserPasswordAsync() -> Database.
        /// Validation Details: UserPasswordDTOValidator runs before the action; FeatureAccessFilter checks Read/Write on the Users feature; an id below 1 answers 400.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls IUserService.SetUserPasswordAsync().
        /// Response Details: Standard ResultArgs with status 200, or 400, 401, 403, 404, 422, 500; the password is never returned.
        /// </remarks>
        /// <param name="id">The user identifier.</param>
        /// <param name="input">The new password.</param>
        /// <returns>The outcome.</returns>
        /// <response code="200">Password changed.</response>
        /// <response code="400">The password or the identifier is invalid.</response>
        /// <response code="403">No Read/Write right on the Users feature, or the user belongs to another organization.</response>
        /// <response code="404">No such user in the organization.</response>
        /// <response code="422">The password cannot be saved.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpPut]
        [ActionName(ApiActionName.Event.SetUserPassword)]
        [SwaggerOperation(Summary = EventSwaggerOperationDocs.User.SetUserPasswordSummary, Description = EventSwaggerOperationDocs.User.SetUserPasswordDescription)]
        public async Task<IActionResult> SetUserPassword([FromQuery] int id, [FromBody] UserPasswordDTO input)
        {
            return ApiResultArgs(await service.SetUserPasswordAsync(id, input), APIHttpType.HttpPut);
        }

        #endregion PUT Methods

        #region DELETE Methods

        /// <summary>
        /// Deletes (soft) a staff user.
        /// </summary>
        /// <remarks>
        /// Purpose: The delete button of a user.
        /// Request Flow: Client API DELETE -> UserController.DeleteUser() -> IUserService.DeleteUserAsync() -> Database.
        /// Validation Details: FeatureAccessFilter checks Read/Write on the Users feature; an id below 1 answers 400.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls IUserService.DeleteUserAsync().
        /// Response Details: Standard ResultArgs with status 200, or 400, 401, 403, 404, 409, 500.
        /// </remarks>
        /// <param name="id">The user identifier.</param>
        /// <returns>The outcome.</returns>
        /// <response code="200">Deleted.</response>
        /// <response code="400">The identifier is below 1.</response>
        /// <response code="403">No Read/Write right on the Users feature, or the user belongs to another organization.</response>
        /// <response code="404">No such user in the organization.</response>
        /// <response code="409">The caller himself, or the last Event Manager of the organization.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpDelete]
        [ActionName(ApiActionName.Event.DeleteUser)]
        [SwaggerOperation(Summary = EventSwaggerOperationDocs.User.DeleteUserSummary, Description = EventSwaggerOperationDocs.User.DeleteUserDescription)]
        public async Task<IActionResult> DeleteUser([FromQuery] int id)
        {
            return ApiResultArgs(await service.DeleteUserAsync(id), APIHttpType.HttpDelete);
        }

        #endregion DELETE Methods
    }
}
