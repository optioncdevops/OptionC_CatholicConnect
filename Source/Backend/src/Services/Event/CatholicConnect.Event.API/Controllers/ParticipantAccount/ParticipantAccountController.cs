namespace CatholicConnect.Event.API.Controllers.ParticipantAccount
{
    /// <summary>
    /// API controller of the participant accounts of the public portal in the Event microservice. Every action needs a participant token (the Participant scheme,
    /// decision P5-1; a staff token is refused) except SignUp and SignIn, which must be reachable before a participant has a token.
    /// Service Responsibility:
    /// - IParticipantAccountService checks passwords and codes, issues participant tokens and returns ResultArgs.
    /// </summary>
    [Authorize(AuthenticationSchemes = ParticipantAuthentication.Scheme)]
    [ApiExplorerSettings(GroupName = SwaggerModuleDoc.Event)]
    [SwaggerTag(EventSwaggerOperationDocs.ParticipantAccount.ControllerDescription)]
    public class ParticipantAccountController(IParticipantAccountService service): BaseController
    {
        #region GET Methods

        /// <summary>
        /// Makes a new image captcha (identifier and image) for the sign-up form. Anonymous on purpose: the sign-up form is shown before a participant has a token.
        /// </summary>
        /// <remarks>
        /// Purpose: The sign-up form of the portal.
        /// Request Flow: Client API GET -> ParticipantAccountController.GetCaptcha() -> IParticipantAccountService.GetCaptchaAsync().
        /// Validation Details: None.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls IParticipantAccountService.GetCaptchaAsync().
        /// Response Details: Standard ResultArgs holding a CaptchaChallengeResult with status 200, or 429, 500.
        /// </remarks>
        /// <returns>The captcha.</returns>
        /// <response code="200">The captcha identifier and image.</response>
        /// <response code="429">Too many requests from this address.</response>
        /// <response code="500">Internal server error occurred.</response>
        [AllowAnonymous]
        [EnableRateLimiting(PublicRateLimit.CredentialsPolicy)]
        [HttpGet]
        [ActionName(ApiActionName.Event.GetCaptcha)]
        [SwaggerOperation(Summary = EventSwaggerOperationDocs.ParticipantAccount.GetCaptchaSummary, Description = EventSwaggerOperationDocs.ParticipantAccount.GetCaptchaDescription)]
        public async Task<IActionResult> GetCaptcha()
        {
            return ApiResultArgs(await service.GetCaptchaAsync(), APIHttpType.HttpGet);
        }

        /// <summary>
        /// Returns the profile of the signed-in participant.
        /// </summary>
        /// <remarks>
        /// Purpose: The header of the portal and the checkout pre-fill.
        /// Request Flow: Client API GET -> ParticipantAccountController.GetProfile() -> IParticipantAccountService.GetProfileAsync() -> Database.
        /// Validation Details: The Participant scheme validates the token.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls IParticipantAccountService.GetProfileAsync().
        /// Response Details: Standard ResultArgs holding a ParticipantProfileResult with status 200, or 401, 500.
        /// </remarks>
        /// <returns>The profile.</returns>
        /// <response code="200">The profile.</response>
        /// <response code="401">No valid participant token.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpGet]
        [ActionName(ApiActionName.Event.GetProfile)]
        [SwaggerOperation(Summary = EventSwaggerOperationDocs.ParticipantAccount.GetProfileSummary, Description = EventSwaggerOperationDocs.ParticipantAccount.GetProfileDescription)]
        public async Task<IActionResult> GetProfile()
        {
            return ApiResultArgs(await service.GetProfileAsync(), APIHttpType.HttpGet);
        }

        #endregion GET Methods

        #region POST Methods

        /// <summary>
        /// Creates a participant account. Anonymous on purpose: the account needs no token to be created. The answer is the same for a new e-mail address and for one that already has an account (security review M3); the participant signs in next.
        /// </summary>
        /// <remarks>
        /// Purpose: The sign-up form.
        /// Request Flow: Client API POST -> ParticipantAccountController.SignUp() -> IParticipantAccountService.SignUpAsync() -> Database.
        /// Validation Details: ParticipantSignUpDTOValidator runs before the action.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls IParticipantAccountService.SignUpAsync().
        /// Response Details: Standard ResultArgs with status 201 and no data, or 400, 500.
        /// </remarks>
        /// <param name="input">The sign-up form.</param>
        /// <returns>The neutral outcome.</returns>
        /// <response code="201">Registration received; sign in next.</response>
        /// <response code="400">The body is invalid.</response>
        /// <response code="409">The e-mail address already has an account.</response>
        /// <response code="422">The captcha check failed.</response>
        /// <response code="429">Too many sign-ups from this address in the last minute (RateLimit:SignUpPermitLimit, 5 by default).</response>
        /// <response code="500">Internal server error occurred.</response>
        [AllowAnonymous]
        [EnableRateLimiting(PublicRateLimit.SignUpPolicy)]
        [HttpPost]
        [ActionName(ApiActionName.Event.SignUp)]
        [SwaggerOperation(Summary = EventSwaggerOperationDocs.ParticipantAccount.SignUpSummary, Description = EventSwaggerOperationDocs.ParticipantAccount.SignUpDescription)]
        public async Task<IActionResult> SignUp([FromBody] ParticipantSignUpDTO input)
        {
            return ApiResultArgs(await service.SignUpAsync(input), APIHttpType.HttpPost);
        }

        /// <summary>
        /// Signs a participant in. Anonymous on purpose: it is the action that issues the token.
        /// </summary>
        /// <remarks>
        /// Purpose: The sign-in form.
        /// Request Flow: Client API POST -> ParticipantAccountController.SignIn() -> IParticipantAccountService.SignInAsync() -> Database.
        /// Validation Details: SignInDTOValidator runs before the action.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls IParticipantAccountService.SignInAsync().
        /// Response Details: Standard ResultArgs holding a ParticipantSignInResult with status 200, or 400, 401, 403, 500.
        /// </remarks>
        /// <param name="input">The e-mail and the password.</param>
        /// <returns>The participant token and the participant.</returns>
        /// <response code="200">Signed in.</response>
        /// <response code="400">The body is invalid.</response>
        /// <response code="401">Invalid e-mail or password.</response>
        /// <response code="403">The account is disabled.</response>
        /// <response code="500">Internal server error occurred.</response>
        [AllowAnonymous]
        [EnableRateLimiting(PublicRateLimit.CredentialsPolicy)]
        [HttpPost]
        [ActionName(ApiActionName.Event.SignIn)]
        [SwaggerOperation(Summary = EventSwaggerOperationDocs.ParticipantAccount.SignInSummary, Description = EventSwaggerOperationDocs.ParticipantAccount.SignInDescription)]
        public async Task<IActionResult> SignIn([FromBody] SignInDTO input)
        {
            return ApiResultArgs(await service.SignInAsync(input), APIHttpType.HttpPost);
        }

        /// <summary>
        /// Changes the password of the signed-in participant.
        /// </summary>
        /// <remarks>
        /// Purpose: The participant Change Password page.
        /// Request Flow: Client API POST -> ParticipantAccountController.ChangePassword() -> IParticipantAccountService.ChangePasswordAsync() -> Database.
        /// Validation Details: ChangePasswordDTOValidator runs before the action; the Participant scheme validates the token.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls IParticipantAccountService.ChangePasswordAsync().
        /// Response Details: Standard ResultArgs with status 200, or 400, 401, 422, 500.
        /// </remarks>
        /// <param name="input">The current and the new password.</param>
        /// <returns>The outcome.</returns>
        /// <response code="200">Password changed.</response>
        /// <response code="400">The body is invalid.</response>
        /// <response code="401">No valid participant token.</response>
        /// <response code="422">The current password is incorrect.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpPost]
        [ActionName(ApiActionName.Event.ChangePassword)]
        [SwaggerOperation(Summary = EventSwaggerOperationDocs.ParticipantAccount.ChangePasswordSummary, Description = EventSwaggerOperationDocs.ParticipantAccount.ChangePasswordDescription)]
        public async Task<IActionResult> ChangePassword([FromBody] ChangePasswordDTO input)
        {
            return ApiResultArgs(await service.ChangePasswordAsync(input), APIHttpType.HttpPost);
        }

        /// <summary>
        /// Mails a new e-mail verification code to the signed-in participant.
        /// </summary>
        /// <remarks>
        /// Purpose: Send Verification Code.
        /// Request Flow: Client API POST -> ParticipantAccountController.SendVerificationCode() -> IParticipantAccountService.SendVerificationCodeAsync() -> Database and mail.
        /// Validation Details: The Participant scheme validates the token.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls IParticipantAccountService.SendVerificationCodeAsync().
        /// Response Details: Standard ResultArgs with status 200, or 401, 409, 500.
        /// </remarks>
        /// <returns>The outcome.</returns>
        /// <response code="200">The code was made (the message says whether it was mailed).</response>
        /// <response code="401">No valid participant token.</response>
        /// <response code="409">The e-mail address is already verified.</response>
        /// <response code="500">Internal server error occurred.</response>
        [EnableRateLimiting(PublicRateLimit.CredentialsPolicy)]
        [HttpPost]
        [ActionName(ApiActionName.Event.SendVerificationCode)]
        [SwaggerOperation(Summary = EventSwaggerOperationDocs.ParticipantAccount.SendVerificationCodeSummary, Description = EventSwaggerOperationDocs.ParticipantAccount.SendVerificationCodeDescription)]
        public async Task<IActionResult> SendVerificationCode()
        {
            return ApiResultArgs(await service.SendVerificationCodeAsync(), APIHttpType.HttpPost);
        }

        /// <summary>
        /// Verifies the e-mail address of the signed-in participant with a code.
        /// </summary>
        /// <remarks>
        /// Purpose: Verify E-mail.
        /// Request Flow: Client API POST -> ParticipantAccountController.VerifyEmail() -> IParticipantAccountService.VerifyEmailAsync() -> Database.
        /// Validation Details: VerifyEmailDTOValidator runs before the action; the Participant scheme validates the token.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls IParticipantAccountService.VerifyEmailAsync().
        /// Response Details: Standard ResultArgs with status 200, or 400, 401, 422, 500.
        /// </remarks>
        /// <param name="input">The code.</param>
        /// <returns>The outcome.</returns>
        /// <response code="200">Verified.</response>
        /// <response code="400">The body is invalid.</response>
        /// <response code="401">No valid participant token.</response>
        /// <response code="422">The code is wrong, expired or tried too often.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpPost]
        [ActionName(ApiActionName.Event.VerifyEmail)]
        [SwaggerOperation(Summary = EventSwaggerOperationDocs.ParticipantAccount.VerifyEmailSummary, Description = EventSwaggerOperationDocs.ParticipantAccount.VerifyEmailDescription)]
        public async Task<IActionResult> VerifyEmail([FromBody] VerifyEmailDTO input)
        {
            return ApiResultArgs(await service.VerifyEmailAsync(input), APIHttpType.HttpPost);
        }

        #endregion POST Methods
    }
}
