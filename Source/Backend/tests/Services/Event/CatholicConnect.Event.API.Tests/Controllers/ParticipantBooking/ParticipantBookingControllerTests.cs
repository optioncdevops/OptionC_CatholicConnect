namespace CatholicConnect.Event.API.Tests.Controllers.ParticipantBooking
{
    /// <summary>
    /// Tests for the action of <see cref="ParticipantBookingController"/> added in phase 7 (GetMyLiveStreams, the participant join links): the class needs a
    /// participant token, the action is a GET, calls the live stream service once with the booking and maps the status to the HTTP answer. The phase 5 actions of
    /// this controller are not covered here (open item of phase 5).
    /// </summary>
    public class ParticipantBookingControllerTests
    {
        private readonly FakeBookingService _bookings = new();
        private readonly FakeLiveStreamService _liveStreams = new();

        private ParticipantBookingController Controller()
        {
            return new ParticipantBookingController(_bookings, _liveStreams) { ControllerContext = new ControllerContext { HttpContext = new DefaultHttpContext() } };
        }

        [Fact]
        public void Class_RequiresAParticipantToken()
        {
            var authorize = typeof(ParticipantBookingController).GetCustomAttribute<AuthorizeAttribute>();

            Assert.NotNull(authorize);
            Assert.Equal(ParticipantAuthentication.Scheme, authorize.AuthenticationSchemes);
            Assert.Null(typeof(ParticipantBookingController).GetCustomAttribute<AllowAnonymousAttribute>());
        }

        [Fact]
        public void GetMyLiveStreams_IsAGet()
        {
            Assert.Single(ActionResults.AttributesOf<HttpGetAttribute>(typeof(ParticipantBookingController), nameof(ParticipantBookingController.GetMyLiveStreams)));
        }

        [Fact]
        public async Task GetMyLiveStreams_ServiceSucceeds_ReturnsOkAndPassesTheBooking()
        {
            var result = await Controller().GetMyLiveStreams(11);

            Assert.Equal(StatusCodes.Status200OK, ActionResults.StatusOf(result));
            Assert.Equal([nameof(ILiveStreamService.GetMyLiveStreamsAsync)], _liveStreams.Calls);
            Assert.Equal(11, _liveStreams.LastId);
            Assert.Empty(_bookings.Calls);
        }

        [Fact]
        public async Task GetMyLiveStreams_ServiceAnswersNotFound_Returns404()
        {
            _liveStreams.Answer = new ResultArgs { StatusCode = ErrorCodes.NotFound, StatusMessage = ErrorMessages.NoRecordFound };

            var result = await Controller().GetMyLiveStreams(11);

            Assert.Equal(StatusCodes.Status404NotFound, ActionResults.StatusOf(result));
        }

        [Fact]
        public void PayBooking_IsAPost()
        {
            Assert.Single(ActionResults.AttributesOf<HttpPostAttribute>(typeof(ParticipantBookingController), nameof(ParticipantBookingController.PayBooking)));
        }

        [Fact]
        public async Task PayBooking_ServiceSucceeds_ReturnsOkAndPassesTheIdAndTheCard()
        {
            var input = new CardPaymentDTO { CardNumber = "4111111111111111" };

            var result = await Controller().PayBooking(11, input);

            Assert.Equal(StatusCodes.Status200OK, ActionResults.StatusOf(result));
            Assert.Equal([nameof(IBookingService.PayBookingAsync)], _bookings.Calls);
            Assert.Equal(11, _bookings.LastId);
            Assert.Same(input, _bookings.LastArgument);
        }

        [Theory]
        [InlineData(ErrorCodes.Conflict, StatusCodes.Status409Conflict)]
        [InlineData(ErrorCodes.NotFound, StatusCodes.Status404NotFound)]
        [InlineData(EventErrorCodes.ServiceUnavailable, StatusCodes.Status503ServiceUnavailable)]
        public async Task PayBooking_ServiceRefuses_ReturnsTheMatchingStatus(int serviceStatus, int httpStatus)
        {
            _bookings.Answer = new ResultArgs { StatusCode = serviceStatus, StatusMessage = EventMessages.CardDeclined };

            var result = await Controller().PayBooking(11, new CardPaymentDTO());

            Assert.Equal(httpStatus, ActionResults.StatusOf(result));
        }
    }
}
