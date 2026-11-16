namespace CatholicConnect.Event.Application.Tests.Services.Discount
{
    /// <summary>
    /// Tests for <see cref="DiscountService"/>: every outcome of every method to its exact status code and message, the event header page and its not-found answer,
    /// the ticket options, the price preview, the unauthenticated refusal and the exception path.
    /// </summary>
    public class DiscountServiceTests
    {
        private readonly FakeDiscountRepository _repository = new();

        private DiscountService Service(UserContextData? user = null)
        {
            return new DiscountService(_repository, user ?? TestUsers.SignedIn(), NullLogger<DiscountService>.Instance);
        }

        private static DiscountDTO Discount()
        {
            return new DiscountDTO { TicketId = 4, Code = "EARLY", OfferType = 3, Value = 10m, AppliesTo = 1 };
        }

        [Fact]
        public async Task GetDiscountListAsync_EventOfTheParish_ReturnsThePage()
        {
            _repository.Page = new EventContentPage<DiscountResult> { EventName = "Retreat", Items = [new DiscountResult { Id = 4 }], TotalCount = 1 };
            var query = new EventContentQueryDTO { EventId = 3 };

            var result = await Service().GetDiscountListAsync(query);

            Assert.Equal(ErrorCodes.Success, result.StatusCode);
            Assert.Equal(ErrorMessages.DataRetrievedSuccessfully, result.StatusMessage);
            Assert.Same(_repository.Page, result.ResultData);
            Assert.Same(query, _repository.ReceivedArgument);
        }

        [Fact]
        public async Task GetDiscountListAsync_EventNotOfTheParish_ReturnsNotFound()
        {
            _repository.Page = null;

            var result = await Service().GetDiscountListAsync(new EventContentQueryDTO { EventId = 3 });

            Assert.Equal(ErrorCodes.NotFound, result.StatusCode);
            Assert.Equal(ErrorMessages.NoRecordFound, result.StatusMessage);
        }

        [Fact]
        public async Task GetDiscountListAsync_NoUser_ReturnsUnAuthorized()
        {
            var result = await Service(TestUsers.Anonymous()).GetDiscountListAsync(new EventContentQueryDTO { EventId = 3 });

            Assert.Equal(ErrorCodes.UnAuthorized, result.StatusCode);
            Assert.Empty(_repository.CallNames);
        }

        [Fact]
        public async Task GetDiscountListAsync_RepositoryThrows_ReturnsInternalServerError()
        {
            _repository.Throws = true;

            var result = await Service().GetDiscountListAsync(new EventContentQueryDTO { EventId = 3 });

            Assert.Equal(ErrorCodes.InternalServerError, result.StatusCode);
            Assert.Equal(ErrorMessages.InternalServerError, result.StatusMessage);
        }

        [Fact]
        public async Task GetDiscountByIdAsync_Found_ReturnsTheDiscount()
        {
            _repository.Row = new DiscountResult { Id = 4, Code = "EARLY" };

            var result = await Service().GetDiscountByIdAsync(3, 4);

            Assert.Equal(ErrorCodes.Success, result.StatusCode);
            Assert.Same(_repository.Row, result.ResultData);
            Assert.Equal((3, 4), (_repository.ReceivedEventId, _repository.ReceivedId));
        }

        [Fact]
        public async Task GetDiscountByIdAsync_NotFound_ReturnsNotFound()
        {
            var result = await Service().GetDiscountByIdAsync(3, 4);

            Assert.Equal(ErrorCodes.NotFound, result.StatusCode);
            Assert.Equal(ErrorMessages.NoRecordFound, result.StatusMessage);
        }

        [Fact]
        public async Task GetDiscountByIdAsync_NoUserOrException_AnswersUnAuthorizedOrInternalServerError()
        {
            var anonymous = await Service(TestUsers.Anonymous()).GetDiscountByIdAsync(3, 4);
            _repository.Throws = true;
            var failed = await Service().GetDiscountByIdAsync(3, 4);

            Assert.Equal(ErrorCodes.UnAuthorized, anonymous.StatusCode);
            Assert.Equal(ErrorCodes.InternalServerError, failed.StatusCode);
        }

        [Fact]
        public async Task GetTicketOptionsAsync_ReturnsTheTickets()
        {
            _repository.Tickets = [new TicketOptionResult { Id = 4, Name = "VIP", Price = 25m }];

            var result = await Service().GetTicketOptionsAsync(3);

            Assert.Equal(ErrorCodes.Success, result.StatusCode);
            Assert.Equal(ErrorMessages.DataRetrievedSuccessfully, result.StatusMessage);
            Assert.Same(_repository.Tickets, result.ResultData);
            Assert.Equal(3, _repository.ReceivedEventId);
        }

        [Fact]
        public async Task GetTicketOptionsAsync_NoUserOrException_AnswersUnAuthorizedOrInternalServerError()
        {
            var anonymous = await Service(TestUsers.Anonymous()).GetTicketOptionsAsync(3);
            _repository.Throws = true;
            var failed = await Service().GetTicketOptionsAsync(3);

            Assert.Equal(ErrorCodes.UnAuthorized, anonymous.StatusCode);
            Assert.Equal(ErrorCodes.InternalServerError, failed.StatusCode);
        }

        [Fact]
        public async Task GetPricePreviewAsync_Computed_ReturnsThePreview()
        {
            _repository.Preview = new PricePreviewResult { Result = 1, TicketAmount = 180m, DiscountAmount = 48m, TotalAmount = 132m, DiscountCodes = "HALF, SAVE6" };
            var query = new PricePreviewQueryDTO { EventId = 3, TicketId = 4, Quantity = 6 };

            var result = await Service().GetPricePreviewAsync(query);

            Assert.Equal(ErrorCodes.Success, result.StatusCode);
            Assert.Equal(ErrorMessages.DataRetrievedSuccessfully, result.StatusMessage);
            Assert.Same(_repository.Preview, result.ResultData);
            Assert.Same(query, _repository.ReceivedArgument);
        }

        [Theory]
        [InlineData(0, ErrorCodes.NotFound, ErrorMessages.NoRecordFound)]
        [InlineData(-14, ErrorCodes.UnprocessableEntity, EventMessages.PreviewQuantityOutsideOrder)]
        [InlineData(-1, ErrorCodes.InternalServerError, ErrorMessages.InternalServerError)]
        public async Task GetPricePreviewAsync_ProcedureRefuses_MapsTheCodeAndReturnsNoData(int code, int status, string message)
        {
            _repository.Preview = new PricePreviewResult { Result = code };

            var result = await Service().GetPricePreviewAsync(new PricePreviewQueryDTO { EventId = 3, TicketId = 4, Quantity = 6 });

            Assert.Equal(status, result.StatusCode);
            Assert.Equal(message, result.StatusMessage);
            Assert.Null(result.ResultData);
        }

        [Fact]
        public async Task GetPricePreviewAsync_NoUserOrException_AnswersUnAuthorizedOrInternalServerError()
        {
            var anonymous = await Service(TestUsers.Anonymous()).GetPricePreviewAsync(new PricePreviewQueryDTO());
            _repository.Throws = true;
            var failed = await Service().GetPricePreviewAsync(new PricePreviewQueryDTO());

            Assert.Equal(ErrorCodes.UnAuthorized, anonymous.StatusCode);
            Assert.Equal(ErrorCodes.InternalServerError, failed.StatusCode);
        }

        [Fact]
        public async Task AddDiscountAsync_Saved_ReturnsCreatedWithTheNewId()
        {
            _repository.Outcome = new TicketingSaveResult { Result = 21 };
            var input = Discount();

            var result = await Service().AddDiscountAsync(3, input);

            Assert.Equal(ErrorCodes.Created, result.StatusCode);
            Assert.Equal(ErrorMessages.SavedSuccessfully, result.StatusMessage);
            Assert.Equal(21, result.ResultData);
            Assert.Same(input, _repository.ReceivedArgument);
        }

        [Theory]
        [InlineData(0, ErrorCodes.NotFound, ErrorMessages.NoRecordFound)]
        [InlineData(-1, ErrorCodes.Conflict, EventMessages.DiscountCodeExists)]
        [InlineData(-2, ErrorCodes.UnprocessableEntity, EventMessages.DiscountTicketInvalid)]
        [InlineData(-6, ErrorCodes.Conflict, EventMessages.EventCompleted)]
        [InlineData(-9, ErrorCodes.Conflict, EventMessages.DiscountsDisabled)]
        [InlineData(-11, ErrorCodes.Conflict, EventMessages.DiscountOverlap)]
        [InlineData(-12, ErrorCodes.UnprocessableEntity, EventMessages.DiscountNotBelowPrice)]
        [InlineData(-13, ErrorCodes.UnprocessableEntity, EventMessages.DiscountNumbersAboveQuantity)]
        [InlineData(-5, ErrorCodes.InternalServerError, ErrorMessages.SaveFailed)]
        public async Task AddDiscountAsync_ProcedureRefuses_MapsTheCode(int code, int status, string message)
        {
            _repository.Outcome = new TicketingSaveResult { Result = code };

            var result = await Service().AddDiscountAsync(3, Discount());

            Assert.Equal(status, result.StatusCode);
            Assert.Equal(message, result.StatusMessage);
            Assert.Null(result.ResultData);
        }

        [Fact]
        public async Task AddDiscountAsync_NoUserOrException_AnswersUnAuthorizedOrInternalServerError()
        {
            var anonymous = await Service(TestUsers.Anonymous()).AddDiscountAsync(3, Discount());
            Assert.Empty(_repository.CallNames);
            _repository.Throws = true;
            var failed = await Service().AddDiscountAsync(3, Discount());

            Assert.Equal(ErrorCodes.UnAuthorized, anonymous.StatusCode);
            Assert.Equal(ErrorCodes.InternalServerError, failed.StatusCode);
        }

        [Theory]
        [InlineData(1, ErrorCodes.Success, ErrorMessages.UpdatedSuccessfully)]
        [InlineData(0, ErrorCodes.NotFound, ErrorMessages.NoRecordFound)]
        [InlineData(-1, ErrorCodes.Conflict, EventMessages.DiscountCodeExists)]
        [InlineData(-2, ErrorCodes.UnprocessableEntity, EventMessages.DiscountTicketInvalid)]
        [InlineData(-6, ErrorCodes.Conflict, EventMessages.EventCompleted)]
        [InlineData(-9, ErrorCodes.Conflict, EventMessages.DiscountsDisabled)]
        [InlineData(-11, ErrorCodes.Conflict, EventMessages.DiscountOverlap)]
        [InlineData(-12, ErrorCodes.UnprocessableEntity, EventMessages.DiscountNotBelowPrice)]
        [InlineData(-13, ErrorCodes.UnprocessableEntity, EventMessages.DiscountNumbersAboveQuantity)]
        public async Task UpdateDiscountAsync_MapsTheOutcome(int code, int status, string message)
        {
            _repository.Outcome = new TicketingSaveResult { Result = code };

            var result = await Service().UpdateDiscountAsync(3, 4, Discount());

            Assert.Equal(status, result.StatusCode);
            Assert.Equal(message, result.StatusMessage);
            Assert.Equal((3, 4), (_repository.ReceivedEventId, _repository.ReceivedId));
        }

        [Fact]
        public async Task UpdateDiscountAsync_NoUserOrException_AnswersUnAuthorizedOrInternalServerError()
        {
            var anonymous = await Service(TestUsers.Anonymous()).UpdateDiscountAsync(3, 4, Discount());
            _repository.Throws = true;
            var failed = await Service().UpdateDiscountAsync(3, 4, Discount());

            Assert.Equal(ErrorCodes.UnAuthorized, anonymous.StatusCode);
            Assert.Equal(ErrorCodes.InternalServerError, failed.StatusCode);
        }

        [Theory]
        [InlineData(1, ErrorCodes.Success, ErrorMessages.DeleteSuccess)]
        [InlineData(0, ErrorCodes.NotFound, ErrorMessages.NoRecordFound)]
        [InlineData(-6, ErrorCodes.Conflict, EventMessages.EventCompleted)]
        [InlineData(-9, ErrorCodes.Conflict, EventMessages.DiscountsDisabled)]
        [InlineData(-1, ErrorCodes.InternalServerError, ErrorMessages.DeleteFailed)]
        public async Task DeleteDiscountAsync_MapsTheOutcome(int code, int status, string message)
        {
            _repository.Outcome = new TicketingSaveResult { Result = code };

            var result = await Service().DeleteDiscountAsync(3, 4);

            Assert.Equal(status, result.StatusCode);
            Assert.Equal(message, result.StatusMessage);
        }

        [Fact]
        public async Task DeleteDiscountAsync_NoUserOrException_AnswersUnAuthorizedOrInternalServerError()
        {
            var anonymous = await Service(TestUsers.Anonymous()).DeleteDiscountAsync(3, 4);
            _repository.Throws = true;
            var failed = await Service().DeleteDiscountAsync(3, 4);

            Assert.Equal(ErrorCodes.UnAuthorized, anonymous.StatusCode);
            Assert.Equal(ErrorCodes.InternalServerError, failed.StatusCode);
        }
    }
}
