namespace CatholicConnect.ParishAcutis.API.Tests.Controllers.CongregationRequest
{
    /// <summary>
    /// Tests for <see cref="CongregationRequestController"/>: the class is protected by the token and the Congregation Requests right, each action has its verb and
    /// catalog name, calls its service method once with the bound argument and maps the status of the ResultArgs to the HTTP answer.
    /// </summary>
    public class CongregationRequestControllerTests
    {
        private readonly FakeCongregationRequestService _service = new();

        private CongregationRequestController Controller()
        {
            return new CongregationRequestController(_service) { ControllerContext = new ControllerContext { HttpContext = new DefaultHttpContext() } };
        }

        [Fact]
        public void Class_RequiresATokenAndTheCongregationRequestsRight()
        {
            Assert.NotNull(typeof(CongregationRequestController).GetCustomAttribute<AuthorizeAttribute>());
            Assert.Equal(ParishAcutisFeature.CongregationRequests, typeof(CongregationRequestController).GetCustomAttribute<FeatureAccessAttribute>()!.Feature);
        }

        [Fact]
        public void Actions_HaveTheExpectedVerbsAndCatalogNames()
        {
            var type = typeof(CongregationRequestController);
            Assert.Single(ActionResults.AttributesOf<HttpGetAttribute>(type, nameof(CongregationRequestController.GetRequests)));
            Assert.Single(ActionResults.AttributesOf<HttpGetAttribute>(type, nameof(CongregationRequestController.GetRequest)));
            Assert.Single(ActionResults.AttributesOf<HttpPutAttribute>(type, nameof(CongregationRequestController.ApproveRequest)));
            Assert.Single(ActionResults.AttributesOf<HttpPutAttribute>(type, nameof(CongregationRequestController.RejectRequest)));
            foreach (string action in new[] { nameof(CongregationRequestController.GetRequests), nameof(CongregationRequestController.GetRequest), nameof(CongregationRequestController.ApproveRequest), nameof(CongregationRequestController.RejectRequest) })
            {
                Assert.Equal(action, Assert.Single(ActionResults.AttributesOf<ActionNameAttribute>(type, action)).Name);
            }
        }

        [Fact]
        public void Reviews_DoNotAcceptAReviewerFromTheRequest()
        {
            foreach (var type in new[] { typeof(CongregationRequestApproveDTO), typeof(CongregationRequestRejectDTO) })
            {
                string[] names = [.. type.GetProperties().Select(property => property.Name)];

                Assert.DoesNotContain("ReviewedBy", names);
                Assert.DoesNotContain("UpdatedBy", names);
                Assert.DoesNotContain("Status", names);
            }
        }

        [Fact]
        public async Task GetRequests_ServiceSucceeds_ReturnsOkAndPassesTheQuery()
        {
            var query = new CongregationRequestQueryDTO { Status = 1 };

            var result = await Controller().GetRequests(query);

            Assert.Equal(StatusCodes.Status200OK, ActionResults.StatusOf(result));
            Assert.Equal([nameof(ICongregationRequestService.GetRequestListAsync)], _service.Calls);
            Assert.Same(query, _service.LastArgument);
        }

        [Fact]
        public async Task GetRequest_ServiceAnswersNotFound_Returns404()
        {
            _service.Answer = new ResultArgs { StatusCode = ErrorCodes.NotFound, StatusMessage = ErrorMessages.NoRecordFound };

            var result = await Controller().GetRequest(9);

            Assert.Equal(StatusCodes.Status404NotFound, ActionResults.StatusOf(result));
            Assert.Equal(9, _service.LastArgument);
        }

        [Theory]
        [InlineData(ErrorCodes.Success, StatusCodes.Status200OK)]
        [InlineData(ErrorCodes.NotFound, StatusCodes.Status404NotFound)]
        [InlineData(ErrorCodes.Conflict, StatusCodes.Status409Conflict)]
        [InlineData(ErrorCodes.UnprocessableEntity, StatusCodes.Status422UnprocessableEntity)]
        public async Task ApproveRequest_MapsTheServiceStatus(int code, int http)
        {
            _service.Answer = new ResultArgs { StatusCode = code, StatusMessage = ParishAcutisMessages.RequestApproved };
            var input = new CongregationRequestApproveDTO { Id = 9, CongregationId = 3 };

            var result = await Controller().ApproveRequest(input);

            Assert.Equal(http, ActionResults.StatusOf(result));
            Assert.Equal([nameof(ICongregationRequestService.ApproveRequestAsync)], _service.Calls);
            Assert.Same(input, _service.LastArgument);
        }

        [Theory]
        [InlineData(ErrorCodes.Success, StatusCodes.Status200OK)]
        [InlineData(ErrorCodes.Conflict, StatusCodes.Status409Conflict)]
        public async Task RejectRequest_MapsTheServiceStatus(int code, int http)
        {
            _service.Answer = new ResultArgs { StatusCode = code, StatusMessage = ParishAcutisMessages.RequestRejected };
            var input = new CongregationRequestRejectDTO { Id = 9, ReviewNote = "No." };

            var result = await Controller().RejectRequest(input);

            Assert.Equal(http, ActionResults.StatusOf(result));
            Assert.Same(input, _service.LastArgument);
        }

        [Theory]
        [InlineData(401)]
        [InlineData(500)]
        public async Task GetRequests_ServiceRefuses_ReturnsTheMappedStatus(int status)
        {
            _service.Answer = new ResultArgs { StatusCode = status, StatusMessage = ErrorMessages.UnAuthorized };

            var result = await Controller().GetRequests(new CongregationRequestQueryDTO());

            Assert.Equal(status, ActionResults.StatusOf(result));
            Assert.Same(_service.Answer, Assert.IsAssignableFrom<ObjectResult>(result).Value);
        }
    }
}
