namespace CatholicConnect.ParishAcutis.API.Controllers.Authentication
{
    /// <summary>
    /// API controller for the sign-in of Acutis users in the ParishAcutis microservice: access token, session and password change.
    /// Every action needs a valid token except SignIn, ForgotPassword, ValidateResetToken and ResetPassword, which must be reachable before sign-in.
    /// Service Responsibility:
    /// - IAuthenticationService checks passwords, issues tokens and returns ResultArgs.
    /// - IPasswordResetService runs the forgot / reset password flow (one-time token, only its hash stored).
    /// </summary>
    [Authorize]
    [ApiExplorerSettings(GroupName = SwaggerModuleDoc.ParishAcutis)]
    [SwaggerTag(ParishAcutisSwaggerOperationDocs.Authentication.ControllerDescription)]
    public class AuthenticationController(IAuthenticationService service, IPasswordResetService passwordResetService): BaseController
    {
        #region GET Methods

        /// <summary>
        /// Returns the signed-in user, the role and the menu of the role.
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
        [ActionName(ApiActionName.ParishAcutis.GetSession)]
        [SwaggerOperation(Summary = ParishAcutisSwaggerOperationDocs.Authentication.GetSessionSummary, Description = ParishAcutisSwaggerOperationDocs.Authentication.GetSessionDescription)]
        public async Task<IActionResult> GetSession()
        {
            return ApiResultArgs(await service.GetSessionAsync(), APIHttpType.HttpGet);
        }

        /// <summary>
        /// Returns the profile of the signed-in user.
        /// </summary>
        /// <remarks>
        /// Purpose: The read-only contact panel of the profile page.
        /// Request Flow: Client API GET -> AuthenticationController.GetProfile() -> IAuthenticationService.GetProfileAsync() -> Database.
        /// Validation Details: None; any signed-in Acutis user may call it (no feature right), and the user is the one in the token, never a value of the request.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls IAuthenticationService.GetProfileAsync().
        /// Response Details: Standard ResultArgs holding a UserProfileResult with status 200, or 401, 404, 500.
        /// </remarks>
        /// <returns>The answer.</returns>
        /// <response code="200">The profile.</response>
        /// <response code="401">Not signed in.</response>
        /// <response code="404">No profile row.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpGet]
        [ActionName(ApiActionName.ParishAcutis.GetProfile)]
        [SwaggerOperation(Summary = ParishAcutisSwaggerOperationDocs.Authentication.GetProfileSummary, Description = ParishAcutisSwaggerOperationDocs.Authentication.GetProfileDescription)]
        public async Task<IActionResult> GetProfile()
        {
            return ApiResultArgs(await service.GetProfileAsync(), APIHttpType.HttpGet);
        }

        /// <summary>
        /// Returns the photo of the signed-in user as an image file.
        /// </summary>
        /// <remarks>
        /// Purpose: The photo in the page header and on the profile page.
        /// Request Flow: Client API GET -> AuthenticationController.GetMyPhoto() -> IAuthenticationService.GetMyPhotoAsync() -> Database.
        /// Validation Details: None; any signed-in Acutis user may call it (no feature right), and the user is the one in the token, never a value of the request.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls IAuthenticationService.GetMyPhotoAsync().
        /// Response Details: The image file (PNG or JPEG) with status 200, or 401, 404, 500.
        /// </remarks>
        /// <returns>The answer.</returns>
        /// <response code="200">The image file.</response>
        /// <response code="401">Not signed in.</response>
        /// <response code="404">The user has no photo.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpGet]
        [ActionName(ApiActionName.ParishAcutis.GetMyPhoto)]
        [SwaggerOperation(Summary = ParishAcutisSwaggerOperationDocs.Authentication.GetMyPhotoSummary, Description = ParishAcutisSwaggerOperationDocs.Authentication.GetMyPhotoDescription)]
        public async Task<IActionResult> GetMyPhoto()
        {
            return ApiFileResultArgs(await service.GetMyPhotoAsync(), APIHttpType.HttpGet);
        }

        #endregion GET Methods

        #region POST Methods

