namespace CatholicConnect.Event.Infrastructure.Repositories.Booking
{
    /// <summary>
    /// Dapper (SQL Server) implementation of IBookingRepository for the Event microservice.
    /// Infrastructure Responsibility:
    /// - Calls Event.usp_Booking_Manage through IDapperHandler; the participant (participant token) and the parish (staff token) come from UserContextData; only
    ///   Result DTOs leave this layer.
    /// </summary>
    public class BookingRepository(IDapperHandler dapperHandler, UserContextData userContext): IBookingRepository
    {
        #region GET Methods

        /// <summary>
        /// Reads one page of the participant's bookings, newest first.
        /// </summary>
        /// <remarks>
        /// Purpose: The My Events page of the portal.
        /// Request Flow: IBookingService.GetMyBookingListAsync() -> BookingRepository.GetMyBookingListAsync() -> SQL Server.
        /// Validation Details: None; the query DTO was validated before the action ran.
        /// Business Logic: The participant is UserContextData.UserId; the page and the total count are read in one round trip.
        /// Repository Interaction: Runs StoredProcedure.BookingManage with ActionId DefaultNumber.Two (my bookings) through IDapperHandler.QueryMultipleAsync.
        /// Response Details: A PagedResult of MyBookingResult.
        /// </remarks>
        /// <param name="query">The page.</param>
        /// <returns>The page and the total count.</returns>
        public async Task<PagedResult<MyBookingResult>> GetMyBookingListAsync(ParticipantPageQueryDTO query)
        {
            ArgumentNullException.ThrowIfNull(query);
            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.ActionId, (int)DefaultNumber.Two, DbType.Int32);
            parameters.Add(Params.Common.ParticipantId, userContext.UserId, DbType.Int32);
            parameters.Add(Params.Common.PageNumber, query.PageNumber, DbType.Int32);
            parameters.Add(Params.Common.PageSize, query.PageSize, DbType.Int32);
            var page = await dapperHandler.QueryMultipleAsync(StoredProcedure.BookingManage, parameters, async grid => new PagedResult<MyBookingResult>
            {
                Items = [.. await grid.ReadAsync<MyBookingResult>()],
                TotalCount = await grid.ReadSingleAsync<int>(),
                PageNumber = query.PageNumber,
                PageSize = query.PageSize
            }, CommandType.StoredProcedure);
            return page;
        }

