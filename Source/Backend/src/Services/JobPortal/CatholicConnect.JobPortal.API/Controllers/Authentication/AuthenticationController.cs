namespace CatholicConnect.JobPortal.API.Controllers.Authentication
{
    /// <summary>
    /// The Job Portal sign-in (phase JP0; JP11 on CFRSaaSApps): CFR launch, the signed-in account and the account switch. Every action needs a Job Portal token
    /// except AuthenticateLaunch (how a token is obtained). There is no password sign-in (JP11).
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
        /// Issues a token for another account of the signed-in person.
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

        #endregion POST Methods
    }
}
