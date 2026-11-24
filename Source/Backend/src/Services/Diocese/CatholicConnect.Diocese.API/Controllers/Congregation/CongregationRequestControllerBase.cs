namespace CatholicConnect.Diocese.API.Controllers.Congregation
{
    /// <summary>
    /// The shared actions of the Religious Men and Religious Women Congregations request controllers of the Diocese microservice (decision RC11). Each derived
    /// controller fixes the type and carries its own menu feature (71 or 72).
    /// Service Responsibility:
    /// - ICongregationRequestService (DPCommon) applies the business rules and returns ResultArgs; the diocese and the user are the token's, the type the controller's.
    /// </summary>
    /// <param name="service">The congregation request service.</param>
    /// <param name="type">The type of the derived controller.</param>
    public abstract class CongregationRequestControllerBase(ICongregationRequestService service, CongregationType type): BaseController
    {
        #region GET Methods

        /// <summary>
        /// Returns one page of the signed-in user's diocese's requests of the type.
        /// </summary>
        /// <remarks>
        /// Purpose: The My Requests tab (server-side paging, search, sort and status filter).
        /// Request Flow: Client API GET -> {Men|Women}CongregationRequestController.GetRequests() -> ICongregationRequestService.GetListAsync() -> Database.
        /// Validation Details: CongregationRequestQueryDTOValidator runs before the action; FeatureAccessFilter checks the right on the menu entry of the type.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls ICongregationRequestService.GetListAsync() with the type.
        /// Response Details: Standard ResultArgs holding a PagedResult of CongregationRequestListResult with status 200, or 400, 401, 403, 500.
        /// </remarks>
        /// <param name="query">The paging, search, sort and status values.</param>
        /// <returns>The page and the total count.</returns>
        /// <response code="200">The page.</response>
        /// <response code="400">The query values are invalid.</response>
        /// <response code="403">No right on the menu entry.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpGet]
        [ActionName(ApiActionName.Diocese.GetRequests)]
        [SwaggerOperation(Summary = DioceseSwaggerOperationDocs.CongregationRequest.GetRequestsSummary, Description = DioceseSwaggerOperationDocs.CongregationRequest.GetRequestsDescription)]
        public async Task<IActionResult> GetRequests([FromQuery] CongregationRequestQueryDTO query)
        {
            return ApiResultArgs(await service.GetListAsync(type, query), APIHttpType.HttpGet);
        }

        #endregion GET Methods

        #region POST Methods

        /// <summary>
        /// Sends a request for a new congregation of the type.
        /// </summary>
        /// <remarks>
        /// Purpose: The Send button of the Request New Congregation dialog.
        /// Request Flow: Client API POST -> {Men|Women}CongregationRequestController.SaveRequest() -> ICongregationRequestService.AddAsync() -> Database.
        /// Validation Details: CongregationRequestDTOValidator runs before the action; FeatureAccessFilter checks the Read/Write right on the menu entry of the type.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls ICongregationRequestService.AddAsync() with the type.
        /// Response Details: Standard ResultArgs holding the new identifier with status 201, or 400, 401, 403, 409, 500.
        /// </remarks>
        /// <param name="input">The request.</param>
        /// <returns>The new identifier.</returns>
        /// <response code="201">Sent.</response>
        /// <response code="400">A value is invalid (including Clerical Or Lay missing for men or given for women).</response>
        /// <response code="403">No right to change the menu entry.</response>
        /// <response code="409">A request of the same name is pending, or the congregation is already present.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpPost]
        [ActionName(ApiActionName.Diocese.SaveRequest)]
        [SwaggerOperation(Summary = DioceseSwaggerOperationDocs.CongregationRequest.SaveRequestSummary, Description = DioceseSwaggerOperationDocs.CongregationRequest.SaveRequestDescription)]
        public async Task<IActionResult> SaveRequest([FromBody] CongregationRequestDTO input)
        {
            return ApiResultArgs(await service.AddAsync(type, input), APIHttpType.HttpPost);
        }

        #endregion POST Methods

        #region PUT Methods

        /// <summary>
        /// Withdraws a pending request of the signed-in user's diocese and the type.
        /// </summary>
        /// <remarks>
        /// Purpose: The Withdraw action of the My Requests tab.
        /// Request Flow: Client API PUT -> {Men|Women}CongregationRequestController.WithdrawRequest() -> ICongregationRequestService.WithdrawAsync() -> Database.
        /// Validation Details: CongregationRequestIdDTOValidator runs before the action; FeatureAccessFilter checks the Read/Write right on the menu entry of the type.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls ICongregationRequestService.WithdrawAsync() with the type.
        /// Response Details: Standard ResultArgs with status 200, or 400, 401, 403, 404, 409, 500.
        /// </remarks>
        /// <param name="input">The request identifier.</param>
        /// <returns>The outcome.</returns>
        /// <response code="200">Withdrawn.</response>
        /// <response code="400">The identifier is missing.</response>
        /// <response code="403">No right to change the menu entry.</response>
        /// <response code="404">No such request of the type in the diocese.</response>
        /// <response code="409">The request is no longer pending.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpPut]
        [ActionName(ApiActionName.Diocese.WithdrawRequest)]
        [SwaggerOperation(Summary = DioceseSwaggerOperationDocs.CongregationRequest.WithdrawRequestSummary, Description = DioceseSwaggerOperationDocs.CongregationRequest.WithdrawRequestDescription)]
        public async Task<IActionResult> WithdrawRequest([FromBody] CongregationRequestIdDTO input)
        {
            return ApiResultArgs(await service.WithdrawAsync(type, input), APIHttpType.HttpPut);
        }

        #endregion PUT Methods
    }
}
