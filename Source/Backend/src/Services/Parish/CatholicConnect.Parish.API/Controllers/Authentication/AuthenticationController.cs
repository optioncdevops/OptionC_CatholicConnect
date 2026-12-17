namespace CatholicConnect.Parish.API.Controllers.Authentication
{
    /// <summary>
    /// API controller for the sign-in of parish users in the Parish microservice: access token, session, role switch and password change.
    /// Every action needs a valid token except SignIn and ConsumeLoginTransfer, which must be reachable before sign-in.
    /// Service Responsibility:
    /// - IAuthenticationService checks passwords and roles, issues tokens and returns ResultArgs.
    /// </summary>
    [Authorize]
    [ApiExplorerSettings(GroupName = SwaggerModuleDoc.Parish)]
    [SwaggerTag(ParishSwaggerOperationDocs.Authentication.ControllerDescription)]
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
        [ActionName(ApiActionName.Parish.GetSession)]
        [SwaggerOperation(Summary = ParishSwaggerOperationDocs.Authentication.GetSessionSummary, Description = ParishSwaggerOperationDocs.Authentication.GetSessionDescription)]
        public async Task<IActionResult> GetSession()
        {
            return ApiResultArgs(await service.GetSessionAsync(), APIHttpType.HttpGet);
        }

        #endregion GET Methods

        #region POST Methods

        /// <summary>
        /// Signs a parish user in. Anonymous on purpose: it is the action that issues the token.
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
        /// <response code="403">The account is disabled or locked, or belongs to a member under 18.</response>
        /// <response code="500">Internal server error occurred.</response>
        [AllowAnonymous]
        [HttpPost]
        [ActionName(ApiActionName.Parish.SignIn)]
        [SwaggerOperation(Summary = ParishSwaggerOperationDocs.Authentication.SignInSummary, Description = ParishSwaggerOperationDocs.Authentication.SignInDescription)]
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
        [ActionName(ApiActionName.Parish.SwitchRole)]
        [SwaggerOperation(Summary = ParishSwaggerOperationDocs.Authentication.SwitchRoleSummary, Description = ParishSwaggerOperationDocs.Authentication.SwitchRoleDescription)]
        public async Task<IActionResult> SwitchRole([FromBody] SwitchRoleDTO input)
        {
            return ApiResultArgs(await service.SwitchRoleAsync(input), APIHttpType.HttpPost);
        }

        /// <summary>
        /// Switches the signed-in user to another parish of the cluster the user's own parish belongs to.
        /// </summary>
        /// <remarks>
        /// Purpose: The parish switch of the Cluster Dashboard.
        /// Request Flow: Client API POST -> AuthenticationController.SwitchParish() -> IAuthenticationService.SwitchParishAsync() -> Database.
        /// Validation Details: SwitchParishDTOValidator runs before the action.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls IAuthenticationService.SwitchParishAsync().
        /// Response Details: Standard ResultArgs holding a SignInResult with status 200, or 400, 401, 403, 500.
        /// </remarks>
        /// <param name="input">The parish to switch to.</param>
        /// <returns>The new session and access token.</returns>
        /// <response code="200">Parish changed.</response>
        /// <response code="400">The body is invalid.</response>
        /// <response code="401">No valid token.</response>
        /// <response code="403">The parish is not a parish of the user's cluster, or the role has no Read/Write on the Cluster Dashboard.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpPost]
        [ActionName(ApiActionName.Parish.SwitchParish)]
        [SwaggerOperation(Summary = ParishSwaggerOperationDocs.Authentication.SwitchParishSummary, Description = ParishSwaggerOperationDocs.Authentication.SwitchParishDescription)]
        public async Task<IActionResult> SwitchParish([FromBody] SwitchParishDTO input)
        {
            return ApiResultArgs(await service.SwitchParishAsync(input), APIHttpType.HttpPost);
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
        [ActionName(ApiActionName.Parish.ChangePassword)]
        [SwaggerOperation(Summary = ParishSwaggerOperationDocs.Authentication.ChangePasswordSummary, Description = ParishSwaggerOperationDocs.Authentication.ChangePasswordDescription)]
        public async Task<IActionResult> ChangePassword([FromBody] ChangePasswordDTO input)
        {
            return ApiResultArgs(await service.ChangePasswordAsync(input), APIHttpType.HttpPost);
        }

        /// <summary>
        /// Signs in with the one-time transfer an Acutis administrator made. Anonymous on purpose: it is an action that issues the token.
        /// </summary>
        /// <remarks>
        /// Purpose: The auto-login page of the Parish portal, opened from the Acutis portal ("Sign In As").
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
        [ActionName(ApiActionName.Parish.ConsumeLoginTransfer)]
        [SwaggerOperation(Summary = ParishSwaggerOperationDocs.Authentication.ConsumeLoginTransferSummary, Description = ParishSwaggerOperationDocs.Authentication.ConsumeLoginTransferDescription)]
        public async Task<IActionResult> ConsumeLoginTransfer([FromBody] ConsumeLoginTransferDTO input)
        {
            return ApiResultArgs(await service.ConsumeLoginTransferAsync(input), APIHttpType.HttpPost);
        }

        /// <summary>
        /// Signs a parish-app user in from the CFR app hub. Anonymous on purpose: it is an action that issues the token.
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
        /// <response code="200">Signed in, or the address of the Diocese app to open instead.</response>
        /// <response code="400">The body is invalid.</response>
        /// <response code="401">CFR refused the launch code.</response>
        /// <response code="403">The launch is not for a parish, CFR does not know the parish, or the account is disabled or locked, or belongs to a member under 18.</response>
        /// <response code="404">No Parish account has the e-mail address CFR proved for that parish.</response>
        /// <response code="500">Internal server error occurred.</response>
        [AllowAnonymous]
        [HttpPost]
        [ActionName(ApiActionName.Parish.AuthenticateLaunch)]
        [SwaggerOperation(Summary = ParishSwaggerOperationDocs.Authentication.AuthenticateLaunchSummary, Description = ParishSwaggerOperationDocs.Authentication.AuthenticateLaunchDescription)]
        public async Task<IActionResult> AuthenticateLaunch([FromBody] CfrLaunchDTO input, [FromServices] ICfrLaunchService launchService)
        {
            ArgumentNullException.ThrowIfNull(launchService);
            return ApiResultArgs(await launchService.AuthenticateLaunchAsync(input), APIHttpType.HttpPost);
        }

        #endregion POST Methods
    }
}
