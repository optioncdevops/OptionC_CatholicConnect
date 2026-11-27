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
        /// Response Details: Created with the BookingDetailResult and "Your Booking Is Confirmed." or "Your Booking Is Saved And Waits For Payment."; UnAuthorized;
        /// Forbidden; NotFound; Conflict; UnprocessableEntity; InternalServerError (logged).
        /// </remarks>
        /// <param name="eventId">The event identifier.</param>
        /// <param name="input">The ticket lines and the attendees.</param>
        /// <returns>ResultArgs containing the booking.</returns>
        Task<ResultArgs> SaveBookingAsync(int eventId, BookingDTO input);

        /// <summary>
        /// Starts the payment of a booking of the participant that waits for payment.
        /// </summary>
        /// <remarks>
        /// Purpose: Pay Now of the booking confirmation.
        /// Request Flow: ParticipantBookingController.StartPayment() -> IBookingService.StartPaymentAsync() -> IBookingRepository.GetMyBookingAsync(), IPaymentGateway.
        /// Validation Details: The request must carry a participant.
        /// Business Logic: Without a provider (MattMoney:BaseUrl) the answer is Conflict "Online Payment Is Not Available Yet." and nothing is written; otherwise the
        /// procedure writes a Started payment of the stored total (a booking that does not wait for payment answers Conflict) and the provider's payment page address is returned.
        /// The booking is not confirmed here (legacy defect C2).
        /// Repository Interaction: Calls IBookingRepository.StartPaymentAsync().
        /// Response Details: Success with the payment page address; UnAuthorized; NotFound; Conflict; InternalServerError (logged).
        /// </remarks>
        /// <param name="id">The booking identifier.</param>
        /// <returns>ResultArgs with the outcome.</returns>
        Task<ResultArgs> StartPaymentAsync(int id);

        /// <summary>
        /// Takes the result the payment provider sent back and confirms the booking when it was paid.
        /// </summary>
        /// <remarks>
        /// Purpose: The payment return page of the portal.
        /// Request Flow: ParticipantBookingController.CompletePayment() -> IBookingService.CompletePaymentAsync() -> IBookingRepository.CompletePaymentAsync().
        /// Validation Details: PaymentReturnDTOValidator ran before the action; the request must carry a participant.
        /// Business Logic: Only the participant's own started payment with result 0 and the stored amount confirms the booking; a repeated return changes nothing.
        /// Repository Interaction: Calls IBookingRepository.CompletePaymentAsync().
        /// Response Details: Success with the booking identifier and "Payment Received. Your Booking Is Confirmed."; UnAuthorized; NotFound; Conflict with the booking
        /// identifier for a failed or closed payment; InternalServerError (logged).
        /// </remarks>
        /// <param name="input">What the provider sent back.</param>
        /// <returns>ResultArgs with the outcome.</returns>
        Task<ResultArgs> CompletePaymentAsync(PaymentReturnDTO input);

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
        /// Response Details: Success with "Updated Successfully."; UnAuthorized; NotFound; Conflict; UnprocessableEntity; InternalServerError (logged).
        /// </remarks>
        /// <param name="id">The booking identifier.</param>
        /// <param name="input">Every attendee of the booking.</param>
        /// <returns>ResultArgs with the outcome.</returns>
        Task<ResultArgs> UpdateAttendeesAsync(int id, BookingAttendeesDTO input);

        #endregion PUT Methods
    }
}
