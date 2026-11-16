namespace CatholicConnect.Event.API.Tests.Controllers.CheckIn
{
    /// <summary>
    /// Tests for <see cref="CheckInController"/>: the class needs a token and the Check-In right, each action has its verb, calls its service method once with the bound
    /// arguments and maps the status of the ResultArgs to the HTTP answer (an already checked-in attendee is a 409 that still carries the attendee).
    /// </summary>
    public class CheckInControllerTests
    {
        private readonly FakeCheckInService _service = new();

        private CheckInController Controller()
        {
            return new CheckInController(_service) { ControllerContext = new ControllerContext { HttpContext = new DefaultHttpContext() } };
        }

        [Fact]
        public void Class_RequiresATokenAndTheCheckInRight()
        {
            Assert.NotNull(typeof(CheckInController).GetCustomAttribute<AuthorizeAttribute>());
            Assert.Null(typeof(CheckInController).GetCustomAttribute<AllowAnonymousAttribute>());
            Assert.Equal(EventFeature.CheckIn, typeof(CheckInController).GetCustomAttribute<FeatureAccessAttribute>()!.Feature);
        }

        [Fact]
        public void Actions_HaveTheExpectedVerbs()
        {
            Assert.Single(ActionResults.AttributesOf<HttpGetAttribute>(typeof(CheckInController), nameof(CheckInController.GetCheckIns)));
            Assert.Single(ActionResults.AttributesOf<HttpPostAttribute>(typeof(CheckInController), nameof(CheckInController.CheckIn)));
            Assert.Single(ActionResults.AttributesOf<HttpPutAttribute>(typeof(CheckInController), nameof(CheckInController.CheckInAttendee)));
            Assert.Single(ActionResults.AttributesOf<HttpPutAttribute>(typeof(CheckInController), nameof(CheckInController.UndoCheckIn)));
        }

        [Fact]
        public async Task GetCheckIns_ServiceSucceeds_ReturnsOkAndPassesTheQuery()
        {
            var query = new AttendeeQueryDTO { EventId = 3, CheckedIn = false };

            var result = await Controller().GetCheckIns(query);

            Assert.Equal(StatusCodes.Status200OK, ActionResults.StatusOf(result));
            Assert.Equal([nameof(ICheckInService.GetCheckInListAsync)], _service.Calls);
            Assert.Same(query, _service.LastArgument);
        }

        [Fact]
        public async Task CheckIn_ServiceSucceeds_ReturnsOkAndPassesTheCode()
        {
            var input = new CheckInDTO { AttendeeCode = "ATK3M9Q2W7XD" };

            var result = await Controller().CheckIn(3, input);

            Assert.Equal(StatusCodes.Status200OK, ActionResults.StatusOf(result));
            Assert.Equal([nameof(ICheckInService.CheckInAsync)], _service.Calls);
            Assert.Equal(3, _service.LastEventId);
            Assert.Same(input, _service.LastArgument);
        }

        [Fact]
        public async Task CheckIn_AlreadyCheckedIn_Returns409WithTheAttendee()
        {
            var attendee = new CheckInOutcomeResult { Id = 41, FirstName = "Mary" };
            _service.Answer = new ResultArgs { StatusCode = ErrorCodes.Conflict, StatusMessage = EventMessages.AttendeeAlreadyCheckedIn, ResultData = attendee };

            var result = await Controller().CheckIn(3, new CheckInDTO { AttendeeCode = "AT1" });

            Assert.Equal(StatusCodes.Status409Conflict, ActionResults.StatusOf(result));
            var body = Assert.IsType<ResultArgs>(Assert.IsType<ObjectResult>(result, exactMatch: false).Value);
            Assert.Same(attendee, body.ResultData);
        }

        [Fact]
        public async Task CheckIn_UnknownCode_Returns404()
        {
            _service.Answer = new ResultArgs { StatusCode = ErrorCodes.NotFound, StatusMessage = ErrorMessages.NoRecordFound };

            var result = await Controller().CheckIn(3, new CheckInDTO { AttendeeCode = "AT1" });

            Assert.Equal(StatusCodes.Status404NotFound, ActionResults.StatusOf(result));
        }

        [Fact]
        public async Task CheckInAttendee_ServiceSucceeds_ReturnsOkAndPassesTheIds()
        {
            var result = await Controller().CheckInAttendee(3, 41);

            Assert.Equal(StatusCodes.Status200OK, ActionResults.StatusOf(result));
            Assert.Equal([nameof(ICheckInService.CheckInAttendeeAsync)], _service.Calls);
            Assert.Equal((3, 41), (_service.LastEventId, _service.LastId));
        }

        [Fact]
        public async Task UndoCheckIn_ServiceSucceeds_ReturnsOkAndPassesTheIds()
        {
            var result = await Controller().UndoCheckIn(3, 41);

            Assert.Equal(StatusCodes.Status200OK, ActionResults.StatusOf(result));
            Assert.Equal([nameof(ICheckInService.UndoCheckInAsync)], _service.Calls);
            Assert.Equal((3, 41), (_service.LastEventId, _service.LastId));
        }

        [Fact]
        public async Task UndoCheckIn_NotCheckedIn_Returns409()
        {
            _service.Answer = new ResultArgs { StatusCode = ErrorCodes.Conflict, StatusMessage = EventMessages.AttendeeNotCheckedIn };

            var result = await Controller().UndoCheckIn(3, 41);

            Assert.Equal(StatusCodes.Status409Conflict, ActionResults.StatusOf(result));
        }
    }
}
