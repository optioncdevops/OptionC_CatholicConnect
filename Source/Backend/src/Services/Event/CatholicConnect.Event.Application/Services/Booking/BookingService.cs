namespace CatholicConnect.Event.Application.Services.Booking
{
    /// <summary>
    /// Business-logic implementation of IBookingService for the Event microservice.
    /// Service Responsibility:
    /// - Owns the ResultArgs responses of the participant's bookings and of the staff orders list; the order is priced and numbered by the server (decision P5-7),
    ///   a paid booking stays Pending Payment until a payment provider confirms it (EV6), and the booking mail goes through the shared mail service (off: logged).
    ///   The participant is UserContextData.UserId of a participant token; the parish of the orders is UserContextData.ParishId of a staff token.
    /// </summary>
    public class BookingService(IBookingRepository repository, IParticipantRepository participantRepository, IPaymentGateway paymentGateway, ISmtpMailService mailService, IOptions<EventPortalSetting> portal, UserContextData userContext, ILogger<BookingService> logger): IBookingService
    {
        #region GET Methods

        /// <summary>
        /// Returns one page of the participant's bookings.
        /// </summary>
        /// <remarks>
        /// Purpose: The My Events page.
        /// Request Flow: ParticipantBookingController.GetMyBookings() -> BookingService.GetMyBookingListAsync() -> IBookingRepository.GetMyBookingListAsync().
        /// Validation Details: ParticipantPageQueryDTOValidator ran before the action; the request must carry a participant.
        /// Business Logic: An empty page is a normal answer.
        /// Repository Interaction: Calls IBookingRepository.GetMyBookingListAsync().
        /// Response Details: Success with "Data retrieved successfully." and the page; UnAuthorized; InternalServerError (logged).
        /// </remarks>
        /// <param name="query">The page.</param>
        /// <returns>ResultArgs containing the page.</returns>
        public async Task<ResultArgs> GetMyBookingListAsync(ParticipantPageQueryDTO query)
        {
            ArgumentNullException.ThrowIfNull(query);
            var result = new ResultArgs();
            try
            {
                if (userContext.UserId <= 0)
                {
                    result.StatusCode = ErrorCodes.UnAuthorized;
                    result.StatusMessage = ErrorMessages.UnAuthorized;
                }
                else
                {
                    result.ResultData = await repository.GetMyBookingListAsync(query);
                    result.StatusCode = ErrorCodes.Success;
                    result.StatusMessage = ErrorMessages.DataRetrievedSuccessfully;
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, EventLogMessages.BookingFailed, nameof(GetMyBookingListAsync), 0, 0, userContext.UserId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        /// <summary>
        /// Returns one booking of the participant.
        /// </summary>
        /// <remarks>
        /// Purpose: The booking confirmation, a booking of My Events and the Edit My Details form.
        /// Request Flow: ParticipantBookingController.GetMyBookingById() -> BookingService.GetMyBookingAsync() -> IBookingRepository.GetMyBookingAsync().
        /// Validation Details: The request must carry a participant.
        /// Business Logic: A booking of another participant answers NotFound "No record found.".
        /// Repository Interaction: Calls IBookingRepository.GetMyBookingAsync().
        /// Response Details: Success with a BookingDetailResult; UnAuthorized; NotFound; InternalServerError (logged).
        /// </remarks>
        /// <param name="id">The booking identifier.</param>
        /// <returns>ResultArgs containing the booking.</returns>
        public async Task<ResultArgs> GetMyBookingAsync(int id)
        {
            var result = new ResultArgs();
            try
            {
                if (userContext.UserId <= 0)
                {
                    result.StatusCode = ErrorCodes.UnAuthorized;
                    result.StatusMessage = ErrorMessages.UnAuthorized;
                }
                else
                {
                    var booking = await repository.GetMyBookingAsync(id);
                    result.StatusCode = booking is null ? ErrorCodes.NotFound : ErrorCodes.Success;
                    result.StatusMessage = booking is null ? ErrorMessages.NoRecordFound : ErrorMessages.DataRetrievedSuccessfully;
                    result.ResultData = booking;
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, EventLogMessages.BookingFailed, nameof(GetMyBookingAsync), id, 0, userContext.UserId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        /// <summary>
        /// Returns one page of the orders of an event of the signed-in staff user's parish.
        /// </summary>
        /// <remarks>
        /// Purpose: The staff Orders page.
        /// Request Flow: OrderController.GetOrders() -> BookingService.GetOrderListAsync() -> IBookingRepository.GetOrderListAsync().
        /// Validation Details: EventContentQueryDTOValidator ran before the action; FeatureAccessFilter checked the right; the request must carry a user.
        /// Business Logic: An event of another parish (no header) answers NotFound "No record found.".
        /// Repository Interaction: Calls IBookingRepository.GetOrderListAsync().
        /// Response Details: Success with an OrderPage; UnAuthorized; NotFound; InternalServerError (logged).
        /// </remarks>
        /// <param name="query">The event, paging, search and sort values.</param>
        /// <returns>ResultArgs containing the page.</returns>
        public async Task<ResultArgs> GetOrderListAsync(EventContentQueryDTO query)
        {
            ArgumentNullException.ThrowIfNull(query);
            var result = new ResultArgs();
            try
            {
                if (userContext.UserId <= 0)
                {
                    result.StatusCode = ErrorCodes.UnAuthorized;
                    result.StatusMessage = ErrorMessages.UnAuthorized;
                }
                else
                {
                    var page = await repository.GetOrderListAsync(query);
                    result.StatusCode = page is null ? ErrorCodes.NotFound : ErrorCodes.Success;
                    result.StatusMessage = page is null ? ErrorMessages.NoRecordFound : ErrorMessages.DataRetrievedSuccessfully;
                    result.ResultData = page;
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, EventLogMessages.GetOrdersFailed, query.EventId, userContext.UserId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        #endregion GET Methods

        #region POST Methods

        /// <summary>
        /// Books tickets of an event for the signed-in participant.
        /// </summary>
        /// <remarks>
        /// Purpose: Complete Registration of the checkout.
        /// Request Flow: ParticipantBookingController.SaveBooking() -> BookingService.SaveBookingAsync() -> IBookingRepository.AddBookingAsync(), GetMyBookingAsync(),
        /// ISmtpMailService.SendMailAsync().
        /// Validation Details: BookingDTOValidator ran before the action; the request must carry a participant.
        /// Business Logic: The participant of the token must still exist: the profile is read first and a token of a deleted or inactive account answers
        /// UnAuthorized with nothing booked (the order would otherwise fail on the foreign key to the participant). When EventPortal:RequireVerifiedEmail is on, an
        /// unverified participant answers Forbidden "Please verify your email address before booking."; a paid ticket of an event whose organisation has no active payment key (dbo.OrganizationPayment) answers Conflict "Online payment is not set up for this event, so paid tickets cannot be booked." with nothing booked; the procedure checks the sale rules, prices and numbers the order; the saved booking is read back and its mail (EventMailContents.BookingBody,
        /// values HTML-encoded) is handed to the mail service, a mail not sent is logged. The codes of the procedure map to: 0 NotFound; -6 Conflict (Completed);
        /// -15 Conflict (registration closed); -17 Conflict (sold out); -14, -16, -18, -19, -20 UnprocessableEntity with their messages.
        /// Repository Interaction: Calls IParticipantRepository.GetProfileAsync(), IBookingRepository.AddBookingAsync() and GetMyBookingAsync().
        /// Response Details: Created with the BookingDetailResult and "Your booking is confirmed." (free) or "Your booking is saved and waits for payment."; UnAuthorized;
        /// Forbidden; NotFound; Conflict; UnprocessableEntity; InternalServerError (logged).
        /// </remarks>
        /// <param name="eventId">The event identifier.</param>
        /// <param name="input">The ticket lines and the attendees.</param>
        /// <returns>ResultArgs containing the booking.</returns>
        public async Task<ResultArgs> SaveBookingAsync(int eventId, BookingDTO input)
        {
            ArgumentNullException.ThrowIfNull(input);
            var result = new ResultArgs();
            try
            {
                var profile = userContext.UserId > 0 ? await participantRepository.GetProfileAsync() : null;
                if (userContext.UserId <= 0 || profile is null)
                {
                    result.StatusCode = ErrorCodes.UnAuthorized;
                    result.StatusMessage = ErrorMessages.UnAuthorized;
                }
                else if (portal.Value.RequireVerifiedEmail && !profile.IsEmailVerified)
                {
                    result.StatusCode = ErrorCodes.Forbidden;
                    result.StatusMessage = EventMessages.EmailNotVerified;
                }
                else if (await repository.HasUnpayableTicketAsync(eventId, input))
                {
                    result.StatusCode = ErrorCodes.Conflict;
                    result.StatusMessage = EventMessages.PaidTicketNotPayable;
                }
                else
                {
                    var saved = await repository.AddBookingAsync(eventId, input);
                    var booking = saved.Result > 0 ? await repository.GetMyBookingAsync(saved.Result) : null;
                    if (booking is not null)
                    {
                        bool confirmed = booking.Status == (int)BookingStatus.Confirmed;
                        string subject = string.Format(CultureInfo.InvariantCulture, EventMailContents.BookingSubject, booking.EventName);
                        string body = string.Format(CultureInfo.InvariantCulture, EventMailContents.BookingBody, WebUtility.HtmlEncode(booking.ParticipantFirstName), booking.BookingCode, WebUtility.HtmlEncode(booking.EventName), booking.TotalAmount.ToString("0.00", CultureInfo.InvariantCulture), confirmed ? EventMailContents.BookingStatusConfirmed : EventMailContents.BookingStatusPending);
                        if (!await mailService.SendMailAsync(subject, body, booking.ParticipantEmail))
                        {
                            AppLogger.LogWarning(logger, null, EventLogMessages.BookingMailNotSent, booking.Id);
                        }

                        result.StatusCode = ErrorCodes.Created;
                        result.StatusMessage = confirmed ? EventMessages.BookingConfirmed : EventMessages.BookingPendingPayment;
                        result.ResultData = booking;
                    }
                    else
                    {
                        (result.StatusCode, result.StatusMessage) = (BookingSaveStatus)saved.Result switch
                        {
                            BookingSaveStatus.NotFound => (ErrorCodes.NotFound, ErrorMessages.NoRecordFound),
                            BookingSaveStatus.Completed => (ErrorCodes.Conflict, EventMessages.EventCompleted),
                            BookingSaveStatus.RegistrationClosed => (ErrorCodes.Conflict, EventMessages.RegistrationClosed),
                            BookingSaveStatus.SoldOut => (ErrorCodes.Conflict, EventMessages.TicketsSoldOut),
                            BookingSaveStatus.QuantityOutsideOrder => (ErrorCodes.UnprocessableEntity, EventMessages.PreviewQuantityOutsideOrder),
                            BookingSaveStatus.TicketNotOnSale => (ErrorCodes.UnprocessableEntity, EventMessages.TicketNotOnSale),
                            BookingSaveStatus.AnswerMissing => (ErrorCodes.UnprocessableEntity, EventMessages.AnswerMissing),
                            BookingSaveStatus.AnswerInvalid => (ErrorCodes.UnprocessableEntity, EventMessages.AnswerInvalid),
                            BookingSaveStatus.AttendeesMismatch => (ErrorCodes.UnprocessableEntity, EventMessages.AttendeesMismatch),
                            BookingSaveStatus.Done or BookingSaveStatus.AlreadyCancelled => (ErrorCodes.InternalServerError, ErrorMessages.SaveFailed),
                            _ => (ErrorCodes.InternalServerError, ErrorMessages.SaveFailed)
                        };
                    }
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, EventLogMessages.BookingFailed, nameof(SaveBookingAsync), 0, eventId, userContext.UserId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        /// <summary>
        /// Charges the card the participant typed for a booking that waits for payment and confirms the booking when the provider approves.
        /// </summary>
        /// <remarks>
        /// Purpose: Pay Now of the booking confirmation.
        /// Request Flow: ParticipantBookingController.PayBooking() -> BookingService.PayBookingAsync() -> IBookingRepository.StartPaymentAsync(), IPaymentGateway.ChargeCardAsync(),
        /// IBookingRepository.CompletePaymentAsync(), GetMyBookingAsync().
        /// Validation Details: CardPaymentDTOValidator ran before the action; the request must carry a participant who still exists (the profile is read first, a deleted or inactive
        /// account answers UnAuthorized).
        /// Business Logic: Without a provider (IPaymentGateway.IsConfigured false) the request is logged and answers Conflict "Online payment is not available yet. The booking
        /// stays pending payment." with nothing written. Otherwise the procedure writes a Started payment of the stored total (0 NotFound for a booking of another participant; -6
        /// Conflict, the event is Completed; -21 Conflict "This booking does not wait for payment."), the gateway charges the card with that amount and the payer's e-mail, and the
        /// server completes the payment from the provider's answer: Approved passes result code 0 and the provider's reference (the procedure confirms the booking and checks the
        /// stored amount), every other outcome passes a non-zero code so the payment is closed as failed and the booking stays Pending Payment (Declined and NotAccepted answer
        /// Conflict with their own message, Unavailable answers ServiceUnavailable). A provider that cannot be reached (HttpRequestException, TaskCanceledException) is logged
        /// without its text and answered as Unavailable after the payment is closed. The card and the provider's text are never logged or returned.
        /// Repository Interaction: Calls IBookingRepository.StartPaymentAsync(), CompletePaymentAsync() and GetMyBookingAsync().
        /// Response Details: Success with the refreshed BookingDetailResult and "Payment received. Your booking is confirmed."; UnAuthorized; NotFound; Conflict;
        /// ServiceUnavailable; InternalServerError (logged).
        /// </remarks>
        /// <param name="id">The booking identifier.</param>
        /// <param name="input">The card.</param>
        /// <returns>ResultArgs with the outcome.</returns>
        public async Task<ResultArgs> PayBookingAsync(int id, CardPaymentDTO input)
        {
            ArgumentNullException.ThrowIfNull(input);
            var result = new ResultArgs();
            try
            {
                var profile = userContext.UserId > 0 ? await participantRepository.GetProfileAsync() : null;
                if (userContext.UserId <= 0 || profile is null)
                {
                    result.StatusCode = ErrorCodes.UnAuthorized;
                    result.StatusMessage = ErrorMessages.UnAuthorized;
                }
                else if (!paymentGateway.IsConfigured)
                {
                    AppLogger.LogWarning(logger, null, EventLogMessages.PaymentNotConfigured, id);
                    result.StatusCode = ErrorCodes.Conflict;
                    result.StatusMessage = EventMessages.PaymentNotAvailable;
                }
                else
                {
                    var start = await repository.StartPaymentAsync(id);
                    if (start.Result <= 0)
                    {
                        (result.StatusCode, result.StatusMessage) = (PaymentStartStatus)start.Result switch
                        {
                            PaymentStartStatus.NotFound => (ErrorCodes.NotFound, ErrorMessages.NoRecordFound),
                            PaymentStartStatus.Completed => (ErrorCodes.Conflict, EventMessages.EventCompleted),
                            PaymentStartStatus.NotPending => (ErrorCodes.Conflict, EventMessages.BookingNeedsNoPayment),
                            _ => (ErrorCodes.InternalServerError, ErrorMessages.InternalServerError)
                        };
                    }
                    else
                    {
                        var charge = new CardChargeDTO { Card = input, PaymentId = start.Result, Amount = start.Amount, OrganizationId = start.OrgId, Email = profile.Email };
                        CardChargeResult charged;
                        try
                        {
                            charged = await paymentGateway.ChargeCardAsync(charge);
                        }
                        catch (Exception ex) when (ex is HttpRequestException or TaskCanceledException)
                        {
                            AppLogger.LogError(logger, null, EventLogMessages.PaymentProviderFailed, start.Result, id);
                            charged = new CardChargeResult { Status = CardChargeStatus.Unavailable };
                        }

                        var completed = await repository.CompletePaymentAsync(new PaymentReturnDTO { PaymentId = start.Result, ProviderReference = charged.ProviderReference, ResultCode = charged.Status == CardChargeStatus.Approved ? PaymentLimits.ResultCodeApproved : (int)charged.Status, ResultDetails = charged.Details, Amount = start.Amount });
                        bool paid = completed.Result is (int)PaymentCompleteStatus.Paid or (int)PaymentCompleteStatus.AlreadyPaid;
                        (result.StatusCode, result.StatusMessage) = paid ? (ErrorCodes.Success, EventMessages.PaymentConfirmed) : charged.Status switch
                        {
                            CardChargeStatus.NotAccepted => (ErrorCodes.Conflict, EventMessages.PaymentCardNotAccepted),
                            CardChargeStatus.Unavailable => (EventErrorCodes.ServiceUnavailable, EventMessages.PaymentProviderUnavailable),
                            CardChargeStatus.Declined => (ErrorCodes.Conflict, EventMessages.CardDeclined),
                            CardChargeStatus.Approved => (ErrorCodes.Conflict, EventMessages.PaymentFailed),
                            _ => (ErrorCodes.Conflict, EventMessages.PaymentFailed)
                        };
                        result.ResultData = paid ? await repository.GetMyBookingAsync(completed.BookingId) : null;
                    }
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, EventLogMessages.BookingFailed, nameof(PayBookingAsync), id, 0, userContext.UserId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        #endregion POST Methods

        #region PUT Methods

        /// <summary>
        /// Replaces the names and answers of the attendees of a booking of the participant.
        /// </summary>
        /// <remarks>
        /// Purpose: Edit My Details.
        /// Request Flow: ParticipantBookingController.UpdateAttendees() -> BookingService.UpdateAttendeesAsync() -> IBookingRepository.UpdateAttendeesAsync().
        /// Validation Details: BookingAttendeesDTOValidator ran before the action; the request must carry a participant.
        /// Business Logic: Tickets and amounts never change (P5-12). The codes map to: 0 NotFound; -6 Conflict (Completed); -18, -19, -20 UnprocessableEntity.
        /// Repository Interaction: Calls IBookingRepository.UpdateAttendeesAsync().
        /// Response Details: Success with "Updated successfully."; UnAuthorized; NotFound; Conflict; UnprocessableEntity; InternalServerError (logged).
        /// </remarks>
        /// <param name="id">The booking identifier.</param>
        /// <param name="input">Every attendee of the booking.</param>
        /// <returns>ResultArgs with the outcome.</returns>
        public async Task<ResultArgs> UpdateAttendeesAsync(int id, BookingAttendeesDTO input)
        {
            ArgumentNullException.ThrowIfNull(input);
            var result = new ResultArgs();
            try
            {
                if (userContext.UserId <= 0)
                {
                    result.StatusCode = ErrorCodes.UnAuthorized;
                    result.StatusMessage = ErrorMessages.UnAuthorized;
                }
                else
                {
                    var outcome = await repository.UpdateAttendeesAsync(id, input);
                    (result.StatusCode, result.StatusMessage) = (BookingSaveStatus)outcome.Result switch
                    {
                        BookingSaveStatus.Done => (ErrorCodes.Success, ErrorMessages.UpdatedSuccessfully),
                        BookingSaveStatus.NotFound => (ErrorCodes.NotFound, ErrorMessages.NoRecordFound),
                        BookingSaveStatus.Completed => (ErrorCodes.Conflict, EventMessages.EventCompleted),
                        BookingSaveStatus.AnswerMissing => (ErrorCodes.UnprocessableEntity, EventMessages.AnswerMissing),
                        BookingSaveStatus.AnswerInvalid => (ErrorCodes.UnprocessableEntity, EventMessages.AnswerInvalid),
                        BookingSaveStatus.AttendeesMismatch => (ErrorCodes.UnprocessableEntity, EventMessages.AttendeesMismatch),
                        BookingSaveStatus.QuantityOutsideOrder or BookingSaveStatus.RegistrationClosed or BookingSaveStatus.TicketNotOnSale or BookingSaveStatus.SoldOut or BookingSaveStatus.AlreadyCancelled => (ErrorCodes.InternalServerError, ErrorMessages.SaveFailed),
                        _ => (ErrorCodes.InternalServerError, ErrorMessages.SaveFailed)
                    };
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, EventLogMessages.BookingFailed, nameof(UpdateAttendeesAsync), id, 0, userContext.UserId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        /// <summary>
        /// Cancels a booking of an event of the signed-in staff user's parish.
        /// </summary>
        /// <remarks>
        /// Purpose: The Cancel action of the staff Orders page (defect D77).
        /// Request Flow: OrderController.CancelOrder() -> BookingService.CancelOrderAsync() -> IBookingRepository.CancelOrderAsync().
        /// Validation Details: FeatureAccessFilter checked the right; the request must carry a user.
        /// Business Logic: The codes map to: 1 Success; 0 NotFound; -6 Conflict (event completed); -21 Conflict (already cancelled).
        /// Repository Interaction: Calls IBookingRepository.CancelOrderAsync().
        /// Response Details: Success with "Booking cancelled successfully."; UnAuthorized; NotFound; Conflict; InternalServerError (logged).
        /// </remarks>
        /// <param name="id">The booking identifier.</param>
        /// <returns>ResultArgs with the outcome.</returns>
        public async Task<ResultArgs> CancelOrderAsync(int id)
        {
            var result = new ResultArgs();
            try
            {
                if (userContext.UserId <= 0)
                {
                    result.StatusCode = ErrorCodes.UnAuthorized;
                    result.StatusMessage = ErrorMessages.UnAuthorized;
                }
                else
                {
                    var outcome = await repository.CancelOrderAsync(id);
                    (result.StatusCode, result.StatusMessage) = (BookingSaveStatus)outcome.Result switch
                    {
                        BookingSaveStatus.Done => (ErrorCodes.Success, EventMessages.BookingCancelled),
                        BookingSaveStatus.NotFound => (ErrorCodes.NotFound, ErrorMessages.NoRecordFound),
                        BookingSaveStatus.Completed => (ErrorCodes.Conflict, EventMessages.EventCompleted),
                        BookingSaveStatus.AlreadyCancelled => (ErrorCodes.Conflict, EventMessages.BookingAlreadyCancelled),
                        BookingSaveStatus.QuantityOutsideOrder or BookingSaveStatus.RegistrationClosed or BookingSaveStatus.TicketNotOnSale or BookingSaveStatus.SoldOut or BookingSaveStatus.AnswerMissing or BookingSaveStatus.AnswerInvalid or BookingSaveStatus.AttendeesMismatch => (ErrorCodes.InternalServerError, ErrorMessages.SaveFailed),
                        _ => (ErrorCodes.InternalServerError, ErrorMessages.SaveFailed)
                    };
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, EventLogMessages.BookingFailed, nameof(CancelOrderAsync), id, 0, userContext.UserId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        #endregion PUT Methods
    }
}
