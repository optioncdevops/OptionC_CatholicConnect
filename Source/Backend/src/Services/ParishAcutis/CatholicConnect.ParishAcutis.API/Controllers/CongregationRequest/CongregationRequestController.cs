namespace CatholicConnect.ParishAcutis.API.Controllers.CongregationRequest
{
    /// <summary>
    /// API controller of the Acutis review of the dioceses' requests for a new congregation (menu feature "Congregation Requests", Religious Congregations decision RC2).
    /// Every action needs a signed-in user with the right on the feature: Read Only may read, Read/Write may also approve or reject.
    /// Service Responsibility:
    /// - ICongregationRequestService applies the business rules and returns ResultArgs; the reviewer is the signed-in user, never a value of the request.
    /// </summary>
    [Authorize]
    [FeatureAccess(ParishAcutisFeature.CongregationRequests)]
    [ApiExplorerSettings(GroupName = SwaggerModuleDoc.ParishAcutis)]
    [SwaggerTag(ParishAcutisSwaggerOperationDocs.CongregationRequest.ControllerDescription)]
    public class CongregationRequestController(ICongregationRequestService service): BaseController
    {
        #region GET Methods

        /// <summary>
        /// Returns one page of the requests of every diocese.
        /// </summary>
        /// <remarks>
        /// Purpose: The Congregation Requests list (pending first by default; status, type and diocese filters).
        /// Request Flow: Client API GET -> CongregationRequestController.GetRequests() -> ICongregationRequestService.GetRequestListAsync() -> Database.
        /// Validation Details: CongregationRequestQueryDTOValidator runs before the action; FeatureAccessFilter checks the right on the feature.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls ICongregationRequestService.GetRequestListAsync().
        /// Response Details: Standard ResultArgs holding a PagedResult of CongregationRequestListResult with status 200, or 400, 401, 403, 500.
        /// </remarks>
        /// <param name="query">Paging, search, sort and filter values.</param>
        /// <returns>The page and the total count.</returns>
        /// <response code="200">The page.</response>
        /// <response code="400">The query values are invalid.</response>
        /// <response code="403">No right on the feature.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpGet]
        [ActionName(ApiActionName.ParishAcutis.GetRequests)]
        [SwaggerOperation(Summary = ParishAcutisSwaggerOperationDocs.CongregationRequest.GetRequestsSummary, Description = ParishAcutisSwaggerOperationDocs.CongregationRequest.GetRequestsDescription)]
        public async Task<IActionResult> GetRequests([FromQuery] CongregationRequestQueryDTO query)
        {
            return ApiResultArgs(await service.GetRequestListAsync(query), APIHttpType.HttpGet);
        }

        /// <summary>
        /// Returns one request and the similar congregations of the master.
        /// </summary>
        /// <remarks>
        /// Purpose: Fill the review page.
        /// Request Flow: Client API GET -> CongregationRequestController.GetRequest() -> ICongregationRequestService.GetRequestByIdAsync() -> Database.
        /// Validation Details: FeatureAccessFilter checks the right on the feature.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls ICongregationRequestService.GetRequestByIdAsync().
        /// Response Details: Standard ResultArgs holding a CongregationRequestDetailResult with status 200, or 401, 403, 404, 500.
        /// </remarks>
        /// <param name="id">The request identifier.</param>
        /// <returns>The request and the similar congregations.</returns>
        /// <response code="200">The review data.</response>
        /// <response code="403">No right on the feature.</response>
        /// <response code="404">No such request.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpGet]
        [ActionName(ApiActionName.ParishAcutis.GetRequest)]
        [SwaggerOperation(Summary = ParishAcutisSwaggerOperationDocs.CongregationRequest.GetRequestSummary, Description = ParishAcutisSwaggerOperationDocs.CongregationRequest.GetRequestDescription)]
        public async Task<IActionResult> GetRequest([FromQuery] int id)
        {
            return ApiResultArgs(await service.GetRequestByIdAsync(id), APIHttpType.HttpGet);
        }

        #endregion GET Methods

        #region PUT Methods

        /// <summary>
        /// Approves a request as a new congregation or linked to an existing one.
        /// </summary>
        /// <remarks>
        /// Purpose: The Approve As New and Link To Existing buttons of the review page.
        /// Request Flow: Client API PUT -> CongregationRequestController.ApproveRequest() -> ICongregationRequestService.ApproveRequestAsync() -> Database.
        /// Validation Details: CongregationRequestApproveDTOValidator runs before the action; FeatureAccessFilter checks Read/Write on the feature.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls ICongregationRequestService.ApproveRequestAsync().
        /// Response Details: Standard ResultArgs holding the congregation and presence with status 200, or 400, 401, 403, 404, 409, 422, 500.
        /// </remarks>
        /// <param name="input">The request and the congregation it is linked to (null for a new one).</param>
        /// <returns>The outcome.</returns>
        /// <response code="200">Approved.</response>
        /// <response code="400">The values are invalid.</response>
        /// <response code="403">No Read/Write right on the feature.</response>
        /// <response code="404">No such request.</response>
        /// <response code="409">The request is no longer pending, or a congregation with the requested name exists.</response>
        /// <response code="422">The linked congregation is of the other type, missing or inactive.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpPut]
        [ActionName(ApiActionName.ParishAcutis.ApproveRequest)]
        [SwaggerOperation(Summary = ParishAcutisSwaggerOperationDocs.CongregationRequest.ApproveRequestSummary, Description = ParishAcutisSwaggerOperationDocs.CongregationRequest.ApproveRequestDescription)]
        public async Task<IActionResult> ApproveRequest([FromBody] CongregationRequestApproveDTO input)
        {
            return ApiResultArgs(await service.ApproveRequestAsync(input), APIHttpType.HttpPut);
        }

        /// <summary>
        /// Rejects a request with a note.
        /// </summary>
        /// <remarks>
        /// Purpose: The Reject button of the review page.
        /// Request Flow: Client API PUT -> CongregationRequestController.RejectRequest() -> ICongregationRequestService.RejectRequestAsync() -> Database.
        /// Validation Details: CongregationRequestRejectDTOValidator runs before the action (the note is required); FeatureAccessFilter checks Read/Write on the feature.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls ICongregationRequestService.RejectRequestAsync().
        /// Response Details: Standard ResultArgs with status 200, or 400, 401, 403, 404, 409, 422, 500.
        /// </remarks>
        /// <param name="input">The request and the note.</param>
        /// <returns>The outcome.</returns>
        /// <response code="200">Rejected.</response>
        /// <response code="400">The values are invalid or the note is missing.</response>
        /// <response code="403">No Read/Write right on the feature.</response>
        /// <response code="404">No such request.</response>
        /// <response code="409">The request is no longer pending.</response>
        /// <response code="422">The note is missing.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpPut]
        [ActionName(ApiActionName.ParishAcutis.RejectRequest)]
        [SwaggerOperation(Summary = ParishAcutisSwaggerOperationDocs.CongregationRequest.RejectRequestSummary, Description = ParishAcutisSwaggerOperationDocs.CongregationRequest.RejectRequestDescription)]
        public async Task<IActionResult> RejectRequest([FromBody] CongregationRequestRejectDTO input)
        {
            return ApiResultArgs(await service.RejectRequestAsync(input), APIHttpType.HttpPut);
        }

        #endregion PUT Methods
    }
}
