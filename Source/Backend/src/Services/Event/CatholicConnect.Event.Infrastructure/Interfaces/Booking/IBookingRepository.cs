namespace CatholicConnect.Event.Infrastructure.Interfaces.Booking
{
    /// <summary>
    /// Repository interface for the bookings of the public portal and the staff orders list in the Event microservice.
    /// Repository Responsibility:
    /// - Declares the calls of Event.usp_Booking_Manage used by BookingService; the participant is UserContextData.UserId of a participant token, the parish is
    ///   UserContextData.ParishId of a staff token; never a value of the request.
    /// </summary>
    public interface IBookingRepository
    {
        #region GET Methods

        /// <summary>
        /// Reads one page of the participant's bookings, newest first.
        /// </summary>
        /// <remarks>
        /// Purpose: The My Events page of the portal.
        /// Request Flow: IBookingService.GetMyBookingListAsync() -> IBookingRepository.GetMyBookingListAsync() -> SQL Server.
        /// Validation Details: None; the query DTO was validated before the action ran.
        /// Business Logic: Passes the page as given; the page and the total count are read in one round trip.
        /// Repository Interaction: Runs StoredProcedure.BookingManage with ActionId DefaultNumber.Two (my bookings) through IDapperHandler.QueryMultipleAsync.
        /// Response Details: A PagedResult of MyBookingResult.
        /// </remarks>
        /// <param name="query">The page.</param>
        /// <returns>The page and the total count.</returns>
        Task<PagedResult<MyBookingResult>> GetMyBookingListAsync(ParticipantPageQueryDTO query);

        /// <summary>
        /// Reads one booking of the participant with its lines, attendees, answers and the questions of the event.
        /// </summary>
        /// <remarks>
        /// Purpose: The booking confirmation, a booking of My Events and the Edit My Details form.
        /// Request Flow: IBookingService.GetMyBookingAsync() -> IBookingRepository.GetMyBookingAsync() -> SQL Server.
        /// Validation Details: None.
        /// Business Logic: A booking of another participant has no header row and answers null; the answers are attached to their attendees.
        /// Repository Interaction: Runs StoredProcedure.BookingManage with ActionId DefaultNumber.Three (my booking) through IDapperHandler.QueryMultipleAsync.
        /// Response Details: A BookingDetailResult, or null.
        /// </remarks>
        /// <param name="id">The booking identifier.</param>
        /// <returns>The booking, or null.</returns>
        Task<BookingDetailResult?> GetMyBookingAsync(int id);

        /// <summary>
        /// Reads one page of the bookings of an event of the signed-in staff user's parish with the event header.
        /// </summary>
        /// <remarks>
        /// Purpose: The staff Orders page (the legacy View Booking).
        /// Request Flow: IBookingService.GetOrderListAsync() -> IBookingRepository.GetOrderListAsync() -> SQL Server.
        /// Validation Details: None; the query DTO was validated before the action ran.
        /// Business Logic: Passes the paging, search and sort as given; no header row (an event of another parish) answers null.
        /// Repository Interaction: Runs StoredProcedure.BookingManage with ActionId DefaultNumber.Five (orders) through IDapperHandler.QueryMultipleAsync.
        /// Response Details: An OrderPage, or null.
        /// </remarks>
        /// <param name="query">The event, paging, search and sort values.</param>
        /// <returns>The page, or null.</returns>
        Task<OrderPage?> GetOrderListAsync(EventContentQueryDTO query);

        /// <summary>
        /// Tells whether an order holds a paid ticket while the organisation of the event has no payment key.
        /// </summary>
        /// <remarks>
        /// Purpose: Refuses a paid line before anything is booked.
        /// Request Flow: IBookingService.SaveBookingAsync() -> IBookingRepository.HasUnpayableTicketAsync() -> SQL Server.
        /// Validation Details: None.
        /// Business Logic: True when a ticket of the order is paid and the payment settings of the event's organisation have no active key.
        /// Repository Interaction: Runs QueryText.BookingPaidTicketBlocked.
        /// Response Details: True or false.
        /// </remarks>
        /// <param name="eventId">The event identifier.</param>
        /// <param name="input">The ticket lines.</param>
        /// <returns>True when the order cannot be paid online.</returns>
        Task<bool> HasUnpayableTicketAsync(int eventId, BookingDTO input);

        #endregion GET Methods

        #region POST Methods

        /// <summary>
        /// Creates a booking of an event for the signed-in participant.
        /// </summary>
        /// <remarks>
        /// Purpose: Complete Registration of the checkout.
        /// Request Flow: IBookingService.SaveBookingAsync() -> IBookingRepository.AddBookingAsync() -> SQL Server.
        /// Validation Details: Parameter mapping only.
        /// Business Logic: The lines and the attendees go to the procedure as JSON; the procedure checks the sale rules, prices, numbers and stores everything in one
        /// transaction (decisions P5-7 to P5-11).
        /// Repository Interaction: Runs StoredProcedure.BookingManage with ActionId DefaultNumber.One (create) through IDapperHandler.QuerySingleAsync.
        /// Response Details: The outcome row: the new booking identifier, or a BookingSaveStatus.
        /// </remarks>
        /// <param name="eventId">The event identifier.</param>
        /// <param name="input">The ticket lines and the attendees.</param>
        /// <returns>The outcome row.</returns>
        Task<TicketingSaveResult> AddBookingAsync(int eventId, BookingDTO input);

        /// <summary>
        /// Starts the payment of a booking of the participant: writes a Started payment of the stored total.
        /// </summary>
        /// <remarks>
        /// Purpose: Pay Now of the booking confirmation.
        /// Request Flow: IBookingService.PayBookingAsync() -> IBookingRepository.StartPaymentAsync() -> SQL Server.
        /// Validation Details: Parameter mapping only.
        /// Business Logic: The amount is read by the procedure from the booking; nothing about it comes from the client; the booking is not changed.
        /// Repository Interaction: Runs StoredProcedure.PaymentManage with ActionId DefaultNumber.One (start) through IDapperHandler.QuerySingleAsync.
        /// Response Details: The start row: the new payment identifier or a PaymentStartStatus, the amount, the organisation and the booking code.
        /// </remarks>
        /// <param name="bookingId">The booking identifier.</param>
        /// <returns>The start row.</returns>
        Task<PaymentStartResult> StartPaymentAsync(int bookingId);

        /// <summary>
        /// Completes a started payment with what the provider sent back and confirms the booking when it was paid.
        /// </summary>
        /// <remarks>
        /// Purpose: The payment return page of the portal.
        /// Request Flow: IBookingService.PayBookingAsync() -> IBookingRepository.CompletePaymentAsync() -> SQL Server.
        /// Validation Details: Parameter mapping only.
        /// Business Logic: The procedure confirms the booking only for the participant's own Started payment with result 0 and the stored amount, in one transaction.
        /// Repository Interaction: Runs StoredProcedure.PaymentManage with ActionId DefaultNumber.Two (complete) through IDapperHandler.QuerySingleAsync.
        /// Response Details: The outcome row: a PaymentCompleteStatus and the booking identifier.
        /// </remarks>
        /// <param name="input">What the provider sent back.</param>
        /// <returns>The outcome row.</returns>
        Task<PaymentCompleteResult> CompletePaymentAsync(PaymentReturnDTO input);

        #endregion POST Methods

        #region PUT Methods

        /// <summary>
        /// Replaces the names and answers of the attendees of a booking of the participant.
        /// </summary>
        /// <remarks>
        /// Purpose: Edit My Details.
        /// Request Flow: IBookingService.UpdateAttendeesAsync() -> IBookingRepository.UpdateAttendeesAsync() -> SQL Server.
        /// Validation Details: Parameter mapping only.
        /// Business Logic: The attendees go to the procedure as JSON; tickets and amounts never change (decision P5-12).
        /// Repository Interaction: Runs StoredProcedure.BookingManage with ActionId DefaultNumber.Four (update attendees) through IDapperHandler.QuerySingleAsync.
        /// Response Details: The outcome row: 1, or a BookingSaveStatus.
        /// </remarks>
        /// <param name="id">The booking identifier.</param>
        /// <param name="input">Every attendee of the booking.</param>
        /// <returns>The outcome row.</returns>
        Task<TicketingSaveResult> UpdateAttendeesAsync(int id, BookingAttendeesDTO input);

        /// <summary>
        /// Cancels a booking of an event of the signed-in staff user's parish.
        /// </summary>
        /// <remarks>
        /// Purpose: The Cancel action of the staff Orders page (defect D77).
        /// Request Flow: IBookingService.CancelOrderAsync() -> IBookingRepository.CancelOrderAsync() -> SQL Server.
        /// Validation Details: Parameter mapping only.
        /// Business Logic: The parish is UserContextData.ParishId, never a value of the request.
        /// Repository Interaction: Runs StoredProcedure.BookingCancel through IDapperHandler.QuerySingleAsync.
        /// Response Details: The outcome row: 1, or a BookingSaveStatus (0, -6, -21).
        /// </remarks>
        /// <param name="id">The booking identifier.</param>
        /// <returns>The outcome row.</returns>
        Task<TicketingSaveResult> CancelOrderAsync(int id);

        #endregion PUT Methods
    }
}
