namespace CatholicConnect.Event.Application.Tests.Services.Ticket
{
    /// <summary>
    /// Tests for <see cref="TicketService"/>: every outcome of every method to its exact status code and message, the event header page and its not-found answer,
    /// the ticket types, the unauthenticated refusal and the exception path.
    /// </summary>
    public class TicketServiceTests
    {
        private readonly FakeTicketRepository _repository = new();

        private TicketService Service(UserContextData? user = null)
        {
            return new TicketService(_repository, user ?? TestUsers.SignedIn(), NullLogger<TicketService>.Instance);
        }

        private static TicketDTO Ticket()
        {
            return new TicketDTO { TicketName = "General", IsPaid = true, Price = 25m, Quantity = 60, SalesStartDate = "2030-01-01", SalesStartTime = "09:00", SalesEndDate = "2030-01-10", SalesEndTime = "18:00", MinPerOrder = 1, MaxPerOrder = 10 };
        }

        [Fact]
        public async Task GetTicketListAsync_EventOfTheParish_ReturnsThePageWithItsHeader()
        {
            _repository.Page = new TicketPage { EventName = "Retreat", NumberOfParticipants = 100, Items = [new TicketResult { Id = 4 }], TotalCount = 1 };
            var query = new EventContentQueryDTO { EventId = 3 };

            var result = await Service().GetTicketListAsync(query);

            Assert.Equal(ErrorCodes.Success, result.StatusCode);
            Assert.Equal(ErrorMessages.DataRetrievedSuccessfully, result.StatusMessage);
            Assert.Same(_repository.Page, result.ResultData);
            Assert.Same(query, _repository.ReceivedArgument);
        }

        [Fact]
        public async Task GetTicketListAsync_TicketWithSales_KeepsTheSoldCount()
        {
            _repository.Page = new TicketPage { EventName = "Retreat", Items = [new TicketResult { Id = 4, Quantity = 100, SoldCount = 37 }], TotalCount = 1 };

            var result = await Service().GetTicketListAsync(new EventContentQueryDTO { EventId = 3 });

            var page = Assert.IsType<TicketPage>(result.ResultData);
            Assert.Equal(37, Assert.Single(page.Items).SoldCount);
        }

        [Fact]
        public async Task GetTicketListAsync_EventNotOfTheParish_ReturnsNotFound()
        {
            _repository.Page = null;

            var result = await Service().GetTicketListAsync(new EventContentQueryDTO { EventId = 3 });

            Assert.Equal(ErrorCodes.NotFound, result.StatusCode);
            Assert.Equal(ErrorMessages.NoRecordFound, result.StatusMessage);
        }

        [Fact]
        public async Task GetTicketListAsync_NoUser_ReturnsUnAuthorized()
        {
            var result = await Service(TestUsers.Anonymous()).GetTicketListAsync(new EventContentQueryDTO { EventId = 3 });

            Assert.Equal(ErrorCodes.UnAuthorized, result.StatusCode);
            Assert.Equal(ErrorMessages.UnAuthorized, result.StatusMessage);
            Assert.Empty(_repository.CallNames);
        }

        [Fact]
        public async Task GetTicketListAsync_RepositoryThrows_ReturnsInternalServerError()
        {
            _repository.Throws = true;

            var result = await Service().GetTicketListAsync(new EventContentQueryDTO { EventId = 3 });

            Assert.Equal(ErrorCodes.InternalServerError, result.StatusCode);
            Assert.Equal(ErrorMessages.InternalServerError, result.StatusMessage);
        }

        [Fact]
        public async Task GetTicketByIdAsync_Found_ReturnsTheTicket()
        {
            _repository.Row = new TicketResult { Id = 4, Name = "VIP", Barcode = "TKABCDEFGHJK" };

            var result = await Service().GetTicketByIdAsync(3, 4);

            Assert.Equal(ErrorCodes.Success, result.StatusCode);
            Assert.Equal(ErrorMessages.DataRetrievedSuccessfully, result.StatusMessage);
            Assert.Same(_repository.Row, result.ResultData);
            Assert.Equal((3, 4), (_repository.ReceivedEventId, _repository.ReceivedId));
        }

