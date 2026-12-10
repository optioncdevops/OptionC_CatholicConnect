namespace CatholicConnect.Parish.API.Controllers.FamilyTransfer
{
    /// <summary>
    /// API controller of the Family Transfers page of the Parish microservice (menu feature 307, script 855, phase 16 step E): the requests the parish sends and
    /// receives, the staff request form (also the Transfer action of the Families page), the correction, the cancel, and the decisions: approve, return and reject
    /// for the source parish, accept (the family moves, F21), return and reject for the destination parish. Every action needs a signed-in user with the right on
    /// the feature (F22); a Member (role 10) is refused by the service.
    /// Service Responsibility:
    /// - IFamilyTransferRequestService applies the business rules and returns ResultArgs; the parish, the user and the role are the signed-in user's, never values of the
    ///   request.
    /// </summary>
    [Authorize]
    [FeatureAccess(ParishFeature.FamilyTransfers)]
    [ApiExplorerSettings(GroupName = SwaggerModuleDoc.Parish)]
    [SwaggerTag(ParishSwaggerOperationDocs.FamilyTransfer.ControllerDescription)]
    public class FamilyTransferController(IFamilyTransferRequestService service): BaseController
    {
        #region GET Methods

        /// <summary>
        /// Returns one page of the requests the parish sends or receives.
        /// </summary>
        /// <remarks>
        /// Purpose: Fill the grid of the Family Transfers page.
        /// Request Flow: Client API GET -> FamilyTransferController.GetFamilyTransfers() -> IFamilyTransferRequestService.GetRequestsAsync() -> Database.
        /// Validation Details: FamilyTransferQueryDTOValidator runs before the action; FeatureAccessFilter checks the right on the feature.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls IFamilyTransferRequestService.GetRequestsAsync().
        /// Response Details: Standard ResultArgs holding a PagedResult of FamilyTransferListResult with status 200, or 400, 401, 403, 500.
        /// </remarks>
        /// <param name="query">The box, the status filter, the paging, search and sort.</param>
        /// <returns>The page.</returns>
        /// <response code="200">The page.</response>
        /// <response code="400">The query is invalid.</response>
        /// <response code="403">No right on the feature, or a Member.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpGet]
        [ActionName(ApiActionName.Parish.GetFamilyTransfers)]
        [SwaggerOperation(Summary = ParishSwaggerOperationDocs.FamilyTransfer.GetFamilyTransfersSummary, Description = ParishSwaggerOperationDocs.FamilyTransfer.GetFamilyTransfersDescription)]
        public async Task<IActionResult> GetFamilyTransfers([FromQuery] FamilyTransferQueryDTO query)
        {
            return ApiResultArgs(await service.GetRequestsAsync(query), APIHttpType.HttpGet);
        }

        /// <summary>
        /// Returns a transfer request with the members it moves and its history.
        /// </summary>
        /// <remarks>
        /// Purpose: Fill the request details of the Family Transfers page.
        /// Request Flow: Client API GET -> FamilyTransferController.GetFamilyTransfer() -> IFamilyTransferRequestService.GetRequestAsync() -> Database.
        /// Validation Details: FeatureAccessFilter checks the right on the feature.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls IFamilyTransferRequestService.GetRequestAsync().
        /// Response Details: Standard ResultArgs holding a FamilyTransferDetailResult with status 200, or 401, 403, 404, 500.
        /// </remarks>
        /// <param name="id">The request.</param>
        /// <returns>The details.</returns>
        /// <response code="200">The details.</response>
        /// <response code="403">No right on the feature.</response>
        /// <response code="404">No such request of the parish.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpGet]
        [ActionName(ApiActionName.Parish.GetFamilyTransfer)]
        [SwaggerOperation(Summary = ParishSwaggerOperationDocs.FamilyTransfer.GetFamilyTransferSummary, Description = ParishSwaggerOperationDocs.FamilyTransfer.GetFamilyTransferDescription)]
        public async Task<IActionResult> GetFamilyTransfer([FromQuery] int id)
        {
            return ApiResultArgs(await service.GetRequestAsync(id), APIHttpType.HttpGet);
        }

        /// <summary>
        /// Returns one page of the parishes a family may move to.
        /// </summary>
        /// <remarks>
        /// Purpose: Fill the destination picker of the staff request form.
        /// Request Flow: Client API GET -> FamilyTransferController.GetFamilyTransferDestinations() -> IFamilyTransferRequestService.GetDestinationsAsync() -> Database.
        /// Validation Details: FamilyTransferDestinationQueryDTOValidator runs before the action; FeatureAccessFilter checks the right on the feature.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls IFamilyTransferRequestService.GetDestinationsAsync().
        /// Response Details: Standard ResultArgs holding a PagedResult of FamilyTransferDestinationResult with status 200, or 400, 401, 403, 500.
        /// </remarks>
        /// <param name="query">The paging and search.</param>
        /// <returns>The page.</returns>
        /// <response code="200">The page.</response>
        /// <response code="400">The query is invalid.</response>
        /// <response code="403">No right on the feature.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpGet]
        [ActionName(ApiActionName.Parish.GetFamilyTransferDestinations)]
        [SwaggerOperation(Summary = ParishSwaggerOperationDocs.FamilyTransfer.GetFamilyTransferDestinationsSummary, Description = ParishSwaggerOperationDocs.FamilyTransfer.GetFamilyTransferDestinationsDescription)]
        public async Task<IActionResult> GetFamilyTransferDestinations([FromQuery] FamilyTransferDestinationQueryDTO query)
        {
            return ApiResultArgs(await service.GetDestinationsAsync(query), APIHttpType.HttpGet);
        }

        #endregion GET Methods

        #region POST Methods

        /// <summary>
        /// Adds a transfer request for a family of the parish.
        /// </summary>
        /// <remarks>
        /// Purpose: The Save button of the staff request form.
        /// Request Flow: Client API POST -> FamilyTransferController.SaveFamilyTransfer() -> IFamilyTransferRequestService.AddRequestAsync() -> Database.
        /// Validation Details: FamilyTransferRequestDTOValidator runs before the action; FeatureAccessFilter checks Read/Write on the feature.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls IFamilyTransferRequestService.AddRequestAsync().
        /// Response Details: Standard ResultArgs holding the new request identifier with status 201, or 400, 401, 403, 404, 409, 422, 500.
        /// </remarks>
        /// <param name="input">The family and the request fields.</param>
        /// <returns>The outcome.</returns>
        /// <response code="201">Saved.</response>
        /// <response code="400">The form is invalid.</response>
        /// <response code="403">No Read/Write right on the feature, or a Member.</response>
        /// <response code="404">No such family of the parish.</response>
        /// <response code="409">The family already has an active request.</response>
        /// <response code="422">The destination is not valid or is the own parish.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpPost]
        [ActionName(ApiActionName.Parish.SaveFamilyTransfer)]
        [SwaggerOperation(Summary = ParishSwaggerOperationDocs.FamilyTransfer.SaveFamilyTransferSummary, Description = ParishSwaggerOperationDocs.FamilyTransfer.SaveFamilyTransferDescription)]
        public async Task<IActionResult> SaveFamilyTransfer([FromBody] FamilyTransferRequestDTO input)
        {
            return ApiResultArgs(await service.AddRequestAsync(input), APIHttpType.HttpPost);
        }

        #endregion POST Methods

        #region PUT Methods

        /// <summary>
        /// Corrects and resubmits a returned request of the parish.
        /// </summary>
        /// <remarks>
        /// Purpose: Save the correction of a returned request.
        /// Request Flow: Client API PUT -> FamilyTransferController.UpdateFamilyTransfer() -> IFamilyTransferRequestService.UpdateRequestAsync() -> Database.
        /// Validation Details: FamilyTransferUpdateDTOValidator runs before the action; FeatureAccessFilter checks Read/Write on the feature.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls IFamilyTransferRequestService.UpdateRequestAsync().
        /// Response Details: Standard ResultArgs holding status 200, or 400, 401, 403, 404, 409, 422, 500.
        /// </remarks>
        /// <param name="input">The request and the corrected fields.</param>
        /// <returns>The outcome.</returns>
        /// <response code="200">Resubmitted.</response>
        /// <response code="400">The form is invalid.</response>
        /// <response code="403">No Read/Write right on the feature.</response>
        /// <response code="404">No such request of the parish.</response>
        /// <response code="409">The request is not returned.</response>
        /// <response code="422">The destination is not valid or is the own parish.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpPut]
        [ActionName(ApiActionName.Parish.UpdateFamilyTransfer)]
        [SwaggerOperation(Summary = ParishSwaggerOperationDocs.FamilyTransfer.UpdateFamilyTransferSummary, Description = ParishSwaggerOperationDocs.FamilyTransfer.UpdateFamilyTransferDescription)]
        public async Task<IActionResult> UpdateFamilyTransfer([FromBody] FamilyTransferUpdateDTO input)
        {
            return ApiResultArgs(await service.UpdateRequestAsync(input), APIHttpType.HttpPut);
        }

        /// <summary>
        /// Cancels a request of the parish that is pending at the source or returned.
        /// </summary>
        /// <remarks>
        /// Purpose: The Cancel action of the Family Transfers page.
        /// Request Flow: Client API PUT -> FamilyTransferController.CancelFamilyTransfer() -> IFamilyTransferRequestService.CancelRequestAsync() -> Database.
        /// Validation Details: FamilyTransferItemDTOValidator runs before the action; FeatureAccessFilter checks Read/Write on the feature.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls IFamilyTransferRequestService.CancelRequestAsync().
        /// Response Details: Standard ResultArgs holding status 200, or 400, 401, 403, 404, 409, 500.
        /// </remarks>
        /// <param name="input">The request.</param>
        /// <returns>The outcome.</returns>
        /// <response code="200">Canceled.</response>
        /// <response code="400">The request is invalid.</response>
        /// <response code="403">No Read/Write right on the feature.</response>
        /// <response code="404">No such request of the parish.</response>
        /// <response code="409">The request can no longer be canceled.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpPut]
        [ActionName(ApiActionName.Parish.CancelFamilyTransfer)]
        [SwaggerOperation(Summary = ParishSwaggerOperationDocs.FamilyTransfer.CancelFamilyTransferSummary, Description = ParishSwaggerOperationDocs.FamilyTransfer.CancelFamilyTransferDescription)]
        public async Task<IActionResult> CancelFamilyTransfer([FromBody] FamilyTransferItemDTO input)
        {
            return ApiResultArgs(await service.CancelRequestAsync(input), APIHttpType.HttpPut);
        }

        /// <summary>
        /// Approves a request for the source parish.
        /// </summary>
        /// <remarks>
        /// Purpose: The Approve action of the outgoing list.
        /// Request Flow: Client API PUT -> FamilyTransferController.ApproveFamilyTransfer() -> IFamilyTransferRequestService.ApproveRequestAsync() -> Database.
        /// Validation Details: FamilyTransferDecisionDTOValidator runs before the action; FeatureAccessFilter checks Read/Write on the feature.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls IFamilyTransferRequestService.ApproveRequestAsync().
        /// Response Details: Standard ResultArgs holding status 200, or 400, 401, 403, 404, 409, 500.
        /// </remarks>
        /// <param name="input">The request and the optional note.</param>
        /// <returns>The outcome.</returns>
        /// <response code="200">Approved.</response>
        /// <response code="400">The input is invalid.</response>
        /// <response code="403">No Read/Write right on the feature, or a Member.</response>
        /// <response code="404">No such request of the parish.</response>
        /// <response code="409">The request is not pending at the source.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpPut]
        [ActionName(ApiActionName.Parish.ApproveFamilyTransfer)]
        [SwaggerOperation(Summary = ParishSwaggerOperationDocs.FamilyTransfer.ApproveFamilyTransferSummary, Description = ParishSwaggerOperationDocs.FamilyTransfer.ApproveFamilyTransferDescription)]
        public async Task<IActionResult> ApproveFamilyTransfer([FromBody] FamilyTransferDecisionDTO input)
        {
            return ApiResultArgs(await service.ApproveRequestAsync(input), APIHttpType.HttpPut);
        }

        /// <summary>
        /// Returns a request for correction.
        /// </summary>
        /// <remarks>
        /// Purpose: The Return action of the Family Transfers page.
        /// Request Flow: Client API PUT -> FamilyTransferController.ReturnFamilyTransfer() -> IFamilyTransferRequestService.ReturnRequestAsync() -> Database.
        /// Validation Details: FamilyTransferReasonDTOValidator runs before the action; FeatureAccessFilter checks Read/Write on the feature.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls IFamilyTransferRequestService.ReturnRequestAsync().
        /// Response Details: Standard ResultArgs holding status 200, or 400, 401, 403, 404, 409, 500.
        /// </remarks>
        /// <param name="input">The request and the reason.</param>
        /// <returns>The outcome.</returns>
        /// <response code="200">Returned.</response>
        /// <response code="400">The input is invalid (the reason is required).</response>
        /// <response code="403">No Read/Write right on the feature, or a Member.</response>
        /// <response code="404">No such request of the parish.</response>
        /// <response code="409">It is not the parish's turn.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpPut]
        [ActionName(ApiActionName.Parish.ReturnFamilyTransfer)]
        [SwaggerOperation(Summary = ParishSwaggerOperationDocs.FamilyTransfer.ReturnFamilyTransferSummary, Description = ParishSwaggerOperationDocs.FamilyTransfer.ReturnFamilyTransferDescription)]
        public async Task<IActionResult> ReturnFamilyTransfer([FromBody] FamilyTransferReasonDTO input)
        {
            return ApiResultArgs(await service.ReturnRequestAsync(input), APIHttpType.HttpPut);
        }

        /// <summary>
        /// Rejects a request.
        /// </summary>
        /// <remarks>
        /// Purpose: The Reject action of the Family Transfers page.
        /// Request Flow: Client API PUT -> FamilyTransferController.RejectFamilyTransfer() -> IFamilyTransferRequestService.RejectRequestAsync() -> Database.
        /// Validation Details: FamilyTransferReasonDTOValidator runs before the action; FeatureAccessFilter checks Read/Write on the feature.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls IFamilyTransferRequestService.RejectRequestAsync().
        /// Response Details: Standard ResultArgs holding status 200, or 400, 401, 403, 404, 409, 500.
        /// </remarks>
        /// <param name="input">The request and the reason.</param>
        /// <returns>The outcome.</returns>
        /// <response code="200">Rejected.</response>
        /// <response code="400">The input is invalid (the reason is required).</response>
        /// <response code="403">No Read/Write right on the feature, or a Member.</response>
        /// <response code="404">No such request of the parish.</response>
        /// <response code="409">It is not the parish's turn.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpPut]
        [ActionName(ApiActionName.Parish.RejectFamilyTransfer)]
        [SwaggerOperation(Summary = ParishSwaggerOperationDocs.FamilyTransfer.RejectFamilyTransferSummary, Description = ParishSwaggerOperationDocs.FamilyTransfer.RejectFamilyTransferDescription)]
        public async Task<IActionResult> RejectFamilyTransfer([FromBody] FamilyTransferReasonDTO input)
        {
            return ApiResultArgs(await service.RejectRequestAsync(input), APIHttpType.HttpPut);
        }

        /// <summary>
        /// Accepts a request for the destination parish: the family moves.
        /// </summary>
        /// <remarks>
        /// Purpose: The Accept action of the incoming list.
        /// Request Flow: Client API PUT -> FamilyTransferController.AcceptFamilyTransfer() -> IFamilyTransferRequestService.AcceptRequestAsync() -> Database.
        /// Validation Details: FamilyTransferDecisionDTOValidator runs before the action; FeatureAccessFilter checks Read/Write on the feature.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls IFamilyTransferRequestService.AcceptRequestAsync().
        /// Response Details: Standard ResultArgs holding status 200, or 400, 401, 403, 404, 409, 500.
        /// </remarks>
        /// <param name="input">The request and the optional note.</param>
        /// <returns>The outcome.</returns>
        /// <response code="200">Transferred.</response>
        /// <response code="400">The input is invalid.</response>
        /// <response code="403">No Read/Write right on the feature, or a Member.</response>
        /// <response code="404">No such request to the parish.</response>
        /// <response code="409">The request is not pending at the destination, or a family or member code exists here.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpPut]
        [ActionName(ApiActionName.Parish.AcceptFamilyTransfer)]
        [SwaggerOperation(Summary = ParishSwaggerOperationDocs.FamilyTransfer.AcceptFamilyTransferSummary, Description = ParishSwaggerOperationDocs.FamilyTransfer.AcceptFamilyTransferDescription)]
        public async Task<IActionResult> AcceptFamilyTransfer([FromBody] FamilyTransferDecisionDTO input)
        {
            return ApiResultArgs(await service.AcceptRequestAsync(input), APIHttpType.HttpPut);
        }

        #endregion PUT Methods
    }
}
