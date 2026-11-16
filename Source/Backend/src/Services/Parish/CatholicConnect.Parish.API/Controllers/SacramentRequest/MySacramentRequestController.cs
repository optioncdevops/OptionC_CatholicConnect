namespace CatholicConnect.Parish.API.Controllers.SacramentRequest
{
    /// <summary>
    /// API controller for the signed-in user's own register requests of the Parish microservice (the My Requests page, decision P60): the decision, the note and, for
    /// an approved request, the corrected entry. Every action needs a signed-in user and reads that user's requests of the parish only; like the notifications there
    /// is no menu feature and no right to check (a parishioner who asked has no right on New Registrations).
    /// Service Responsibility:
    /// - ISacramentRequestService applies the business rules and returns ResultArgs; the requester is the signed-in user, never a value of the request.
    /// </summary>
    [Authorize]
    [ApiExplorerSettings(GroupName = SwaggerModuleDoc.Parish)]
    [SwaggerTag(ParishSwaggerOperationDocs.MySacramentRequest.ControllerDescription)]
    public class MySacramentRequestController(ISacramentRequestService service): BaseController
    {
        #region GET Methods

        /// <summary>
        /// Returns one page of the signed-in user's own register requests.
        /// </summary>
        /// <remarks>
        /// Purpose: The My Requests page (server-side paging, search and filters).
        /// Request Flow: Client API GET -> MySacramentRequestController.GetMySacramentRequests() -> ISacramentRequestService.GetMyRequestsAsync() -> Database.
        /// Validation Details: SacramentRequestQueryDTOValidator runs before the action; the token must carry a user.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls ISacramentRequestService.GetMyRequestsAsync().
        /// Response Details: Standard ResultArgs holding a PagedResult of MySacramentRequestResult with status 200, or 400, 401, 500.
        /// </remarks>
        /// <param name="query">The paging, the search and the filters.</param>
        /// <returns>The page and the total count.</returns>
        /// <response code="200">The page.</response>
        /// <response code="400">The query values are invalid.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpGet]
        [ActionName(ApiActionName.Parish.GetMySacramentRequests)]
        [SwaggerOperation(Summary = ParishSwaggerOperationDocs.MySacramentRequest.GetMySacramentRequestsSummary, Description = ParishSwaggerOperationDocs.MySacramentRequest.GetMySacramentRequestsDescription)]
        public async Task<IActionResult> GetMySacramentRequests([FromQuery] SacramentRequestQueryDTO query)
        {
            return ApiResultArgs(await service.GetMyRequestsAsync(query), APIHttpType.HttpGet);
        }

        #endregion GET Methods
    }
}
