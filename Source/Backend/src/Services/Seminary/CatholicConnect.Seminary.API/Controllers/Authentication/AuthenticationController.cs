namespace CatholicConnect.Seminary.API.Controllers.Authentication
{
    /// <summary>
    /// API controller of the sign-in of the Seminary Portal (module 1): the Seminary Portal token, the choice of a seminary and the session. Every action needs a Seminary Portal
    /// token (the audience of this service: tokens of the other portals are refused) except SignIn, which must be reachable before sign-in. These actions carry no FeatureAccess
    /// attribute on purpose: they are used before a seminary is entered, and the service re-reads the account and the membership itself.
    /// Service Responsibility:
    /// - IAuthenticationService checks passwords in SQL Server, issues the tokens and returns ResultArgs.
    /// </summary>
    [Authorize]
    [ApiExplorerSettings(GroupName = SwaggerModuleDoc.Seminary)]
    [SwaggerTag(SeminarySwaggerOperationDocs.Authentication.ControllerDescription)]
    public class AuthenticationController(IAuthenticationService service): BaseController
    {
        #region GET Methods

        /// <summary>
        /// Returns the session of the signed-in person: the user in the entered seminary, the menu and the seminaries the person may enter.
        /// </summary>
        /// <remarks>
        /// Purpose: Let the app refresh its user and menu after a reload.
        /// Request Flow: Client API GET -> AuthenticationController.GetSession() -> IAuthenticationService.GetSessionAsync() -> Database.
        /// Validation Details: None.
        /// Business Logic: None at the controller level; delegates to the service layer (which re-reads the account and the membership).
        /// Service Interaction: Calls IAuthenticationService.GetSessionAsync().
        /// Response Details: Standard ResultArgs holding a SessionResult with status 200, or 401, 500.
        /// </remarks>
        /// <returns>The session.</returns>
        /// <response code="200">The session.</response>
        /// <response code="401">No valid Seminary Portal token, the account is no longer active, or the membership changed.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpGet]
        [ActionName(ApiActionName.Seminary.GetSession)]
        [SwaggerOperation(Summary = SeminarySwaggerOperationDocs.Authentication.GetSessionSummary, Description = SeminarySwaggerOperationDocs.Authentication.GetSessionDescription)]
        public async Task<IActionResult> GetSession()
        {
            return ApiResultArgs(await service.GetSessionAsync(), APIHttpType.HttpGet);
        }

        /// <summary>
        /// Lists the seminaries the signed-in person may enter.
        /// </summary>
        /// <remarks>
        /// Purpose: The Choose Seminary page and the seminary switcher.
        /// Request Flow: Client API GET -> AuthenticationController.GetMySeminaries() -> IAuthenticationService.GetMySeminariesAsync() -> Database.
        /// Validation Details: None.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls IAuthenticationService.GetMySeminariesAsync().
        /// Response Details: Standard ResultArgs holding the seminaries with status 200, or 401, 500.
        /// </remarks>
        /// <returns>The seminaries.</returns>
        /// <response code="200">The seminaries.</response>
        /// <response code="401">No valid Seminary Portal token, or the account is no longer active.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpGet]
        [ActionName(ApiActionName.Seminary.GetMySeminaries)]
        [SwaggerOperation(Summary = SeminarySwaggerOperationDocs.Authentication.GetMySeminariesSummary, Description = SeminarySwaggerOperationDocs.Authentication.GetMySeminariesDescription)]
        public async Task<IActionResult> GetMySeminaries()
        {
            return ApiResultArgs(await service.GetMySeminariesAsync(), APIHttpType.HttpGet);
        }

        #endregion GET Methods

        #region POST Methods

        /// <summary>
        /// Signs a person in to the Seminary Portal. Anonymous on purpose: it is the action that issues the token.
        /// </summary>
        /// <remarks>
        /// Purpose: The sign-in page.
        /// Request Flow: Client API POST -> AuthenticationController.SignIn() -> IAuthenticationService.SignInAsync() -> Database.
        /// Validation Details: SignInDTOValidator runs before the action.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls IAuthenticationService.SignInAsync().
        /// Response Details: Standard ResultArgs holding a SignInResult with status 200, or 400, 401, 403, 500.
        /// </remarks>
        /// <param name="input">The e-mail and password.</param>
        /// <returns>The token and the session.</returns>
        /// <response code="200">Signed in; NeedsChoice tells whether a seminary must be chosen.</response>
        /// <response code="400">The form is invalid.</response>
        /// <response code="401">The e-mail or the password is wrong.</response>
        /// <response code="403">The account is disabled, locked or linked to no seminary.</response>
        /// <response code="500">Internal server error occurred.</response>
        [AllowAnonymous]
        [HttpPost]
        [ActionName(ApiActionName.Seminary.SignIn)]
        [SwaggerOperation(Summary = SeminarySwaggerOperationDocs.Authentication.SignInSummary, Description = SeminarySwaggerOperationDocs.Authentication.SignInDescription)]
        public async Task<IActionResult> SignIn([FromBody] SignInDTO input)
        {
            return ApiResultArgs(await service.SignInAsync(input), APIHttpType.HttpPost);
        }

        /// <summary>
        /// Enters or switches to one of the signed-in person's seminaries.
        /// </summary>
        /// <remarks>
        /// Purpose: The Choose Seminary page and the seminary switcher.
        /// Request Flow: Client API POST -> AuthenticationController.ChooseSeminary() -> IAuthenticationService.ChooseSeminaryAsync() -> Database.
        /// Validation Details: ChooseSeminaryDTOValidator runs before the action.
        /// Business Logic: None at the controller level; delegates to the service layer (which checks the membership in the database).
        /// Service Interaction: Calls IAuthenticationService.ChooseSeminaryAsync().
        /// Response Details: Standard ResultArgs holding a SignInResult with status 200, or 400, 401, 403, 500.
        /// </remarks>
        /// <param name="input">The seminary to enter.</param>
        /// <returns>The new token and the session in that seminary.</returns>
        /// <response code="200">The seminary was entered.</response>
        /// <response code="400">No seminary was named.</response>
        /// <response code="401">No valid Seminary Portal token, or the account is no longer active.</response>
        /// <response code="403">The person is not linked to the seminary.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpPost]
        [ActionName(ApiActionName.Seminary.ChooseSeminary)]
        [SwaggerOperation(Summary = SeminarySwaggerOperationDocs.Authentication.ChooseSeminarySummary, Description = SeminarySwaggerOperationDocs.Authentication.ChooseSeminaryDescription)]
        public async Task<IActionResult> ChooseSeminary([FromBody] ChooseSeminaryDTO input)
        {
            return ApiResultArgs(await service.ChooseSeminaryAsync(input), APIHttpType.HttpPost);
        }

        #endregion POST Methods
    }
}
