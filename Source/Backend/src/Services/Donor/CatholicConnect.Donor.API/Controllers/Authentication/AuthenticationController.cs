namespace CatholicConnect.Donor.API.Controllers.Authentication
{
    /// <summary>
    /// API controller for the sign-in of donor-app users in the Donor microservice: access token, organisation choice, role switch, session,
    /// password change and the forgot / reset password flow.
    /// Every action needs a valid token except SignIn, ForgotPassword and ResetPassword, which must be reachable before sign-in.
    /// Service Responsibility:
    /// - IAuthenticationService checks passwords, roles and organisations, issues tokens and returns ResultArgs.
    /// - IPasswordResetService runs the forgot / reset password flow (one-time token, only its hash stored).
    /// </summary>
    [Authorize]
    [ApiExplorerSettings(GroupName = SwaggerModuleDoc.Donor)]
    [SwaggerTag(DonorSwaggerOperationDocs.Authentication.ControllerDescription)]
    public class AuthenticationController(IAuthenticationService service, IPasswordResetService passwordResetService): BaseController
    {
        #region GET Methods

        /// <summary>
        /// Returns the signed-in user, the roles and the menu of the current role.
        /// </summary>
        /// <remarks>
        /// Purpose: Refresh the menu of the client.
        /// Request Flow: Client API GET -> AuthenticationController.GetSession() -> IAuthenticationService.GetSessionAsync() -> Database.
        /// Validation Details: None.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls IAuthenticationService.GetSessionAsync().
        /// Response Details: Standard ResultArgs holding a SessionResult with status 200, 401 or 500.
        /// </remarks>
        /// <returns>The session.</returns>
        /// <response code="200">The session.</response>
        /// <response code="401">No valid token, or the account no longer works with the role or the organisation of the token.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpGet]
        [ActionName(ApiActionName.Donor.GetSession)]
        [SwaggerOperation(Summary = DonorSwaggerOperationDocs.Authentication.GetSessionSummary, Description = DonorSwaggerOperationDocs.Authentication.GetSessionDescription)]
        public async Task<IActionResult> GetSession()
        {
            return ApiResultArgs(await service.GetSessionAsync(), APIHttpType.HttpGet);
        }

        #endregion GET Methods

        #region POST Methods

        /// <summary>
        /// Signs a donor-app user in. Anonymous on purpose: it is the action that issues the token.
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
        /// <response code="200">Signed in, or an organisation must be chosen.</response>
        /// <response code="400">The body is invalid.</response>
        /// <response code="401">Invalid e-mail or password.</response>
        /// <response code="403">The account is deactivated or has no organisation with an active Donor licence.</response>
        /// <response code="500">Internal server error occurred.</response>
        [AllowAnonymous]
        [EnableRateLimiting(PublicRateLimit.CredentialsPolicy)]
        [HttpPost]
        [ActionName(ApiActionName.Donor.SignIn)]
        [SwaggerOperation(Summary = DonorSwaggerOperationDocs.Authentication.SignInSummary, Description = DonorSwaggerOperationDocs.Authentication.SignInDescription)]
        public async Task<IActionResult> SignIn([FromBody] SignInDTO input)
        {
            return ApiResultArgs(await service.SignInAsync(input), APIHttpType.HttpPost);
        }

        /// <summary>
        /// Chooses the organisation an Admin works in.
        /// </summary>
        /// <remarks>
        /// Purpose: The organisation chooser after the sign-in of an Admin of several organisations.
        /// Request Flow: Client API POST -> AuthenticationController.SelectOrganization() -> IAuthenticationService.SelectOrganizationAsync() -> Database.
        /// Validation Details: SelectOrganizationDTOValidator runs before the action.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls IAuthenticationService.SelectOrganizationAsync().
        /// Response Details: Standard ResultArgs holding a SignInResult with status 200, or 400, 401, 403, 500.
        /// </remarks>
        /// <param name="input">The organisation.</param>
        /// <returns>The new session and access token.</returns>
        /// <response code="200">Organisation chosen.</response>
        /// <response code="400">The body is invalid.</response>
        /// <response code="401">No valid token.</response>
        /// <response code="403">The user is not an Admin of that active organisation.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpPost]
        [ActionName(ApiActionName.Donor.SelectOrganization)]
        [SwaggerOperation(Summary = DonorSwaggerOperationDocs.Authentication.SelectOrganizationSummary, Description = DonorSwaggerOperationDocs.Authentication.SelectOrganizationDescription)]
        public async Task<IActionResult> SelectOrganization([FromBody] SelectOrganizationDTO input)
        {
            return ApiResultArgs(await service.SelectOrganizationAsync(input), APIHttpType.HttpPost);
        }

        /// <summary>
        /// Signs a donor-app user in from the CFR app hub. Anonymous on purpose: it is an action that issues the token.
        /// </summary>
        /// <remarks>
        /// Purpose: The CFR launch page (/sso/authorization?code=...).
        /// Request Flow: Client API POST -> AuthenticationController.AuthenticateLaunch() -> IAuthenticationService.AuthenticateLaunchAsync() -> CFR and Database.
        /// Validation Details: CfrLaunchDTOValidator runs before the action.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls IAuthenticationService.AuthenticateLaunchAsync().
        /// Response Details: Standard ResultArgs holding a LaunchSignInResult with status 200, or 400, 401, 403, 404, 500.
        /// </remarks>
        /// <param name="input">The one-time launch code.</param>
        /// <returns>The session, the access token and the CFR App Switcher values.</returns>
        /// <response code="200">Signed in, or an organisation must be chosen.</response>
        /// <response code="400">The body is invalid.</response>
        /// <response code="401">CFR refused the launch code.</response>
        /// <response code="403">The account is deactivated or has no organisation with an active Donor licence.</response>
        /// <response code="404">No donor-app account has the e-mail address CFR proved.</response>
        /// <response code="500">Internal server error occurred.</response>
        [AllowAnonymous]
        [HttpPost]
        [ActionName(ApiActionName.Donor.AuthenticateLaunch)]
        [SwaggerOperation(Summary = DonorSwaggerOperationDocs.Authentication.AuthenticateLaunchSummary, Description = DonorSwaggerOperationDocs.Authentication.AuthenticateLaunchDescription)]
        public async Task<IActionResult> AuthenticateLaunch([FromBody] CfrLaunchDTO input)
        {
            return ApiResultArgs(await service.AuthenticateLaunchAsync(input), APIHttpType.HttpPost);
        }

        /// <summary>
        /// Switches the signed-in user to another role the user holds.
        /// </summary>
        /// <remarks>
        /// Purpose: The role switch of the header.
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
        [ActionName(ApiActionName.Donor.SwitchRole)]
        [SwaggerOperation(Summary = DonorSwaggerOperationDocs.Authentication.SwitchRoleSummary, Description = DonorSwaggerOperationDocs.Authentication.SwitchRoleDescription)]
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
        /// Response Details: Standard ResultArgs with status 200, or 400, 401, 422, 500.
        /// </remarks>
        /// <param name="input">The current and the new password.</param>
        /// <returns>The outcome.</returns>
        /// <response code="200">Password changed.</response>
        /// <response code="400">The body is invalid.</response>
        /// <response code="401">No valid token.</response>
        /// <response code="422">The current password is incorrect.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpPost]
        [ActionName(ApiActionName.Donor.ChangePassword)]
        [SwaggerOperation(Summary = DonorSwaggerOperationDocs.Authentication.ChangePasswordSummary, Description = DonorSwaggerOperationDocs.Authentication.ChangePasswordDescription)]
        public async Task<IActionResult> ChangePassword([FromBody] ChangePasswordDTO input)
        {
            return ApiResultArgs(await service.ChangePasswordAsync(input), APIHttpType.HttpPost);
        }

        /// <summary>
        /// Starts the forgot-password flow. Anonymous on purpose: the user cannot sign in.
        /// </summary>
        /// <remarks>
        /// Purpose: The forgot-password form.
        /// Request Flow: Client API POST -> AuthenticationController.ForgotPassword() -> IPasswordResetService.ForgotPasswordAsync() -> Database.
        /// Validation Details: ForgotPasswordDTOValidator runs before the action.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls IPasswordResetService.ForgotPasswordAsync().
        /// Response Details: Standard ResultArgs with status 200 and the same neutral message for every e-mail, or 400, 500.
        /// </remarks>
        /// <param name="input">The e-mail.</param>
        /// <returns>The neutral answer.</returns>
        /// <response code="200">The neutral answer.</response>
        /// <response code="400">The body is invalid.</response>
        /// <response code="500">Internal server error occurred.</response>
        [AllowAnonymous]
        [EnableRateLimiting(PublicRateLimit.CredentialsPolicy)]
        [HttpPost]
        [ActionName(ApiActionName.Donor.ForgotPassword)]
        [SwaggerOperation(Summary = DonorSwaggerOperationDocs.Authentication.ForgotPasswordSummary, Description = DonorSwaggerOperationDocs.Authentication.ForgotPasswordDescription)]
        public async Task<IActionResult> ForgotPassword([FromBody] ForgotPasswordDTO input)
        {
            return ApiResultArgs(await passwordResetService.ForgotPasswordAsync(input), APIHttpType.HttpPost);
        }

        /// <summary>
        /// Sets a new password with the token of a reset link. Anonymous on purpose: the token is the proof.
        /// </summary>
        /// <remarks>
        /// Purpose: The reset-password form.
        /// Request Flow: Client API POST -> AuthenticationController.ResetPassword() -> IPasswordResetService.ResetPasswordAsync() -> Database.
        /// Validation Details: ResetPasswordDTOValidator runs before the action.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls IPasswordResetService.ResetPasswordAsync().
        /// Response Details: Standard ResultArgs with status 200, or 400, 422, 500.
        /// </remarks>
        /// <param name="input">The token and the new password.</param>
        /// <returns>The outcome.</returns>
        /// <response code="200">Password reset.</response>
        /// <response code="400">The body is invalid.</response>
        /// <response code="422">The link is invalid, used or expired.</response>
        /// <response code="500">Internal server error occurred.</response>
        [AllowAnonymous]
        [EnableRateLimiting(PublicRateLimit.CredentialsPolicy)]
        [HttpPost]
        [ActionName(ApiActionName.Donor.ResetPassword)]
        [SwaggerOperation(Summary = DonorSwaggerOperationDocs.Authentication.ResetPasswordSummary, Description = DonorSwaggerOperationDocs.Authentication.ResetPasswordDescription)]
        public async Task<IActionResult> ResetPassword([FromBody] ResetPasswordDTO input)
        {
            return ApiResultArgs(await passwordResetService.ResetPasswordAsync(input), APIHttpType.HttpPost);
        }

        #endregion POST Methods
    }
}
