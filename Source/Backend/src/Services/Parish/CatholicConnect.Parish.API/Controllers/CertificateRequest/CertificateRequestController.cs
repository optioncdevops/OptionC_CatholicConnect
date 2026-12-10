namespace CatholicConnect.Parish.API.Controllers.CertificateRequest
{
    /// <summary>
    /// API controller of the member's Certificate Requests page of the Parish microservice (menu feature 304 "Certificate Requests" under My Family, script 853,
    /// phase 16 step C): the entries a member may ask a certificate for, the member's requests, a new request, cancel, the history and the single-use view ticket
    /// (F9). Every action needs a signed-in user with the right on the feature (role 10 Member has Read/Write by default); the procedure only ever shows and
    /// changes the caller's own requests.
    /// Service Responsibility:
    /// - ICertificateRequestService applies the business rules and returns ResultArgs; the parish, the user and the role are the signed-in user's, never values of
    ///   the request.
    /// </summary>
    [Authorize]
    [FeatureAccess(ParishFeature.CertificateRequests)]
    [ApiExplorerSettings(GroupName = SwaggerModuleDoc.Parish)]
    [SwaggerTag(ParishSwaggerOperationDocs.CertificateRequest.ControllerDescription)]
    public class CertificateRequestController(ICertificateRequestService service): BaseController
    {
        #region GET Methods

        /// <summary>
        /// Returns the register entries the signed-in member may ask a certificate for.
        /// </summary>
        /// <remarks>
        /// Purpose: Fill the certificates table of the New Request form.
        /// Request Flow: Client API GET -> CertificateRequestController.GetCertificateEntries() -> ICertificateRequestService.GetEntriesAsync() -> Database.
        /// Validation Details: FeatureAccessFilter checks the right on the feature.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls ICertificateRequestService.GetEntriesAsync().
        /// Response Details: Standard ResultArgs holding a list of CertificateEntryResult with status 200, or 401, 403, 500.
        /// </remarks>
        /// <returns>The eligible entries.</returns>
        /// <response code="200">The eligible entries.</response>
        /// <response code="403">No right on the feature.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpGet]
        [ActionName(ApiActionName.Parish.GetCertificateEntries)]
        [SwaggerOperation(Summary = ParishSwaggerOperationDocs.CertificateRequest.GetCertificateEntriesSummary, Description = ParishSwaggerOperationDocs.CertificateRequest.GetCertificateEntriesDescription)]
        public async Task<IActionResult> GetCertificateEntries()
        {
            return ApiResultArgs(await service.GetEntriesAsync(), APIHttpType.HttpGet);
        }

        /// <summary>
        /// Returns one page of the certificates of the signed-in user's requests.
        /// </summary>
        /// <remarks>
        /// Purpose: Fill the grid of the member's Certificate Requests page.
        /// Request Flow: Client API GET -> CertificateRequestController.GetMyCertificateRequests() -> ICertificateRequestService.GetMyItemsAsync() -> Database.
        /// Validation Details: CertificateRequestQueryDTOValidator runs before the action; FeatureAccessFilter checks the right on the feature.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls ICertificateRequestService.GetMyItemsAsync().
        /// Response Details: Standard ResultArgs holding a PagedResult of CertificateItemResult with status 200, or 400, 401, 403, 500.
        /// </remarks>
        /// <param name="query">The paging, search, sort and status filter.</param>
        /// <returns>The page.</returns>
        /// <response code="200">The page.</response>
        /// <response code="400">The query is invalid.</response>
        /// <response code="403">No right on the feature.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpGet]
        [ActionName(ApiActionName.Parish.GetMyCertificateRequests)]
        [SwaggerOperation(Summary = ParishSwaggerOperationDocs.CertificateRequest.GetMyCertificateRequestsSummary, Description = ParishSwaggerOperationDocs.CertificateRequest.GetMyCertificateRequestsDescription)]
        public async Task<IActionResult> GetMyCertificateRequests([FromQuery] CertificateRequestQueryDTO query)
        {
            return ApiResultArgs(await service.GetMyItemsAsync(query), APIHttpType.HttpGet);
        }

        /// <summary>
        /// Returns the history of a certificate of the signed-in user's request.
        /// </summary>
        /// <remarks>
        /// Purpose: Fill the History dialog of the member's page.
        /// Request Flow: Client API GET -> CertificateRequestController.GetMyCertificateRequestHistory() -> ICertificateRequestService.GetHistoryAsync() -> Database.
        /// Validation Details: FeatureAccessFilter checks the right on the feature.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls ICertificateRequestService.GetHistoryAsync().
        /// Response Details: Standard ResultArgs holding a list of CertificateHistoryResult with status 200, or 401, 403, 404, 500.
        /// </remarks>
        /// <param name="itemId">The certificate.</param>
        /// <returns>The actions.</returns>
        /// <response code="200">The actions.</response>
        /// <response code="403">No right on the feature.</response>
        /// <response code="404">No such certificate of the caller's requests.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpGet]
        [ActionName(ApiActionName.Parish.GetMyCertificateRequestHistory)]
        [SwaggerOperation(Summary = ParishSwaggerOperationDocs.CertificateRequest.GetMyCertificateRequestHistorySummary, Description = ParishSwaggerOperationDocs.CertificateRequest.GetMyCertificateRequestHistoryDescription)]
        public async Task<IActionResult> GetMyCertificateRequestHistory([FromQuery] int itemId)
        {
            return ApiResultArgs(await service.GetHistoryAsync(itemId), APIHttpType.HttpGet);
        }

        #endregion GET Methods

        #region POST Methods

        /// <summary>
        /// Adds a certificate request of the signed-in member.
        /// </summary>
        /// <remarks>
        /// Purpose: The Submit button of the New Request form.
        /// Request Flow: Client API POST -> CertificateRequestController.SaveCertificateRequest() -> ICertificateRequestService.AddRequestAsync() -> Database.
        /// Validation Details: CertificateRequestDTOValidator runs before the action; FeatureAccessFilter checks Read/Write on the feature.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls ICertificateRequestService.AddRequestAsync().
        /// Response Details: Standard ResultArgs holding the new request identifier with status 201, or 400, 401, 403, 409, 422, 500.
        /// </remarks>
        /// <param name="input">The purpose, the remarks and the certificates.</param>
        /// <returns>The outcome.</returns>
        /// <response code="201">Saved.</response>
        /// <response code="400">The form is invalid.</response>
        /// <response code="403">No Read/Write right on the feature.</response>
        /// <response code="409">A selected entry already has an open request.</response>
        /// <response code="422">A selected entry is not available to the caller.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpPost]
        [ActionName(ApiActionName.Parish.SaveCertificateRequest)]
        [SwaggerOperation(Summary = ParishSwaggerOperationDocs.CertificateRequest.SaveCertificateRequestSummary, Description = ParishSwaggerOperationDocs.CertificateRequest.SaveCertificateRequestDescription)]
        public async Task<IActionResult> SaveCertificateRequest([FromBody] CertificateRequestDTO input)
        {
            return ApiResultArgs(await service.AddRequestAsync(input), APIHttpType.HttpPost);
        }

        /// <summary>
        /// Issues a single-use view ticket for an approved certificate of the signed-in user's request.
        /// </summary>
        /// <remarks>
        /// Purpose: The View Certificate action of the member's page (F9): the page opens the Report viewer with the ticket.
        /// Request Flow: Client API POST -> CertificateRequestController.IssueCertificateTicket() -> ICertificateRequestService.IssueTicketAsync() -> Database.
        /// Validation Details: CertificateItemDTOValidator runs before the action; FeatureAccessFilter checks Read/Write on the feature.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls ICertificateRequestService.IssueTicketAsync().
        /// Response Details: Standard ResultArgs holding a CertificateTicketResult with status 200, or 400, 401, 403, 404, 422, 500.
        /// </remarks>
        /// <param name="input">The certificate.</param>
        /// <returns>The ticket.</returns>
        /// <response code="200">The ticket, the kind and the layout code.</response>
        /// <response code="400">The certificate is invalid.</response>
        /// <response code="403">No Read/Write right on the feature.</response>
        /// <response code="404">No such certificate of the caller's requests.</response>
        /// <response code="422">The certificate is not approved or was already downloaded.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpPost]
        [ActionName(ApiActionName.Parish.IssueCertificateTicket)]
        [SwaggerOperation(Summary = ParishSwaggerOperationDocs.CertificateRequest.IssueCertificateTicketSummary, Description = ParishSwaggerOperationDocs.CertificateRequest.IssueCertificateTicketDescription)]
        public async Task<IActionResult> IssueCertificateTicket([FromBody] CertificateItemDTO input)
        {
            return ApiResultArgs(await service.IssueTicketAsync(input), APIHttpType.HttpPost);
        }

        #endregion POST Methods

        #region PUT Methods

        /// <summary>
        /// Cancels a pending certificate of the signed-in user's request.
        /// </summary>
        /// <remarks>
        /// Purpose: The Cancel action of the member's page.
        /// Request Flow: Client API PUT -> CertificateRequestController.CancelCertificateRequestItem() -> ICertificateRequestService.CancelItemAsync() -> Database.
        /// Validation Details: CertificateItemDTOValidator runs before the action; FeatureAccessFilter checks Read/Write on the feature.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls ICertificateRequestService.CancelItemAsync().
        /// Response Details: Standard ResultArgs holding status 200, or 400, 401, 403, 404, 409, 500.
        /// </remarks>
        /// <param name="input">The certificate.</param>
        /// <returns>The outcome.</returns>
        /// <response code="200">Cancelled.</response>
        /// <response code="400">The certificate is invalid.</response>
        /// <response code="403">No Read/Write right on the feature.</response>
        /// <response code="404">No such certificate of the caller's requests.</response>
        /// <response code="409">The certificate is no longer pending.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpPut]
        [ActionName(ApiActionName.Parish.CancelCertificateRequestItem)]
        [SwaggerOperation(Summary = ParishSwaggerOperationDocs.CertificateRequest.CancelCertificateRequestItemSummary, Description = ParishSwaggerOperationDocs.CertificateRequest.CancelCertificateRequestItemDescription)]
        public async Task<IActionResult> CancelCertificateRequestItem([FromBody] CertificateItemDTO input)
        {
            return ApiResultArgs(await service.CancelItemAsync(input), APIHttpType.HttpPut);
        }

        /// <summary>
        /// Resubmits a certificate of the signed-in user's request that was returned for correction.
        /// </summary>
        /// <remarks>
        /// Purpose: The Correct And Resubmit action of the member's page.
        /// Request Flow: Client API PUT -> CertificateRequestController.ResubmitCertificateRequestItem() -> ICertificateRequestService.ResubmitItemAsync() -> Database.
        /// Validation Details: CertificateResubmitDTOValidator runs before the action; FeatureAccessFilter checks Read/Write on the feature.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls ICertificateRequestService.ResubmitItemAsync().
        /// Response Details: Standard ResultArgs holding status 200, or 400, 401, 403, 404, 409, 500.
        /// </remarks>
        /// <param name="input">The certificate, the corrected purpose and remarks.</param>
        /// <returns>The outcome.</returns>
        /// <response code="200">Resubmitted.</response>
        /// <response code="400">The input is invalid (the purpose is required).</response>
        /// <response code="403">No Read/Write right on the feature.</response>
        /// <response code="404">No such certificate of the caller's requests.</response>
        /// <response code="409">The certificate is not returned for correction.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpPut]
        [ActionName(ApiActionName.Parish.ResubmitCertificateRequestItem)]
        [SwaggerOperation(Summary = ParishSwaggerOperationDocs.CertificateRequest.ResubmitCertificateRequestItemSummary, Description = ParishSwaggerOperationDocs.CertificateRequest.ResubmitCertificateRequestItemDescription)]
        public async Task<IActionResult> ResubmitCertificateRequestItem([FromBody] CertificateResubmitDTO input)
        {
            return ApiResultArgs(await service.ResubmitItemAsync(input), APIHttpType.HttpPut);
        }

        #endregion PUT Methods
    }
}
