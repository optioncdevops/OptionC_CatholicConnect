namespace CatholicConnect.Diocese.API.Tests.Legacy
{
    /// <summary>
    /// Tests for <see cref="LegacyDioceseForwarder"/>: a refusal of the guard is answered without calling the legacy API; an allowed call is
    /// sent to LegacyDioceseApi:BaseUrl with a transformer for the legacy route; a legacy API that does not answer gives 503 with the catalog message.
    /// </summary>
    public class LegacyDioceseForwarderTests
    {
        private readonly FakeHttpForwarder _http = new();

        private readonly FakeLegacyWriteGuard _guard = new();

        private LegacyDioceseForwarder Forwarder()
        {
            var options = Options.Create(LegacyTestSettings.Create());
            return new LegacyDioceseForwarder(_http, _guard, new LegacyDioceseTokenGenerator(options), options, new UserContextData { UserId = 7, DioceseId = 1 }, NullLogger<LegacyDioceseForwarder>.Instance);
        }

        private static LegacyDioceseController Controller()
        {
            return new LegacyDioceseController(new FakeLegacyDioceseService(), new FakeLegacyDioceseForwarder()) { ControllerContext = new ControllerContext { HttpContext = new DefaultHttpContext() } };
        }

        private static ResultArgs Allowed()
        {
            return new ResultArgs { StatusCode = ErrorCodes.Success, ResultData = new LegacyForwardResult { LegacyPath = "/api/v1/CatholicSchool/GetList", Link = new LegacyDioceseLinkResult { LegacyDioceseId = 6, LegacySiteLoginId = 900 } } };
        }

        [Theory]
        [InlineData(ErrorCodes.UnAuthorized)]
        [InlineData(ErrorCodes.Forbidden)]
        [InlineData(ErrorCodes.NotFound)]
        [InlineData(ErrorCodes.Conflict)]
        [InlineData(ErrorCodes.InternalServerError)]
        public async Task ForwardAsync_Refused_AnswersTheRefusalWithoutCallingTheLegacyApi(int status)
        {
            var refusal = new ResultArgs { StatusCode = status, StatusMessage = "Refused." };

            var result = await Forwarder().ForwardAsync(Controller(), refusal, APIHttpType.HttpGet);

            var answer = Assert.IsAssignableFrom<ObjectResult>(result);
            Assert.Equal(status, answer.StatusCode);
            Assert.Same(refusal, answer.Value);
            Assert.Equal(0, _http.Calls);
        }

        [Fact]
        public async Task ForwardAsync_SuccessWithoutATarget_IsTreatedAsARefusal()
        {
            var result = await Forwarder().ForwardAsync(Controller(), new ResultArgs { StatusCode = ErrorCodes.Success }, APIHttpType.HttpGet);

            Assert.IsAssignableFrom<ObjectResult>(result);
            Assert.Equal(0, _http.Calls);
        }

        [Fact]
        public async Task ForwardAsync_Allowed_SendsToTheLegacyApiAndReturnsAnEmptyResult()
        {
            var result = await Forwarder().ForwardAsync(Controller(), Allowed(), APIHttpType.HttpGet);

            Assert.IsType<EmptyResult>(result);
            Assert.Equal(1, _http.Calls);
            Assert.Equal("http://legacy.test", _http.Destination);
            Assert.IsType<LegacyDioceseTransformer>(_http.Transformer);
        }

        [Theory]
        [InlineData(ErrorCodes.BadRequest)]
        [InlineData(ErrorCodes.Conflict)]
        public async Task ForwardAsync_BodyRefusedByTheGuard_AnswersTheRefusalWithoutCallingTheLegacyApi(int status)
        {
            _guard.Answer = new ResultArgs { StatusCode = status, StatusMessage = "Refused." };

            var result = await Forwarder().ForwardAsync(Controller(), Allowed(), APIHttpType.HttpPost);

            var answer = Assert.IsAssignableFrom<ObjectResult>(result);
            Assert.Equal(status, answer.StatusCode);
            Assert.Same(_guard.Answer, answer.Value);
            Assert.Equal(1, _guard.Calls);
            Assert.Equal(0, _http.Calls);
        }

        [Fact]
        public async Task ForwardAsync_LegacyApiDoesNotAnswer_Returns503WithTheCatalogMessage()
        {
            _http.Error = ForwarderError.Request;

            var result = await Forwarder().ForwardAsync(Controller(), Allowed(), APIHttpType.HttpGet);

            var answer = Assert.IsAssignableFrom<ObjectResult>(result);
            Assert.Equal(DioceseErrorCodes.LegacyApiUnavailable, answer.StatusCode);
            Assert.Equal(DioceseMessages.LegacyApiUnavailable, Assert.IsType<ResultArgs>(answer.Value).StatusMessage);
        }
    }
}
