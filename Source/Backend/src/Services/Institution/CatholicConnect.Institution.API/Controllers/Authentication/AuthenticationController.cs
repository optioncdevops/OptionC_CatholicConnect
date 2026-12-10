namespace CatholicConnect.Institution.API.Controllers.Authentication
{
    /// <summary>
    /// API controller of the sign-in of the Institution portal (Institutions phase IN2): the Institution token, Choose Your Institution, the CFR launch, the session, the password
    /// change and the forgot / set password flow. Every action needs an Institution token (the audience of this service: a staff or congregation token is refused) except SignIn,
    /// AuthenticateLaunch, ForgotPassword and SetPassword, which must be reachable before sign-in (anonymous on purpose, rate limited per client address).
    /// Service Responsibility:
    /// - IAuthenticationService checks passwords in SQL Server, chooses the institution, issues the tokens, mails the links and returns ResultArgs; ICfrLaunchService runs the
    ///   CFR launch.
    /// </summary>
    [Authorize]
    [ApiExplorerSettings(GroupName = SwaggerModuleDoc.Institution)]
    [SwaggerTag(InstitutionSwaggerOperationDocs.Authentication.ControllerDescription)]
    public class AuthenticationController(IAuthenticationService service): BaseController
    {
        #region GET Methods

        /// <summary>
        /// Returns the session of the signed-in account in the institution of its token: the user, its role and its menu.
        /// </summary>
        /// <remarks>
        /// Purpose: Let the app refresh its user and menu after a reload.
        /// Request Flow: Client API GET -> AuthenticationController.GetSession() -> IAuthenticationService.GetSessionAsync() -> Database.
        /// Validation Details: None.
        /// Business Logic: None at the controller level; delegates to the service layer (which re-reads the account in its institution).
        /// Service Interaction: Calls IAuthenticationService.GetSessionAsync().
        /// Response Details: Standard ResultArgs holding a SessionResult with status 200, or 401, 500.
        /// </remarks>
        /// <returns>The session.</returns>
        /// <response code="200">The session.</response>
        /// <response code="401">No valid Institution token, a choice token, the access was switched off, or the role changed.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpGet]
        [ActionName(ApiActionName.Institution.GetSession)]
        [SwaggerOperation(Summary = InstitutionSwaggerOperationDocs.Authentication.GetSessionSummary, Description = InstitutionSwaggerOperationDocs.Authentication.GetSessionDescription)]
        public async Task<IActionResult> GetSession()
        {
            return ApiResultArgs(await service.GetSessionAsync(), APIHttpType.HttpGet);
        }

        /// <summary>
        /// Returns the institutions the signed-in account may open (Choose Your Institution).
        /// </summary>
        /// <remarks>
        /// Purpose: The Choose Your Institution page (IN19); works with the choice token and a full token.
        /// Request Flow: Client API GET -> AuthenticationController.GetInstitutions() -> IAuthenticationService.GetInstitutionsAsync() -> Database.
        /// Validation Details: None.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls IAuthenticationService.GetInstitutionsAsync().
        /// Response Details: Standard ResultArgs holding the institutions with status 200, or 401, 500.
        /// </remarks>
        /// <returns>The institutions.</returns>
        /// <response code="200">The institutions.</response>
        /// <response code="401">No valid Institution token, or the account is no longer active.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpGet]
        [ActionName(ApiActionName.Institution.GetInstitutions)]
        [SwaggerOperation(Summary = InstitutionSwaggerOperationDocs.Authentication.GetInstitutionsSummary, Description = InstitutionSwaggerOperationDocs.Authentication.GetInstitutionsDescription)]
        public async Task<IActionResult> GetInstitutions()
        {
            return ApiResultArgs(await service.GetInstitutionsAsync(), APIHttpType.HttpGet);
        }

        #endregion GET Methods

        #region POST Methods

        /// <summary>
        /// Signs an account in with e-mail and password. Anonymous on purpose: it is the action that issues the token.
        /// </summary>
        /// <remarks>
        /// Purpose: The Sign In page of the portal.
        /// Request Flow: Client API POST -> AuthenticationController.SignIn() -> IAuthenticationService.SignInAsync() -> Database.
        /// Validation Details: SignInDTOValidator runs before the action.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls IAuthenticationService.SignInAsync().
        /// Response Details: Standard ResultArgs holding a SignInResult with status 200, or 400, 401, 403, 429, 500.
        /// </remarks>
        /// <param name="input">The e-mail and password.</param>
        /// <returns>The token, the session or the Choose Your Institution list.</returns>
        /// <response code="200">Signed in, or the choice token and the list (requiresInstitutionChoice).</response>
        /// <response code="400">The body is invalid.</response>
        /// <response code="401">Invalid e-mail or password.</response>
        /// <response code="403">The account is disabled or locked, or has no active institution.</response>
        /// <response code="429">Too many calls from this address.</response>
        /// <response code="500">Internal server error occurred.</response>
        [AllowAnonymous]
        [HttpPost]
        [EnableRateLimiting(InstitutionRateLimit.CredentialsPolicy)]
        [ActionName(ApiActionName.Institution.SignIn)]
        [SwaggerOperation(Summary = InstitutionSwaggerOperationDocs.Authentication.SignInSummary, Description = InstitutionSwaggerOperationDocs.Authentication.SignInDescription)]
        public async Task<IActionResult> SignIn([FromBody] SignInDTO input)
        {
            return ApiResultArgs(await service.SignInAsync(input), APIHttpType.HttpPost);
        }

        /// <summary>
        /// Signs an account in from the CFR app hub. Anonymous on purpose: it is the action that issues the token.
        /// </summary>
        /// <remarks>
        /// Purpose: The CFR launch page of the institution app (/sso/authorization).
        /// Request Flow: Client API POST -> AuthenticationController.AuthenticateLaunch() -> ICfrLaunchService.AuthenticateLaunchAsync() -> CFR and Database.
        /// Validation Details: CfrLaunchDTOValidator runs before the action.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls ICfrLaunchService.AuthenticateLaunchAsync() (the CFR launch has its own service).
        /// Response Details: Standard ResultArgs holding a LaunchSignInResult with status 200, or 400, 401, 403, 404, 429, 500.
        /// </remarks>
        /// <param name="input">The one-time launch code, the entity-type hint and the institution of the launch.</param>
        /// <param name="launchService">The CFR launch service (resolved by the container for this action).</param>
        /// <returns>The token, the session and the CFR App Switcher values.</returns>
        /// <response code="200">Signed in, or the choice token and the list.</response>
        /// <response code="400">The body is invalid.</response>
        /// <response code="401">CFR refused the launch code.</response>
        /// <response code="403">The account is disabled or locked, or has no access to the institution of the launch.</response>
        /// <response code="404">No Institution portal account has the e-mail CFR proved.</response>
        /// <response code="429">Too many calls from this address.</response>
        /// <response code="500">Internal server error occurred (also when the CFR client is not configured).</response>
        [AllowAnonymous]
        [HttpPost]
        [EnableRateLimiting(InstitutionRateLimit.CredentialsPolicy)]
        [ActionName(ApiActionName.Institution.AuthenticateLaunch)]
        [SwaggerOperation(Summary = InstitutionSwaggerOperationDocs.Authentication.AuthenticateLaunchSummary, Description = InstitutionSwaggerOperationDocs.Authentication.AuthenticateLaunchDescription)]
        public async Task<IActionResult> AuthenticateLaunch([FromBody] CfrLaunchDTO input, [FromServices] ICfrLaunchService launchService)
        {
            ArgumentNullException.ThrowIfNull(launchService);
            return ApiResultArgs(await launchService.AuthenticateLaunchAsync(input), APIHttpType.HttpPost);
        }

        /// <summary>
        /// Issues the token of the institution the signed-in account chose.
        /// </summary>
        /// <remarks>
        /// Purpose: The Choose Your Institution page (IN19).
        /// Request Flow: Client API POST -> AuthenticationController.SelectInstitution() -> IAuthenticationService.SelectInstitutionAsync() -> Database.
        /// Validation Details: SelectInstitutionDTOValidator runs before the action.
        /// Business Logic: None at the controller level; the service refuses an institution the account holds no active access to.
        /// Service Interaction: Calls IAuthenticationService.SelectInstitutionAsync().
        /// Response Details: Standard ResultArgs holding a SignInResult with status 200, or 400, 401, 403, 500.
        /// </remarks>
        /// <param name="input">The chosen institution.</param>
        /// <returns>The token and the session of that institution.</returns>
        /// <response code="200">Signed in to the institution.</response>
        /// <response code="400">The body is invalid.</response>
        /// <response code="401">No valid Institution token.</response>
        /// <response code="403">The account has no access to that institution, or is disabled or locked.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpPost]
        [ActionName(ApiActionName.Institution.SelectInstitution)]
        [SwaggerOperation(Summary = InstitutionSwaggerOperationDocs.Authentication.SelectInstitutionSummary, Description = InstitutionSwaggerOperationDocs.Authentication.SelectInstitutionDescription)]
        public async Task<IActionResult> SelectInstitution([FromBody] SelectInstitutionDTO input)
        {
            return ApiResultArgs(await service.SelectInstitutionAsync(input), APIHttpType.HttpPost);
        }

        /// <summary>
        /// Starts the forgot-password flow for an e-mail. Anonymous on purpose: the user cannot sign in.
        /// </summary>
        /// <remarks>
        /// Purpose: The Forgot Password page of the portal.
        /// Request Flow: Client API POST -> AuthenticationController.ForgotPassword() -> IAuthenticationService.ForgotPasswordAsync() -> Database.
        /// Validation Details: ForgotPasswordDTOValidator runs before the action.
        /// Business Logic: None at the controller level; the service answers the same neutral message whether or not the e-mail belongs to an account.
        /// Service Interaction: Calls IAuthenticationService.ForgotPasswordAsync().
        /// Response Details: Standard ResultArgs with status 200 and the neutral message, or 400, 429, 500. The token is never part of the answer.
        /// </remarks>
        /// <param name="input">The e-mail address.</param>
        /// <returns>The neutral answer.</returns>
        /// <response code="200">The neutral answer.</response>
        /// <response code="400">The body is invalid.</response>
        /// <response code="429">Too many calls from this address.</response>
        /// <response code="500">Internal server error occurred.</response>
        [AllowAnonymous]
        [HttpPost]
        [EnableRateLimiting(InstitutionRateLimit.CredentialsPolicy)]
        [ActionName(ApiActionName.Institution.ForgotPassword)]
        [SwaggerOperation(Summary = InstitutionSwaggerOperationDocs.Authentication.ForgotPasswordSummary, Description = InstitutionSwaggerOperationDocs.Authentication.ForgotPasswordDescription)]
        public async Task<IActionResult> ForgotPassword([FromBody] ForgotPasswordDTO input)
        {
            return ApiResultArgs(await service.ForgotPasswordAsync(input), APIHttpType.HttpPost);
        }

        /// <summary>
        /// Sets a password with an invitation or forgot-password token. Anonymous on purpose: the user cannot sign in yet.
        /// </summary>
        /// <remarks>
        /// Purpose: The Set Password page (/set-password?token=...).
        /// Request Flow: Client API POST -> AuthenticationController.SetPassword() -> IAuthenticationService.SetPasswordAsync() -> Database.
        /// Validation Details: SetPasswordDTOValidator runs before the action (the same password rules as ChangePassword).
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls IAuthenticationService.SetPasswordAsync().
        /// Response Details: Standard ResultArgs with status 200, or 400, 422, 429, 500.
        /// </remarks>
        /// <param name="input">The token of the link and the new password.</param>
        /// <returns>The outcome.</returns>
        /// <response code="200">The password was set.</response>
        /// <response code="400">The body is invalid or the password breaks the password rules.</response>
        /// <response code="422">The link is invalid or has expired.</response>
        /// <response code="429">Too many calls from this address.</response>
        /// <response code="500">Internal server error occurred.</response>
        [AllowAnonymous]
        [HttpPost]
        [EnableRateLimiting(InstitutionRateLimit.CredentialsPolicy)]
        [ActionName(ApiActionName.Institution.SetPassword)]
        [SwaggerOperation(Summary = InstitutionSwaggerOperationDocs.Authentication.SetPasswordSummary, Description = InstitutionSwaggerOperationDocs.Authentication.SetPasswordDescription)]
        public async Task<IActionResult> SetPassword([FromBody] SetPasswordDTO input)
        {
            return ApiResultArgs(await service.SetPasswordAsync(input), APIHttpType.HttpPost);
        }

        /// <summary>
        /// Changes the signed-in account's password.
        /// </summary>
        /// <remarks>
        /// Purpose: The Change Password page (IN20).
        /// Request Flow: Client API POST -> AuthenticationController.ChangePassword() -> IAuthenticationService.ChangePasswordAsync() -> Database.
        /// Validation Details: ChangePasswordDTOValidator runs before the action; FeatureAccessFilter checks the Change Password right first.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls IAuthenticationService.ChangePasswordAsync().
        /// Response Details: Standard ResultArgs with status 200, or 400, 401, 403, 422, 500.
        /// </remarks>
        /// <param name="input">The current and the new password.</param>
        /// <returns>The outcome.</returns>
        /// <response code="200">Password changed.</response>
        /// <response code="400">The body is invalid.</response>
        /// <response code="401">No valid Institution token.</response>
        /// <response code="403">No right on Change Password.</response>
        /// <response code="422">The current password is incorrect.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpPost]
        [FeatureAccess(InstitutionFeature.ChangePassword)]
        [ActionName(ApiActionName.Institution.ChangePassword)]
        [SwaggerOperation(Summary = InstitutionSwaggerOperationDocs.Authentication.ChangePasswordSummary, Description = InstitutionSwaggerOperationDocs.Authentication.ChangePasswordDescription)]
        public async Task<IActionResult> ChangePassword([FromBody] ChangePasswordDTO input)
        {
            return ApiResultArgs(await service.ChangePasswordAsync(input), APIHttpType.HttpPost);
        }

        #endregion POST Methods
    }
}
