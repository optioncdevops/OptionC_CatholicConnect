namespace CatholicConnect.Event.API.Tests.Controllers.Event
{
    /// <summary>
    /// Tests for <see cref="EventController"/>: the class needs a token and the Events right, each action has its verb, calls its service method once with the
    /// bound argument and maps the status of the ResultArgs to the HTTP answer.
    /// </summary>
    public class EventControllerTests
    {
        private readonly FakeEventService _service = new();

        private EventController Controller()
        {
            return new EventController(_service) { ControllerContext = new ControllerContext { HttpContext = new DefaultHttpContext() } };
        }

        [Fact]
        public void Class_RequiresATokenAndTheEventsRight()
        {
            Assert.NotNull(typeof(EventController).GetCustomAttribute<AuthorizeAttribute>());
            Assert.Null(typeof(EventController).GetCustomAttribute<AllowAnonymousAttribute>());
            Assert.Equal(EventFeature.Events, typeof(EventController).GetCustomAttribute<FeatureAccessAttribute>()!.Feature);
        }

        [Fact]
        public void Actions_HaveTheExpectedVerbs()
        {
            Assert.Single(ActionResults.AttributesOf<HttpGetAttribute>(typeof(EventController), nameof(EventController.GetEvents)));
            Assert.Single(ActionResults.AttributesOf<HttpGetAttribute>(typeof(EventController), nameof(EventController.GetEventById)));
            Assert.Single(ActionResults.AttributesOf<HttpGetAttribute>(typeof(EventController), nameof(EventController.GetEventOptions)));
            Assert.Single(ActionResults.AttributesOf<HttpGetAttribute>(typeof(EventController), nameof(EventController.GetCoordinators)));
            Assert.Single(ActionResults.AttributesOf<HttpPostAttribute>(typeof(EventController), nameof(EventController.SaveEvent)));
            Assert.Single(ActionResults.AttributesOf<HttpPutAttribute>(typeof(EventController), nameof(EventController.UpdateEvent)));
            Assert.Single(ActionResults.AttributesOf<HttpPutAttribute>(typeof(EventController), nameof(EventController.UpdateEventStatus)));
            Assert.Single(ActionResults.AttributesOf<HttpPutAttribute>(typeof(EventController), nameof(EventController.UpdateGreetings)));
            Assert.Single(ActionResults.AttributesOf<HttpDeleteAttribute>(typeof(EventController), nameof(EventController.DeleteEvent)));
            Assert.Single(ActionResults.AttributesOf<HttpPostAttribute>(typeof(EventController), nameof(EventController.CopyEvent)));
            Assert.Single(ActionResults.AttributesOf<HttpPutAttribute>(typeof(EventController), nameof(EventController.ArchiveEvent)));
            Assert.Single(ActionResults.AttributesOf<HttpPutAttribute>(typeof(EventController), nameof(EventController.RestoreEvent)));
        }

        [Fact]
        public void Actions_DoNotAcceptAParishOrAnAuditValueFromTheRequest()
        {
            foreach (var type in new[] { typeof(EventDTO), typeof(EventStatusDTO), typeof(EventGreetingsDTO), typeof(EventQueryDTO), typeof(CoordinatorQueryDTO) })
            {
                string[] names = [.. type.GetProperties().Select(property => property.Name)];

                Assert.DoesNotContain("ParishId", names);
                Assert.DoesNotContain("UserId", names);
                Assert.DoesNotContain("CreatedBy", names);
                Assert.DoesNotContain("UpdatedBy", names);
            }
        }

        [Fact]
        public async Task GetEvents_ServiceSucceeds_ReturnsOkAndPassesTheQuery()
        {
            var query = new EventQueryDTO { Tab = 1, PageNumber = 2, Search = "a" };

            var result = await Controller().GetEvents(query);

            Assert.Equal(StatusCodes.Status200OK, ActionResults.StatusOf(result));
            Assert.Equal([nameof(IEventService.GetEventListAsync)], _service.Calls);
            Assert.Same(query, _service.LastArgument);
        }

        [Fact]
        public async Task GetEvents_ServiceAnswersUnAuthorized_Returns401()
        {
            _service.Answer = new ResultArgs { StatusCode = ErrorCodes.UnAuthorized, StatusMessage = ErrorMessages.UnAuthorized };

            var result = await Controller().GetEvents(new EventQueryDTO());

            Assert.Equal(StatusCodes.Status401Unauthorized, ActionResults.StatusOf(result));
        }

        [Fact]
        public async Task GetEventById_ServiceSucceeds_ReturnsOkAndPassesTheId()
        {
            var result = await Controller().GetEventById(7);

            Assert.Equal(StatusCodes.Status200OK, ActionResults.StatusOf(result));
            Assert.Equal([nameof(IEventService.GetEventByIdAsync)], _service.Calls);
            Assert.Equal(7, _service.LastId);
        }

        [Fact]
        public async Task GetEventById_ServiceAnswersNotFound_Returns404WithTheBody()
        {
            _service.Answer = new ResultArgs { StatusCode = ErrorCodes.NotFound, StatusMessage = ErrorMessages.NoRecordFound };

            var result = await Controller().GetEventById(7);

            Assert.Equal(StatusCodes.Status404NotFound, ActionResults.StatusOf(result));
            Assert.Same(_service.Answer, Assert.IsType<NotFoundObjectResult>(result).Value);
        }

        [Fact]
        public async Task GetEventOptions_ServiceSucceeds_ReturnsOk()
        {
            var result = await Controller().GetEventOptions();

            Assert.Equal(StatusCodes.Status200OK, ActionResults.StatusOf(result));
            Assert.Equal([nameof(IEventService.GetEventOptionsAsync)], _service.Calls);
        }

        [Fact]
        public async Task GetCoordinators_ServiceSucceeds_ReturnsOkAndPassesTheQuery()
        {
            var query = new CoordinatorQueryDTO { Search = "an" };

            var result = await Controller().GetCoordinators(query);

            Assert.Equal(StatusCodes.Status200OK, ActionResults.StatusOf(result));
            Assert.Equal([nameof(IEventService.GetCoordinatorListAsync)], _service.Calls);
            Assert.Same(query, _service.LastArgument);
        }

        [Fact]
        public async Task SaveEvent_ServiceCreates_Returns201AndPassesTheBody()
        {
            _service.Answer = new ResultArgs { StatusCode = ErrorCodes.Created, StatusMessage = ErrorMessages.SavedSuccessfully, ResultData = 5 };
            var input = new EventDTO { Name = "Fair" };

            var result = await Controller().SaveEvent(input);

            Assert.Equal(StatusCodes.Status201Created, ActionResults.StatusOf(result));
            Assert.Equal([nameof(IEventService.AddEventAsync)], _service.Calls);
            Assert.Same(input, _service.LastArgument);
        }

        [Theory]
        [InlineData(ErrorCodes.Conflict, StatusCodes.Status409Conflict)]
        [InlineData(ErrorCodes.UnprocessableEntity, StatusCodes.Status422UnprocessableEntity)]
        [InlineData(ErrorCodes.InternalServerError, StatusCodes.Status500InternalServerError)]
        public async Task SaveEvent_ServiceRefuses_MapsTheStatus(int code, int http)
        {
            _service.Answer = new ResultArgs { StatusCode = code, StatusMessage = EventMessages.EventNameExists };

            var result = await Controller().SaveEvent(new EventDTO());

            Assert.Equal(http, ActionResults.StatusOf(result));
        }

        [Fact]
        public async Task UpdateEvent_ServiceSucceeds_ReturnsOkAndPassesIdAndBody()
        {
            var input = new EventDTO { Name = "Fair" };

            var result = await Controller().UpdateEvent(9, input);

            Assert.Equal(StatusCodes.Status200OK, ActionResults.StatusOf(result));
            Assert.Equal([nameof(IEventService.UpdateEventAsync)], _service.Calls);
            Assert.Equal(9, _service.LastId);
            Assert.Same(input, _service.LastArgument);
        }

        [Fact]
        public async Task UpdateEvent_ServiceAnswersConflict_Returns409()
        {
            _service.Answer = new ResultArgs { StatusCode = ErrorCodes.Conflict, StatusMessage = EventMessages.EventCompleted };

            var result = await Controller().UpdateEvent(9, new EventDTO());

            Assert.Equal(StatusCodes.Status409Conflict, ActionResults.StatusOf(result));
        }

        [Fact]
        public async Task UpdateEventStatus_ServiceSucceeds_ReturnsOkAndPassesIdAndBody()
        {
            var input = new EventStatusDTO { StatusId = 3 };

            var result = await Controller().UpdateEventStatus(9, input);

            Assert.Equal(StatusCodes.Status200OK, ActionResults.StatusOf(result));
            Assert.Equal([nameof(IEventService.UpdateEventStatusAsync)], _service.Calls);
            Assert.Equal(9, _service.LastId);
            Assert.Same(input, _service.LastArgument);
        }

        [Fact]
        public async Task UpdateGreetings_ServiceSucceeds_ReturnsOkAndPassesIdAndBody()
        {
            var input = new EventGreetingsDTO { Greeting1 = "Hello" };

            var result = await Controller().UpdateGreetings(9, input);

            Assert.Equal(StatusCodes.Status200OK, ActionResults.StatusOf(result));
            Assert.Equal([nameof(IEventService.UpdateGreetingsAsync)], _service.Calls);
            Assert.Equal(9, _service.LastId);
            Assert.Same(input, _service.LastArgument);
        }

        [Fact]
        public async Task ArchiveEvent_ServiceSucceeds_ReturnsOkAndPassesTheId()
        {
            var result = await Controller().ArchiveEvent(4);

            Assert.Equal(StatusCodes.Status200OK, ActionResults.StatusOf(result));
            Assert.Equal([nameof(IEventService.ArchiveEventAsync)], _service.Calls);
            Assert.Equal(4, _service.LastId);
        }

        [Fact]
        public async Task RestoreEvent_ServiceAnswersNotFound_Returns404()
        {
            _service.Answer = new ResultArgs { StatusCode = ErrorCodes.NotFound, StatusMessage = ErrorMessages.NoRecordFound };

            var result = await Controller().RestoreEvent(4);

            Assert.Equal(StatusCodes.Status404NotFound, ActionResults.StatusOf(result));
            Assert.Equal([nameof(IEventService.RestoreEventAsync)], _service.Calls);
        }

        [Fact]
        public async Task CopyEvent_ServiceCreates_Returns201AndPassesTheId()
        {
            _service.Answer = new ResultArgs { StatusCode = ErrorCodes.Created, StatusMessage = EventMessages.EventCopied, ResultData = 77 };

            var result = await Controller().CopyEvent(4);

            Assert.Equal(StatusCodes.Status201Created, ActionResults.StatusOf(result));
            Assert.Equal([nameof(IEventService.CopyEventAsync)], _service.Calls);
            Assert.Equal(4, _service.LastId);
        }

        [Fact]
        public async Task CopyEvent_ServiceAnswersNotFound_Returns404()
        {
            _service.Answer = new ResultArgs { StatusCode = ErrorCodes.NotFound, StatusMessage = ErrorMessages.NoRecordFound };

            var result = await Controller().CopyEvent(4);

            Assert.Equal(StatusCodes.Status404NotFound, ActionResults.StatusOf(result));
        }

        [Fact]
        public async Task DeleteEvent_ServiceSucceeds_ReturnsOkAndPassesTheId()
        {
            var result = await Controller().DeleteEvent(4);

            Assert.Equal(StatusCodes.Status200OK, ActionResults.StatusOf(result));
            Assert.Equal([nameof(IEventService.DeleteEventAsync)], _service.Calls);
            Assert.Equal(4, _service.LastId);
        }

        [Fact]
        public async Task DeleteEvent_ServiceAnswersNotFound_Returns404()
        {
            _service.Answer = new ResultArgs { StatusCode = ErrorCodes.NotFound, StatusMessage = ErrorMessages.NoRecordFound };

            var result = await Controller().DeleteEvent(4);

            Assert.Equal(StatusCodes.Status404NotFound, ActionResults.StatusOf(result));
        }
    }
}
