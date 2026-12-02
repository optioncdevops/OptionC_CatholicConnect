namespace CatholicConnect.Event.API.Tests.Controllers.Ticket
{
    /// <summary>
    /// Tests for <see cref="TicketController"/>: the class needs a token and the Tickets right, each action has its verb, calls its service method once with the bound
    /// arguments and maps the status of the ResultArgs to the HTTP answer; no DTO carries the parish or an audit field.
    /// </summary>
    public class TicketControllerTests
    {
        private readonly FakeTicketService _service = new();

        private TicketController Controller()
        {
            return new TicketController(_service) { ControllerContext = new ControllerContext { HttpContext = new DefaultHttpContext() } };
        }

        [Fact]
        public void Class_RequiresATokenAndTheTicketsRight()
        {
            Assert.NotNull(typeof(TicketController).GetCustomAttribute<AuthorizeAttribute>());
            Assert.Null(typeof(TicketController).GetCustomAttribute<AllowAnonymousAttribute>());
            Assert.Equal(EventFeature.Tickets, typeof(TicketController).GetCustomAttribute<FeatureAccessAttribute>()!.Feature);
        }

        [Fact]
        public void Actions_HaveTheExpectedVerbs()
        {
            Assert.Single(ActionResults.AttributesOf<HttpGetAttribute>(typeof(TicketController), nameof(TicketController.GetTickets)));
            Assert.Single(ActionResults.AttributesOf<HttpGetAttribute>(typeof(TicketController), nameof(TicketController.GetTicketById)));
            Assert.Single(ActionResults.AttributesOf<HttpGetAttribute>(typeof(TicketController), nameof(TicketController.GetTicketTypes)));
            Assert.Single(ActionResults.AttributesOf<HttpPostAttribute>(typeof(TicketController), nameof(TicketController.SaveTicket)));
            Assert.Single(ActionResults.AttributesOf<HttpPutAttribute>(typeof(TicketController), nameof(TicketController.UpdateTicket)));
            Assert.Single(ActionResults.AttributesOf<HttpDeleteAttribute>(typeof(TicketController), nameof(TicketController.DeleteTicket)));
        }

        [Fact]
        public void Dtos_CarryNoParishNoAuditFieldAndNoBarcode()
        {
            string[] names = [.. typeof(TicketDTO).GetProperties().Select(property => property.Name)];

            Assert.DoesNotContain("ParishId", names);
            Assert.DoesNotContain("CreatedBy", names);
            Assert.DoesNotContain("UpdatedBy", names);
            Assert.DoesNotContain("Barcode", names);
            Assert.DoesNotContain("EventId", names);
        }

        [Fact]
        public async Task GetTickets_ServiceSucceeds_ReturnsOkAndPassesTheQuery()
        {
            var query = new EventContentQueryDTO { EventId = 3 };

            var result = await Controller().GetTickets(query);

            Assert.Equal(StatusCodes.Status200OK, ActionResults.StatusOf(result));
            Assert.Equal([nameof(ITicketService.GetTicketListAsync)], _service.Calls);
            Assert.Same(query, _service.LastArgument);
        }

        [Fact]
        public async Task GetTickets_ServiceAnswersNotFound_Returns404()
        {
            _service.Answer = new ResultArgs { StatusCode = ErrorCodes.NotFound, StatusMessage = ErrorMessages.NoRecordFound };

            var result = await Controller().GetTickets(new EventContentQueryDTO { EventId = 3 });

            Assert.Equal(StatusCodes.Status404NotFound, ActionResults.StatusOf(result));
        }

        [Fact]
        public async Task GetTicketById_ServiceSucceeds_ReturnsOkAndPassesTheIds()
        {
            var result = await Controller().GetTicketById(3, 4);

            Assert.Equal(StatusCodes.Status200OK, ActionResults.StatusOf(result));
            Assert.Equal([nameof(ITicketService.GetTicketByIdAsync)], _service.Calls);
            Assert.Equal((3, 4), (_service.LastEventId, _service.LastId));
        }

        [Fact]
        public async Task GetTicketTypes_ServiceSucceeds_ReturnsOk()
        {
            var result = await Controller().GetTicketTypes();

            Assert.Equal(StatusCodes.Status200OK, ActionResults.StatusOf(result));
            Assert.Equal([nameof(ITicketService.GetTicketTypesAsync)], _service.Calls);
        }

        [Fact]
        public async Task SaveTicket_ServiceCreates_Returns201AndPassesTheBody()
        {
            _service.Answer = new ResultArgs { StatusCode = ErrorCodes.Created, StatusMessage = ErrorMessages.SavedSuccessfully, ResultData = 9 };
            var input = new TicketDTO { TicketName = "General" };

            var result = await Controller().SaveTicket(3, input);

            Assert.Equal(StatusCodes.Status201Created, ActionResults.StatusOf(result));
            Assert.Equal([nameof(ITicketService.AddTicketAsync)], _service.Calls);
            Assert.Equal(3, _service.LastEventId);
            Assert.Same(input, _service.LastArgument);
        }

        [Theory]
        [InlineData(ErrorCodes.NotFound, StatusCodes.Status404NotFound)]
        [InlineData(ErrorCodes.Conflict, StatusCodes.Status409Conflict)]
        [InlineData(ErrorCodes.UnprocessableEntity, StatusCodes.Status422UnprocessableEntity)]
        [InlineData(ErrorCodes.InternalServerError, StatusCodes.Status500InternalServerError)]
        public async Task SaveTicket_ServiceRefuses_MapsTheStatus(int code, int http)
        {
            _service.Answer = new ResultArgs { StatusCode = code, StatusMessage = EventMessages.TicketCapacityExceeded };

            var result = await Controller().SaveTicket(3, new TicketDTO());

            Assert.Equal(http, ActionResults.StatusOf(result));
        }

        [Fact]
        public async Task UpdateTicket_ServiceSucceeds_ReturnsOkAndPassesTheIdsAndBody()
        {
            var input = new TicketDTO { TicketName = "General" };

            var result = await Controller().UpdateTicket(3, 4, input);

            Assert.Equal(StatusCodes.Status200OK, ActionResults.StatusOf(result));
            Assert.Equal([nameof(ITicketService.UpdateTicketAsync)], _service.Calls);
            Assert.Equal((3, 4), (_service.LastEventId, _service.LastId));
            Assert.Same(input, _service.LastArgument);
        }

        [Fact]
        public async Task DeleteTicket_ServiceSucceeds_ReturnsOkAndPassesTheIds()
        {
            var result = await Controller().DeleteTicket(3, 4);

            Assert.Equal(StatusCodes.Status200OK, ActionResults.StatusOf(result));
            Assert.Equal([nameof(ITicketService.DeleteTicketAsync)], _service.Calls);
            Assert.Equal((3, 4), (_service.LastEventId, _service.LastId));
        }

        [Fact]
        public async Task DeleteTicket_ServiceAnswersConflict_Returns409()
        {
            _service.Answer = new ResultArgs { StatusCode = ErrorCodes.Conflict, StatusMessage = EventMessages.EventCompleted };

            var result = await Controller().DeleteTicket(3, 4);

            Assert.Equal(StatusCodes.Status409Conflict, ActionResults.StatusOf(result));
        }
    }
}
