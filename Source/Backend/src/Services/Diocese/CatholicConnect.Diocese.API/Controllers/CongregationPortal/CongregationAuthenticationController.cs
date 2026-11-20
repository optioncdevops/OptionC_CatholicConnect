namespace CatholicConnect.Diocese.API.Controllers.CongregationPortal
{
    /// <summary>
    /// API controller of the sign-in of the Congregation portal (Religious Congregations RC6): the Congregation token, the profile, the password change and the forgot / reset
    /// password flow. Every action needs a Congregation token (scheme "Congregation": a staff token is refused) except SignIn, ForgotPassword and ResetPassword, which must be
    /// reachable before sign-in.
    /// Service Responsibility:
    /// - ICongregationAuthenticationService checks passwords in SQL Server, issues the tokens, mails the reset links and returns ResultArgs.
    /// </summary>
    [Authorize(AuthenticationSchemes = CongregationAuthentication.Scheme)]
    [ApiExplorerSettings(GroupName = SwaggerModuleDoc.Diocese)]
    [SwaggerTag(DioceseSwaggerOperationDocs.CongregationAuthentication.ControllerDescription)]
    public class CongregationAuthenticationController(ICongregationAuthenticationService service): BaseController
    {
        #region GET Methods

        /// <summary>
        /// Returns the signed-in congregation account.
        /// </summary>
        /// <remarks>
        /// Purpose: My Profile of the portal and the refresh of the session.
        /// Request Flow: Client API GET -> CongregationAuthenticationController.GetProfile() -> ICongregationAuthenticationService.GetProfileAsync() -> Database.
        /// Validation Details: None.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls ICongregationAuthenticationService.GetProfileAsync().
        /// Response Details: Standard ResultArgs holding a CongregationAccountResult with status 200, or 401, 500.
        /// </remarks>
        /// <returns>The account.</returns>
        /// <response code="200">The account.</response>
        /// <response code="401">No valid Congregation token, or the account is no longer active.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpGet]
        [ActionName(ApiActionName.Diocese.GetProfile)]
        [SwaggerOperation(Summary = DioceseSwaggerOperationDocs.CongregationAuthentication.GetProfileSummary, Description = DioceseSwaggerOperationDocs.CongregationAuthentication.GetProfileDescription)]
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
        /// Request Flow: Client API POST -> CongregationAuthenticationController.SignIn() -> ICongregationAuthenticationService.SignInAsync() -> Database.
        /// Validation Details: SignInDTOValidator runs before the action.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls ICongregationAuthenticationService.SignInAsync().
        /// Response Details: Standard ResultArgs holding a CongregationSignInResult with status 200, or 400, 401, 403, 500.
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
        [ActionName(ApiActionName.Diocese.SignIn)]
        [SwaggerOperation(Summary = DioceseSwaggerOperationDocs.CongregationAuthentication.SignInSummary, Description = DioceseSwaggerOperationDocs.CongregationAuthentication.SignInDescription)]
        public async Task<IActionResult> SignIn([FromBody] SignInDTO input)
        {
            return ApiResultArgs(await service.SignInAsync(input), APIHttpType.HttpPost);
        }

        /// <summary>
        /// Starts the forgot-password flow for an e-mail. Anonymous on purpose: the user cannot sign in.
        /// </summary>
        /// <remarks>
        /// Purpose: The forgot-password form of the portal's sign-in page.
        /// Request Flow: Client API POST -> CongregationAuthenticationController.ForgotPassword() -> ICongregationAuthenticationService.ForgotPasswordAsync() -> Database.
        /// Validation Details: ForgotPasswordDTOValidator runs before the action.
        /// Business Logic: None at the controller level; the service answers the same neutral message whether or not the e-mail belongs to an account.
        /// Service Interaction: Calls ICongregationAuthenticationService.ForgotPasswordAsync().
        /// Response Details: Standard ResultArgs with status 200 and the neutral message, or 400, 500. The token is never part of the answer.
        /// </remarks>
        /// <param name="input">The e-mail address.</param>
        /// <returns>The outcome.</returns>
        /// <response code="200">The neutral answer.</response>
        /// <response code="400">The body is invalid.</response>
        /// <response code="500">Internal server error occurred.</response>
        [AllowAnonymous]
        [HttpPost]
        [ActionName(ApiActionName.Diocese.ForgotPassword)]
        [SwaggerOperation(Summary = DioceseSwaggerOperationDocs.CongregationAuthentication.ForgotPasswordSummary, Description = DioceseSwaggerOperationDocs.CongregationAuthentication.ForgotPasswordDescription)]
        public async Task<IActionResult> ForgotPassword([FromBody] ForgotPasswordDTO input)
        {
            return ApiResultArgs(await service.ForgotPasswordAsync(input), APIHttpType.HttpPost);
        }

        /// <summary>
        /// Sets a new password with a reset or invite token. Anonymous on purpose: the user cannot sign in.
        /// </summary>
        /// <remarks>
        /// Purpose: The reset-password page of the portal.
        /// Request Flow: Client API POST -> CongregationAuthenticationController.ResetPassword() -> ICongregationAuthenticationService.ResetPasswordAsync() -> Database.
        /// Validation Details: ResetPasswordDTOValidator runs before the action (the same password rules as ChangePassword).
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls ICongregationAuthenticationService.ResetPasswordAsync().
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
        [ActionName(ApiActionName.Diocese.ResetPassword)]
        [SwaggerOperation(Summary = DioceseSwaggerOperationDocs.CongregationAuthentication.ResetPasswordSummary, Description = DioceseSwaggerOperationDocs.CongregationAuthentication.ResetPasswordDescription)]
        public async Task<IActionResult> ResetPassword([FromBody] ResetPasswordDTO input)
        {
            return ApiResultArgs(await service.ResetPasswordAsync(input), APIHttpType.HttpPost);
        }

        /// <summary>
        /// Changes the signed-in account's password.
        /// </summary>
        /// <remarks>
        /// Purpose: The change password form of My Profile.
        /// Request Flow: Client API POST -> CongregationAuthenticationController.ChangePassword() -> ICongregationAuthenticationService.ChangePasswordAsync() -> Database.
        /// Validation Details: ChangePasswordDTOValidator runs before the action.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls ICongregationAuthenticationService.ChangePasswordAsync().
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
        [ActionName(ApiActionName.Diocese.ChangePassword)]
        [SwaggerOperation(Summary = DioceseSwaggerOperationDocs.CongregationAuthentication.ChangePasswordSummary, Description = DioceseSwaggerOperationDocs.CongregationAuthentication.ChangePasswordDescription)]
        public async Task<IActionResult> ChangePassword([FromBody] ChangePasswordDTO input)
        {
            return ApiResultArgs(await service.ChangePasswordAsync(input), APIHttpType.HttpPost);
        }

        #endregion POST Methods
    }
}
