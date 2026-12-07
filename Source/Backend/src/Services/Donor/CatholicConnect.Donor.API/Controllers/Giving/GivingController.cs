namespace CatholicConnect.Donor.API.Controllers.Giving
{
    /// <summary>
    /// API controller for Make Donation, My Giving and Failed Donations of the signed-in donor (legacy get-event-info, GetDetailsforDonation, the GET save-donation-details, get-donation-info, Update-donation-details, stop-recurring, get-my-giving and FetchAllFailedDonations;
    /// D-A.27, D-B.8): the form of an event or an organisation and the save of a one-time donation (charged through the payment gateway) or a
    /// scheduled or recurring donation. Donor only; the donor is always the token's user and the role is re-checked on the server by
    /// DonorRoleAccessFilter. An event or organisation that is not the caller's answers 404.
    /// Service Responsibility:
    /// - IGivingService reads the form, saves the donation, starts its payment and returns ResultArgs.
    /// </summary>
    [Authorize]
    [DonorRoleAccess(DonorRole.Donor)]
    [ApiExplorerSettings(GroupName = SwaggerModuleDoc.Donor)]
    [SwaggerTag(DonorSwaggerOperationDocs.Giving.ControllerDescription)]
    public class GivingController(IGivingService service): BaseController
    {
        #region GET Methods

        /// <summary>
        /// Returns the Make Donation form of an event or an organisation of the caller.
        /// </summary>
        /// <remarks>
        /// Purpose: The header, Pay enabled or not, the joined groups (Pay As Group) and the categories of an organisation donation.
        /// Request Flow: Client API GET -> GivingController.GetDonationForm() -> IGivingService.GetDonationFormAsync() -> Database.
        /// Validation Details: DonationTargetDTOValidator runs before the action (exactly one of eventId and organizationId).
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls IGivingService.GetDonationFormAsync().
        /// Response Details: Standard ResultArgs holding a DonationFormResult with status 200, 400, 401, 403, 404 or 500.
        /// </remarks>
        /// <param name="target">The event or the organisation.</param>
        /// <returns>The form.</returns>
        /// <response code="200">The form.</response>
        /// <response code="400">Neither or both of an event and an organisation were named.</response>
        /// <response code="401">No valid token.</response>
        /// <response code="403">The caller is not a Donor.</response>
        /// <response code="404">The event or the organisation is not one of the caller's.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpGet]
        [ActionName(ApiActionName.Donor.GetDonationForm)]
        [SwaggerOperation(Summary = DonorSwaggerOperationDocs.Giving.GetDonationFormSummary, Description = DonorSwaggerOperationDocs.Giving.GetDonationFormDescription)]
        public async Task<IActionResult> GetDonationForm([FromQuery] DonationTargetDTO target)
        {
            return ApiResultArgs(await service.GetDonationFormAsync(target), APIHttpType.HttpGet);
        }

        /// <summary>
        /// Returns a schedule or money pledge of the caller for edit, with the form of its event or organisation.
        /// </summary>
        /// <remarks>
        /// Purpose: Make Donation in edit mode (from My Giving with scheduleId, from My Commitments with donationId).
        /// Request Flow: Client API GET -> GivingController.GetSchedule() -> IGivingService.GetScheduleAsync() -> Database.
        /// Validation Details: ScheduleKeyDTOValidator runs before the action (exactly one of scheduleId and donationId).
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls IGivingService.GetScheduleAsync().
        /// Response Details: Standard ResultArgs holding a ScheduleFormResult with status 200, 400, 401, 403, 404 or 500.
        /// </remarks>
        /// <param name="key">The schedule or the money pledge.</param>
        /// <returns>The form and the values.</returns>
        /// <response code="200">The form and the values.</response>
        /// <response code="400">Neither or both of a schedule and a money pledge were named.</response>
        /// <response code="401">No valid token.</response>
        /// <response code="403">The caller is not a Donor.</response>
        /// <response code="404">The schedule or the money pledge is not the caller's.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpGet]
        [ActionName(ApiActionName.Donor.GetSchedule)]
        [SwaggerOperation(Summary = DonorSwaggerOperationDocs.Giving.GetScheduleSummary, Description = DonorSwaggerOperationDocs.Giving.GetScheduleDescription)]
        public async Task<IActionResult> GetSchedule([FromQuery] ScheduleKeyDTO key)
        {
            return ApiResultArgs(await service.GetScheduleAsync(key), APIHttpType.HttpGet);
        }

        /// <summary>
        /// Returns one page of My Giving, Single Transaction, with the total amount of the filter.
        /// </summary>
        /// <remarks>
        /// Purpose: The Single Transaction tab of My Giving.
        /// Request Flow: Client API GET -> GivingController.GetSingleGiving() -> IGivingService.GetSingleGivingAsync() -> Database.
        /// Validation Details: SingleGivingQueryDTOValidator runs before the action.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls IGivingService.GetSingleGivingAsync().
        /// Response Details: Standard ResultArgs holding a DonationPagedResult of SingleGivingResult with status 200, 400, 401, 403 or 500.
        /// </remarks>
        /// <param name="query">Filters, paging and sort.</param>
        /// <returns>The page.</returns>
        /// <response code="200">The page.</response>
        /// <response code="400">The query is invalid.</response>
        /// <response code="401">No valid token.</response>
        /// <response code="403">The caller is not a Donor.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpGet]
        [ActionName(ApiActionName.Donor.GetSingleGiving)]
        [SwaggerOperation(Summary = DonorSwaggerOperationDocs.Giving.GetSingleGivingSummary, Description = DonorSwaggerOperationDocs.Giving.GetSingleGivingDescription)]
        public async Task<IActionResult> GetSingleGiving([FromQuery] SingleGivingQueryDTO query)
        {
            return ApiResultArgs(await service.GetSingleGivingAsync(query), APIHttpType.HttpGet);
        }

        /// <summary>
        /// Returns one page of the caller's active or inactive schedules, each with its instalments.
        /// </summary>
        /// <remarks>
        /// Purpose: The Recurring Transaction tab of My Giving.
        /// Request Flow: Client API GET -> GivingController.GetRecurringGiving() -> IGivingService.GetRecurringGivingAsync() -> Database.
        /// Validation Details: RecurringGivingQueryDTOValidator runs before the action.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls IGivingService.GetRecurringGivingAsync().
        /// Response Details: Standard ResultArgs holding a PagedResult of RecurringGivingResult with status 200, 400, 401, 403 or 500.
        /// </remarks>
        /// <param name="query">The tab, paging and sort.</param>
        /// <returns>The page.</returns>
        /// <response code="200">The page.</response>
        /// <response code="400">The query is invalid.</response>
        /// <response code="401">No valid token.</response>
        /// <response code="403">The caller is not a Donor.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpGet]
        [ActionName(ApiActionName.Donor.GetRecurringGiving)]
        [SwaggerOperation(Summary = DonorSwaggerOperationDocs.Giving.GetRecurringGivingSummary, Description = DonorSwaggerOperationDocs.Giving.GetRecurringGivingDescription)]
        public async Task<IActionResult> GetRecurringGiving([FromQuery] RecurringGivingQueryDTO query)
        {
            return ApiResultArgs(await service.GetRecurringGivingAsync(query), APIHttpType.HttpGet);
        }

        /// <summary>
        /// Returns one page of the caller's rejected online donations or rejected in-hand cheques.
        /// </summary>
        /// <remarks>
        /// Purpose: Failed Donations.
        /// Request Flow: Client API GET -> GivingController.GetFailedDonations() -> IGivingService.GetFailedDonationsAsync() -> Database.
        /// Validation Details: FailedDonationQueryDTOValidator runs before the action.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls IGivingService.GetFailedDonationsAsync().
        /// Response Details: Standard ResultArgs holding a DonationPagedResult of FailedDonationResult with status 200, 400, 401, 403 or 500.
        /// </remarks>
        /// <param name="query">The tab, paging and sort.</param>
        /// <returns>The page.</returns>
        /// <response code="200">The page.</response>
        /// <response code="400">The query is invalid.</response>
        /// <response code="401">No valid token.</response>
        /// <response code="403">The caller is not a Donor.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpGet]
        [ActionName(ApiActionName.Donor.GetFailedDonations)]
        [SwaggerOperation(Summary = DonorSwaggerOperationDocs.Giving.GetFailedDonationsSummary, Description = DonorSwaggerOperationDocs.Giving.GetFailedDonationsDescription)]
        public async Task<IActionResult> GetFailedDonations([FromQuery] FailedDonationQueryDTO query)
        {
            return ApiResultArgs(await service.GetFailedDonationsAsync(query), APIHttpType.HttpGet);
        }

        #endregion GET Methods

        #region POST Methods

        /// <summary>
        /// Saves a one-time donation and starts its payment, or saves a schedule with its instalments.
        /// </summary>
        /// <remarks>
        /// Purpose: Pay on Make Donation.
        /// Request Flow: Client API POST -> GivingController.SaveDonation() -> IGivingService.SaveDonationAsync() -> Database and payment gateway.
        /// Validation Details: DonationSaveDTOValidator runs before the action.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls IGivingService.SaveDonationAsync().
        /// Response Details: Standard ResultArgs holding a GivingSaveResult with status 201, or 400, 401, 403, 404, 422, 500.
        /// </remarks>
        /// <param name="input">The donation.</param>
        /// <returns>The outcome with the payment result.</returns>
        /// <response code="201">Saved: the payment was funded or is being processed, or the schedule was created.</response>
        /// <response code="400">The body is invalid.</response>
        /// <response code="401">No valid token.</response>
        /// <response code="403">The caller is not a Donor.</response>
        /// <response code="404">The event, the organisation or the group is not the caller's.</response>
        /// <response code="422">The payment is not available, the details are not valid, or the payment was rejected.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpPost]
        [EnableRateLimiting(PublicRateLimit.PaymentPolicy)]
        [ActionName(ApiActionName.Donor.SaveDonation)]
        [SwaggerOperation(Summary = DonorSwaggerOperationDocs.Giving.SaveDonationSummary, Description = DonorSwaggerOperationDocs.Giving.SaveDonationDescription)]
        public async Task<IActionResult> SaveDonation([FromBody] DonationSaveDTO input)
        {
            return ApiResultArgs(await service.SaveDonationAsync(input), APIHttpType.HttpPost);
        }

        #endregion POST Methods

        #region PUT Methods

        /// <summary>
        /// Updates a schedule or money pledge of the caller in place; a money pledge changed to One Time (Immediate) is charged now.
        /// </summary>
        /// <remarks>
        /// Purpose: Update on Make Donation in edit mode.
        /// Request Flow: Client API PUT -> GivingController.UpdateSchedule() -> IGivingService.UpdateScheduleAsync() -> Database and payment gateway.
        /// Validation Details: ScheduleKeyDTOValidator (query) and DonationValuesDTOValidator (body) run before the action.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls IGivingService.UpdateScheduleAsync().
        /// Response Details: Standard ResultArgs holding a GivingSaveResult with status 200, or 400, 401, 403, 404, 422, 500.
        /// </remarks>
        /// <param name="key">The schedule or the money pledge (query string).</param>
        /// <param name="input">The new values.</param>
        /// <returns>The outcome with the payment result of a pledge paid now.</returns>
        /// <response code="200">Updated, or the pledge paid now was funded or is being processed.</response>
        /// <response code="400">The query or the body is invalid.</response>
        /// <response code="401">No valid token.</response>
        /// <response code="403">The caller is not a Donor.</response>
        /// <response code="404">The record or the group is not the caller's.</response>
        /// <response code="422">The record can no longer be changed, the payment is not available, the details are not valid, or the payment was rejected.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpPut]
        [EnableRateLimiting(PublicRateLimit.PaymentPolicy)]
        [ActionName(ApiActionName.Donor.UpdateSchedule)]
        [SwaggerOperation(Summary = DonorSwaggerOperationDocs.Giving.UpdateScheduleSummary, Description = DonorSwaggerOperationDocs.Giving.UpdateScheduleDescription)]
        public async Task<IActionResult> UpdateSchedule([FromQuery] ScheduleKeyDTO key, [FromBody] DonationValuesDTO input)
        {
            return ApiResultArgs(await service.UpdateScheduleAsync(key, input), APIHttpType.HttpPut);
        }

        /// <summary>
        /// Stops a schedule of the caller: its open instalments dated on or after Stop On are cancelled.
        /// </summary>
        /// <remarks>
        /// Purpose: Stop Recurring on My Giving.
        /// Request Flow: Client API PUT -> GivingController.StopSchedule() -> IGivingService.StopScheduleAsync() -> Database.
        /// Validation Details: ScheduleStopDTOValidator runs before the action.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls IGivingService.StopScheduleAsync().
        /// Response Details: Standard ResultArgs holding a GivingSaveResult with status 200, or 400, 401, 403, 404, 422, 500.
        /// </remarks>
        /// <param name="input">The schedule, Stop On and the comment.</param>
        /// <returns>The outcome.</returns>
        /// <response code="200">Stopped.</response>
        /// <response code="400">The body is invalid.</response>
        /// <response code="401">No valid token.</response>
        /// <response code="403">The caller is not a Donor.</response>
        /// <response code="404">The schedule is not the caller's.</response>
        /// <response code="422">The schedule is already stopped.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpPut]
        [ActionName(ApiActionName.Donor.StopSchedule)]
        [SwaggerOperation(Summary = DonorSwaggerOperationDocs.Giving.StopScheduleSummary, Description = DonorSwaggerOperationDocs.Giving.StopScheduleDescription)]
        public async Task<IActionResult> StopSchedule([FromBody] ScheduleStopDTO input)
        {
            return ApiResultArgs(await service.StopScheduleAsync(input), APIHttpType.HttpPut);
        }

        #endregion PUT Methods
    }
}
