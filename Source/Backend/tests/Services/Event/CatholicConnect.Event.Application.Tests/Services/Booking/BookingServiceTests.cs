namespace CatholicConnect.Event.Application.Tests.Services.Booking
{
    /// <summary>
    /// Tests for <see cref="BookingService"/>: my bookings, one booking, the staff orders, the booking (confirmed or pending, the mail sent or not, encoded, the
    /// verified-e-mail setting on and off, every procedure code), the card payment (no provider, approved, declined, provider down, every start code), edit my details with every code, the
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

        private static CardPaymentDTO Card()
        {
            return new CardPaymentDTO { CardType = 4, CardNumber = "4111111111111111", ExpirationMonth = 12, ExpirationYear = 2099, Cvv = "123", HolderFirstName = "Ann", HolderLastName = "Lee" };
        }

        [Fact]
        public async Task PayBookingAsync_NoProvider_ReturnsConflictAndWritesNothing()
        {
            var result = await Service().PayBookingAsync(11, Card());

            Assert.Equal(ErrorCodes.Conflict, result.StatusCode);
            Assert.Equal(EventMessages.PaymentNotAvailable, result.StatusMessage);
            Assert.Null(_gateway.Asked);
            Assert.DoesNotContain(nameof(IBookingRepository.StartPaymentAsync), _repository.CallNames);
        }

        [Fact]
        public async Task PayBookingAsync_Approved_ChargesTheStoredAmountAndConfirmsTheBooking()
        {
            _gateway.IsConfigured = true;

            var result = await Service().PayBookingAsync(11, Card());

            Assert.Equal((ErrorCodes.Success, EventMessages.PaymentConfirmed), (result.StatusCode, result.StatusMessage));
            Assert.Same(_repository.Booking, result.ResultData);
            Assert.Equal((5, 75m, 3, "ann@x.org"), (_gateway.Asked!.PaymentId, _gateway.Asked.Amount, _gateway.Asked.OrganizationId, _gateway.Asked.Email));
            Assert.Equal([nameof(IBookingRepository.StartPaymentAsync), nameof(IBookingRepository.CompletePaymentAsync), nameof(IBookingRepository.GetMyBookingAsync)], _repository.CallNames);
            var completed = Assert.IsType<PaymentReturnDTO>(_repository.ReceivedArgument);
            Assert.Equal((5, "R-1", PaymentLimits.ResultCodeApproved, 75m), (completed.PaymentId, completed.ProviderReference, completed.ResultCode, completed.Amount));
        }

        [Fact]
        public async Task PayBookingAsync_AlreadyPaid_AnswersSuccess()
        {
            _gateway.IsConfigured = true;
            _repository.PaymentComplete = new PaymentCompleteResult { Result = 2, BookingId = 11 };

            var result = await Service().PayBookingAsync(11, Card());

            Assert.Equal(ErrorCodes.Success, result.StatusCode);
        }

        [Theory]
        [InlineData(CardChargeStatus.Declined, ErrorCodes.Conflict, EventMessages.CardDeclined)]
        [InlineData(CardChargeStatus.NotAccepted, ErrorCodes.Conflict, EventMessages.PaymentCardNotAccepted)]
        [InlineData(CardChargeStatus.Unavailable, EventErrorCodes.ServiceUnavailable, EventMessages.PaymentProviderUnavailable)]
        public async Task PayBookingAsync_NotApproved_ClosesThePaymentAsFailedAndAnswersTheOutcome(CardChargeStatus outcome, int status, string message)
        {
            _gateway.IsConfigured = true;
            _gateway.Result = new CardChargeResult { Status = outcome, Details = "reason" };
            _repository.PaymentComplete = new PaymentCompleteResult { Result = -22, BookingId = 11 };

            var result = await Service().PayBookingAsync(11, Card());

            Assert.Equal((status, message), (result.StatusCode, result.StatusMessage));
            Assert.Null(result.ResultData);
            var completed = Assert.IsType<PaymentReturnDTO>(_repository.ReceivedArgument);
            Assert.NotEqual(PaymentLimits.ResultCodeApproved, completed.ResultCode);
            Assert.DoesNotContain(nameof(IBookingRepository.GetMyBookingAsync), _repository.CallNames);
        }

        [Theory]
        [InlineData(typeof(HttpRequestException))]
        [InlineData(typeof(TaskCanceledException))]
        public async Task PayBookingAsync_ProviderDown_ClosesThePaymentAndAnswersServiceUnavailable(Type failure)
        {
            _gateway.IsConfigured = true;
            _gateway.Failure = (Exception)Activator.CreateInstance(failure, "down")!;
            _repository.PaymentComplete = new PaymentCompleteResult { Result = -22, BookingId = 11 };

            var result = await Service().PayBookingAsync(11, Card());

            Assert.Equal((EventErrorCodes.ServiceUnavailable, EventMessages.PaymentProviderUnavailable), (result.StatusCode, result.StatusMessage));
            Assert.Contains(nameof(IBookingRepository.CompletePaymentAsync), _repository.CallNames);
            Assert.NotEqual(PaymentLimits.ResultCodeApproved, Assert.IsType<PaymentReturnDTO>(_repository.ReceivedArgument).ResultCode);
        }

        [Fact]
        public async Task PayBookingAsync_ApprovedButAmountMismatch_DoesNotConfirm()
        {
            _gateway.IsConfigured = true;
            _repository.PaymentComplete = new PaymentCompleteResult { Result = -24, BookingId = 11 };

            var result = await Service().PayBookingAsync(11, Card());

            Assert.Equal((ErrorCodes.Conflict, EventMessages.PaymentFailed), (result.StatusCode, result.StatusMessage));
            Assert.Null(result.ResultData);
        }

        [Theory]
        [InlineData(0, ErrorCodes.NotFound, ErrorMessages.NoRecordFound)]
        [InlineData(-6, ErrorCodes.Conflict, EventMessages.EventCompleted)]
        [InlineData(-21, ErrorCodes.Conflict, EventMessages.BookingNeedsNoPayment)]
        [InlineData(-99, ErrorCodes.InternalServerError, ErrorMessages.InternalServerError)]
        public async Task PayBookingAsync_ProcedureRefusesTheStart_MapsTheCodeAndChargesNothing(int code, int status, string message)
        {
            _gateway.IsConfigured = true;
            _repository.PaymentStart = new PaymentStartResult { Result = code };

            var result = await Service().PayBookingAsync(11, Card());

            Assert.Equal((status, message), (result.StatusCode, result.StatusMessage));
            Assert.Null(_gateway.Asked);
            Assert.DoesNotContain(nameof(IBookingRepository.CompletePaymentAsync), _repository.CallNames);
        }

        [Fact]
        public async Task PayBookingAsync_NoParticipantOrException_AnswersUnAuthorizedOrInternalServerError()
        {
            _gateway.IsConfigured = true;
            var anonymous = await Service(TestUsers.Anonymous()).PayBookingAsync(11, Card());
            Assert.Empty(_repository.CallNames);
            _participants.Profile = null;
            var noAccount = await Service().PayBookingAsync(11, Card());
            _participants.Profile = new ParticipantProfileResult { Id = 4, Email = "ann@x.org" };
            _repository.Throws = true;
            var failed = await Service().PayBookingAsync(11, Card());

            Assert.Equal(ErrorCodes.UnAuthorized, anonymous.StatusCode);
            Assert.Equal(ErrorCodes.UnAuthorized, noAccount.StatusCode);
            Assert.Equal(ErrorCodes.InternalServerError, failed.StatusCode);
            Assert.Null(_gateway.Asked);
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

        [Theory]
        [InlineData(1, ErrorCodes.Success, EventMessages.BookingCancelled)]
        [InlineData(0, ErrorCodes.NotFound, ErrorMessages.NoRecordFound)]
        [InlineData(-6, ErrorCodes.Conflict, EventMessages.EventCompleted)]
        [InlineData(-21, ErrorCodes.Conflict, EventMessages.BookingAlreadyCancelled)]
        [InlineData(-17, ErrorCodes.InternalServerError, ErrorMessages.SaveFailed)]
        public async Task CancelOrderAsync_ProcedureOutcome_MapsTheCode(int code, int status, string message)
        {
            _repository.Outcome = new TicketingSaveResult { Result = code };

            var result = await Service().CancelOrderAsync(11);

            Assert.Equal(status, result.StatusCode);
            Assert.Equal(message, result.StatusMessage);
            Assert.Equal([nameof(IBookingRepository.CancelOrderAsync)], _repository.CallNames);
            Assert.Equal(11, _repository.ReceivedId);
        }

        [Fact]
        public async Task CancelOrderAsync_NoUserOrException_AnswersUnAuthorizedOrInternalServerError()
        {
            var anonymous = await Service(TestUsers.Anonymous()).CancelOrderAsync(11);
            Assert.Empty(_repository.CallNames);
            _repository.Throws = true;
            var failed = await Service().CancelOrderAsync(11);

            Assert.Equal(ErrorCodes.UnAuthorized, anonymous.StatusCode);
            Assert.Equal(ErrorCodes.InternalServerError, failed.StatusCode);
        }
    }
}
