namespace CatholicConnect.Event.API.Controllers.Donation
{
    /// <summary>
    /// API controller for the donations an organiser records for an event of the signed-in user's parish: the paged list with the total, the form and add, edit and delete.
    /// The donations are the Event service's own records (decision P8-1). Every action needs a signed-in user with the right on the Donations feature: Read Only may
    /// read, Read/Write may also change.
    /// Service Responsibility:
    /// - IDonationService applies the business rules and returns ResultArgs; the parish and the user are the signed-in user's, never a value of the request.
    /// </summary>
    [Authorize]
    [FeatureAccess(EventFeature.Donations)]
    [ApiExplorerSettings(GroupName = SwaggerModuleDoc.Event)]
    [SwaggerTag(EventSwaggerOperationDocs.Donation.ControllerDescription)]
    public class DonationController(IDonationService service): BaseController
    {
        #region GET Methods

        /// <summary>
        /// Returns one page of the donations of an event with the header and the total amount.
        /// </summary>
        /// <remarks>
        /// Purpose: The Donations page.
        /// Request Flow: Client API GET -> DonationController.GetDonations() -> IDonationService.GetDonationListAsync() -> Database.
        /// Validation Details: EventContentQueryDTOValidator runs before the action; FeatureAccessFilter checks the right on the Donations feature.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls IDonationService.GetDonationListAsync().
        /// Response Details: Standard ResultArgs holding a DonationPage with status 200, or 400, 401, 403, 404, 500.
        /// </remarks>
        /// <param name="query">The event, paging, search and sort values.</param>
        /// <returns>The page, the total count, the header and the total amount.</returns>
        /// <response code="200">The page.</response>
        /// <response code="400">The query values are invalid.</response>
        /// <response code="403">No right on the Donations feature.</response>
        /// <response code="404">No such event in the parish.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpGet]
        [ActionName(ApiActionName.Event.GetDonations)]
        [SwaggerOperation(Summary = EventSwaggerOperationDocs.Donation.GetDonationsSummary, Description = EventSwaggerOperationDocs.Donation.GetDonationsDescription)]
        public async Task<IActionResult> GetDonations([FromQuery] EventContentQueryDTO query)
        {
            return ApiResultArgs(await service.GetDonationListAsync(query), APIHttpType.HttpGet);
        }

        /// <summary>
        /// Returns one page of the pledges visitors made to an event with the header and the pledged total.
        /// </summary>
        /// <remarks>
        /// Purpose: The Pledges tab of the Donations page. A pledge is a promise made on the public event page; nothing was charged.
        /// Request Flow: Client API GET -> DonationController.GetPledges() -> IDonationService.GetPledgeListAsync() -> Database.
        /// Validation Details: EventContentQueryDTOValidator runs before the action; FeatureAccessFilter checks the right on the Donations feature.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls IDonationService.GetPledgeListAsync().
        /// Response Details: Standard ResultArgs holding a PledgePage with status 200, or 400, 401, 403, 404, 500.
        /// </remarks>
        /// <param name="query">The event, paging, search and sort values.</param>
        /// <returns>The page, the total count, the header and the pledged total.</returns>
        /// <response code="200">The page.</response>
        /// <response code="400">The query values are invalid.</response>
        /// <response code="403">No right on the Donations feature.</response>
        /// <response code="404">No such event in the parish.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpGet]
        [ActionName(ApiActionName.Event.GetPledges)]
        [SwaggerOperation(Summary = EventSwaggerOperationDocs.Donation.GetPledgesSummary, Description = EventSwaggerOperationDocs.Donation.GetPledgesDescription)]
        public async Task<IActionResult> GetPledges([FromQuery] EventContentQueryDTO query)
        {
            return ApiResultArgs(await service.GetPledgeListAsync(query), APIHttpType.HttpGet);
        }

