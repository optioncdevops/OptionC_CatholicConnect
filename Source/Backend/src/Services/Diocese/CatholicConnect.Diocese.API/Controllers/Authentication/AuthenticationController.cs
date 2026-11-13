namespace CatholicConnect.Diocese.API.Controllers.Authentication
{
    /// <summary>
    /// API controller for the sign-in of diocese users in the Diocese microservice: access token, session, role switch and password change.
    /// Every action needs a valid token except SignIn and ConsumeLoginTransfer, which must be reachable before sign-in.
    /// Service Responsibility:
    /// - IAuthenticationService checks passwords and roles, issues tokens and returns ResultArgs.
    /// </summary>
    [Authorize]
    [ApiExplorerSettings(GroupName = SwaggerModuleDoc.Diocese)]
    [SwaggerTag(DioceseSwaggerOperationDocs.Authentication.ControllerDescription)]
    public class AuthenticationController(IAuthenticationService service): BaseController
    {
        #region GET Methods

        /// <summary>
        /// Returns the signed-in user, the roles and the menu of the current role.
        /// </summary>
        /// <remarks>
        /// Purpose: Refresh the menu and rights of the client.
        /// Request Flow: Client API GET -> AuthenticationController.GetSession() -> IAuthenticationService.GetSessionAsync() -> Database.
        /// Validation Details: None.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls IAuthenticationService.GetSessionAsync().
        /// Response Details: Standard ResultArgs holding a SessionResult with status 200, 401 or 500.
        /// </remarks>
        /// <returns>The session.</returns>
        /// <response code="200">The session.</response>
        /// <response code="401">No valid token, or the account is no longer active.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpGet]
        [ActionName(ApiActionName.Diocese.GetSession)]
        [SwaggerOperation(Summary = DioceseSwaggerOperationDocs.Authentication.GetSessionSummary, Description = DioceseSwaggerOperationDocs.Authentication.GetSessionDescription)]
        public async Task<IActionResult> GetSession()
        {
            return ApiResultArgs(await service.GetSessionAsync(), APIHttpType.HttpGet);
        }

        #endregion GET Methods

        #region POST Methods

        /// <summary>
        /// Signs a diocese user in. Anonymous on purpose: it is the action that issues the token.
        /// </summary>
        /// <remarks>
        /// Purpose: The sign-in form.
        /// Request Flow: Client API POST -> AuthenticationController.SignIn() -> IAuthenticationService.SignInAsync() -> Database.
        /// Validation Details: SignInDTOValidator runs before the action.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls IAuthenticationService.SignInAsync().
        /// Response Details: Standard ResultArgs holding a SignInResult with status 200, or 400, 401, 403, 500.
        /// </remarks>
        /// <param name="input">The e-mail and password.</param>
        /// <returns>The session and the access token.</returns>
        /// <response code="200">Signed in.</response>
        /// <response code="400">The body is invalid.</response>
        /// <response code="401">Invalid e-mail or password.</response>
        /// <response code="403">The account is disabled or locked.</response>
        /// <response code="500">Internal server error occurred.</response>
        [AllowAnonymous]
        [HttpPost]
        [ActionName(ApiActionName.Diocese.SignIn)]
        [SwaggerOperation(Summary = DioceseSwaggerOperationDocs.Authentication.SignInSummary, Description = DioceseSwaggerOperationDocs.Authentication.SignInDescription)]
        public async Task<IActionResult> SignIn([FromBody] SignInDTO input)
        {
            return ApiResultArgs(await service.SignInAsync(input), APIHttpType.HttpPost);
        }

        /// <summary>
        /// Switches the signed-in user to another role the user holds.
        /// </summary>
        /// <remarks>
        /// Purpose: The role menu of the header.
        /// Request Flow: Client API POST -> AuthenticationController.SwitchRole() -> IAuthenticationService.SwitchRoleAsync() -> Database.
        /// Validation Details: SwitchRoleDTOValidator runs before the action.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls IAuthenticationService.SwitchRoleAsync().
        /// Response Details: Standard ResultArgs holding a SignInResult with status 200, or 400, 401, 403, 500.
        /// </remarks>
        /// <param name="input">The role to switch to.</param>
        /// <returns>The new session and access token.</returns>
        /// <response code="200">Role changed.</response>
        /// <response code="400">The body is invalid.</response>
        /// <response code="401">No valid token.</response>
        /// <response code="403">The user does not hold the role.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpPost]
        [ActionName(ApiActionName.Diocese.SwitchRole)]
        [SwaggerOperation(Summary = DioceseSwaggerOperationDocs.Authentication.SwitchRoleSummary, Description = DioceseSwaggerOperationDocs.Authentication.SwitchRoleDescription)]
        public async Task<IActionResult> SwitchRole([FromBody] SwitchRoleDTO input)
        {
            return ApiResultArgs(await service.SwitchRoleAsync(input), APIHttpType.HttpPost);
        }

        /// <summary>
        /// Changes the signed-in user's password.
        /// </summary>
        /// <remarks>
        /// Purpose: The change password form.
        /// Request Flow: Client API POST -> AuthenticationController.ChangePassword() -> IAuthenticationService.ChangePasswordAsync() -> Database.
        /// Validation Details: ChangePasswordDTOValidator runs before the action.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls IAuthenticationService.ChangePasswordAsync().
        /// Response Details: Standard ResultArgs with status 200, or 400, 401, 404, 422, 500.
        /// </remarks>
        /// <param name="input">The current and the new password.</param>
        /// <returns>The outcome.</returns>
        /// <response code="200">Password changed.</response>
        /// <response code="400">The body is invalid.</response>
        /// <response code="401">No valid token.</response>
        /// <response code="422">The current password is incorrect.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpPost]
        [ActionName(ApiActionName.Diocese.ChangePassword)]
        [SwaggerOperation(Summary = DioceseSwaggerOperationDocs.Authentication.ChangePasswordSummary, Description = DioceseSwaggerOperationDocs.Authentication.ChangePasswordDescription)]
        public async Task<IActionResult> ChangePassword([FromBody] ChangePasswordDTO input)
        {
            return ApiResultArgs(await service.ChangePasswordAsync(input), APIHttpType.HttpPost);
        }

        /// <summary>
        /// Signs in with the one-time transfer an Acutis administrator made. Anonymous on purpose: it is an action that issues the token.
        /// </summary>
        /// <remarks>
        /// Purpose: The auto-login page of the Diocese portal, opened from the Acutis portal ("Sign In As").
        /// Request Flow: Client API POST -> AuthenticationController.ConsumeLoginTransfer() -> IAuthenticationService.ConsumeLoginTransferAsync() -> Database.
        /// Validation Details: ConsumeLoginTransferDTOValidator runs before the action.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls IAuthenticationService.ConsumeLoginTransferAsync().
        /// Response Details: Standard ResultArgs holding a SignInResult with status 200, or 400, 401, 500.
        /// </remarks>
        /// <param name="input">The transfer id.</param>
        /// <returns>The session and the access token.</returns>
        /// <response code="200">Signed in as the administrator.</response>
        /// <response code="400">The body is invalid.</response>
        /// <response code="401">The transfer is unknown, used, expired or for another portal, or the account cannot sign in.</response>
        /// <response code="500">Internal server error occurred.</response>
        [AllowAnonymous]
        [HttpPost]
        [ActionName(ApiActionName.Diocese.ConsumeLoginTransfer)]
        [SwaggerOperation(Summary = DioceseSwaggerOperationDocs.Authentication.ConsumeLoginTransferSummary, Description = DioceseSwaggerOperationDocs.Authentication.ConsumeLoginTransferDescription)]
        public async Task<IActionResult> ConsumeLoginTransfer([FromBody] ConsumeLoginTransferDTO input)
        {
            return ApiResultArgs(await service.ConsumeLoginTransferAsync(input), APIHttpType.HttpPost);
        }

        #endregion POST Methods
    }
}