        [Fact]
        public async Task GetTicketByIdAsync_NotFound_ReturnsNotFound()
        {
            var result = await Service().GetTicketByIdAsync(3, 4);

            Assert.Equal(ErrorCodes.NotFound, result.StatusCode);
            Assert.Equal(ErrorMessages.NoRecordFound, result.StatusMessage);
        }

        [Fact]
        public async Task GetTicketByIdAsync_NoUser_ReturnsUnAuthorized()
        {
            var result = await Service(TestUsers.Anonymous()).GetTicketByIdAsync(3, 4);

            Assert.Equal(ErrorCodes.UnAuthorized, result.StatusCode);
            Assert.Empty(_repository.CallNames);
        }

        [Fact]
        public async Task GetTicketByIdAsync_RepositoryThrows_ReturnsInternalServerError()
        {
            _repository.Throws = true;

            var result = await Service().GetTicketByIdAsync(3, 4);

            Assert.Equal(ErrorCodes.InternalServerError, result.StatusCode);
            Assert.Equal(ErrorMessages.InternalServerError, result.StatusMessage);
        }

        [Fact]
        public async Task GetTicketTypesAsync_ReturnsTheList()
        {
            _repository.Types = [new EventLookupResult { Id = 1, Name = "VIP" }];

            var result = await Service().GetTicketTypesAsync();

            Assert.Equal(ErrorCodes.Success, result.StatusCode);
            Assert.Equal(ErrorMessages.DataRetrievedSuccessfully, result.StatusMessage);
            Assert.Same(_repository.Types, result.ResultData);
        }

        [Fact]
        public async Task GetTicketTypesAsync_NoUser_ReturnsUnAuthorized()
        {
            var result = await Service(TestUsers.Anonymous()).GetTicketTypesAsync();

            Assert.Equal(ErrorCodes.UnAuthorized, result.StatusCode);
            Assert.Empty(_repository.CallNames);
        }

        [Fact]
        public async Task GetTicketTypesAsync_RepositoryThrows_ReturnsInternalServerError()
        {
            _repository.Throws = true;

            var result = await Service().GetTicketTypesAsync();

            Assert.Equal(ErrorCodes.InternalServerError, result.StatusCode);
        }

        [Fact]
        public async Task AddTicketAsync_Saved_ReturnsCreatedWithTheNewId()
        {
            _repository.Outcome = new TicketingSaveResult { Result = 17 };
            var input = Ticket();

            var result = await Service().AddTicketAsync(3, input);

            Assert.Equal(ErrorCodes.Created, result.StatusCode);
            Assert.Equal(ErrorMessages.SavedSuccessfully, result.StatusMessage);
            Assert.Equal(17, result.ResultData);
            Assert.Same(input, _repository.ReceivedArgument);
            Assert.Equal(3, _repository.ReceivedEventId);
        }

        [Theory]
        [InlineData(0, ErrorCodes.NotFound, ErrorMessages.NoRecordFound)]
        [InlineData(-1, ErrorCodes.Conflict, EventMessages.TicketTypeExists)]
        [InlineData(-2, ErrorCodes.UnprocessableEntity, EventMessages.TicketTypeInvalid)]
        [InlineData(-5, ErrorCodes.UnprocessableEntity, EventMessages.TicketSalesPeriodInvalid)]
        [InlineData(-6, ErrorCodes.Conflict, EventMessages.EventCompleted)]
        [InlineData(-8, ErrorCodes.UnprocessableEntity, EventMessages.TicketLimit)]
        [InlineData(-9, ErrorCodes.Conflict, EventMessages.RegistrationFormDisabled)]
        [InlineData(-10, ErrorCodes.UnprocessableEntity, EventMessages.TicketCapacityExceeded)]
        [InlineData(-11, ErrorCodes.InternalServerError, ErrorMessages.SaveFailed)]
        public async Task AddTicketAsync_ProcedureRefuses_MapsTheCode(int code, int status, string message)
        {
            _repository.Outcome = new TicketingSaveResult { Result = code };

            var result = await Service().AddTicketAsync(3, Ticket());

            Assert.Equal(status, result.StatusCode);
            Assert.Equal(message, result.StatusMessage);
            Assert.Null(result.ResultData);
        }

        [Fact]
        public async Task AddTicketAsync_NoUser_ReturnsUnAuthorized()
        {
            var result = await Service(TestUsers.Anonymous()).AddTicketAsync(3, Ticket());

            Assert.Equal(ErrorCodes.UnAuthorized, result.StatusCode);
            Assert.Empty(_repository.CallNames);
        }

