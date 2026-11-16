namespace CatholicConnect.Donor.API.Controllers.Donation
{
    /// <summary>
    /// API controller for Donation Details of the Admin's organisation (legacy donation-list, single-donations and get-group-donations; D-A.22,
    /// D-A.26 and the group donations modal of phase 1): the online, in-hand and cheque lists, the online history, cheque approve / reject, the
    /// single donor view and the group donations. Admin only; the organisation is always the token's and the role is re-checked on the server by
    /// DonorRoleAccessFilter. A donor, group or cheque of another organisation answers 404.
    /// Service Responsibility:
    /// - IDonationService runs the donation procedure and returns ResultArgs.
    /// </summary>
    [Authorize]
    [DonorRoleAccess(DonorRole.Admin)]
    [ApiExplorerSettings(GroupName = SwaggerModuleDoc.Donor)]
    [SwaggerTag(DonorSwaggerOperationDocs.Donation.ControllerDescription)]
    public class DonationController(IDonationService service): BaseController
    {
        #region GET Methods

        /// <summary>
        /// Returns one page of the paid online donations summed per donor (or group and member) and event.
        /// </summary>
        /// <remarks>
        /// Purpose: The Online Cash tab.
        /// Request Flow: Client API GET -> DonationController.GetOnline() -> IDonationService.GetOnlineAsync() -> Database.
        /// Validation Details: DonationQueryDTOValidator runs before the action.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls IDonationService.GetOnlineAsync().
        /// Response Details: Standard ResultArgs holding a DonationPagedResult of OnlineDonationResult with status 200, 400, 401, 403 or 500.
        /// </remarks>
        /// <param name="query">Paging, sort (event, donor, amount) and the filters.</param>
        /// <returns>The page.</returns>
        /// <response code="200">The page.</response>
        /// <response code="400">The query is invalid.</response>
        /// <response code="401">No valid token.</response>
        /// <response code="403">The caller is not an Admin.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpGet]
        [ActionName(ApiActionName.Donor.GetOnline)]
        [SwaggerOperation(Summary = DonorSwaggerOperationDocs.Donation.GetOnlineSummary, Description = DonorSwaggerOperationDocs.Donation.GetOnlineDescription)]
        public async Task<IActionResult> GetOnline([FromQuery] DonationQueryDTO query)
        {
            return ApiResultArgs(await service.GetOnlineAsync(query), APIHttpType.HttpGet);
        }

        /// <summary>
        /// Returns the paid online donations of one row of the online list.
        /// </summary>
        /// <remarks>
        /// Purpose: The Donation History dialog.
        /// Request Flow: Client API GET -> DonationController.GetOnlineHistory() -> IDonationService.GetOnlineHistoryAsync() -> Database.
        /// Validation Details: DonationHistoryQueryDTOValidator runs before the action.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls IDonationService.GetOnlineHistoryAsync().
        /// Response Details: Standard ResultArgs holding an OnlineHistoryResult with status 200, 400, 401, 403 or 500.
        /// </remarks>
        /// <param name="query">The row (donor type, donor, group, event) and the date filter.</param>
        /// <returns>The donations.</returns>
        /// <response code="200">The donations and the grand total.</response>
        /// <response code="400">The query is invalid.</response>
        /// <response code="401">No valid token.</response>
        /// <response code="403">The caller is not an Admin.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpGet]
        [ActionName(ApiActionName.Donor.GetOnlineHistory)]
        [SwaggerOperation(Summary = DonorSwaggerOperationDocs.Donation.GetOnlineHistorySummary, Description = DonorSwaggerOperationDocs.Donation.GetOnlineHistoryDescription)]
        public async Task<IActionResult> GetOnlineHistory([FromQuery] DonationHistoryQueryDTO query)
        {
            return ApiResultArgs(await service.GetOnlineHistoryAsync(query), APIHttpType.HttpGet);
        }

        /// <summary>
        /// Returns one page of the in-hand cash donations, gift lines and approved cheques.
        /// </summary>
        /// <remarks>
        /// Purpose: The In-Hand Cash / Gifts tab.
        /// Request Flow: Client API GET -> DonationController.GetInHand() -> IDonationService.GetInHandAsync() -> Database.
        /// Validation Details: DonationQueryDTOValidator runs before the action.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls IDonationService.GetInHandAsync().
        /// Response Details: Standard ResultArgs holding a DonationPagedResult of InHandDonationResult with status 200, 400, 401, 403 or 500.
        /// </remarks>
        /// <param name="query">Paging, sort (date, event, donor, amount) and the filters.</param>
        /// <returns>The page.</returns>
        /// <response code="200">The page.</response>
        /// <response code="400">The query is invalid.</response>
        /// <response code="401">No valid token.</response>
        /// <response code="403">The caller is not an Admin.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpGet]
        [ActionName(ApiActionName.Donor.GetInHand)]
        [SwaggerOperation(Summary = DonorSwaggerOperationDocs.Donation.GetInHandSummary, Description = DonorSwaggerOperationDocs.Donation.GetInHandDescription)]
        public async Task<IActionResult> GetInHand([FromQuery] DonationQueryDTO query)
        {
            return ApiResultArgs(await service.GetInHandAsync(query), APIHttpType.HttpGet);
        }

        /// <summary>
        /// Returns one page of the cheques of any status.
        /// </summary>
        /// <remarks>
        /// Purpose: The Checks Cleared tab.
        /// Request Flow: Client API GET -> DonationController.GetCheques() -> IDonationService.GetChequesAsync() -> Database.
        /// Validation Details: DonationQueryDTOValidator runs before the action.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls IDonationService.GetChequesAsync().
        /// Response Details: Standard ResultArgs holding a DonationPagedResult of ChequeResult with status 200, 400, 401, 403 or 500.
        /// </remarks>
        /// <param name="query">Paging, sort (submitted, donor, amount, status) and the filters.</param>
        /// <returns>The page.</returns>
        /// <response code="200">The page.</response>
        /// <response code="400">The query is invalid.</response>
        /// <response code="401">No valid token.</response>
        /// <response code="403">The caller is not an Admin.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpGet]
        [ActionName(ApiActionName.Donor.GetCheques)]
        [SwaggerOperation(Summary = DonorSwaggerOperationDocs.Donation.GetChequesSummary, Description = DonorSwaggerOperationDocs.Donation.GetChequesDescription)]
        public async Task<IActionResult> GetCheques([FromQuery] DonationQueryDTO query)
        {
            return ApiResultArgs(await service.GetChequesAsync(query), APIHttpType.HttpGet);
        }

        /// <summary>
        /// Returns the profile and one page of the donations of a member of the organisation.
        /// </summary>
        /// <remarks>
        /// Purpose: The single donor donations view.
        /// Request Flow: Client API GET -> DonationController.GetDonorDonations() -> IDonationService.GetDonorDonationsAsync() -> Database.
        /// Validation Details: DonorDonationQueryDTOValidator runs before the action.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls IDonationService.GetDonorDonationsAsync().
        /// Response Details: Standard ResultArgs holding a DonorDonationsResult with status 200, 400, 401, 403, 404 or 500.
        /// </remarks>
        /// <param name="query">The donor and paging.</param>
        /// <returns>The view.</returns>
        /// <response code="200">The view.</response>
        /// <response code="400">The query is invalid.</response>
        /// <response code="401">No valid token.</response>
        /// <response code="403">The caller is not an Admin.</response>
        /// <response code="404">The donor is not a member of the organisation.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpGet]
        [ActionName(ApiActionName.Donor.GetDonorDonations)]
        [SwaggerOperation(Summary = DonorSwaggerOperationDocs.Donation.GetDonorDonationsSummary, Description = DonorSwaggerOperationDocs.Donation.GetDonorDonationsDescription)]
        public async Task<IActionResult> GetDonorDonations([FromQuery] DonorDonationQueryDTO query)
        {
            return ApiResultArgs(await service.GetDonorDonationsAsync(query), APIHttpType.HttpGet);
        }

        /// <summary>
        /// Returns one page of the donations made for a group of the organisation.
        /// </summary>
        /// <remarks>
        /// Purpose: The group donations dialog of the Group Donors tab.
        /// Request Flow: Client API GET -> DonationController.GetGroupDonations() -> IDonationService.GetGroupDonationsAsync() -> Database.
        /// Validation Details: GroupDonationQueryDTOValidator runs before the action.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls IDonationService.GetGroupDonationsAsync().
        /// Response Details: Standard ResultArgs holding a DonationPagedResult of DonationRowResult with status 200, 400, 401, 403, 404 or 500.
        /// </remarks>
        /// <param name="query">The group and paging.</param>
        /// <returns>The page.</returns>
        /// <response code="200">The page.</response>
        /// <response code="400">The query is invalid.</response>
        /// <response code="401">No valid token.</response>
        /// <response code="403">The caller is not an Admin.</response>
        /// <response code="404">The group is not a group of the organisation.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpGet]
        [ActionName(ApiActionName.Donor.GetGroupDonations)]
        [SwaggerOperation(Summary = DonorSwaggerOperationDocs.Donation.GetGroupDonationsSummary, Description = DonorSwaggerOperationDocs.Donation.GetGroupDonationsDescription)]
        public async Task<IActionResult> GetGroupDonations([FromQuery] GroupDonationQueryDTO query)
        {
            return ApiResultArgs(await service.GetGroupDonationsAsync(query), APIHttpType.HttpGet);
        }

        #endregion GET Methods

        #region PUT Methods

        /// <summary>
        /// Approves or rejects a Submitted cheque of the organisation.
        /// </summary>
        /// <remarks>
        /// Purpose: The approve and reject actions of the Checks Cleared tab.
        /// Request Flow: Client API PUT -> DonationController.SetChequeStatus() -> IDonationService.SetChequeStatusAsync() -> Database.
        /// Validation Details: ChequeStatusDTOValidator runs before the action (a reject needs a reason).
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls IDonationService.SetChequeStatusAsync().
        /// Response Details: Standard ResultArgs with status 200, or 400, 401, 403, 404, 422, 500.
        /// </remarks>
        /// <param name="input">The cheque, the decision and the reason.</param>
        /// <returns>The outcome.</returns>
        /// <response code="200">Approved or rejected.</response>
        /// <response code="400">The body is invalid (a reject without a reason).</response>
        /// <response code="401">No valid token.</response>
        /// <response code="403">The caller is not an Admin.</response>
        /// <response code="404">The cheque is unknown or of another organisation.</response>
        /// <response code="422">The cheque is not Submitted.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpPut]
        [ActionName(ApiActionName.Donor.SetChequeStatus)]
        [SwaggerOperation(Summary = DonorSwaggerOperationDocs.Donation.SetChequeStatusSummary, Description = DonorSwaggerOperationDocs.Donation.SetChequeStatusDescription)]
        public async Task<IActionResult> SetChequeStatus([FromBody] ChequeStatusDTO input)
        {
            return ApiResultArgs(await service.SetChequeStatusAsync(input), APIHttpType.HttpPut);
        }

        #endregion PUT Methods
    }
}
