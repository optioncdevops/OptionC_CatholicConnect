namespace CatholicConnect.Parish.API.Controllers.SacramentRequest
{
    /// <summary>
    /// API controller for the register requests of the Parish microservice: a user asks for a correction of a register entry (the right on that register, Read Only
    /// being enough; certificates are asked through Certificate Requests since phase 16 step C), and the parish staff with the right on Certificate Approvals list,
    /// approve and reject the requests (the Correction Requests tab of Certificate Approvals since script 901; New Registrations until then).
    /// Service Responsibility:
    /// - ISacramentRequestService applies the business rules and returns ResultArgs; the parish, the requester and the decider are the token's, never values of the
    ///   request (the legacy saved the request with the user id and the parish id sent from the browser).
    /// </summary>
    [Authorize]
    [FeatureAccess(ParishFeature.CertificateApprovals)]
    [ApiExplorerSettings(GroupName = SwaggerModuleDoc.Parish)]
    [SwaggerTag(ParishSwaggerOperationDocs.SacramentRequest.ControllerDescription)]
    public class SacramentRequestController(ISacramentRequestService service): BaseController
    {
        #region GET Methods

        /// <summary>
        /// Returns one page of the register requests of the parish.
        /// </summary>
        /// <remarks>
        /// Purpose: The Correction Requests tab of Certificate Approvals (server-side paging, search and filters; corrections only, script 901).
        /// Request Flow: Client API GET -> SacramentRequestController.GetSacramentRequests() -> ISacramentRequestService.GetRequestsAsync() -> Database.
        /// Validation Details: SacramentRequestQueryDTOValidator runs before the action; FeatureAccessFilter checks the right on Certificate Approvals.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls ISacramentRequestService.GetRequestsAsync().
        /// Response Details: Standard ResultArgs holding a PagedResult of SacramentRequestResult with status 200, or 400, 401, 403, 500.
        /// </remarks>
        /// <param name="query">The paging, the search and the filters.</param>
        /// <returns>The page and the total count.</returns>
        /// <response code="200">The page.</response>
        /// <response code="400">The query values are invalid.</response>
        /// <response code="403">No right on Certificate Approvals.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpGet]
        [ActionName(ApiActionName.Parish.GetSacramentRequests)]
        [SwaggerOperation(Summary = ParishSwaggerOperationDocs.SacramentRequest.GetSacramentRequestsSummary, Description = ParishSwaggerOperationDocs.SacramentRequest.GetSacramentRequestsDescription)]
        public async Task<IActionResult> GetSacramentRequests([FromQuery] SacramentRequestQueryDTO query)
        {
            return ApiResultArgs(await service.GetRequestsAsync(query), APIHttpType.HttpGet);
        }

        #endregion GET Methods

        #region POST Methods

        /// <summary>
        /// Asks for a correction of a baptism entry.
        /// </summary>
        /// <remarks>
        /// Purpose: The Request action of the Baptism list.
        /// Request Flow: Client API POST -> SacramentRequestController.RequestBaptismEntry() -> ISacramentRequestService.AddRequestAsync() -> Database.
        /// Validation Details: SacramentRequestDTOValidator runs before the action; FeatureAccessFilter checks the right on Baptism (Read Only is enough).
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls ISacramentRequestService.AddRequestAsync() with SacramentRequestKind.Baptism.
        /// Response Details: Standard ResultArgs holding the new identifier with status 201, or 400, 401, 403, 404, 409, 500.
        /// </remarks>
        /// <param name="input">The entry, what is asked and the reason.</param>
        /// <returns>The outcome and the new identifier.</returns>
        /// <response code="201">The request was sent.</response>
        /// <response code="400">The body is invalid.</response>
        /// <response code="403">No right on Baptism.</response>
        /// <response code="404">No such entry for the caller.</response>
        /// <response code="409">A request for the entry is already open.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpPost]
        [FeatureAccess(ParishFeature.Baptism, ReadIsEnough = true)]
        [ActionName(ApiActionName.Parish.RequestBaptismEntry)]
        [SwaggerOperation(Summary = ParishSwaggerOperationDocs.SacramentRequest.RequestBaptismEntrySummary, Description = ParishSwaggerOperationDocs.SacramentRequest.RequestBaptismEntryDescription)]
        public async Task<IActionResult> RequestBaptismEntry([FromBody] SacramentRequestDTO input)
        {
            return ApiResultArgs(await service.AddRequestAsync(SacramentRequestKind.Baptism, input), APIHttpType.HttpPost);
        }

        /// <summary>
        /// Asks for a correction of a holy eucharist entry.
        /// </summary>
        /// <remarks>
        /// Purpose: The Request action of the Holy Eucharist list.
        /// Request Flow: Client API POST -> SacramentRequestController.RequestEucharistEntry() -> ISacramentRequestService.AddRequestAsync() -> Database.
        /// Validation Details: SacramentRequestDTOValidator runs before the action; FeatureAccessFilter checks the right on Holy Eucharist (Read Only is enough).
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls ISacramentRequestService.AddRequestAsync() with SacramentRequestKind.Eucharist.
        /// Response Details: Standard ResultArgs holding the new identifier with status 201, or 400, 401, 403, 404, 409, 500.
        /// </remarks>
        /// <param name="input">The entry, what is asked and the reason.</param>
        /// <returns>The outcome and the new identifier.</returns>
        /// <response code="201">The request was sent.</response>
        /// <response code="400">The body is invalid.</response>
        /// <response code="403">No right on Holy Eucharist.</response>
        /// <response code="404">No such entry for the caller.</response>
        /// <response code="409">A request for the entry is already open.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpPost]
        [FeatureAccess(ParishFeature.Eucharist, ReadIsEnough = true)]
        [ActionName(ApiActionName.Parish.RequestEucharistEntry)]
        [SwaggerOperation(Summary = ParishSwaggerOperationDocs.SacramentRequest.RequestEucharistEntrySummary, Description = ParishSwaggerOperationDocs.SacramentRequest.RequestEucharistEntryDescription)]
        public async Task<IActionResult> RequestEucharistEntry([FromBody] SacramentRequestDTO input)
        {
            return ApiResultArgs(await service.AddRequestAsync(SacramentRequestKind.Eucharist, input), APIHttpType.HttpPost);
        }

        /// <summary>
        /// Asks for a correction of a confirmation entry.
        /// </summary>
        /// <remarks>
        /// Purpose: The Request action of the Confirmation list.
        /// Request Flow: Client API POST -> SacramentRequestController.RequestConfirmationEntry() -> ISacramentRequestService.AddRequestAsync() -> Database.
        /// Validation Details: SacramentRequestDTOValidator runs before the action; FeatureAccessFilter checks the right on Confirmation (Read Only is enough).
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls ISacramentRequestService.AddRequestAsync() with SacramentRequestKind.Confirmation.
        /// Response Details: Standard ResultArgs holding the new identifier with status 201, or 400, 401, 403, 404, 409, 500.
        /// </remarks>
        /// <param name="input">The entry, what is asked and the reason.</param>
        /// <returns>The outcome and the new identifier.</returns>
        /// <response code="201">The request was sent.</response>
        /// <response code="400">The body is invalid.</response>
        /// <response code="403">No right on Confirmation.</response>
        /// <response code="404">No such entry for the caller.</response>
        /// <response code="409">A request for the entry is already open.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpPost]
        [FeatureAccess(ParishFeature.Confirmation, ReadIsEnough = true)]
        [ActionName(ApiActionName.Parish.RequestConfirmationEntry)]
        [SwaggerOperation(Summary = ParishSwaggerOperationDocs.SacramentRequest.RequestConfirmationEntrySummary, Description = ParishSwaggerOperationDocs.SacramentRequest.RequestConfirmationEntryDescription)]
        public async Task<IActionResult> RequestConfirmationEntry([FromBody] SacramentRequestDTO input)
        {
            return ApiResultArgs(await service.AddRequestAsync(SacramentRequestKind.Confirmation, input), APIHttpType.HttpPost);
        }

        /// <summary>
        /// Asks for a correction of a matrimony entry.
        /// </summary>
        /// <remarks>
        /// Purpose: The Request action of the Matrimony list.
        /// Request Flow: Client API POST -> SacramentRequestController.RequestMatrimonyEntry() -> ISacramentRequestService.AddRequestAsync() -> Database.
        /// Validation Details: SacramentRequestDTOValidator runs before the action; FeatureAccessFilter checks the right on Matrimony (Read Only is enough).
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls ISacramentRequestService.AddRequestAsync() with SacramentRequestKind.Matrimony.
        /// Response Details: Standard ResultArgs holding the new identifier with status 201, or 400, 401, 403, 404, 409, 500.
        /// </remarks>
        /// <param name="input">The entry, what is asked and the reason.</param>
        /// <returns>The outcome and the new identifier.</returns>
        /// <response code="201">The request was sent.</response>
        /// <response code="400">The body is invalid.</response>
        /// <response code="403">No right on Matrimony.</response>
        /// <response code="404">No such entry for the caller.</response>
        /// <response code="409">A request for the entry is already open.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpPost]
        [FeatureAccess(ParishFeature.Matrimony, ReadIsEnough = true)]
        [ActionName(ApiActionName.Parish.RequestMatrimonyEntry)]
        [SwaggerOperation(Summary = ParishSwaggerOperationDocs.SacramentRequest.RequestMatrimonyEntrySummary, Description = ParishSwaggerOperationDocs.SacramentRequest.RequestMatrimonyEntryDescription)]
        public async Task<IActionResult> RequestMatrimonyEntry([FromBody] SacramentRequestDTO input)
        {
            return ApiResultArgs(await service.AddRequestAsync(SacramentRequestKind.Matrimony, input), APIHttpType.HttpPost);
        }

        /// <summary>
        /// Asks for a correction of a funeral entry.
        /// </summary>
        /// <remarks>
        /// Purpose: The Request action of the Bereavement And Funerals list.
        /// Request Flow: Client API POST -> SacramentRequestController.RequestFuneralEntry() -> ISacramentRequestService.AddRequestAsync() -> Database.
        /// Validation Details: SacramentRequestDTOValidator runs before the action; FeatureAccessFilter checks the right on Bereavement And Funerals (Read Only is enough).
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls ISacramentRequestService.AddRequestAsync() with SacramentRequestKind.Funeral.
        /// Response Details: Standard ResultArgs holding the new identifier with status 201, or 400, 401, 403, 404, 409, 500.
        /// </remarks>
        /// <param name="input">The entry, what is asked and the reason.</param>
        /// <returns>The outcome and the new identifier.</returns>
        /// <response code="201">The request was sent.</response>
        /// <response code="400">The body is invalid.</response>
        /// <response code="403">No right on Bereavement And Funerals.</response>
        /// <response code="404">No such entry for the caller.</response>
        /// <response code="409">A request for the entry is already open.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpPost]
        [FeatureAccess(ParishFeature.Funerals, ReadIsEnough = true)]
        [ActionName(ApiActionName.Parish.RequestFuneralEntry)]
        [SwaggerOperation(Summary = ParishSwaggerOperationDocs.SacramentRequest.RequestFuneralEntrySummary, Description = ParishSwaggerOperationDocs.SacramentRequest.RequestFuneralEntryDescription)]
        public async Task<IActionResult> RequestFuneralEntry([FromBody] SacramentRequestDTO input)
        {
            return ApiResultArgs(await service.AddRequestAsync(SacramentRequestKind.Funeral, input), APIHttpType.HttpPost);
        }

        #endregion POST Methods

        #region PUT Methods

        /// <summary>
        /// Approves an open request of the parish.
        /// </summary>
        /// <remarks>
        /// Purpose: The Approve action of the Correction Requests tab of Certificate Approvals.
        /// Request Flow: Client API PUT -> SacramentRequestController.ApproveSacramentRequest() -> ISacramentRequestService.ApproveAsync() -> Database.
        /// Validation Details: SacramentRequestDecisionDTOValidator runs before the action; FeatureAccessFilter checks the Read/Write right on Certificate Approvals.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls ISacramentRequestService.ApproveAsync().
        /// Response Details: Standard ResultArgs with status 200, or 400, 401, 403, 404, 409, 500.
        /// </remarks>
        /// <param name="input">The request and an optional note.</param>
        /// <returns>The outcome.</returns>
        /// <response code="200">Approved.</response>
        /// <response code="400">The body is invalid.</response>
        /// <response code="403">No Read/Write right on Certificate Approvals.</response>
        /// <response code="404">No such request in the parish.</response>
        /// <response code="409">The request was already decided.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpPut]
        [ActionName(ApiActionName.Parish.ApproveSacramentRequest)]
        [SwaggerOperation(Summary = ParishSwaggerOperationDocs.SacramentRequest.ApproveSacramentRequestSummary, Description = ParishSwaggerOperationDocs.SacramentRequest.ApproveSacramentRequestDescription)]
        public async Task<IActionResult> ApproveSacramentRequest([FromBody] SacramentRequestDecisionDTO input)
        {
            return ApiResultArgs(await service.ApproveAsync(input), APIHttpType.HttpPut);
        }

        /// <summary>
        /// Rejects an open request of the parish.
        /// </summary>
        /// <remarks>
        /// Purpose: The Reject action of the Correction Requests tab of Certificate Approvals.
        /// Request Flow: Client API PUT -> SacramentRequestController.RejectSacramentRequest() -> ISacramentRequestService.RejectAsync() -> Database.
        /// Validation Details: SacramentRequestRejectDTOValidator runs before the action (the reason is required); FeatureAccessFilter checks the Read/Write right on
        /// Certificate Approvals.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls ISacramentRequestService.RejectAsync().
        /// Response Details: Standard ResultArgs with status 200, or 400, 401, 403, 404, 409, 500.
        /// </remarks>
        /// <param name="input">The request and the reason.</param>
        /// <returns>The outcome.</returns>
        /// <response code="200">Rejected.</response>
        /// <response code="400">The body is invalid.</response>
        /// <response code="403">No Read/Write right on Certificate Approvals.</response>
        /// <response code="404">No such request in the parish.</response>
        /// <response code="409">The request was already decided.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpPut]
        [ActionName(ApiActionName.Parish.RejectSacramentRequest)]
        [SwaggerOperation(Summary = ParishSwaggerOperationDocs.SacramentRequest.RejectSacramentRequestSummary, Description = ParishSwaggerOperationDocs.SacramentRequest.RejectSacramentRequestDescription)]
        public async Task<IActionResult> RejectSacramentRequest([FromBody] SacramentRequestRejectDTO input)
        {
            return ApiResultArgs(await service.RejectAsync(input), APIHttpType.HttpPut);
        }

        #endregion PUT Methods
    }
}
