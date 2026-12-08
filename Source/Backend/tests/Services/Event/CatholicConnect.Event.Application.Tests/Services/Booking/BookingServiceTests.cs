namespace CatholicConnect.Event.Application.Tests.Services.Booking
{
    /// <summary>
    /// Tests for <see cref="BookingService"/>: my bookings, one booking, the staff orders, the booking (confirmed or pending, the mail sent or not, encoded, the
    /// verified-e-mail setting on and off, every procedure code), the payment start (not pending, no provider, provider), edit my details with every code, the
    /// unauthenticated refusals and the exception paths.
    /// </summary>
    public class BookingServiceTests
    {
        private readonly FakeBookingRepository _repository = new();
        private readonly FakeParticipantRepository _participants = new();
        private readonly FakePaymentGateway _gateway = new();
        private readonly FakeMailService _mail = new();

        private BookingService Service(UserContextData? user = null, bool requireVerified = false)
        {
            return new BookingService(_repository, _participants, _gateway, _mail, Options.Create(new EventPortalSetting { PublicBaseUrl = "https://events.example.org/", RequireVerifiedEmail = requireVerified }), user ?? TestUsers.SignedIn(), NullLogger<BookingService>.Instance);
        }

        private static BookingDTO Booking()
        {
            return new BookingDTO { Items = [new BookingItemDTO { TicketId = 7, Quantity = 1 }], Attendees = [new AttendeeDTO { TicketId = 7, FirstName = "Ann", LastName = "Lee" }] };
        }

        [Fact]
        public async Task GetMyBookingListAsync_Participant_ReturnsThePage()
        {
            var query = new ParticipantPageQueryDTO();

            var result = await Service().GetMyBookingListAsync(query);

            Assert.Equal(ErrorCodes.Success, result.StatusCode);
            Assert.Equal(ErrorMessages.DataRetrievedSuccessfully, result.StatusMessage);
            Assert.Same(_repository.Page, result.ResultData);
            Assert.Same(query, _repository.ReceivedArgument);
        }

        [Fact]
        public async Task GetMyBookingListAsync_NoParticipantOrException_AnswersUnAuthorizedOrInternalServerError()
        {
            var anonymous = await Service(TestUsers.Anonymous()).GetMyBookingListAsync(new ParticipantPageQueryDTO());
            Assert.Empty(_repository.CallNames);
            _repository.Throws = true;
            var failed = await Service().GetMyBookingListAsync(new ParticipantPageQueryDTO());

            Assert.Equal(ErrorCodes.UnAuthorized, anonymous.StatusCode);
            Assert.Equal(ErrorCodes.InternalServerError, failed.StatusCode);
        }

        [Fact]
        public async Task GetMyBookingAsync_OwnBooking_ReturnsIt()
        {
            var result = await Service().GetMyBookingAsync(11);

            Assert.Equal(ErrorCodes.Success, result.StatusCode);
            Assert.Same(_repository.Booking, result.ResultData);
            Assert.Equal(11, _repository.ReceivedId);
        }

        [Fact]
        public async Task GetMyBookingAsync_NotOwnNoParticipantOrException_AnswersNotFoundUnAuthorizedOrInternalServerError()
        {
            var anonymous = await Service(TestUsers.Anonymous()).GetMyBookingAsync(11);
            _repository.Booking = null;
            var missing = await Service().GetMyBookingAsync(11);
            _repository.Throws = true;
            var failed = await Service().GetMyBookingAsync(11);

            Assert.Equal(ErrorCodes.UnAuthorized, anonymous.StatusCode);
            Assert.Equal((ErrorCodes.NotFound, ErrorMessages.NoRecordFound), (missing.StatusCode, missing.StatusMessage));
            Assert.Equal(ErrorCodes.InternalServerError, failed.StatusCode);
        }

        [Fact]
        public async Task GetOrderListAsync_EventOfTheParish_ReturnsThePage()
        {
            var query = new EventContentQueryDTO { EventId = 5 };

            var result = await Service().GetOrderListAsync(query);

            Assert.Equal(ErrorCodes.Success, result.StatusCode);
            Assert.Same(_repository.Orders, result.ResultData);
            Assert.Same(query, _repository.ReceivedArgument);
        }

        [Fact]
        public async Task GetOrderListAsync_NotOfTheParishNoUserOrException_AnswersNotFoundUnAuthorizedOrInternalServerError()
        {
            var anonymous = await Service(TestUsers.Anonymous()).GetOrderListAsync(new EventContentQueryDTO { EventId = 5 });
            _repository.Orders = null;
            var missing = await Service().GetOrderListAsync(new EventContentQueryDTO { EventId = 5 });
            _repository.Throws = true;
            var failed = await Service().GetOrderListAsync(new EventContentQueryDTO { EventId = 5 });

            Assert.Equal(ErrorCodes.UnAuthorized, anonymous.StatusCode);
            Assert.Equal((ErrorCodes.NotFound, ErrorMessages.NoRecordFound), (missing.StatusCode, missing.StatusMessage));
            Assert.Equal(ErrorCodes.InternalServerError, failed.StatusCode);
        }

        [Fact]
        public async Task SaveBookingAsync_PaidBooking_AnswersPendingAndMailsTheEncodedBooking()
        {
            var input = Booking();

            var result = await Service().SaveBookingAsync(5, input);

            Assert.Equal(ErrorCodes.Created, result.StatusCode);
            Assert.Equal(EventMessages.BookingPendingPayment, result.StatusMessage);
            Assert.Same(_repository.Booking, result.ResultData);
            Assert.Equal([nameof(IBookingRepository.HasUnpayableTicketAsync), nameof(IBookingRepository.AddBookingAsync), nameof(IBookingRepository.GetMyBookingAsync)], _repository.CallNames);
            Assert.Equal(11, _repository.ReceivedId);
            Assert.Equal(["ann@x.org"], _mail.Asked);
            Assert.Contains("Feast &lt;i&gt;", _mail.LastBody, StringComparison.Ordinal);
            Assert.Contains("75.00", _mail.LastBody, StringComparison.Ordinal);
            Assert.Contains(EventMailContents.BookingStatusPending, _mail.LastBody, StringComparison.Ordinal);
            Assert.Equal([nameof(IParticipantRepository.GetProfileAsync)], _participants.CallNames);
        }

        [Fact]
        public async Task SaveBookingAsync_PaidTicketAndOrganisationHasNoPaymentKey_ReturnsConflictAndBooksNothing()
        {
            _repository.Unpayable = true;

            var result = await Service().SaveBookingAsync(5, Booking());

            Assert.Equal((ErrorCodes.Conflict, EventMessages.PaidTicketNotPayable), (result.StatusCode, result.StatusMessage));
            Assert.Null(result.ResultData);
            Assert.Equal([nameof(IBookingRepository.HasUnpayableTicketAsync)], _repository.CallNames);
            Assert.Empty(_mail.Asked);
        }

        [Fact]
        public async Task SaveBookingAsync_ParticipantAccountDeletedAndVerificationOff_ReturnsUnAuthorizedAndBooksNothing()
        {
            _participants.Profile = null;

            var result = await Service(requireVerified: false).SaveBookingAsync(5, Booking());

            Assert.Equal((ErrorCodes.UnAuthorized, ErrorMessages.UnAuthorized), (result.StatusCode, result.StatusMessage));
            Assert.Null(result.ResultData);
            Assert.Empty(_repository.CallNames);
            Assert.Empty(_mail.Asked);
        }

        [Fact]
        public async Task SaveBookingAsync_FreeBookingMailSent_AnswersConfirmed()
        {
            _repository.Booking!.Status = (int)BookingStatus.Confirmed;
            _mail.Accepts.Add("ann@x.org");

            var result = await Service().SaveBookingAsync(5, Booking());

            Assert.Equal(ErrorCodes.Created, result.StatusCode);
            Assert.Equal(EventMessages.BookingConfirmed, result.StatusMessage);
            Assert.Contains(EventMailContents.BookingStatusConfirmed, _mail.LastBody, StringComparison.Ordinal);
        }

        [Fact]
        public async Task SaveBookingAsync_VerificationRequiredAndNotVerified_ReturnsForbiddenAndBooksNothing()
        {
            var result = await Service(requireVerified: true).SaveBookingAsync(5, Booking());

            Assert.Equal(ErrorCodes.Forbidden, result.StatusCode);
            Assert.Equal(EventMessages.EmailNotVerified, result.StatusMessage);
            Assert.Empty(_repository.CallNames);
        }

        [Fact]
        public async Task SaveBookingAsync_VerificationRequiredAndVerified_Books()
        {
            _participants.Profile!.IsEmailVerified = true;

            var result = await Service(requireVerified: true).SaveBookingAsync(5, Booking());

            Assert.Equal(ErrorCodes.Created, result.StatusCode);
            Assert.Equal([nameof(IParticipantRepository.GetProfileAsync)], _participants.CallNames);
        }

        [Fact]
        public async Task SaveBookingAsync_VerificationRequiredAndNoAccount_ReturnsUnAuthorized()
        {
            _participants.Profile = null;

            var result = await Service(requireVerified: true).SaveBookingAsync(5, Booking());

            Assert.Equal(ErrorCodes.UnAuthorized, result.StatusCode);
            Assert.Empty(_repository.CallNames);
        }

        [Theory]
        [InlineData(0, ErrorCodes.NotFound, ErrorMessages.NoRecordFound)]
        [InlineData(-6, ErrorCodes.Conflict, EventMessages.EventCompleted)]
        [InlineData(-15, ErrorCodes.Conflict, EventMessages.RegistrationClosed)]
        [InlineData(-17, ErrorCodes.Conflict, EventMessages.TicketsSoldOut)]
        [InlineData(-14, ErrorCodes.UnprocessableEntity, EventMessages.PreviewQuantityOutsideOrder)]
        [InlineData(-16, ErrorCodes.UnprocessableEntity, EventMessages.TicketNotOnSale)]
        [InlineData(-18, ErrorCodes.UnprocessableEntity, EventMessages.AnswerMissing)]
        [InlineData(-19, ErrorCodes.UnprocessableEntity, EventMessages.AnswerInvalid)]
        [InlineData(-20, ErrorCodes.UnprocessableEntity, EventMessages.AttendeesMismatch)]
        [InlineData(-99, ErrorCodes.InternalServerError, ErrorMessages.SaveFailed)]
        public async Task SaveBookingAsync_ProcedureRefuses_MapsTheCodeAndMailsNothing(int code, int status, string message)
        {
            _repository.Outcome = new TicketingSaveResult { Result = code };

            var result = await Service().SaveBookingAsync(5, Booking());

            Assert.Equal(status, result.StatusCode);
            Assert.Equal(message, result.StatusMessage);
            Assert.Empty(_mail.Asked);
            Assert.Null(result.ResultData);
        }

        [Fact]
        public async Task SaveBookingAsync_NoParticipantOrException_AnswersUnAuthorizedOrInternalServerError()
        {
            var anonymous = await Service(TestUsers.Anonymous()).SaveBookingAsync(5, Booking());
            Assert.Empty(_repository.CallNames);
            _repository.Throws = true;
            var failed = await Service().SaveBookingAsync(5, Booking());

            Assert.Equal(ErrorCodes.UnAuthorized, anonymous.StatusCode);
            Assert.Equal((ErrorCodes.InternalServerError, ErrorMessages.InternalServerError), (failed.StatusCode, failed.StatusMessage));
        }

        [Fact]
        public async Task StartPaymentAsync_NoProvider_ReturnsConflictAndWritesNothing()
        {
            var result = await Service().StartPaymentAsync(11);

            Assert.Equal(ErrorCodes.Conflict, result.StatusCode);
            Assert.Equal(EventMessages.PaymentNotAvailable, result.StatusMessage);
            Assert.Null(_gateway.Asked);
            Assert.Empty(_repository.CallNames);
        }

        [Fact]
        public async Task StartPaymentAsync_ProviderConfigured_ReturnsThePaymentPage()
        {
            _gateway.IsConfigured = true;

            var result = await Service().StartPaymentAsync(11);

            Assert.Equal(ErrorCodes.Success, result.StatusCode);
            Assert.Equal(ErrorMessages.DataRetrievedSuccessfully, result.StatusMessage);
            Assert.Equal("https://pay.example.org/p/11", result.ResultData);
            Assert.Same(_repository.PaymentStart, _gateway.Asked);
            Assert.Equal(11, _repository.ReceivedId);
        }

        [Fact]
        public async Task StartPaymentAsync_ProviderAnswersNoPage_ReturnsConflictPaymentNotAvailable()
        {
            _gateway.IsConfigured = true;
            _gateway.Url = null;

            var result = await Service().StartPaymentAsync(11);

            Assert.Equal(ErrorCodes.Conflict, result.StatusCode);
            Assert.Equal(EventMessages.PaymentNotAvailable, result.StatusMessage);
        }

        [Theory]
        [InlineData(0, ErrorCodes.NotFound, ErrorMessages.NoRecordFound)]
        [InlineData(-6, ErrorCodes.Conflict, EventMessages.EventCompleted)]
        [InlineData(-21, ErrorCodes.Conflict, EventMessages.BookingNeedsNoPayment)]
        [InlineData(-99, ErrorCodes.InternalServerError, ErrorMessages.InternalServerError)]
        public async Task StartPaymentAsync_ProcedureRefuses_MapsTheCodeAndAsksNoProvider(int code, int status, string message)
        {
            _gateway.IsConfigured = true;
            _repository.PaymentStart = new PaymentStartResult { Result = code };

            var result = await Service().StartPaymentAsync(11);

            Assert.Equal(status, result.StatusCode);
            Assert.Equal(message, result.StatusMessage);
            Assert.Null(_gateway.Asked);
        }

        [Fact]
        public async Task StartPaymentAsync_NoParticipantOrException_AnswersUnAuthorizedOrInternalServerError()
        {
            _gateway.IsConfigured = true;
            var anonymous = await Service(TestUsers.Anonymous()).StartPaymentAsync(11);
            Assert.Empty(_repository.CallNames);
            _repository.Throws = true;
            var failed = await Service().StartPaymentAsync(11);

            Assert.Equal(ErrorCodes.UnAuthorized, anonymous.StatusCode);
            Assert.Equal(ErrorCodes.InternalServerError, failed.StatusCode);
        }

        [Theory]
        [InlineData(1, ErrorCodes.Success, EventMessages.PaymentConfirmed)]
        [InlineData(2, ErrorCodes.Success, EventMessages.PaymentConfirmed)]
        [InlineData(-22, ErrorCodes.Conflict, EventMessages.PaymentFailed)]
        [InlineData(-23, ErrorCodes.Conflict, EventMessages.PaymentClosed)]
        [InlineData(-24, ErrorCodes.Conflict, EventMessages.PaymentAmountMismatch)]
        [InlineData(-25, ErrorCodes.Conflict, EventMessages.PaymentBookingClosed)]
        [InlineData(-99, ErrorCodes.InternalServerError, ErrorMessages.InternalServerError)]
        public async Task CompletePaymentAsync_ProcedureOutcome_MapsTheCodeAndAnswersTheBooking(int code, int status, string message)
        {
            _repository.PaymentComplete = new PaymentCompleteResult { Result = code, BookingId = 11 };
            var input = new PaymentReturnDTO { PaymentId = 5, ResultCode = 0 };

            var result = await Service().CompletePaymentAsync(input);

            Assert.Equal(status, result.StatusCode);
            Assert.Equal(message, result.StatusMessage);
            Assert.Equal(11, result.ResultData);
            Assert.Same(input, _repository.ReceivedArgument);
        }

        [Fact]
        public async Task CompletePaymentAsync_NotTheParticipantsPayment_AnswersNotFoundWithoutABooking()
        {
            _repository.PaymentComplete = new PaymentCompleteResult { Result = 0, BookingId = 0 };

            var result = await Service().CompletePaymentAsync(new PaymentReturnDTO { PaymentId = 5 });

            Assert.Equal((ErrorCodes.NotFound, ErrorMessages.NoRecordFound), (result.StatusCode, result.StatusMessage));
            Assert.Null(result.ResultData);
        }

        [Fact]
        public async Task CompletePaymentAsync_NoParticipantOrException_AnswersUnAuthorizedOrInternalServerError()
        {
            var anonymous = await Service(TestUsers.Anonymous()).CompletePaymentAsync(new PaymentReturnDTO { PaymentId = 5 });
            Assert.Empty(_repository.CallNames);
            _repository.Throws = true;
            var failed = await Service().CompletePaymentAsync(new PaymentReturnDTO { PaymentId = 5 });

            Assert.Equal(ErrorCodes.UnAuthorized, anonymous.StatusCode);
            Assert.Equal(ErrorCodes.InternalServerError, failed.StatusCode);
        }

        [Theory]
        [InlineData(1, ErrorCodes.Success, ErrorMessages.UpdatedSuccessfully)]
        [InlineData(0, ErrorCodes.NotFound, ErrorMessages.NoRecordFound)]
        [InlineData(-6, ErrorCodes.Conflict, EventMessages.EventCompleted)]
        [InlineData(-18, ErrorCodes.UnprocessableEntity, EventMessages.AnswerMissing)]
        [InlineData(-19, ErrorCodes.UnprocessableEntity, EventMessages.AnswerInvalid)]
        [InlineData(-20, ErrorCodes.UnprocessableEntity, EventMessages.AttendeesMismatch)]
        [InlineData(-17, ErrorCodes.InternalServerError, ErrorMessages.SaveFailed)]
        public async Task UpdateAttendeesAsync_ProcedureOutcome_MapsTheCode(int code, int status, string message)
        {
            _repository.Outcome = new TicketingSaveResult { Result = code };
            var input = new BookingAttendeesDTO { Attendees = [new AttendeeUpdateDTO { AttendeeId = 1, FirstName = "A", LastName = "B" }] };

            var result = await Service().UpdateAttendeesAsync(11, input);

            Assert.Equal(status, result.StatusCode);
            Assert.Equal(message, result.StatusMessage);
            Assert.Same(input, _repository.ReceivedArgument);
            Assert.Equal(11, _repository.ReceivedId);
        }

        [Fact]
        public async Task UpdateAttendeesAsync_NoParticipantOrException_AnswersUnAuthorizedOrInternalServerError()
        {
            var anonymous = await Service(TestUsers.Anonymous()).UpdateAttendeesAsync(11, new BookingAttendeesDTO());
            Assert.Empty(_repository.CallNames);
            _repository.Throws = true;
            var failed = await Service().UpdateAttendeesAsync(11, new BookingAttendeesDTO());

            Assert.Equal(ErrorCodes.UnAuthorized, anonymous.StatusCode);
            Assert.Equal(ErrorCodes.InternalServerError, failed.StatusCode);
        }
    }
}
