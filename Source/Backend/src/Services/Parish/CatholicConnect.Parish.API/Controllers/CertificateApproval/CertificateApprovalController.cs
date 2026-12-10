namespace CatholicConnect.Parish.API.Controllers.CertificateApproval
{
    /// <summary>
    /// API controller of the Certificate Approvals page of the Parish microservice (menu feature 305, script 853, phase 16 step C): the certificates the
    /// signed-in user's parish issues (G10), approve, reject, reissue (F10) and the history. Every action needs a signed-in user with the right on the feature;
    /// a Member (role 10) is refused by the service on every change, and only an Admin or Pastor of the issuing parish may reissue.
    /// Service Responsibility:
    /// - ICertificateRequestService applies the business rules and returns ResultArgs; the parish, the user and the role are the signed-in user's, never values of
    ///   the request.
    /// </summary>
    [Authorize]
    [FeatureAccess(ParishFeature.CertificateApprovals)]
    [ApiExplorerSettings(GroupName = SwaggerModuleDoc.Parish)]
    [SwaggerTag(ParishSwaggerOperationDocs.CertificateApproval.ControllerDescription)]
    public class CertificateApprovalController(ICertificateRequestService service): BaseController
    {
        #region GET Methods

        /// <summary>
        /// Returns one page of the certificates the parish issues.
        /// </summary>
        /// <remarks>
        /// Purpose: Fill the grid of the Certificate Approvals page.
        /// Request Flow: Client API GET -> CertificateApprovalController.GetCertificateApprovals() -> ICertificateRequestService.GetParishItemsAsync() -> Database.
        /// Validation Details: CertificateRequestQueryDTOValidator runs before the action; FeatureAccessFilter checks the right on the feature.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls ICertificateRequestService.GetParishItemsAsync().
        /// Response Details: Standard ResultArgs holding a PagedResult of CertificateItemResult with status 200, or 400, 401, 403, 500.
        /// </remarks>
        /// <param name="query">The paging, search, sort and status filter.</param>
        /// <returns>The page.</returns>
        /// <response code="200">The page.</response>
        /// <response code="400">The query is invalid.</response>
        /// <response code="403">No right on the feature.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpGet]
        [ActionName(ApiActionName.Parish.GetCertificateApprovals)]
        [SwaggerOperation(Summary = ParishSwaggerOperationDocs.CertificateApproval.GetCertificateApprovalsSummary, Description = ParishSwaggerOperationDocs.CertificateApproval.GetCertificateApprovalsDescription)]
        public async Task<IActionResult> GetCertificateApprovals([FromQuery] CertificateRequestQueryDTO query)
        {
            return ApiResultArgs(await service.GetParishItemsAsync(query), APIHttpType.HttpGet);
        }

        /// <summary>
        /// Returns the history of a certificate the parish issues.
        /// </summary>
        /// <remarks>
        /// Purpose: Fill the History dialog of the Certificate Approvals page.
        /// Request Flow: Client API GET -> CertificateApprovalController.GetCertificateApprovalHistory() -> ICertificateRequestService.GetHistoryAsync() -> Database.
        /// Validation Details: FeatureAccessFilter checks the right on the feature.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls ICertificateRequestService.GetHistoryAsync().
        /// Response Details: Standard ResultArgs holding a list of CertificateHistoryResult with status 200, or 401, 403, 404, 500.
        /// </remarks>
        /// <param name="itemId">The certificate.</param>
        /// <returns>The actions.</returns>
        /// <response code="200">The actions.</response>
        /// <response code="403">No right on the feature.</response>
        /// <response code="404">No such certificate of the parish.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpGet]
        [ActionName(ApiActionName.Parish.GetCertificateApprovalHistory)]
        [SwaggerOperation(Summary = ParishSwaggerOperationDocs.CertificateApproval.GetCertificateApprovalHistorySummary, Description = ParishSwaggerOperationDocs.CertificateApproval.GetCertificateApprovalHistoryDescription)]
        public async Task<IActionResult> GetCertificateApprovalHistory([FromQuery] int itemId)
        {
            return ApiResultArgs(await service.GetHistoryAsync(itemId), APIHttpType.HttpGet);
        }

        #endregion GET Methods

        #region PUT Methods

        /// <summary>
        /// Approves a pending certificate the parish issues.
        /// </summary>
        /// <remarks>
        /// Purpose: The Approve action of the Certificate Approvals page.
        /// Request Flow: Client API PUT -> CertificateApprovalController.ApproveCertificateRequestItem() -> ICertificateRequestService.ApproveItemAsync() -> Database.
        /// Validation Details: CertificateItemDecisionDTOValidator runs before the action; FeatureAccessFilter checks Read/Write on the feature.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls ICertificateRequestService.ApproveItemAsync().
        /// Response Details: Standard ResultArgs holding status 200, or 400, 401, 403, 404, 409, 500.
        /// </remarks>
        /// <param name="input">The certificate and the optional note.</param>
        /// <returns>The outcome.</returns>
        /// <response code="200">Approved.</response>
        /// <response code="400">The input is invalid.</response>
        /// <response code="403">No Read/Write right on the feature, or a Member.</response>
        /// <response code="404">No such certificate of the parish.</response>
        /// <response code="409">The certificate is no longer pending.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpPut]
        [ActionName(ApiActionName.Parish.ApproveCertificateRequestItem)]
        [SwaggerOperation(Summary = ParishSwaggerOperationDocs.CertificateApproval.ApproveCertificateRequestItemSummary, Description = ParishSwaggerOperationDocs.CertificateApproval.ApproveCertificateRequestItemDescription)]
        public async Task<IActionResult> ApproveCertificateRequestItem([FromBody] CertificateItemDecisionDTO input)
        {
            return ApiResultArgs(await service.ApproveItemAsync(input), APIHttpType.HttpPut);
        }

        /// <summary>
        /// Rejects a pending certificate the parish issues.
        /// </summary>
        /// <remarks>
        /// Purpose: The Reject action of the Certificate Approvals page.
        /// Request Flow: Client API PUT -> CertificateApprovalController.RejectCertificateRequestItem() -> ICertificateRequestService.RejectItemAsync() -> Database.
        /// Validation Details: CertificateItemReasonDTOValidator runs before the action; FeatureAccessFilter checks Read/Write on the feature.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls ICertificateRequestService.RejectItemAsync().
        /// Response Details: Standard ResultArgs holding status 200, or 400, 401, 403, 404, 409, 500.
        /// </remarks>
        /// <param name="input">The certificate and the reason.</param>
        /// <returns>The outcome.</returns>
        /// <response code="200">Rejected.</response>
        /// <response code="400">The input is invalid (the reason is required).</response>
        /// <response code="403">No Read/Write right on the feature, or a Member.</response>
        /// <response code="404">No such certificate of the parish.</response>
        /// <response code="409">The certificate is no longer pending.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpPut]
        [ActionName(ApiActionName.Parish.RejectCertificateRequestItem)]
        [SwaggerOperation(Summary = ParishSwaggerOperationDocs.CertificateApproval.RejectCertificateRequestItemSummary, Description = ParishSwaggerOperationDocs.CertificateApproval.RejectCertificateRequestItemDescription)]
        public async Task<IActionResult> RejectCertificateRequestItem([FromBody] CertificateItemReasonDTO input)
        {
            return ApiResultArgs(await service.RejectItemAsync(input), APIHttpType.HttpPut);
        }

        /// <summary>
        /// Returns a pending certificate the parish issues for correction.
        /// </summary>
        /// <remarks>
        /// Purpose: The Return action of the Certificate Approvals page.
        /// Request Flow: Client API PUT -> CertificateApprovalController.ReturnCertificateRequestItem() -> ICertificateRequestService.ReturnItemAsync() -> Database.
        /// Validation Details: CertificateItemReasonDTOValidator runs before the action; FeatureAccessFilter checks Read/Write on the feature.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls ICertificateRequestService.ReturnItemAsync().
        /// Response Details: Standard ResultArgs holding status 200, or 400, 401, 403, 404, 409, 500.
        /// </remarks>
        /// <param name="input">The certificate and the reason.</param>
        /// <returns>The outcome.</returns>
        /// <response code="200">Returned for correction.</response>
        /// <response code="400">The input is invalid (the reason is required).</response>
        /// <response code="403">No Read/Write right on the feature, or a Member.</response>
        /// <response code="404">No such certificate of the parish.</response>
        /// <response code="409">The certificate is no longer pending.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpPut]
        [ActionName(ApiActionName.Parish.ReturnCertificateRequestItem)]
        [SwaggerOperation(Summary = ParishSwaggerOperationDocs.CertificateApproval.ReturnCertificateRequestItemSummary, Description = ParishSwaggerOperationDocs.CertificateApproval.ReturnCertificateRequestItemDescription)]
        public async Task<IActionResult> ReturnCertificateRequestItem([FromBody] CertificateItemReasonDTO input)
        {
            return ApiResultArgs(await service.ReturnItemAsync(input), APIHttpType.HttpPut);
        }

        /// <summary>
        /// Reissues a viewed certificate the parish issues.
        /// </summary>
        /// <remarks>
        /// Purpose: The Reissue action of the Certificate Approvals page (F10).
        /// Request Flow: Client API PUT -> CertificateApprovalController.ReissueCertificateRequestItem() -> ICertificateRequestService.ReissueItemAsync() -> Database.
        /// Validation Details: CertificateItemReasonDTOValidator runs before the action; FeatureAccessFilter checks Read/Write on the feature.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls ICertificateRequestService.ReissueItemAsync().
        /// Response Details: Standard ResultArgs holding status 200, or 400, 401, 403, 404, 409, 500.
        /// </remarks>
        /// <param name="input">The certificate and the reason.</param>
        /// <returns>The outcome.</returns>
        /// <response code="200">Reissued.</response>
        /// <response code="400">The input is invalid (the reason is required).</response>
        /// <response code="403">No Read/Write right on the feature, a Member, or not an Admin or Pastor.</response>
        /// <response code="404">No such certificate of the parish.</response>
        /// <response code="409">The certificate was not viewed.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpPut]
        [ActionName(ApiActionName.Parish.ReissueCertificateRequestItem)]
        [SwaggerOperation(Summary = ParishSwaggerOperationDocs.CertificateApproval.ReissueCertificateRequestItemSummary, Description = ParishSwaggerOperationDocs.CertificateApproval.ReissueCertificateRequestItemDescription)]
        public async Task<IActionResult> ReissueCertificateRequestItem([FromBody] CertificateItemReasonDTO input)
        {
            return ApiResultArgs(await service.ReissueItemAsync(input), APIHttpType.HttpPut);
        }

        #endregion PUT Methods
    }
}