        /// <summary>
        /// Signs an Acutis user in. Anonymous on purpose: it is the action that issues the token.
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
        [EnableRateLimiting(AuthenticationRateLimit.PolicyName)]
        [ActionName(ApiActionName.ParishAcutis.SignIn)]
        [SwaggerOperation(Summary = ParishAcutisSwaggerOperationDocs.Authentication.SignInSummary, Description = ParishAcutisSwaggerOperationDocs.Authentication.SignInDescription)]
        public async Task<IActionResult> SignIn([FromBody] SignInDTO input)
        {
            return ApiResultArgs(await service.SignInAsync(input, ClientRequestInfo.From(HttpContext)), APIHttpType.HttpPost);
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
        /// <response code="422">The current password is incorrect, or the new password equals the current one.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpPost]
        [EnableRateLimiting(AuthenticationRateLimit.PolicyName)]
        [ActionName(ApiActionName.ParishAcutis.ChangePassword)]
        [SwaggerOperation(Summary = ParishAcutisSwaggerOperationDocs.Authentication.ChangePasswordSummary, Description = ParishAcutisSwaggerOperationDocs.Authentication.ChangePasswordDescription)]
        public async Task<IActionResult> ChangePassword([FromBody] ChangePasswordDTO input)
        {
            return ApiResultArgs(await service.ChangePasswordAsync(input), APIHttpType.HttpPost);
        }

        /// <summary>
        /// Starts the forgot-password flow for an e-mail. Anonymous on purpose: the user cannot sign in.
        /// </summary>
        /// <remarks>
        /// Purpose: The forgot-password form.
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
        [EnableRateLimiting(AuthenticationRateLimit.PolicyName)]
        [ActionName(ApiActionName.ParishAcutis.ForgotPassword)]
        [SwaggerOperation(Summary = ParishAcutisSwaggerOperationDocs.Authentication.ForgotPasswordSummary, Description = ParishAcutisSwaggerOperationDocs.Authentication.ForgotPasswordDescription)]
        public async Task<IActionResult> ForgotPassword([FromBody] ForgotPasswordDTO input)
        {
            return ApiResultArgs(await passwordResetService.ForgotPasswordAsync(input), APIHttpType.HttpPost);
        }

        /// <summary>
        /// Checks that a reset-password link is still usable. Anonymous on purpose: the user cannot sign in.
        /// </summary>
        /// <remarks>
        /// Purpose: Let the reset page tell an expired link from a usable one before the user types a password.
        /// Request Flow: Client API POST -> AuthenticationController.ValidateResetToken() -> IPasswordResetService.ValidateResetTokenAsync() -> Database.
        /// Validation Details: ValidateResetTokenDTOValidator runs before the action.
        /// Business Logic: None at the controller level; delegates to the service layer, which hashes the token and looks the hash up.
        /// Service Interaction: Calls IPasswordResetService.ValidateResetTokenAsync().
        /// Response Details: Standard ResultArgs with status 200, or 400, 422, 500; one message for an unknown, used or expired token.
        /// </remarks>
        /// <param name="input">The token of the reset link.</param>
        /// <returns>The outcome.</returns>
        /// <response code="200">The link is usable.</response>
        /// <response code="400">The body is invalid.</response>
        /// <response code="422">The link is invalid or has expired.</response>
        /// <response code="500">Internal server error occurred.</response>
        [AllowAnonymous]
        [HttpPost]
        [EnableRateLimiting(AuthenticationRateLimit.PolicyName)]
        [ActionName(ApiActionName.ParishAcutis.ValidateResetToken)]
        [SwaggerOperation(Summary = ParishAcutisSwaggerOperationDocs.Authentication.ValidateResetTokenSummary, Description = ParishAcutisSwaggerOperationDocs.Authentication.ValidateResetTokenDescription)]
        public async Task<IActionResult> ValidateResetToken([FromBody] ValidateResetTokenDTO input)
        {
            return ApiResultArgs(await passwordResetService.ValidateResetTokenAsync(input), APIHttpType.HttpPost);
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
        [EnableRateLimiting(AuthenticationRateLimit.PolicyName)]
        [ActionName(ApiActionName.ParishAcutis.ResetPassword)]
        [SwaggerOperation(Summary = ParishAcutisSwaggerOperationDocs.Authentication.ResetPasswordSummary, Description = ParishAcutisSwaggerOperationDocs.Authentication.ResetPasswordDescription)]
        public async Task<IActionResult> ResetPassword([FromBody] ResetPasswordDTO input)
        {
            return ApiResultArgs(await passwordResetService.ResetPasswordAsync(input), APIHttpType.HttpPost);
        }

        #endregion POST Methods
    }
}