        /// <summary>
        /// Reads one booking of the participant with its lines, attendees, answers and the questions of the event.
        /// </summary>
        /// <remarks>
        /// Purpose: The booking confirmation, a booking of My Events and the Edit My Details form.
        /// Request Flow: IBookingService.GetMyBookingAsync() -> BookingRepository.GetMyBookingAsync() -> SQL Server.
        /// Validation Details: None.
        /// Business Logic: The participant is UserContextData.UserId; the five result sets are read in one round trip and the answers attached to their attendees; no
        /// header row answers null.
        /// Repository Interaction: Runs StoredProcedure.BookingManage with ActionId DefaultNumber.Three (my booking) through IDapperHandler.QueryMultipleAsync.
        /// Response Details: A BookingDetailResult, or null.
        /// </remarks>
        /// <param name="id">The booking identifier.</param>
        /// <returns>The booking, or null.</returns>
        public async Task<BookingDetailResult?> GetMyBookingAsync(int id)
        {
            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.ActionId, (int)DefaultNumber.Three, DbType.Int32);
            parameters.Add(Params.Common.ParticipantId, userContext.UserId, DbType.Int32);
            parameters.Add(Params.Common.BookingId, id, DbType.Int32);
            var booking = await dapperHandler.QueryMultipleAsync(StoredProcedure.BookingManage, parameters, async grid =>
            {
                var header = await grid.ReadFirstOrDefaultAsync<BookingDetailResult>();
                List<BookingItemResult> items = [.. await grid.ReadAsync<BookingItemResult>()];
                List<AttendeeResult> attendees = [.. await grid.ReadAsync<AttendeeResult>()];
                List<AttendeeAnswerResult> answers = [.. await grid.ReadAsync<AttendeeAnswerResult>()];
                List<RegistrationQuestionResult> questions = [.. await grid.ReadAsync<RegistrationQuestionResult>()];
                foreach (var attendee in attendees)
                {
                    attendee.Answers = [.. answers.Where(answer => answer.AttendeeId == attendee.Id)];
                }

                header?.Items = items;
                header?.Attendees = attendees;
                header?.Questions = questions;
                return header;
            }, CommandType.StoredProcedure);
            return booking;
        }

        /// <summary>
        /// Reads one page of the bookings of an event of the signed-in staff user's parish with the event header.
        /// </summary>
        /// <remarks>
        /// Purpose: The staff Orders page.
        /// Request Flow: IBookingService.GetOrderListAsync() -> BookingRepository.GetOrderListAsync() -> SQL Server.
        /// Validation Details: None; the query DTO was validated before the action ran.
        /// Business Logic: The parish is UserContextData.ParishId; passes the paging, search and sort as given; no header row answers null.
        /// Repository Interaction: Runs StoredProcedure.BookingManage with ActionId DefaultNumber.Five (orders) through IDapperHandler.QueryMultipleAsync.
        /// Response Details: An OrderPage, or null.
        /// </remarks>
        /// <param name="query">The event, paging, search and sort values.</param>
        /// <returns>The page, or null.</returns>
        public async Task<OrderPage?> GetOrderListAsync(EventContentQueryDTO query)
        {
            ArgumentNullException.ThrowIfNull(query);
            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.ActionId, (int)DefaultNumber.Five, DbType.Int32);
            parameters.Add(Params.Common.ParishId, userContext.ParishId, DbType.Int32);
            parameters.Add(Params.Common.EventId, query.EventId, DbType.Int32);
            parameters.Add(Params.Common.PageNumber, query.PageNumber, DbType.Int32);
            parameters.Add(Params.Common.PageSize, query.PageSize, DbType.Int32);
            parameters.Add(Params.Common.Search, query.Search, DbType.String, size: Constant.Paging.MaxSearchLength);
            parameters.Add(Params.Common.SortBy, query.SortBy, DbType.AnsiString, size: Constant.Paging.MaxSortByLength);
            parameters.Add(Params.Common.SortDescending, query.SortDescending, DbType.Boolean);
            var page = await dapperHandler.QueryMultipleAsync(StoredProcedure.BookingManage, parameters, async grid =>
            {
                var header = await grid.ReadFirstOrDefaultAsync<OrderPage>();
                var items = await grid.ReadAsync<OrderResult>();
                int total = await grid.ReadSingleAsync<int>();
                header?.Items = [.. items];
                header?.TotalCount = total;
                header?.PageNumber = query.PageNumber;
                header?.PageSize = query.PageSize;
                return header;
            }, CommandType.StoredProcedure);
            return page;
        }

        /// <summary>
        /// Tells whether an order holds a paid ticket while the organisation of the event has no payment key.
        /// </summary>
        /// <remarks>
        /// Purpose: Refuses a paid line before anything is booked.
        /// Request Flow: IBookingService.SaveBookingAsync() -> BookingRepository.HasUnpayableTicketAsync() -> SQL Server.
        /// Validation Details: Parameter mapping only.
        /// Business Logic: True when a ticket of the order is paid and the payment settings of the event's organisation have no active key.
        /// Repository Interaction: Runs QueryText.BookingPaidTicketBlocked through IDapperHandler.QueryFirstOrDefaultAsync.
        /// Response Details: True or false.
        /// </remarks>
        /// <param name="eventId">The event identifier.</param>
        /// <param name="input">The ticket lines.</param>
        /// <returns>True when the order cannot be paid online.</returns>
        public async Task<bool> HasUnpayableTicketAsync(int eventId, BookingDTO input)
        {
            ArgumentNullException.ThrowIfNull(input);
            int[] ticketIds = [.. input.Items.Select(item => item.TicketId)];
            bool blocked = await dapperHandler.QueryFirstOrDefaultAsync<bool>(QueryText.BookingPaidTicketBlocked, new { EventId = eventId, TicketIds = ticketIds }, CommandType.Text);
            return blocked;
        }

        #endregion GET Methods

        #region POST Methods

        /// <summary>
        /// Creates a booking of an event for the signed-in participant.
        /// </summary>
        /// <remarks>
        /// Purpose: Complete Registration of the checkout.
        /// Request Flow: IBookingService.SaveBookingAsync() -> BookingRepository.AddBookingAsync() -> SQL Server.
        /// Validation Details: Parameter mapping only.
        /// Business Logic: The participant is UserContextData.UserId; the lines and the attendees are serialised to JSON (CommonMethods.SerializeObject, the names
        /// the procedure's OPENJSON paths read); no amount, discount or ticket number is sent.
        /// Repository Interaction: Runs StoredProcedure.BookingManage with ActionId DefaultNumber.One (create) through IDapperHandler.QuerySingleAsync.
        /// Response Details: The outcome row: the new booking identifier, or a BookingSaveStatus.
        /// </remarks>
        /// <param name="eventId">The event identifier.</param>
        /// <param name="input">The ticket lines and the attendees.</param>
        /// <returns>The outcome row.</returns>
        public async Task<TicketingSaveResult> AddBookingAsync(int eventId, BookingDTO input)
        {
            ArgumentNullException.ThrowIfNull(input);
            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.ActionId, (int)DefaultNumber.One, DbType.Int32);
            parameters.Add(Params.Common.ParticipantId, userContext.UserId, DbType.Int32);
            parameters.Add(Params.Common.EventId, eventId, DbType.Int32);
            parameters.Add(Params.ParticipantBooking.Items, CommonMethods.SerializeObject(input.Items), DbType.String, size: -1);
            parameters.Add(Params.ParticipantBooking.Attendees, CommonMethods.SerializeObject(input.Attendees), DbType.String, size: -1);
            var outcome = await dapperHandler.QuerySingleAsync<TicketingSaveResult>(StoredProcedure.BookingManage, parameters, CommandType.StoredProcedure);
            return outcome;
        }

        /// <summary>
        /// Starts the payment of a booking of the participant: writes a Started payment of the stored total.
        /// </summary>
        /// <remarks>
        /// Purpose: Pay Now of the booking confirmation.
        /// Request Flow: IBookingService.PayBookingAsync() -> BookingRepository.StartPaymentAsync() -> SQL Server.
        /// Validation Details: Parameter mapping only.
        /// Business Logic: The participant is UserContextData.UserId; the amount is read by the procedure from the booking; the booking is not changed.
        /// Repository Interaction: Runs StoredProcedure.PaymentManage with ActionId DefaultNumber.One (start) through IDapperHandler.QuerySingleAsync.
        /// Response Details: The start row: the new payment identifier or a PaymentStartStatus, the amount, the organisation and the booking code.
        /// </remarks>
        /// <param name="bookingId">The booking identifier.</param>
        /// <returns>The start row.</returns>
        public async Task<PaymentStartResult> StartPaymentAsync(int bookingId)
        {
            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.ActionId, (int)DefaultNumber.One, DbType.Int32);
            parameters.Add(Params.Common.ParticipantId, userContext.UserId, DbType.Int32);
            parameters.Add(Params.Common.BookingId, bookingId, DbType.Int32);
            var start = await dapperHandler.QuerySingleAsync<PaymentStartResult>(StoredProcedure.PaymentManage, parameters, CommandType.StoredProcedure);
            return start;
        }

        /// <summary>
        /// Completes a started payment with what the provider sent back and confirms the booking when it was paid.
        /// </summary>
        /// <remarks>
        /// Purpose: The payment return page of the portal.
        /// Request Flow: IBookingService.PayBookingAsync() -> BookingRepository.CompletePaymentAsync() -> SQL Server.
        /// Validation Details: Parameter mapping only.
        /// Business Logic: The participant is UserContextData.UserId; the procedure confirms the booking only for the participant's own Started payment with result 0 and the stored amount.
        /// Repository Interaction: Runs StoredProcedure.PaymentManage with ActionId DefaultNumber.Two (complete) through IDapperHandler.QuerySingleAsync.
        /// Response Details: The outcome row: a PaymentCompleteStatus and the booking identifier.
        /// </remarks>
        /// <param name="input">What the provider sent back.</param>
        /// <returns>The outcome row.</returns>
        public async Task<PaymentCompleteResult> CompletePaymentAsync(PaymentReturnDTO input)
        {
            ArgumentNullException.ThrowIfNull(input);
            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.ActionId, (int)DefaultNumber.Two, DbType.Int32);
            parameters.Add(Params.Common.ParticipantId, userContext.UserId, DbType.Int32);
            parameters.Add(Params.ParticipantBooking.PaymentId, input.PaymentId, DbType.Int32);
            parameters.Add(Params.ParticipantBooking.ProviderReference, input.ProviderReference, DbType.AnsiString, size: PaymentLimits.ReferenceMaxLength);
            parameters.Add(Params.ParticipantBooking.ResultCode, input.ResultCode, DbType.Int32);
            parameters.Add(Params.ParticipantBooking.ResultDetails, input.ResultDetails, DbType.String, size: PaymentLimits.DetailsMaxLength);
            parameters.Add(Params.ParticipantBooking.Amount, input.Amount, DbType.Decimal);
            var outcome = await dapperHandler.QuerySingleAsync<PaymentCompleteResult>(StoredProcedure.PaymentManage, parameters, CommandType.StoredProcedure);
            return outcome;
        }

        #endregion POST Methods

        #region PUT Methods

        /// <summary>
        /// Replaces the names and answers of the attendees of a booking of the participant.
        /// </summary>
        /// <remarks>
        /// Purpose: Edit My Details.
        /// Request Flow: IBookingService.UpdateAttendeesAsync() -> BookingRepository.UpdateAttendeesAsync() -> SQL Server.
        /// Validation Details: Parameter mapping only.
        /// Business Logic: The participant is UserContextData.UserId; the attendees are serialised to JSON; tickets and amounts never change.
        /// Repository Interaction: Runs StoredProcedure.BookingManage with ActionId DefaultNumber.Four (update attendees) through IDapperHandler.QuerySingleAsync.
        /// Response Details: The outcome row: 1, or a BookingSaveStatus.
        /// </remarks>
        /// <param name="id">The booking identifier.</param>
        /// <param name="input">Every attendee of the booking.</param>
        /// <returns>The outcome row.</returns>
        public async Task<TicketingSaveResult> UpdateAttendeesAsync(int id, BookingAttendeesDTO input)
        {
            ArgumentNullException.ThrowIfNull(input);
            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.ActionId, (int)DefaultNumber.Four, DbType.Int32);
            parameters.Add(Params.Common.ParticipantId, userContext.UserId, DbType.Int32);
            parameters.Add(Params.Common.BookingId, id, DbType.Int32);
            parameters.Add(Params.ParticipantBooking.Attendees, CommonMethods.SerializeObject(input.Attendees), DbType.String, size: -1);
            var outcome = await dapperHandler.QuerySingleAsync<TicketingSaveResult>(StoredProcedure.BookingManage, parameters, CommandType.StoredProcedure);
            return outcome;
        }

        /// <summary>
        /// Cancels a booking of an event of the signed-in staff user's parish.
        /// </summary>
        /// <remarks>
        /// Purpose: The Cancel action of the staff Orders page (defect D77).
        /// Request Flow: IBookingService.CancelOrderAsync() -> BookingRepository.CancelOrderAsync() -> SQL Server.
        /// Validation Details: Parameter mapping only.
        /// Business Logic: The parish is UserContextData.ParishId, never a value of the request.
        /// Repository Interaction: Runs StoredProcedure.BookingCancel through IDapperHandler.QuerySingleAsync.
        /// Response Details: The outcome row: 1, or a BookingSaveStatus (0, -6, -21).
        /// </remarks>
        /// <param name="id">The booking identifier.</param>
        /// <returns>The outcome row.</returns>
        public async Task<TicketingSaveResult> CancelOrderAsync(int id)
        {
            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.ParishId, userContext.ParishId, DbType.Int32);
            parameters.Add(Params.Common.BookingId, id, DbType.Int32);
            var outcome = await dapperHandler.QuerySingleAsync<TicketingSaveResult>(StoredProcedure.BookingCancel, parameters, CommandType.StoredProcedure);
            return outcome;
        }

        #endregion PUT Methods
    }
}
