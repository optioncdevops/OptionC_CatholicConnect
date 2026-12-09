namespace CatholicConnect.Event.Application.Contracts.Booking
{
    /// <summary>
    /// Service contract of the bookings in the Event microservice: the participant's bookings (create, my events, one booking, edit my details, start a payment) and
    /// the staff orders list of an event (decisions P5-7 to P5-16).
    /// </summary>
    public interface IBookingService
    {
        #region GET Methods

        /// <summary>
        /// Returns one page of the participant's bookings.
        /// </summary>
        /// <remarks>
        /// Purpose: The My Events page.
        /// Request Flow: ParticipantBookingController.GetMyBookings() -> IBookingService.GetMyBookingListAsync() -> IBookingRepository.GetMyBookingListAsync().
        /// Validation Details: ParticipantPageQueryDTOValidator ran before the action; the request must carry a participant.
        /// Business Logic: An empty page is a normal answer.
        /// Repository Interaction: Calls IBookingRepository.GetMyBookingListAsync().
        /// Response Details: Success with the page; UnAuthorized; InternalServerError (logged).
        /// </remarks>
        /// <param name="query">The page.</param>
        /// <returns>ResultArgs containing the page.</returns>
        Task<ResultArgs> GetMyBookingListAsync(ParticipantPageQueryDTO query);

        /// <summary>
        /// Returns one booking of the participant.
        /// </summary>
        /// <remarks>
        /// Purpose: The booking confirmation, a booking of My Events and the Edit My Details form.
        /// Request Flow: ParticipantBookingController.GetMyBookingById() -> IBookingService.GetMyBookingAsync() -> IBookingRepository.GetMyBookingAsync().
        /// Validation Details: The request must carry a participant.
        /// Business Logic: A booking of another participant answers NotFound.
        /// Repository Interaction: Calls IBookingRepository.GetMyBookingAsync().
        /// Response Details: Success with a BookingDetailResult; UnAuthorized; NotFound; InternalServerError (logged).
        /// </remarks>
        /// <param name="id">The booking identifier.</param>
        /// <returns>ResultArgs containing the booking.</returns>
        Task<ResultArgs> GetMyBookingAsync(int id);

        /// <summary>
        /// Returns one page of the orders of an event of the signed-in staff user's parish.
        /// </summary>
        /// <remarks>
        /// Purpose: The staff Orders page.
        /// Request Flow: OrderController.GetOrders() -> IBookingService.GetOrderListAsync() -> IBookingRepository.GetOrderListAsync().
        /// Validation Details: EventContentQueryDTOValidator ran before the action; FeatureAccessFilter checked the right; the request must carry a user.
        /// Business Logic: An event of another parish answers NotFound.
        /// Repository Interaction: Calls IBookingRepository.GetOrderListAsync().
        /// Response Details: Success with an OrderPage; UnAuthorized; NotFound; InternalServerError (logged).
        /// </remarks>
        /// <param name="query">The event, paging, search and sort values.</param>
        /// <returns>ResultArgs containing the page.</returns>
        Task<ResultArgs> GetOrderListAsync(EventContentQueryDTO query);

        #endregion GET Methods

        #region POST Methods

        /// <summary>
        /// Books tickets of an event for the signed-in participant.
        /// </summary>
        /// <remarks>
        /// Purpose: Complete Registration of the checkout.
        /// Request Flow: ParticipantBookingController.SaveBooking() -> IBookingService.SaveBookingAsync() -> IBookingRepository.AddBookingAsync(), ISmtpMailService.
        /// Validation Details: BookingDTOValidator ran before the action; the request must carry a participant.
        /// Business Logic: A token of a participant that no longer exists is refused (UnAuthorized, nothing booked); when EventPortal:RequireVerifiedEmail is on an unverified participant is refused; the server prices the order; a booking mail is handed to
        /// the mail service (off: logged).
        /// Repository Interaction: Calls IParticipantRepository.GetProfileAsync(), IBookingRepository.AddBookingAsync() and GetMyBookingAsync().
        /// Response Details: Created with the BookingDetailResult and "Your booking is confirmed." or "Your booking is saved and waits for payment."; UnAuthorized;
        /// Forbidden; NotFound; Conflict; UnprocessableEntity; InternalServerError (logged).
        /// </remarks>
        /// <param name="eventId">The event identifier.</param>
        /// <param name="input">The ticket lines and the attendees.</param>
        /// <returns>ResultArgs containing the booking.</returns>
        Task<ResultArgs> SaveBookingAsync(int eventId, BookingDTO input);

        /// <summary>
        /// Charges the card the participant typed for a booking that waits for payment and confirms the booking when the provider approves.
        /// </summary>
        /// <remarks>
        /// Purpose: Pay Now of the booking confirmation.
        /// Request Flow: ParticipantBookingController.PayBooking() -> IBookingService.PayBookingAsync() -> IBookingRepository.StartPaymentAsync(), IPaymentGateway.ChargeCardAsync(),
        /// IBookingRepository.CompletePaymentAsync(), GetMyBookingAsync().
        /// Validation Details: CardPaymentDTOValidator ran before the action; the request must carry a participant.
        /// Business Logic: Without a provider the answer is Conflict "Online payment is not available yet." and nothing is written. The procedure starts a payment of the stored
        /// total (a booking that does not wait for payment answers Conflict), the gateway charges the card, and the server completes the payment from the provider's answer: an
        /// approval confirms the booking, a refusal closes the payment as failed and the booking stays pending. Nothing the browser reports decides the outcome (legacy defects
        /// C1 and C2) and the card is never stored, logged or echoed.
        /// Repository Interaction: Calls IBookingRepository.StartPaymentAsync(), CompletePaymentAsync() and GetMyBookingAsync().
        /// Response Details: Success with the refreshed BookingDetailResult and "Payment received. Your booking is confirmed."; UnAuthorized; NotFound; Conflict (not payable,
        /// card declined, organisation without card payments); ServiceUnavailable (provider down); InternalServerError (logged).
        /// </remarks>
        /// <param name="id">The booking identifier.</param>
        /// <param name="input">The card.</param>
        /// <returns>ResultArgs with the outcome.</returns>
        Task<ResultArgs> PayBookingAsync(int id, CardPaymentDTO input);

        #endregion POST Methods

        #region PUT Methods

        /// <summary>
        /// Replaces the names and answers of the attendees of a booking of the participant.
        /// </summary>
        /// <remarks>
        /// Purpose: Edit My Details.
        /// Request Flow: ParticipantBookingController.UpdateAttendees() -> IBookingService.UpdateAttendeesAsync() -> IBookingRepository.UpdateAttendeesAsync().
        /// Validation Details: BookingAttendeesDTOValidator ran before the action; the request must carry a participant.
        /// Business Logic: Tickets and amounts never change; a Completed event answers Conflict.
        /// Repository Interaction: Calls IBookingRepository.UpdateAttendeesAsync().
        /// Response Details: Success with "Updated successfully."; UnAuthorized; NotFound; Conflict; UnprocessableEntity; InternalServerError (logged).
        /// </remarks>
        /// <param name="id">The booking identifier.</param>
        /// <param name="input">Every attendee of the booking.</param>
        /// <returns>ResultArgs with the outcome.</returns>
        Task<ResultArgs> UpdateAttendeesAsync(int id, BookingAttendeesDTO input);

        /// <summary>
        /// Cancels a booking of an event of the signed-in staff user's parish.
        /// </summary>
        /// <remarks>
        /// Purpose: The Cancel action of the staff Orders page (defect D77).
        /// Request Flow: OrderController.CancelOrder() -> IBookingService.CancelOrderAsync() -> IBookingRepository.CancelOrderAsync().
        /// Validation Details: FeatureAccessFilter checked the right; the request must carry a user.
        /// Business Logic: 1 Success "Booking cancelled successfully."; 0 NotFound; -6 Conflict (event completed); -21 Conflict (already cancelled).
        /// Repository Interaction: Calls IBookingRepository.CancelOrderAsync().
        /// Response Details: Success; UnAuthorized; NotFound; Conflict; InternalServerError (logged).
        /// </remarks>
        /// <param name="id">The booking identifier.</param>
        /// <returns>ResultArgs with the outcome.</returns>
        Task<ResultArgs> CancelOrderAsync(int id);

        #endregion PUT Methods
    }
}
