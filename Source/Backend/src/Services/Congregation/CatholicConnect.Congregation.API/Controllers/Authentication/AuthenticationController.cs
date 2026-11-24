namespace CatholicConnect.Congregation.API.Controllers.Authentication
{
    /// <summary>
    /// API controller of the sign-in of the Congregation portal (Religious Congregations RC6): the Congregation token, the profile, the password change and the forgot / reset
    /// password flow. Every action needs a Congregation token (the audience of this service: a staff token is refused) except SignIn, ForgotPassword and ResetPassword, which must be
    /// reachable before sign-in.
    /// Service Responsibility:
    /// - IAuthenticationService checks passwords in SQL Server, issues the tokens, mails the reset links and returns ResultArgs.
    /// </summary>
    [Authorize]
    [ApiExplorerSettings(GroupName = SwaggerModuleDoc.Congregation)]
    [SwaggerTag(CongregationSwaggerOperationDocs.Authentication.ControllerDescription)]
    public class AuthenticationController(IAuthenticationService service): BaseController
    {
        #region GET Methods

        /// <summary>
        /// Returns the session of the signed-in congregation account: the user, its role and the menu of the role.
        /// </summary>
        /// <remarks>
        /// Purpose: Let the app refresh its user and menu (as Authentication/GetSession of the Diocese and Parish portals).
        /// Request Flow: Client API GET -> AuthenticationController.GetSession() -> IAuthenticationService.GetSessionAsync() -> Database.
        /// Validation Details: None.
        /// Business Logic: None at the controller level; delegates to the service layer (which re-reads the account).
        /// Service Interaction: Calls IAuthenticationService.GetSessionAsync().
        /// Response Details: Standard ResultArgs holding a SessionResult with status 200, or 401, 500.
        /// </remarks>
        /// <returns>The session.</returns>
        /// <response code="200">The session.</response>
        /// <response code="401">No valid Congregation token, or the account is no longer active.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpGet]
        [ActionName(ApiActionName.Congregation.GetSession)]
        [SwaggerOperation(Summary = CongregationSwaggerOperationDocs.Authentication.GetSessionSummary, Description = CongregationSwaggerOperationDocs.Authentication.GetSessionDescription)]
        public async Task<IActionResult> GetSession()
        {
            return ApiResultArgs(await service.GetSessionAsync(), APIHttpType.HttpGet);
        }

        /// <summary>
        /// Returns the signed-in congregation account.
        /// </summary>
        /// <remarks>
        /// Purpose: My Profile of the portal and the refresh of the session.
        /// Request Flow: Client API GET -> AuthenticationController.GetProfile() -> IAuthenticationService.GetProfileAsync() -> Database.
        /// Validation Details: None.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls IAuthenticationService.GetProfileAsync().
        /// Response Details: Standard ResultArgs holding a AccountResult with status 200, or 401, 500.
        /// </remarks>
        /// <returns>The account.</returns>
        /// <response code="200">The account.</response>
        /// <response code="401">No valid Congregation token, or the account is no longer active.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpGet]
        [FeatureAccess(CongregationFeature.MyProfile)]
        [ActionName(ApiActionName.Congregation.GetProfile)]
        [SwaggerOperation(Summary = CongregationSwaggerOperationDocs.Authentication.GetProfileSummary, Description = CongregationSwaggerOperationDocs.Authentication.GetProfileDescription)]
        public async Task<IActionResult> GetProfile()
        {
            return ApiResultArgs(await service.GetProfileAsync(), APIHttpType.HttpGet);
        }

        #endregion GET Methods

        #region POST Methods

        /// <summary>
        /// Signs a congregation account in. Anonymous on purpose: it is the action that issues the token.
        /// </summary>
        /// <remarks>
        /// Purpose: The sign-in page of the portal.
        /// Request Flow: Client API POST -> AuthenticationController.SignIn() -> IAuthenticationService.SignInAsync() -> Database.
        /// Validation Details: SignInDTOValidator runs before the action.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls IAuthenticationService.SignInAsync().
        /// Response Details: Standard ResultArgs holding a SignInResult with status 200, or 400, 401, 403, 500.
        /// </remarks>
        /// <param name="input">The e-mail and password.</param>
        /// <returns>The token and the account.</returns>
        /// <response code="200">Signed in.</response>
        /// <response code="400">The body is invalid.</response>
        /// <response code="401">Invalid e-mail or password.</response>
        /// <response code="403">The account is deactivated or locked.</response>
        /// <response code="500">Internal server error occurred.</response>
        [AllowAnonymous]
        [HttpPost]
        [ActionName(ApiActionName.Congregation.SignIn)]
        [SwaggerOperation(Summary = CongregationSwaggerOperationDocs.Authentication.SignInSummary, Description = CongregationSwaggerOperationDocs.Authentication.SignInDescription)]
        public async Task<IActionResult> SignIn([FromBody] SignInDTO input)
        {
            return ApiResultArgs(await service.SignInAsync(input), APIHttpType.HttpPost);
        }

        /// <summary>
        /// Starts the forgot-password flow for an e-mail. Anonymous on purpose: the user cannot sign in.
        /// </summary>
        /// <remarks>
        /// Purpose: The forgot-password form of the portal's sign-in page.
        /// Request Flow: Client API POST -> AuthenticationController.ForgotPassword() -> IAuthenticationService.ForgotPasswordAsync() -> Database.
        /// Validation Details: ForgotPasswordDTOValidator runs before the action.
        /// Business Logic: None at the controller level; the service answers the same neutral message whether or not the e-mail belongs to an account.
        /// Service Interaction: Calls IAuthenticationService.ForgotPasswordAsync().
        /// Response Details: Standard ResultArgs with status 200 and the neutral message, or 400, 500. The token is never part of the answer.
        /// </remarks>
        /// <param name="input">The e-mail address.</param>
        /// <returns>The outcome.</returns>
        /// <response code="200">The neutral answer.</response>
        /// <response code="400">The body is invalid.</response>
        /// <response code="500">Internal server error occurred.</response>
        [AllowAnonymous]
        [HttpPost]
        [ActionName(ApiActionName.Congregation.ForgotPassword)]
        [SwaggerOperation(Summary = CongregationSwaggerOperationDocs.Authentication.ForgotPasswordSummary, Description = CongregationSwaggerOperationDocs.Authentication.ForgotPasswordDescription)]
        public async Task<IActionResult> ForgotPassword([FromBody] ForgotPasswordDTO input)
        {
            return ApiResultArgs(await service.ForgotPasswordAsync(input), APIHttpType.HttpPost);
        }

        /// <summary>
        /// Sets a new password with a reset or invite token. Anonymous on purpose: the user cannot sign in.
        /// </summary>
        /// <remarks>
        /// Purpose: The reset-password page of the portal.
        /// Request Flow: Client API POST -> AuthenticationController.ResetPassword() -> IAuthenticationService.ResetPasswordAsync() -> Database.
        /// Validation Details: ResetPasswordDTOValidator runs before the action (the same password rules as ChangePassword).
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls IAuthenticationService.ResetPasswordAsync().
        /// Response Details: Standard ResultArgs with status 200, or 400, 422, 500.
        /// </remarks>
        /// <param name="input">The token of the link and the new password.</param>
        /// <returns>The outcome.</returns>
        /// <response code="200">The password was set.</response>
        /// <response code="400">The body is invalid or the password breaks the password rules.</response>
        /// <response code="422">The link is invalid or has expired.</response>
        /// <response code="500">Internal server error occurred.</response>
        [AllowAnonymous]
        [HttpPost]
        [ActionName(ApiActionName.Congregation.ResetPassword)]
        [SwaggerOperation(Summary = CongregationSwaggerOperationDocs.Authentication.ResetPasswordSummary, Description = CongregationSwaggerOperationDocs.Authentication.ResetPasswordDescription)]
        public async Task<IActionResult> ResetPassword([FromBody] ResetPasswordDTO input)
        {
            return ApiResultArgs(await service.ResetPasswordAsync(input), APIHttpType.HttpPost);
        }

        /// <summary>
        /// Changes the signed-in account's password.
        /// </summary>
        /// <remarks>
        /// Purpose: The change password form of My Profile.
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
        /// <response code="401">No valid Congregation token.</response>
        /// <response code="422">The current password is incorrect.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpPost]
        [FeatureAccess(CongregationFeature.MyProfile)]
        [ActionName(ApiActionName.Congregation.ChangePassword)]
        [SwaggerOperation(Summary = CongregationSwaggerOperationDocs.Authentication.ChangePasswordSummary, Description = CongregationSwaggerOperationDocs.Authentication.ChangePasswordDescription)]
        public async Task<IActionResult> ChangePassword([FromBody] ChangePasswordDTO input)
        {
            return ApiResultArgs(await service.ChangePasswordAsync(input), APIHttpType.HttpPost);
        }

        #endregion POST Methods
    }
}
