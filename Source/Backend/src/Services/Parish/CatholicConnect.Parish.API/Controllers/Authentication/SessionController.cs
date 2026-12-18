namespace CatholicConnect.Parish.API.Controllers.Authentication
{
    /// <summary>
    /// API controller for ending a session in the Parish microservice: Sign Out puts the token of the request on the deny list, so a copy of it is refused afterwards.
    /// It needs a valid token and no feature right: every signed-in user may sign out.
    /// Service Responsibility:
    /// - ISignOutService stores the token id until the token would have expired and returns ResultArgs.
    /// </summary>
    [Authorize]
    [ApiExplorerSettings(GroupName = SwaggerModuleDoc.Parish)]
    [SwaggerTag(ParishSwaggerOperationDocs.Session.ControllerDescription)]
    public class SessionController(ISignOutService service): BaseController
    {
        #region POST Methods

        /// <summary>
        /// Ends the session of the token of the request.
        /// </summary>
        /// <remarks>
        /// Purpose: The Sign Out of the Parish portal.
        /// Request Flow: Client API POST -> SessionController.EndSession() -> ISignOutService.SignOutAsync() -> Database.
        /// Validation Details: None; the request needs a valid token.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls ISignOutService.SignOutAsync().
        /// Response Details: Standard ResultArgs with status 200, 401 or 500.
        /// </remarks>
        /// <returns>The outcome.</returns>
        /// <response code="200">Signed out; the token is refused from now on.</response>
        /// <response code="401">No valid token.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpPost]
        [ActionName(ApiActionName.Parish.SignOut)]
        [SwaggerOperation(Summary = ParishSwaggerOperationDocs.Session.SignOutSummary, Description = ParishSwaggerOperationDocs.Session.SignOutDescription)]
        public async Task<IActionResult> EndSession()
        {
            return ApiResultArgs(await service.SignOutAsync(), APIHttpType.HttpPost);
        }

        #endregion POST Methods
    }
}