        [Fact]
        public async Task AddTicketAsync_RepositoryThrows_ReturnsInternalServerError()
        {
            _repository.Throws = true;

            var result = await Service().AddTicketAsync(3, Ticket());

            Assert.Equal(ErrorCodes.InternalServerError, result.StatusCode);
            Assert.Equal(ErrorMessages.InternalServerError, result.StatusMessage);
        }

        [Theory]
        [InlineData(1, ErrorCodes.Success, ErrorMessages.UpdatedSuccessfully)]
        [InlineData(0, ErrorCodes.NotFound, ErrorMessages.NoRecordFound)]
        [InlineData(-1, ErrorCodes.Conflict, EventMessages.TicketTypeExists)]
        [InlineData(-2, ErrorCodes.UnprocessableEntity, EventMessages.TicketTypeInvalid)]
        [InlineData(-5, ErrorCodes.UnprocessableEntity, EventMessages.TicketSalesPeriodInvalid)]
        [InlineData(-6, ErrorCodes.Conflict, EventMessages.EventCompleted)]
        [InlineData(-9, ErrorCodes.Conflict, EventMessages.RegistrationFormDisabled)]
        [InlineData(-10, ErrorCodes.UnprocessableEntity, EventMessages.TicketCapacityExceeded)]
        [InlineData(-8, ErrorCodes.InternalServerError, ErrorMessages.SaveFailed)]
        public async Task UpdateTicketAsync_MapsTheOutcome(int code, int status, string message)
        {
            _repository.Outcome = new TicketingSaveResult { Result = code };

            var result = await Service().UpdateTicketAsync(3, 4, Ticket());

            Assert.Equal(status, result.StatusCode);
            Assert.Equal(message, result.StatusMessage);
            Assert.Equal((3, 4), (_repository.ReceivedEventId, _repository.ReceivedId));
        }

        [Fact]
        public async Task UpdateTicketAsync_NoUser_ReturnsUnAuthorized()
        {
            var result = await Service(TestUsers.Anonymous()).UpdateTicketAsync(3, 4, Ticket());

            Assert.Equal(ErrorCodes.UnAuthorized, result.StatusCode);
            Assert.Empty(_repository.CallNames);
        }

        [Fact]
        public async Task UpdateTicketAsync_RepositoryThrows_ReturnsInternalServerError()
        {
            _repository.Throws = true;

            var result = await Service().UpdateTicketAsync(3, 4, Ticket());

            Assert.Equal(ErrorCodes.InternalServerError, result.StatusCode);
        }

        [Theory]
        [InlineData(1, ErrorCodes.Success, ErrorMessages.DeleteSuccess)]
        [InlineData(0, ErrorCodes.NotFound, ErrorMessages.NoRecordFound)]
        [InlineData(-6, ErrorCodes.Conflict, EventMessages.EventCompleted)]
        [InlineData(-9, ErrorCodes.Conflict, EventMessages.RegistrationFormDisabled)]
        [InlineData(-1, ErrorCodes.InternalServerError, ErrorMessages.DeleteFailed)]
        public async Task DeleteTicketAsync_MapsTheOutcome(int code, int status, string message)
        {
            _repository.Outcome = new TicketingSaveResult { Result = code };

            var result = await Service().DeleteTicketAsync(3, 4);

            Assert.Equal(status, result.StatusCode);
            Assert.Equal(message, result.StatusMessage);
            Assert.Equal((3, 4), (_repository.ReceivedEventId, _repository.ReceivedId));
        }

        [Fact]
        public async Task DeleteTicketAsync_NoUser_ReturnsUnAuthorized()
        {
            var result = await Service(TestUsers.Anonymous()).DeleteTicketAsync(3, 4);

            Assert.Equal(ErrorCodes.UnAuthorized, result.StatusCode);
            Assert.Empty(_repository.CallNames);
        }

        [Fact]
        public async Task DeleteTicketAsync_RepositoryThrows_ReturnsInternalServerError()
        {
            _repository.Throws = true;

            var result = await Service().DeleteTicketAsync(3, 4);

            Assert.Equal(ErrorCodes.InternalServerError, result.StatusCode);
        }
    }
}
