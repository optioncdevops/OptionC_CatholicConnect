namespace CatholicConnect.Event.API.Controllers.Discount
{
    /// <summary>
    /// API controller for the discounts of the tickets of an event and the price preview: the list, view, ticket options, preview, add, edit and delete of the
    /// discounts of an event of the signed-in user's parish. Every action needs a signed-in user with the right on the Discounts feature: Read Only may read,
    /// Read/Write may also change.
    /// Service Responsibility:
    /// - IDiscountService applies the business rules and returns ResultArgs; the parish and the user are the signed-in user's, never a value of the request.
    /// </summary>
    [Authorize]
    [FeatureAccess(EventFeature.Discounts)]
    [ApiExplorerSettings(GroupName = SwaggerModuleDoc.Event)]
    [SwaggerTag(EventSwaggerOperationDocs.Discount.ControllerDescription)]
    public class DiscountController(IDiscountService service): BaseController
    {
        #region GET Methods

        /// <summary>
        /// Returns one page of the discounts of an event with the event header.
        /// </summary>
        /// <remarks>
        /// Purpose: The Discounts page (grid with search, sort and paging).
        /// Request Flow: Client API GET -> DiscountController.GetDiscounts() -> IDiscountService.GetDiscountListAsync() -> Database.
        /// Validation Details: EventContentQueryDTOValidator runs before the action; FeatureAccessFilter checks the right on the Discounts feature.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls IDiscountService.GetDiscountListAsync().
        /// Response Details: Standard ResultArgs holding an EventContentPage of DiscountResult with status 200, or 400, 401, 403, 404, 500.
        /// </remarks>
        /// <param name="query">The event, paging, search and sort values.</param>
        /// <returns>The page, the total count and the event header.</returns>
        /// <response code="200">The page.</response>
        /// <response code="400">The query values are invalid.</response>
        /// <response code="403">No right on the Discounts feature.</response>
        /// <response code="404">No such event in the parish.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpGet]
        [ActionName(ApiActionName.Event.GetDiscounts)]
        [SwaggerOperation(Summary = EventSwaggerOperationDocs.Discount.GetDiscountsSummary, Description = EventSwaggerOperationDocs.Discount.GetDiscountsDescription)]
        public async Task<IActionResult> GetDiscounts([FromQuery] EventContentQueryDTO query)
        {
            return ApiResultArgs(await service.GetDiscountListAsync(query), APIHttpType.HttpGet);
        }

        /// <summary>
        /// Returns one discount of an event.
        /// </summary>
        /// <remarks>
        /// Purpose: Fill the edit form.
        /// Request Flow: Client API GET -> DiscountController.GetDiscountById() -> IDiscountService.GetDiscountByIdAsync() -> Database.
        /// Validation Details: FeatureAccessFilter checks the right on the Discounts feature.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls IDiscountService.GetDiscountByIdAsync().
        /// Response Details: Standard ResultArgs holding a DiscountResult with status 200, or 401, 403, 404, 500.
        /// </remarks>
        /// <param name="eventId">The event identifier.</param>
        /// <param name="id">The discount identifier.</param>
        /// <returns>The discount.</returns>
        /// <response code="200">The discount.</response>
        /// <response code="403">No right on the Discounts feature.</response>
        /// <response code="404">No such discount of the event in the parish.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpGet]
        [ActionName(ApiActionName.Event.GetDiscountById)]
        [SwaggerOperation(Summary = EventSwaggerOperationDocs.Discount.GetDiscountByIdSummary, Description = EventSwaggerOperationDocs.Discount.GetDiscountByIdDescription)]
        public async Task<IActionResult> GetDiscountById([FromQuery] int eventId, [FromQuery] int id)
        {
            return ApiResultArgs(await service.GetDiscountByIdAsync(eventId, id), APIHttpType.HttpGet);
        }

        /// <summary>
        /// Returns the tickets of an event for the Ticket field of the discount form.
        /// </summary>
        /// <remarks>
        /// Purpose: Fill the Ticket field of the discount form and of the price preview.
        /// Request Flow: Client API GET -> DiscountController.GetDiscountTickets() -> IDiscountService.GetTicketOptionsAsync() -> Database.
        /// Validation Details: FeatureAccessFilter checks the right on the Discounts feature.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls IDiscountService.GetTicketOptionsAsync().
        /// Response Details: Standard ResultArgs holding the list with status 200, or 401, 403, 500.
        /// </remarks>
        /// <param name="eventId">The event identifier.</param>
        /// <returns>The tickets.</returns>
        /// <response code="200">The tickets (empty for an event of another parish).</response>
        /// <response code="403">No right on the Discounts feature.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpGet]
        [ActionName(ApiActionName.Event.GetDiscountTickets)]
        [SwaggerOperation(Summary = EventSwaggerOperationDocs.Discount.GetDiscountTicketsSummary, Description = EventSwaggerOperationDocs.Discount.GetDiscountTicketsDescription)]
        public async Task<IActionResult> GetDiscountTickets([FromQuery] int eventId)
        {
            return ApiResultArgs(await service.GetTicketOptionsAsync(eventId), APIHttpType.HttpGet);
        }

        /// <summary>
        /// Returns the price preview of one order of a ticket.
        /// </summary>
        /// <remarks>
        /// Purpose: Show the amount, the discount and the total of an order with the discounts that apply today.
        /// Request Flow: Client API GET -> DiscountController.GetPricePreview() -> IDiscountService.GetPricePreviewAsync() -> Database.
        /// Validation Details: PricePreviewQueryDTOValidator runs before the action; FeatureAccessFilter checks the right on the Discounts feature.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls IDiscountService.GetPricePreviewAsync().
        /// Response Details: Standard ResultArgs holding a PricePreviewResult with status 200, or 400, 401, 403, 404, 422, 500.
        /// </remarks>
        /// <param name="query">The event, the ticket and the quantity.</param>
        /// <returns>The preview.</returns>
        /// <response code="200">The preview.</response>
        /// <response code="400">The query values are invalid.</response>
        /// <response code="403">No right on the Discounts feature.</response>
        /// <response code="404">No such ticket of the event in the parish.</response>
        /// <response code="422">The quantity is outside the tickets per order of the ticket.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpGet]
        [ActionName(ApiActionName.Event.GetPricePreview)]
        [SwaggerOperation(Summary = EventSwaggerOperationDocs.Discount.GetPricePreviewSummary, Description = EventSwaggerOperationDocs.Discount.GetPricePreviewDescription)]
        public async Task<IActionResult> GetPricePreview([FromQuery] PricePreviewQueryDTO query)
        {
            return ApiResultArgs(await service.GetPricePreviewAsync(query), APIHttpType.HttpGet);
        }

        #endregion GET Methods

        #region POST Methods

        /// <summary>
        /// Adds a discount to a ticket of an event.
        /// </summary>
        /// <remarks>
        /// Purpose: Save the add form.
        /// Request Flow: Client API POST -> DiscountController.SaveDiscount() -> IDiscountService.AddDiscountAsync() -> Database.
        /// Validation Details: DiscountDTOValidator runs before the action; FeatureAccessFilter checks Read/Write on the Discounts feature.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls IDiscountService.AddDiscountAsync().
        /// Response Details: Standard ResultArgs holding the new id with status 201, or 400, 401, 403, 404, 409, 422, 500.
        /// </remarks>
        /// <param name="eventId">The event identifier.</param>
        /// <param name="input">The discount.</param>
        /// <returns>The new discount identifier.</returns>
        /// <response code="201">Created.</response>
        /// <response code="400">The form values are invalid.</response>
        /// <response code="403">No Read/Write right on the Discounts feature.</response>
        /// <response code="404">No such event in the parish.</response>
        /// <response code="409">The code is used, the tickets already have a discount, the event is Completed or the Discounts module is off.</response>
        /// <response code="422">The ticket, the price or the quantity rule refuses it.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpPost]
        [ActionName(ApiActionName.Event.SaveDiscount)]
        [SwaggerOperation(Summary = EventSwaggerOperationDocs.Discount.SaveDiscountSummary, Description = EventSwaggerOperationDocs.Discount.SaveDiscountDescription)]
        public async Task<IActionResult> SaveDiscount([FromQuery] int eventId, [FromBody] DiscountDTO input)
        {
            return ApiResultArgs(await service.AddDiscountAsync(eventId, input), APIHttpType.HttpPost);
        }

        #endregion POST Methods

        #region PUT Methods

        /// <summary>
        /// Updates a discount of an event.
        /// </summary>
        /// <remarks>
        /// Purpose: Save the edit form.
        /// Request Flow: Client API PUT -> DiscountController.UpdateDiscount() -> IDiscountService.UpdateDiscountAsync() -> Database.
        /// Validation Details: DiscountDTOValidator runs before the action; FeatureAccessFilter checks Read/Write on the Discounts feature.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls IDiscountService.UpdateDiscountAsync().
        /// Response Details: Standard ResultArgs with status 200, or 400, 401, 403, 404, 409, 422, 500.
        /// </remarks>
        /// <param name="eventId">The event identifier.</param>
        /// <param name="id">The discount identifier.</param>
        /// <param name="input">The discount.</param>
        /// <returns>The outcome.</returns>
        /// <response code="200">Updated.</response>
        /// <response code="400">The form values are invalid.</response>
        /// <response code="403">No Read/Write right on the Discounts feature.</response>
        /// <response code="404">No such discount of the event in the parish.</response>
        /// <response code="409">The code is used, the tickets already have a discount, the event is Completed or the Discounts module is off.</response>
        /// <response code="422">The ticket, the price or the quantity rule refuses it.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpPut]
        [ActionName(ApiActionName.Event.UpdateDiscount)]
        [SwaggerOperation(Summary = EventSwaggerOperationDocs.Discount.UpdateDiscountSummary, Description = EventSwaggerOperationDocs.Discount.UpdateDiscountDescription)]
        public async Task<IActionResult> UpdateDiscount([FromQuery] int eventId, [FromQuery] int id, [FromBody] DiscountDTO input)
        {
            return ApiResultArgs(await service.UpdateDiscountAsync(eventId, id, input), APIHttpType.HttpPut);
        }

        #endregion PUT Methods

        #region DELETE Methods

        /// <summary>
        /// Deletes a discount of an event.
        /// </summary>
        /// <remarks>
        /// Purpose: The delete button of a discount row.
        /// Request Flow: Client API DELETE -> DiscountController.DeleteDiscount() -> IDiscountService.DeleteDiscountAsync() -> Database.
        /// Validation Details: FeatureAccessFilter checks Read/Write on the Discounts feature.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls IDiscountService.DeleteDiscountAsync().
        /// Response Details: Standard ResultArgs with status 200, or 401, 403, 404, 409, 500.
        /// </remarks>
        /// <param name="eventId">The event identifier.</param>
        /// <param name="id">The discount identifier.</param>
        /// <returns>The outcome.</returns>
        /// <response code="200">Deleted.</response>
        /// <response code="403">No Read/Write right on the Discounts feature.</response>
        /// <response code="404">No such discount of the event in the parish.</response>
        /// <response code="409">The event is Completed or the Discounts module is off.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpDelete]
        [ActionName(ApiActionName.Event.DeleteDiscount)]
        [SwaggerOperation(Summary = EventSwaggerOperationDocs.Discount.DeleteDiscountSummary, Description = EventSwaggerOperationDocs.Discount.DeleteDiscountDescription)]
        public async Task<IActionResult> DeleteDiscount([FromQuery] int eventId, [FromQuery] int id)
        {
            return ApiResultArgs(await service.DeleteDiscountAsync(eventId, id), APIHttpType.HttpDelete);
        }

        #endregion DELETE Methods
    }
}
