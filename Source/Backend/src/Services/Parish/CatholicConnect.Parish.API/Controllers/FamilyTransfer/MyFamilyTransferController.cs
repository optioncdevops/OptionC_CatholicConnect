namespace CatholicConnect.Parish.API.Controllers.FamilyTransfer
{
    /// <summary>
    /// API controller of the member's Family Transfer page of the Parish microservice (menu feature 306 "Family Transfer" under My Family, script 855,
    /// phase 16 step E): the requests of the member's own family, the request form (only the Head of Family may ask, checked by the procedure), its correction
    /// after a return and the cancel. Every action needs a signed-in user with the right on the feature (role 10 Member has Read/Write by default).
    /// Service Responsibility:
    /// - IFamilyTransferRequestService applies the business rules and returns ResultArgs; the parish, the user and the role are the signed-in user's, never values of the
    ///   request.
    /// </summary>
    [Authorize]
    [FeatureAccess(ParishFeature.FamilyTransfer)]
    [ApiExplorerSettings(GroupName = SwaggerModuleDoc.Parish)]
    [SwaggerTag(ParishSwaggerOperationDocs.MyFamilyTransfer.ControllerDescription)]
    public class MyFamilyTransferController(IFamilyTransferRequestService service): BaseController
    {
        #region GET Methods

        /// <summary>
        /// Returns the transfer requests of the signed-in member's family.
        /// </summary>
        /// <remarks>
        /// Purpose: Fill the member's Family Transfer page.
        /// Request Flow: Client API GET -> MyFamilyTransferController.GetMyFamilyTransfers() -> IFamilyTransferRequestService.GetMyRequestsAsync() -> Database.
        /// Validation Details: FeatureAccessFilter checks the right on the feature.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls IFamilyTransferRequestService.GetMyRequestsAsync().
        /// Response Details: Standard ResultArgs holding a list of MyFamilyTransferResult with status 200, or 401, 403, 500.
        /// </remarks>
        /// <returns>The requests.</returns>
        /// <response code="200">The requests.</response>
        /// <response code="403">No right on the feature.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpGet]
        [ActionName(ApiActionName.Parish.GetMyFamilyTransfers)]
        [SwaggerOperation(Summary = ParishSwaggerOperationDocs.MyFamilyTransfer.GetMyFamilyTransfersSummary, Description = ParishSwaggerOperationDocs.MyFamilyTransfer.GetMyFamilyTransfersDescription)]
        public async Task<IActionResult> GetMyFamilyTransfers()
        {
            return ApiResultArgs(await service.GetMyRequestsAsync(), APIHttpType.HttpGet);
        }

        /// <summary>
        /// Returns a transfer request of the signed-in member's family.
        /// </summary>
        /// <remarks>
        /// Purpose: Fill the request details of the member's page.
        /// Request Flow: Client API GET -> MyFamilyTransferController.GetMyFamilyTransfer() -> IFamilyTransferRequestService.GetRequestAsync() -> Database.
        /// Validation Details: FeatureAccessFilter checks the right on the feature.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls IFamilyTransferRequestService.GetRequestAsync().
        /// Response Details: Standard ResultArgs holding a FamilyTransferDetailResult with status 200, or 401, 403, 404, 500.
        /// </remarks>
        /// <param name="id">The request.</param>
        /// <returns>The details.</returns>
        /// <response code="200">The details.</response>
        /// <response code="403">No right on the feature.</response>
        /// <response code="404">No such request of the caller's family.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpGet]
        [ActionName(ApiActionName.Parish.GetMyFamilyTransfer)]
        [SwaggerOperation(Summary = ParishSwaggerOperationDocs.MyFamilyTransfer.GetMyFamilyTransferSummary, Description = ParishSwaggerOperationDocs.MyFamilyTransfer.GetMyFamilyTransferDescription)]
        public async Task<IActionResult> GetMyFamilyTransfer([FromQuery] int id)
        {
            return ApiResultArgs(await service.GetRequestAsync(id), APIHttpType.HttpGet);
        }

        /// <summary>
        /// Returns one page of the parishes the family may move to.
        /// </summary>
        /// <remarks>
        /// Purpose: Fill the destination picker of the member's request form.
        /// Request Flow: Client API GET -> MyFamilyTransferController.GetMyFamilyTransferDestinations() -> IFamilyTransferRequestService.GetDestinationsAsync() -> Database.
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
        [ActionName(ApiActionName.Parish.GetMyFamilyTransferDestinations)]
        [SwaggerOperation(Summary = ParishSwaggerOperationDocs.MyFamilyTransfer.GetMyFamilyTransferDestinationsSummary, Description = ParishSwaggerOperationDocs.MyFamilyTransfer.GetMyFamilyTransferDestinationsDescription)]
        public async Task<IActionResult> GetMyFamilyTransferDestinations([FromQuery] FamilyTransferDestinationQueryDTO query)
        {
            return ApiResultArgs(await service.GetDestinationsAsync(query), APIHttpType.HttpGet);
        }

        #endregion GET Methods

        #region POST Methods

        /// <summary>
        /// Adds a transfer request of the Head of Family for the own family.
        /// </summary>
        /// <remarks>
        /// Purpose: The Save button of the member's request form.
        /// Request Flow: Client API POST -> MyFamilyTransferController.SaveMyFamilyTransfer() -> IFamilyTransferRequestService.AddMyRequestAsync() -> Database.
        /// Validation Details: MyFamilyTransferRequestDTOValidator runs before the action; FeatureAccessFilter checks Read/Write on the feature.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls IFamilyTransferRequestService.AddMyRequestAsync().
        /// Response Details: Standard ResultArgs holding the new request identifier with status 201, or 400, 401, 403, 404, 409, 422, 500.
        /// </remarks>
        /// <param name="input">The destination, the reason, the proposed date and the remarks.</param>
        /// <returns>The outcome.</returns>
        /// <response code="201">Saved.</response>
        /// <response code="400">The form is invalid.</response>
        /// <response code="403">No Read/Write right on the feature, or not the Head of Family.</response>
        /// <response code="404">The caller has no family.</response>
        /// <response code="409">The family already has an active request.</response>
        /// <response code="422">The destination is not valid or is the own parish.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpPost]
        [ActionName(ApiActionName.Parish.SaveMyFamilyTransfer)]
        [SwaggerOperation(Summary = ParishSwaggerOperationDocs.MyFamilyTransfer.SaveMyFamilyTransferSummary, Description = ParishSwaggerOperationDocs.MyFamilyTransfer.SaveMyFamilyTransferDescription)]
        public async Task<IActionResult> SaveMyFamilyTransfer([FromBody] MyFamilyTransferRequestDTO input)
        {
            return ApiResultArgs(await service.AddMyRequestAsync(input), APIHttpType.HttpPost);
        }

        #endregion POST Methods

        #region PUT Methods

        /// <summary>
        /// Corrects and resubmits a returned request of the member.
        /// </summary>
        /// <remarks>
        /// Purpose: Save the correction of a returned request.
        /// Request Flow: Client API PUT -> MyFamilyTransferController.UpdateMyFamilyTransfer() -> IFamilyTransferRequestService.UpdateRequestAsync() -> Database.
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
        /// <response code="404">No such request of the caller's.</response>
        /// <response code="409">The request is not returned.</response>
        /// <response code="422">The destination is not valid or is the own parish.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpPut]
        [ActionName(ApiActionName.Parish.UpdateMyFamilyTransfer)]
        [SwaggerOperation(Summary = ParishSwaggerOperationDocs.MyFamilyTransfer.UpdateMyFamilyTransferSummary, Description = ParishSwaggerOperationDocs.MyFamilyTransfer.UpdateMyFamilyTransferDescription)]
        public async Task<IActionResult> UpdateMyFamilyTransfer([FromBody] FamilyTransferUpdateDTO input)
        {
            return ApiResultArgs(await service.UpdateRequestAsync(input), APIHttpType.HttpPut);
        }

        /// <summary>
        /// Cancels a request of the member that is pending at the source or returned.
        /// </summary>
        /// <remarks>
        /// Purpose: The Cancel action of the member's page.
        /// Request Flow: Client API PUT -> MyFamilyTransferController.CancelMyFamilyTransfer() -> IFamilyTransferRequestService.CancelRequestAsync() -> Database.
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
        /// <response code="404">No such request of the caller's.</response>
        /// <response code="409">The request can no longer be canceled.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpPut]
        [ActionName(ApiActionName.Parish.CancelMyFamilyTransfer)]
        [SwaggerOperation(Summary = ParishSwaggerOperationDocs.MyFamilyTransfer.CancelMyFamilyTransferSummary, Description = ParishSwaggerOperationDocs.MyFamilyTransfer.CancelMyFamilyTransferDescription)]
        public async Task<IActionResult> CancelMyFamilyTransfer([FromBody] FamilyTransferItemDTO input)
        {
            return ApiResultArgs(await service.CancelRequestAsync(input), APIHttpType.HttpPut);
        }

        #endregion PUT Methods
    }
}