        /// <summary>
        /// Returns one donation with the form options, or the blank form for id 0.
        /// </summary>
        /// <remarks>
        /// Purpose: Fill the add and edit forms.
        /// Request Flow: Client API GET -> DonationController.GetDonationById() -> IDonationService.GetDonationByIdAsync() -> Database.
        /// Validation Details: FeatureAccessFilter checks the right on the Donations feature.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls IDonationService.GetDonationByIdAsync().
        /// Response Details: Standard ResultArgs holding a DonationFormResult with status 200, or 401, 403, 404, 500.
        /// </remarks>
        /// <param name="eventId">The event identifier.</param>
        /// <param name="id">The donation identifier, or 0 for the blank form.</param>
        /// <returns>The form.</returns>
        /// <response code="200">The form.</response>
        /// <response code="403">No right on the Donations feature.</response>
        /// <response code="404">No such event or donation in the parish.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpGet]
        [ActionName(ApiActionName.Event.GetDonationById)]
        [SwaggerOperation(Summary = EventSwaggerOperationDocs.Donation.GetDonationByIdSummary, Description = EventSwaggerOperationDocs.Donation.GetDonationByIdDescription)]
        public async Task<IActionResult> GetDonationById([FromQuery] int eventId, [FromQuery] int id)
        {
            return ApiResultArgs(await service.GetDonationByIdAsync(eventId, id), APIHttpType.HttpGet);
        }

        #endregion GET Methods

        #region POST Methods

        /// <summary>
        /// Adds a donation to an event.
        /// </summary>
        /// <remarks>
        /// Purpose: Save the add form.
        /// Request Flow: Client API POST -> DonationController.SaveDonation() -> IDonationService.AddDonationAsync() -> Database.
        /// Validation Details: DonationDTOValidator runs before the action; FeatureAccessFilter checks Read/Write on the Donations feature.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls IDonationService.AddDonationAsync().
        /// Response Details: Standard ResultArgs holding the new id with status 201, or 400, 401, 403, 404, 409, 422, 500.
        /// </remarks>
        /// <param name="eventId">The event identifier.</param>
        /// <param name="input">The donation.</param>
        /// <returns>The outcome.</returns>
        /// <response code="201">Created.</response>
        /// <response code="400">The form values are invalid.</response>
        /// <response code="403">No Read/Write right on the Donations feature.</response>
        /// <response code="404">No such event in the parish.</response>
        /// <response code="409">The event is Completed or its Donation module is switched off.</response>
        /// <response code="422">The payment type is not valid or the date is in the future.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpPost]
        [ActionName(ApiActionName.Event.SaveDonation)]
        [SwaggerOperation(Summary = EventSwaggerOperationDocs.Donation.SaveDonationSummary, Description = EventSwaggerOperationDocs.Donation.SaveDonationDescription)]
        public async Task<IActionResult> SaveDonation([FromQuery] int eventId, [FromBody] DonationDTO input)
        {
            return ApiResultArgs(await service.AddDonationAsync(eventId, input), APIHttpType.HttpPost);
        }

        #endregion POST Methods

        #region PUT Methods

