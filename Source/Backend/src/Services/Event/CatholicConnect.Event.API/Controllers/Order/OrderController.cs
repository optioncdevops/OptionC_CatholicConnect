namespace CatholicConnect.Event.API.Controllers.Order
{
    /// <summary>
    /// API controller of the orders (bookings) of an event for the staff of the parish in the Event microservice (the legacy View Booking). The action needs a
    /// signed-in staff user with the right on the Registration Form feature (decision P5-16: the legacy Registrations group); a participant token is refused.
    /// Service Responsibility:
    /// - IBookingService returns ResultArgs; the parish is the signed-in user's, never a value of the request.
    /// </summary>
    [Authorize]
    [FeatureAccess(EventFeature.RegistrationForm)]
    [ApiExplorerSettings(GroupName = SwaggerModuleDoc.Event)]
    [SwaggerTag(EventSwaggerOperationDocs.Order.ControllerDescription)]
    public class OrderController(IBookingService service): BaseController
    {
        #region GET Methods

        /// <summary>
        /// Returns one page of the orders of an event with the event header.
        /// </summary>
        /// <remarks>
        /// Purpose: The staff Orders page.
        /// Request Flow: Client API GET -> OrderController.GetOrders() -> IBookingService.GetOrderListAsync() -> Database.
        /// Validation Details: EventContentQueryDTOValidator runs before the action; FeatureAccessFilter checks the right on the Registration Form feature.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls IBookingService.GetOrderListAsync().
        /// Response Details: Standard ResultArgs holding an OrderPage with status 200, or 400, 401, 403, 404, 500.
        /// </remarks>
        /// <param name="query">The event, paging, search (start of the booking code or the buyer's e-mail) and sort (createdAt, buyer, amount) values.</param>
        /// <returns>The page, the total count and the event header.</returns>
        /// <response code="200">The page.</response>
        /// <response code="400">The query values are invalid.</response>
        /// <response code="403">No right on the Registration Form feature.</response>
        /// <response code="404">No such event in the parish.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpGet]
        [ActionName(ApiActionName.Event.GetOrders)]
        [SwaggerOperation(Summary = EventSwaggerOperationDocs.Order.GetOrdersSummary, Description = EventSwaggerOperationDocs.Order.GetOrdersDescription)]
        public async Task<IActionResult> GetOrders([FromQuery] EventContentQueryDTO query)
        {
            return ApiResultArgs(await service.GetOrderListAsync(query), APIHttpType.HttpGet);
        }

        #endregion GET Methods

        #region PUT Methods

        /// <summary>
        /// Cancels a booking of an event of the signed-in staff user's parish.
        /// </summary>
        /// <remarks>
        /// Purpose: The Cancel action of the staff Orders page (defect D77).
        /// Request Flow: Client API PUT -> OrderController.CancelOrder() -> IBookingService.CancelOrderAsync() -> Database.
        /// Validation Details: FeatureAccessFilter checks the right on the Registration Form feature (a read-only role is refused).
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls IBookingService.CancelOrderAsync().
        /// Response Details: Standard ResultArgs with status 200, or 401, 403, 404, 409 (event completed, already cancelled), 500.
        /// </remarks>
        /// <param name="id">The booking identifier.</param>
        /// <returns>The outcome with its message.</returns>
        /// <response code="200">The booking was cancelled.</response>
        /// <response code="403">No write right on the Registration Form feature.</response>
        /// <response code="404">No such booking in the parish.</response>
        /// <response code="409">The event is completed, or the booking is already cancelled.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpPut]
        [ActionName(ApiActionName.Event.CancelOrder)]
        [SwaggerOperation(Summary = EventSwaggerOperationDocs.Order.CancelOrderSummary, Description = EventSwaggerOperationDocs.Order.CancelOrderDescription)]
        public async Task<IActionResult> CancelOrder([FromQuery] int id)
        {
            return ApiResultArgs(await service.CancelOrderAsync(id), APIHttpType.HttpPut);
        }

        #endregion PUT Methods
    }
}
