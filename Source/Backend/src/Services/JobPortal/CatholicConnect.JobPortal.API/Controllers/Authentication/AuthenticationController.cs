namespace CatholicConnect.JobPortal.API.Controllers.Authentication
{
    /// <summary>
    /// The Job Portal sign-in (phases JP0, JP0b): CFR launch, the password sign-in, forgot and reset password, the signed-in account and the account switch.
    /// Every action needs a Job Portal token except AuthenticateLaunch, SignIn, ForgotPassword and ResetPassword (how a token or a password is obtained).
    /// </summary>
    [Authorize]
    [ApiExplorerSettings(GroupName = SwaggerModuleDoc.JobPortal)]
    [SwaggerTag(JobPortalSwaggerOperationDocs.Authentication.ControllerDescription)]
    public class AuthenticationController(IAuthenticationService service): BaseController
    {
        #region GET Methods

        /// <summary>
        /// Returns the signed-in account, re-read from the database.
        /// </summary>
        /// <remarks>
        /// Purpose: The app's session refresh. Request Flow: AuthenticationController.GetSession() -> AuthenticationService.GetSessionAsync().
        /// </remarks>
        /// <returns>The account, or 401 when it is no longer active.</returns>
        /// <response code="200">The account.</response>
        /// <response code="401">No valid token, or the account is no longer active.</response>
        [HttpGet]
        [ActionName(ApiActionName.JobPortal.GetSession)]
        [SwaggerOperation(Summary = JobPortalSwaggerOperationDocs.Authentication.GetSessionSummary, Description = JobPortalSwaggerOperationDocs.Authentication.GetSessionDescription)]
        public async Task<IActionResult> GetSession()
        {
            return ApiResultArgs(await service.GetSessionAsync(), APIHttpType.HttpGet);
        }

        /// <summary>
        /// Returns the active accounts of the signed-in person's e-mail.
        /// </summary>
        /// <remarks>
        /// Purpose: Choose Your Account. Request Flow: AuthenticationController.GetAccounts() -> AuthenticationService.GetAccountsAsync().
        /// </remarks>
        /// <returns>The accounts, or 401 when the account is no longer active.</returns>
        /// <response code="200">The accounts, Poster roles first.</response>
        /// <response code="401">No valid token, or the account is no longer active.</response>
        [HttpGet]
        [ActionName(ApiActionName.JobPortal.GetAccounts)]
        [SwaggerOperation(Summary = JobPortalSwaggerOperationDocs.Authentication.GetAccountsSummary, Description = JobPortalSwaggerOperationDocs.Authentication.GetAccountsDescription)]
        public async Task<IActionResult> GetAccounts()
        {
            return ApiResultArgs(await service.GetAccountsAsync(), APIHttpType.HttpGet);
        }

        #endregion GET Methods

        #region POST Methods

        /// <summary>
        /// Signs a person in from the CFR app hub with a one-time launch code; anonymous because it is how a token is obtained.
        /// </summary>
        /// <remarks>
        /// Purpose: The CFR sign-in of Job Portal. Request Flow: AuthenticationController.AuthenticateLaunch() -> AuthenticationService.AuthenticateLaunchAsync().
        /// Validation Details: CfrLaunchDTOValidator (code required, at most 200 characters).
        /// </remarks>
        /// <param name="input">The launch code.</param>
        /// <returns>The token, the account and every account of the e-mail.</returns>
        /// <response code="200">Signed in.</response>
        /// <response code="400">The code is missing or too long.</response>
        /// <response code="401">CFR refused the code.</response>
        /// <response code="403">The e-mail has no account in Catholic Connect.</response>
        /// <response code="429">Too many sign-in calls from this address (PublicRateLimit.CredentialsPolicy): each call reaches CFR with the Job Portal client.</response>
        [AllowAnonymous]
        [EnableRateLimiting(PublicRateLimit.CredentialsPolicy)]
        [HttpPost]
        [ActionName(ApiActionName.JobPortal.AuthenticateLaunch)]
        [SwaggerOperation(Summary = JobPortalSwaggerOperationDocs.Authentication.AuthenticateLaunchSummary, Description = JobPortalSwaggerOperationDocs.Authentication.AuthenticateLaunchDescription)]
        public async Task<IActionResult> AuthenticateLaunch([FromBody] CfrLaunchDTO input)
        {
            return ApiResultArgs(await service.AuthenticateLaunchAsync(input), APIHttpType.HttpPost);
        }

        /// <summary>
        /// Issues a token for another account of the signed-in person's e-mail.
        /// </summary>
        /// <remarks>
        /// Purpose: Choose Your Account. Request Flow: AuthenticationController.ChooseAccount() -> AuthenticationService.ChooseAccountAsync().
        /// Validation Details: ChooseAccountDTOValidator (an account id above 0).
        /// </remarks>
        /// <param name="input">The account chosen.</param>
        /// <returns>The new token and the account.</returns>
        /// <response code="200">The account is changed.</response>
        /// <response code="400">No account id.</response>
        /// <response code="401">No valid token, or the account is no longer active.</response>
        /// <response code="404">The account is not one of the signed-in person's accounts.</response>
        [HttpPost]
        [ActionName(ApiActionName.JobPortal.ChooseAccount)]
        [SwaggerOperation(Summary = JobPortalSwaggerOperationDocs.Authentication.ChooseAccountSummary, Description = JobPortalSwaggerOperationDocs.Authentication.ChooseAccountDescription)]
        public async Task<IActionResult> ChooseAccount([FromBody] ChooseAccountDTO input)
        {
            return ApiResultArgs(await service.ChooseAccountAsync(input), APIHttpType.HttpPost);
        }

        /// <summary>
        /// Signs a person in with the e-mail and the password of the parish site; anonymous because it is how a token is obtained.
        /// </summary>
        /// <remarks>
        /// Purpose: The password sign-in next to the CFR launch (phase JP0b). Request Flow: AuthenticationController.SignIn() -> AuthenticationService.SignInAsync().
        /// Validation Details: PasswordSignInDTOValidator (e-mail required, at most 255 characters, printable ASCII, valid; password required, at most 40 characters).
        /// </remarks>
        /// <param name="input">The e-mail and the password.</param>
        /// <returns>The token and the user's own account (a password session never reaches the other accounts of the e-mail).</returns>
        /// <response code="200">Signed in.</response>
        /// <response code="400">The e-mail or the password is missing or invalid.</response>
        /// <response code="401">The e-mail or password is incorrect, or the e-mail is locked for 15 minutes (one text for every refusal of a password).</response>
        /// <response code="429">Too many sign-in calls from this address (PublicRateLimit.CredentialsPolicy).</response>
        [AllowAnonymous]
        [EnableRateLimiting(PublicRateLimit.CredentialsPolicy)]
        [HttpPost]
        [ActionName(ApiActionName.JobPortal.SignIn)]
        [SwaggerOperation(Summary = JobPortalSwaggerOperationDocs.Authentication.SignInSummary, Description = JobPortalSwaggerOperationDocs.Authentication.SignInDescription)]
        public async Task<IActionResult> SignIn([FromBody] PasswordSignInDTO input)
        {
            return ApiResultArgs(await service.SignInAsync(input), APIHttpType.HttpPost);
        }

        /// <summary>
        /// Starts a password reset; anonymous, and the answer is the same for every e-mail.
        /// </summary>
        /// <remarks>
        /// Purpose: The Forgot Password page (phase JP0b). Request Flow: AuthenticationController.ForgotPassword() -> AuthenticationService.ForgotPasswordAsync().
        /// Validation Details: ForgotPasswordDTOValidator (e-mail required, at most 255 characters, printable ASCII, valid).
        /// </remarks>
        /// <param name="input">The e-mail.</param>
        /// <returns>The neutral answer.</returns>
        /// <response code="200">"If the e-mail belongs to an account with a password, a reset link has been sent."</response>
        /// <response code="400">The e-mail is missing or invalid.</response>
        /// <response code="429">Too many calls from this address (PublicRateLimit.CredentialsPolicy).</response>
        [AllowAnonymous]
        [EnableRateLimiting(PublicRateLimit.CredentialsPolicy)]
        [HttpPost]
        [ActionName(ApiActionName.JobPortal.ForgotPassword)]
        [SwaggerOperation(Summary = JobPortalSwaggerOperationDocs.Authentication.ForgotPasswordSummary, Description = JobPortalSwaggerOperationDocs.Authentication.ForgotPasswordDescription)]
        public async Task<IActionResult> ForgotPassword([FromBody] ForgotPasswordDTO input)
        {
            return ApiResultArgs(await service.ForgotPasswordAsync(input), APIHttpType.HttpPost);
        }

        /// <summary>
        /// Sets a new password with the token of the reset link; anonymous, the token is the proof.
        /// </summary>
        /// <remarks>
        /// Purpose: The Reset Password page (phase JP0b). Request Flow: AuthenticationController.ResetPassword() -> AuthenticationService.ResetPasswordAsync().
        /// Validation Details: ResetPasswordDTOValidator (token required, at most 256 characters; new password 8 to 40 characters with a lower-case letter, an
        /// upper-case letter, a digit and a special character).
        /// </remarks>
        /// <param name="input">The token and the new password.</param>
        /// <returns>The outcome.</returns>
        /// <response code="200">The password was reset.</response>
        /// <response code="400">The token or the new password is missing or invalid.</response>
        /// <response code="422">The reset link is invalid or has expired.</response>
        /// <response code="429">Too many calls from this address (PublicRateLimit.CredentialsPolicy).</response>
        [AllowAnonymous]
        [EnableRateLimiting(PublicRateLimit.CredentialsPolicy)]
        [HttpPost]
        [ActionName(ApiActionName.JobPortal.ResetPassword)]
        [SwaggerOperation(Summary = JobPortalSwaggerOperationDocs.Authentication.ResetPasswordSummary, Description = JobPortalSwaggerOperationDocs.Authentication.ResetPasswordDescription)]
        public async Task<IActionResult> ResetPassword([FromBody] ResetPasswordDTO input)
        {
            return ApiResultArgs(await service.ResetPasswordAsync(input), APIHttpType.HttpPost);
        }

        #endregion POST Methods
    }
}
