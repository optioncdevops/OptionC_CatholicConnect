namespace CatholicConnect.Event.API.Controllers.ParticipantBooking
{
    /// <summary>
    /// API controller of the bookings of the signed-in participant in the Event microservice. Every action needs a participant token (the Participant scheme,
    /// decision P5-1; a staff token is refused); the participant is the one of the token, never a value of the request.
    /// Service Responsibility:
    /// - IBookingService prices and checks the order on the server and returns ResultArgs.
    /// - ILiveStreamService returns the join links of the event of a Confirmed booking (phase 7, decision P7-12).
    /// </summary>
    [Authorize(AuthenticationSchemes = ParticipantAuthentication.Scheme)]
    [ApiExplorerSettings(GroupName = SwaggerModuleDoc.Event)]
    [SwaggerTag(EventSwaggerOperationDocs.ParticipantBooking.ControllerDescription)]
    public class ParticipantBookingController(IBookingService service, ILiveStreamService liveStreamService): BaseController
    {
        #region GET Methods

        /// <summary>
        /// Returns the live streams of the event of a Confirmed booking of the participant.
        /// </summary>
        /// <remarks>
        /// Purpose: The join links of My Events (phase 5 item E-A.42).
        /// Request Flow: Client API GET -> ParticipantBookingController.GetMyLiveStreams() -> ILiveStreamService.GetMyLiveStreamsAsync() -> Database.
        /// Validation Details: The Participant scheme validates the token.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls ILiveStreamService.GetMyLiveStreamsAsync().
        /// Response Details: Standard ResultArgs holding a ParticipantLiveStreamResult with status 200, or 401, 404, 500.
        /// </remarks>
        /// <param name="id">The booking identifier.</param>
        /// <returns>The live streams of the event.</returns>
        /// <response code="200">The live streams.</response>
        /// <response code="401">No valid participant token.</response>
        /// <response code="404">No such Confirmed booking of the participant.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpGet]
        [ActionName(ApiActionName.Event.GetMyLiveStreams)]
        [SwaggerOperation(Summary = EventSwaggerOperationDocs.ParticipantBooking.GetMyLiveStreamsSummary, Description = EventSwaggerOperationDocs.ParticipantBooking.GetMyLiveStreamsDescription)]
        public async Task<IActionResult> GetMyLiveStreams([FromQuery] int id)
        {
            return ApiResultArgs(await liveStreamService.GetMyLiveStreamsAsync(id), APIHttpType.HttpGet);
        }

        /// <summary>
        /// Returns one page of the participant's bookings.
        /// </summary>
        /// <remarks>
        /// Purpose: The My Events page.
        /// Request Flow: Client API GET -> ParticipantBookingController.GetMyBookings() -> IBookingService.GetMyBookingListAsync() -> Database.
        /// Validation Details: ParticipantPageQueryDTOValidator runs before the action; the Participant scheme validates the token.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls IBookingService.GetMyBookingListAsync().
        /// Response Details: Standard ResultArgs holding a PagedResult of MyBookingResult with status 200, or 400, 401, 500.
        /// </remarks>
        /// <param name="query">The page.</param>
        /// <returns>The page and the total count.</returns>
        /// <response code="200">The page.</response>
        /// <response code="400">The query values are invalid.</response>
        /// <response code="401">No valid participant token.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpGet]
        [ActionName(ApiActionName.Event.GetMyBookings)]
        [SwaggerOperation(Summary = EventSwaggerOperationDocs.ParticipantBooking.GetMyBookingsSummary, Description = EventSwaggerOperationDocs.ParticipantBooking.GetMyBookingsDescription)]
        public async Task<IActionResult> GetMyBookings([FromQuery] ParticipantPageQueryDTO query)
        {
            return ApiResultArgs(await service.GetMyBookingListAsync(query), APIHttpType.HttpGet);
        }

        /// <summary>
        /// Returns one booking of the participant.
        /// </summary>
        /// <remarks>
        /// Purpose: The booking confirmation, a booking of My Events and the Edit My Details form.
        /// Request Flow: Client API GET -> ParticipantBookingController.GetMyBookingById() -> IBookingService.GetMyBookingAsync() -> Database.
        /// Validation Details: The Participant scheme validates the token.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls IBookingService.GetMyBookingAsync().
        /// Response Details: Standard ResultArgs holding a BookingDetailResult with status 200, or 401, 404, 500.
        /// </remarks>
        /// <param name="id">The booking identifier.</param>
        /// <returns>The booking.</returns>
        /// <response code="200">The booking.</response>
        /// <response code="401">No valid participant token.</response>
        /// <response code="404">No such booking of the participant.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpGet]
        [ActionName(ApiActionName.Event.GetMyBookingById)]
        [SwaggerOperation(Summary = EventSwaggerOperationDocs.ParticipantBooking.GetMyBookingByIdSummary, Description = EventSwaggerOperationDocs.ParticipantBooking.GetMyBookingByIdDescription)]
        public async Task<IActionResult> GetMyBookingById([FromQuery] int id)
        {
            return ApiResultArgs(await service.GetMyBookingAsync(id), APIHttpType.HttpGet);
        }

        #endregion GET Methods

        #region POST Methods

        /// <summary>
        /// Books tickets of an event for the signed-in participant.
        /// </summary>
        /// <remarks>
        /// Purpose: Complete Registration of the checkout.
        /// Request Flow: Client API POST -> ParticipantBookingController.SaveBooking() -> IBookingService.SaveBookingAsync() -> Database and mail.
        /// Validation Details: BookingDTOValidator runs before the action; the Participant scheme validates the token.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls IBookingService.SaveBookingAsync().
        /// Response Details: Standard ResultArgs holding a BookingDetailResult with status 201, or 400, 401, 403, 404, 409, 422, 500.
        /// </remarks>
        /// <param name="eventId">The event identifier.</param>
        /// <param name="input">The ticket lines and the attendees.</param>
        /// <returns>The booking.</returns>
        /// <response code="201">Booked.</response>
        /// <response code="400">The body is invalid.</response>
        /// <response code="401">No valid participant token.</response>
        /// <response code="403">The e-mail address must be verified first (when required).</response>
        /// <response code="404">No such event.</response>
        /// <response code="409">The event is Completed, registration is closed, or not enough tickets are left.</response>
        /// <response code="422">A ticket is not on sale, a quantity is outside the order limits, or the attendees or answers are not valid.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpPost]
        [ActionName(ApiActionName.Event.SaveBooking)]
        [SwaggerOperation(Summary = EventSwaggerOperationDocs.ParticipantBooking.SaveBookingSummary, Description = EventSwaggerOperationDocs.ParticipantBooking.SaveBookingDescription)]
        public async Task<IActionResult> SaveBooking([FromQuery] int eventId, [FromBody] BookingDTO input)
        {
            return ApiResultArgs(await service.SaveBookingAsync(eventId, input), APIHttpType.HttpPost);
        }

        /// <summary>
        /// Starts the payment of a booking of the participant that waits for payment.
        /// </summary>
        /// <remarks>
        /// Purpose: Pay Now of the booking confirmation.
        /// Request Flow: Client API POST -> ParticipantBookingController.StartPayment() -> IBookingService.StartPaymentAsync() -> Database and the payment provider.
        /// Validation Details: The Participant scheme validates the token.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls IBookingService.StartPaymentAsync().
        /// Response Details: Standard ResultArgs holding the payment page address with status 200, or 401, 404, 409, 500.
        /// </remarks>
        /// <param name="id">The booking identifier.</param>
        /// <returns>The payment page address.</returns>
        /// <response code="200">The payment page address.</response>
        /// <response code="401">No valid participant token.</response>
        /// <response code="404">No such booking of the participant.</response>
        /// <response code="409">The booking does not wait for payment, or no payment provider is set up.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpPost]
        [ActionName(ApiActionName.Event.StartPayment)]
        [SwaggerOperation(Summary = EventSwaggerOperationDocs.ParticipantBooking.StartPaymentSummary, Description = EventSwaggerOperationDocs.ParticipantBooking.StartPaymentDescription)]
        public async Task<IActionResult> StartPayment([FromQuery] int id)
        {
            return ApiResultArgs(await service.StartPaymentAsync(id), APIHttpType.HttpPost);
        }

        /// <summary>
        /// Takes the result the payment provider sent back and confirms the booking when it was paid.
        /// </summary>
        /// <remarks>
        /// Purpose: The payment return page of the portal.
        /// Request Flow: Client API POST -> ParticipantBookingController.CompletePayment() -> IBookingService.CompletePaymentAsync() -> Database.
        /// Validation Details: The Participant scheme validates the token; PaymentReturnDTOValidator checks the values.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls IBookingService.CompletePaymentAsync().
        /// Response Details: Standard ResultArgs holding the booking identifier with status 200, or 400, 401, 404, 409, 500.
        /// </remarks>
        /// <param name="input">What the provider sent back.</param>
        /// <returns>The booking identifier.</returns>
        /// <response code="200">The payment was received and the booking is Confirmed.</response>
        /// <response code="400">The values are not valid.</response>
        /// <response code="401">No valid participant token.</response>
        /// <response code="404">No such payment of the participant.</response>
        /// <response code="409">The payment was not completed, was already closed or does not match the booking.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpPost]
        [ActionName(ApiActionName.Event.CompletePayment)]
        [SwaggerOperation(Summary = EventSwaggerOperationDocs.ParticipantBooking.CompletePaymentSummary, Description = EventSwaggerOperationDocs.ParticipantBooking.CompletePaymentDescription)]
        public async Task<IActionResult> CompletePayment([FromBody] PaymentReturnDTO input)
        {
            return ApiResultArgs(await service.CompletePaymentAsync(input), APIHttpType.HttpPost);
        }

        #endregion POST Methods

        #region PUT Methods

        /// <summary>
        /// Replaces the names and answers of the attendees of a booking of the participant.
        /// </summary>
        /// <remarks>
        /// Purpose: Edit My Details.
        /// Request Flow: Client API PUT -> ParticipantBookingController.UpdateAttendees() -> IBookingService.UpdateAttendeesAsync() -> Database.
        /// Validation Details: BookingAttendeesDTOValidator runs before the action; the Participant scheme validates the token.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls IBookingService.UpdateAttendeesAsync().
        /// Response Details: Standard ResultArgs with status 200, or 400, 401, 404, 409, 422, 500.
        /// </remarks>
        /// <param name="id">The booking identifier.</param>
        /// <param name="input">Every attendee of the booking.</param>
        /// <returns>The outcome.</returns>
        /// <response code="200">Updated.</response>
        /// <response code="400">The body is invalid.</response>
        /// <response code="401">No valid participant token.</response>
        /// <response code="404">No such booking of the participant.</response>
        /// <response code="409">The event is Completed.</response>
        /// <response code="422">The attendees or answers are not valid.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpPut]
        [ActionName(ApiActionName.Event.UpdateAttendees)]
        [SwaggerOperation(Summary = EventSwaggerOperationDocs.ParticipantBooking.UpdateAttendeesSummary, Description = EventSwaggerOperationDocs.ParticipantBooking.UpdateAttendeesDescription)]
        public async Task<IActionResult> UpdateAttendees([FromQuery] int id, [FromBody] BookingAttendeesDTO input)
        {
            return ApiResultArgs(await service.UpdateAttendeesAsync(id, input), APIHttpType.HttpPut);
        }

        #endregion PUT Methods
    }
}
