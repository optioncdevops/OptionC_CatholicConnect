namespace CatholicConnect.Diocese.API.Controllers.Authentication
{
    /// <summary>
    /// API controller for the sign-in of diocese users in the Diocese microservice: access token, session, role switch, password change and the forgot / reset password flow.
    /// Every action needs a valid token except SignIn, ConsumeLoginTransfer, ForgotPassword and ResetPassword, which must be reachable before sign-in.
    /// Service Responsibility:
    /// - IAuthenticationService checks passwords and roles, issues tokens and returns ResultArgs.
    /// - IPasswordResetService runs the forgot / reset password flow (one-time token, only its hash stored).
    /// </summary>
    [Authorize]
    [ApiExplorerSettings(GroupName = SwaggerModuleDoc.Diocese)]
    [SwaggerTag(DioceseSwaggerOperationDocs.Authentication.ControllerDescription)]
    public class AuthenticationController(IAuthenticationService service, IPasswordResetService passwordResetService): BaseController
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
        [IssueAuthCookie]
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
        [IssueAuthCookie]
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
        [IssueAuthCookie]
        [ActionName(ApiActionName.Diocese.ConsumeLoginTransfer)]
        [SwaggerOperation(Summary = DioceseSwaggerOperationDocs.Authentication.ConsumeLoginTransferSummary, Description = DioceseSwaggerOperationDocs.Authentication.ConsumeLoginTransferDescription)]
        public async Task<IActionResult> ConsumeLoginTransfer([FromBody] ConsumeLoginTransferDTO input)
        {
            return ApiResultArgs(await service.ConsumeLoginTransferAsync(input), APIHttpType.HttpPost);
        }

        /// <summary>
        /// Starts the forgot-password flow for an e-mail. Anonymous on purpose: the user cannot sign in.
        /// </summary>
        /// <remarks>
        /// Purpose: The forgot-password form of the sign-in page.
        /// Request Flow: Client API POST -> AuthenticationController.ForgotPassword() -> IPasswordResetService.ForgotPasswordAsync() -> Database.
        /// Validation Details: ForgotPasswordDTOValidator runs before the action.
        /// Business Logic: None at the controller level; delegates to the service layer, which answers the same neutral message whether or not the e-mail belongs to an account and mails the reset link only when it does.
        /// Service Interaction: Calls IPasswordResetService.ForgotPasswordAsync().
        /// Response Details: Standard ResultArgs with status 200 and the neutral message, or 400, 500. The token is never part of the answer.
        /// </remarks>
        /// <param name="input">The e-mail address.</param>
        /// <returns>The outcome.</returns>
        /// <response code="200">The neutral answer: a reset link has been sent if the e-mail belongs to an account.</response>
        /// <response code="400">The body is invalid.</response>
        /// <response code="500">Internal server error occurred.</response>
        [AllowAnonymous]
        [HttpPost]
        [ActionName(ApiActionName.Diocese.ForgotPassword)]
        [SwaggerOperation(Summary = DioceseSwaggerOperationDocs.Authentication.ForgotPasswordSummary, Description = DioceseSwaggerOperationDocs.Authentication.ForgotPasswordDescription)]
        public async Task<IActionResult> ForgotPassword([FromBody] ForgotPasswordDTO input)
        {
            return ApiResultArgs(await passwordResetService.ForgotPasswordAsync(input), APIHttpType.HttpPost);
        }

        /// <summary>
        /// Sets a new password with a reset token. Anonymous on purpose: the user cannot sign in.
        /// </summary>
        /// <remarks>
        /// Purpose: The reset-password form.
        /// Request Flow: Client API POST -> AuthenticationController.ResetPassword() -> IPasswordResetService.ResetPasswordAsync() -> Database.
        /// Validation Details: ResetPasswordDTOValidator runs before the action (the same password rules as ChangePassword).
        /// Business Logic: None at the controller level; delegates to the service layer, which hashes the token, consumes it and replaces the password in one database transaction.
        /// Service Interaction: Calls IPasswordResetService.ResetPasswordAsync().
        /// Response Details: Standard ResultArgs with status 200, or 400, 422, 500; one message for an unknown, used or expired token.
        /// </remarks>
        /// <param name="input">The token of the reset link and the new password.</param>
        /// <returns>The outcome.</returns>
        /// <response code="200">The password was reset.</response>
        /// <response code="400">The body is invalid or the password breaks the password rules.</response>
        /// <response code="422">The link is invalid or has expired.</response>
        /// <response code="500">Internal server error occurred.</response>
        [AllowAnonymous]
        [HttpPost]
        [ActionName(ApiActionName.Diocese.ResetPassword)]
        [SwaggerOperation(Summary = DioceseSwaggerOperationDocs.Authentication.ResetPasswordSummary, Description = DioceseSwaggerOperationDocs.Authentication.ResetPasswordDescription)]
        public async Task<IActionResult> ResetPassword([FromBody] ResetPasswordDTO input)
        {
            return ApiResultArgs(await passwordResetService.ResetPasswordAsync(input), APIHttpType.HttpPost);
        }

        /// <summary>
        /// Signs a diocese-app user in from the CFR app hub. Anonymous on purpose: it is an action that issues the token.
        /// </summary>
        /// <remarks>
        /// Purpose: The CFR launch page (/sso/authorization?code=...).
        /// Request Flow: Client API POST -> AuthenticationController.AuthenticateLaunch() -> ICfrLaunchService.AuthenticateLaunchAsync() -> CFR and Database.
        /// Validation Details: CfrLaunchDTOValidator runs before the action.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls ICfrLaunchService.AuthenticateLaunchAsync() (the CFR launch has its own service, so AuthenticationService is unchanged).
        /// Response Details: Standard ResultArgs holding a LaunchSignInResult with status 200, or 400, 401, 403, 404, 500.
        /// </remarks>
        /// <param name="input">The one-time launch code and the optional entity-type hint.</param>
        /// <param name="launchService">The CFR launch service (resolved by the container for this action).</param>
        /// <returns>The session, the access token and the CFR App Switcher values.</returns>
        /// <response code="200">Signed in.</response>
        /// <response code="400">The body is invalid.</response>
        /// <response code="401">CFR refused the launch code.</response>
        /// <response code="403">The launch is not for a diocese, CFR does not know the diocese, or the account is disabled or locked.</response>
        /// <response code="404">No Diocese account has the e-mail address CFR proved for that diocese.</response>
        /// <response code="500">Internal server error occurred.</response>
        [AllowAnonymous]
        [HttpPost]
        [IssueAuthCookie]
        [ActionName(ApiActionName.Diocese.AuthenticateLaunch)]
        [SwaggerOperation(Summary = DioceseSwaggerOperationDocs.Authentication.AuthenticateLaunchSummary, Description = DioceseSwaggerOperationDocs.Authentication.AuthenticateLaunchDescription)]
        public async Task<IActionResult> AuthenticateLaunch([FromBody] CfrLaunchDTO input, [FromServices] ICfrLaunchService launchService)
        {
            ArgumentNullException.ThrowIfNull(launchService);
            return ApiResultArgs(await launchService.AuthenticateLaunchAsync(input), APIHttpType.HttpPost);
        }

        /// <summary>
        /// Ends a cookie session of the Diocese app: the sign-in cookies are removed from the browser. Anonymous on purpose: a session whose token has already
        /// expired must still be able to remove its cookies.
        /// </summary>
        /// <remarks>
        /// Purpose: Sign Out of the header menu (the app also clears its own session).
        /// Request Flow: Client API POST -> AuthenticationController.EndSession() -> IAuthenticationService.SignOutAsync(); ClearAuthCookieAttribute deletes the cookies on the answer.
        /// Validation Details: None (no body).
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls IAuthenticationService.SignOutAsync().
        /// Response Details: Standard ResultArgs with status 200.
        /// </remarks>
        /// <returns>The outcome.</returns>
        /// <response code="200">Signed out.</response>
        /// <response code="500">Internal server error occurred.</response>
        [AllowAnonymous]
        [HttpPost]
        [ClearAuthCookie]
        [ActionName(ApiActionName.Diocese.SignOut)]
        [SwaggerOperation(Summary = DioceseSwaggerOperationDocs.Authentication.SignOutSummary, Description = DioceseSwaggerOperationDocs.Authentication.SignOutDescription)]
        public async Task<IActionResult> EndSession()
        {
            return ApiResultArgs(await service.SignOutAsync(), APIHttpType.HttpPost);
        }

        #endregion POST Methods
    }
}