        /// <summary>
        /// Updates a donation.
        /// </summary>
        /// <remarks>
        /// Purpose: Save the edit form.
        /// Request Flow: Client API PUT -> DonationController.UpdateDonation() -> IDonationService.UpdateDonationAsync() -> Database.
        /// Validation Details: DonationDTOValidator runs before the action; FeatureAccessFilter checks Read/Write on the Donations feature.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls IDonationService.UpdateDonationAsync().
        /// Response Details: Standard ResultArgs with status 200, or 400, 401, 403, 404, 409, 422, 500.
        /// </remarks>
        /// <param name="eventId">The event identifier.</param>
        /// <param name="id">The donation identifier.</param>
        /// <param name="input">The donation.</param>
        /// <returns>The outcome.</returns>
        /// <response code="200">Updated.</response>
        /// <response code="400">The form values are invalid.</response>
        /// <response code="403">No Read/Write right on the Donations feature.</response>
        /// <response code="404">No such donation of the event in the parish.</response>
        /// <response code="409">The event is Completed or its Donation module is switched off.</response>
        /// <response code="422">The payment type is not valid or the date is in the future.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpPut]
        [ActionName(ApiActionName.Event.UpdateDonation)]
        [SwaggerOperation(Summary = EventSwaggerOperationDocs.Donation.UpdateDonationSummary, Description = EventSwaggerOperationDocs.Donation.UpdateDonationDescription)]
        public async Task<IActionResult> UpdateDonation([FromQuery] int eventId, [FromQuery] int id, [FromBody] DonationDTO input)
        {
            return ApiResultArgs(await service.UpdateDonationAsync(eventId, id, input), APIHttpType.HttpPut);
        }

        #endregion PUT Methods

        #region DELETE Methods

        /// <summary>
        /// Deletes a donation.
        /// </summary>
        /// <remarks>
        /// Purpose: The delete button of a donation.
        /// Request Flow: Client API DELETE -> DonationController.DeleteDonation() -> IDonationService.DeleteDonationAsync() -> Database.
        /// Validation Details: FeatureAccessFilter checks Read/Write on the Donations feature.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls IDonationService.DeleteDonationAsync().
        /// Response Details: Standard ResultArgs with status 200, or 401, 403, 404, 409, 500.
        /// </remarks>
        /// <param name="eventId">The event identifier.</param>
        /// <param name="id">The donation identifier.</param>
        /// <returns>The outcome.</returns>
        /// <response code="200">Deleted.</response>
        /// <response code="403">No Read/Write right on the Donations feature.</response>
        /// <response code="404">No such donation of the event in the parish.</response>
        /// <response code="409">The event is Completed or its Donation module is switched off.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpDelete]
        [ActionName(ApiActionName.Event.DeleteDonation)]
        [SwaggerOperation(Summary = EventSwaggerOperationDocs.Donation.DeleteDonationSummary, Description = EventSwaggerOperationDocs.Donation.DeleteDonationDescription)]
        public async Task<IActionResult> DeleteDonation([FromQuery] int eventId, [FromQuery] int id)
        {
            return ApiResultArgs(await service.DeleteDonationAsync(eventId, id), APIHttpType.HttpDelete);
        }

        /// <summary>
        /// Deletes a pledge a visitor made.
        /// </summary>
        /// <remarks>
        /// Purpose: The delete button of the Pledges tab.
        /// Request Flow: Client API DELETE -> DonationController.DeletePledge() -> IDonationService.DeletePledgeAsync() -> Database.
        /// Validation Details: FeatureAccessFilter checks Read/Write on the Donations feature.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls IDonationService.DeletePledgeAsync().
        /// Response Details: Standard ResultArgs with status 200, or 401, 403, 404, 409, 500.
        /// </remarks>
        /// <param name="eventId">The event identifier.</param>
        /// <param name="id">The pledge identifier.</param>
        /// <returns>The outcome.</returns>
        /// <response code="200">Deleted.</response>
        /// <response code="403">No Read/Write right on the Donations feature.</response>
        /// <response code="404">No such pledge of the event in the parish.</response>
        /// <response code="409">The event is Completed or its Donation module is switched off.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpDelete]
        [ActionName(ApiActionName.Event.DeletePledge)]
        [SwaggerOperation(Summary = EventSwaggerOperationDocs.Donation.DeletePledgeSummary, Description = EventSwaggerOperationDocs.Donation.DeletePledgeDescription)]
        public async Task<IActionResult> DeletePledge([FromQuery] int eventId, [FromQuery] int id)
        {
            return ApiResultArgs(await service.DeletePledgeAsync(eventId, id), APIHttpType.HttpDelete);
        }

        #endregion DELETE Methods
    }
}
