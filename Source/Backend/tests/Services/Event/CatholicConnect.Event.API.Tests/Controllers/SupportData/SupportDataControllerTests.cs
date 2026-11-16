namespace CatholicConnect.Event.API.Tests.Controllers.SupportData
{
    /// <summary>
    /// Tests for <see cref="SupportDataController"/>: the class needs a token, each action has its verb and right, calls its service method once with the
    /// bound argument and maps the status of the ResultArgs to the HTTP answer.
    /// </summary>
    public class SupportDataControllerTests
    {
        private readonly FakeSupportDataService _service = new();

        private SupportDataController Controller()
        {
            return new SupportDataController(_service) { ControllerContext = new ControllerContext { HttpContext = new DefaultHttpContext() } };
        }

        [Fact]
        public void Class_RequiresAToken()
        {
            Assert.NotNull(typeof(SupportDataController).GetCustomAttribute<AuthorizeAttribute>());
            Assert.Null(typeof(SupportDataController).GetCustomAttribute<AllowAnonymousAttribute>());
        }

        [Fact]
        public void Actions_HaveTheExpectedVerbs()
        {
            Assert.Single(ActionResults.AttributesOf<HttpGetAttribute>(typeof(SupportDataController), nameof(SupportDataController.GetSupportData)));
            Assert.Single(ActionResults.AttributesOf<HttpGetAttribute>(typeof(SupportDataController), nameof(SupportDataController.GetSupportDataById)));
            Assert.Single(ActionResults.AttributesOf<HttpGetAttribute>(typeof(SupportDataController), nameof(SupportDataController.GetCountries)));
            Assert.Single(ActionResults.AttributesOf<HttpGetAttribute>(typeof(SupportDataController), nameof(SupportDataController.GetStates)));
            Assert.Single(ActionResults.AttributesOf<HttpPostAttribute>(typeof(SupportDataController), nameof(SupportDataController.SaveSupportData)));
            Assert.Single(ActionResults.AttributesOf<HttpPutAttribute>(typeof(SupportDataController), nameof(SupportDataController.UpdateSupportData)));
            Assert.Single(ActionResults.AttributesOf<HttpDeleteAttribute>(typeof(SupportDataController), nameof(SupportDataController.DeleteSupportData)));
        }

        [Fact]
        public void Actions_HaveTheirRight()
        {
            foreach (string action in new[] { nameof(SupportDataController.GetSupportData), nameof(SupportDataController.GetSupportDataById), nameof(SupportDataController.SaveSupportData), nameof(SupportDataController.UpdateSupportData), nameof(SupportDataController.DeleteSupportData) })
            {
                Assert.Single(ActionResults.AttributesOf<NodeFeatureAccessAttribute>(typeof(SupportDataController), action));
            }

            Assert.Equal(EventFeature.Countries, ActionResults.AttributesOf<FeatureAccessAttribute>(typeof(SupportDataController), nameof(SupportDataController.GetCountries)).Single().Feature);
            Assert.Equal(EventFeature.States, ActionResults.AttributesOf<FeatureAccessAttribute>(typeof(SupportDataController), nameof(SupportDataController.GetStates)).Single().Feature);
        }

        [Fact]
        public void Actions_DoNotAcceptAParishOrAnAuditValueFromTheRequest()
        {
            foreach (var type in new[] { typeof(SupportDataDTO), typeof(SupportDataKeyDTO), typeof(SupportDataQueryDTO), typeof(CountryQueryDTO), typeof(StateQueryDTO) })
            {
                string[] names = [.. type.GetProperties().Select(property => property.Name)];

                Assert.DoesNotContain("ParishId", names);
                Assert.DoesNotContain("CreatedBy", names);
                Assert.DoesNotContain("UpdatedBy", names);
            }
        }

        [Fact]
        public async Task GetSupportData_ServiceSucceeds_ReturnsOkAndPassesTheQuery()
        {
            var query = new SupportDataQueryDTO { NodeId = 4, PageNumber = 2, PageSize = 5, Search = "pl" };

            var result = await Controller().GetSupportData(query);

            Assert.Equal(StatusCodes.Status200OK, ActionResults.StatusOf(result));
            Assert.Equal([nameof(ISupportDataService.GetSupportDataListAsync)], _service.Calls);
            Assert.Same(query, _service.LastArgument);
        }

        [Fact]
        public async Task GetSupportData_ServiceAnswersUnAuthorized_Returns401()
        {
            _service.Answer = new ResultArgs { StatusCode = ErrorCodes.UnAuthorized, StatusMessage = ErrorMessages.UnAuthorized };

            var result = await Controller().GetSupportData(new SupportDataQueryDTO());

            Assert.Equal(StatusCodes.Status401Unauthorized, ActionResults.StatusOf(result));
        }

        [Fact]
        public async Task GetSupportDataById_ServiceSucceeds_ReturnsOkAndPassesTheKey()
        {
            var key = new SupportDataKeyDTO { NodeId = 3, Id = 4 };

            var result = await Controller().GetSupportDataById(key);

            Assert.Equal(StatusCodes.Status200OK, ActionResults.StatusOf(result));
            Assert.Equal([nameof(ISupportDataService.GetSupportDataByIdAsync)], _service.Calls);
            Assert.Same(key, _service.LastArgument);
        }

        [Fact]
        public async Task GetSupportDataById_ServiceAnswersNotFound_Returns404WithTheBody()
        {
            _service.Answer = new ResultArgs { StatusCode = ErrorCodes.NotFound, StatusMessage = ErrorMessages.NoRecordFound };

            var result = await Controller().GetSupportDataById(new SupportDataKeyDTO { NodeId = 3, Id = 4 });

            Assert.Equal(StatusCodes.Status404NotFound, ActionResults.StatusOf(result));
            Assert.Same(_service.Answer, Assert.IsType<NotFoundObjectResult>(result).Value);
        }

        [Fact]
        public async Task GetCountries_ServiceSucceeds_ReturnsOkAndPassesTheQuery()
        {
            var query = new CountryQueryDTO { Search = "b" };

            var result = await Controller().GetCountries(query);

            Assert.Equal(StatusCodes.Status200OK, ActionResults.StatusOf(result));
            Assert.Equal([nameof(ISupportDataService.GetCountryListAsync)], _service.Calls);
            Assert.Same(query, _service.LastArgument);
        }

        [Fact]
        public async Task GetStates_ServiceSucceeds_ReturnsOkAndPassesTheQuery()
        {
            var query = new StateQueryDTO { CountryId = 1 };

            var result = await Controller().GetStates(query);

            Assert.Equal(StatusCodes.Status200OK, ActionResults.StatusOf(result));
            Assert.Equal([nameof(ISupportDataService.GetStateListAsync)], _service.Calls);
            Assert.Same(query, _service.LastArgument);
        }

        [Fact]
        public async Task SaveSupportData_ServiceCreates_Returns201AndPassesTheBody()
        {
            _service.Answer = new ResultArgs { StatusCode = ErrorCodes.Created, StatusMessage = ErrorMessages.SavedSuccessfully, ResultData = 12 };
            var input = new SupportDataDTO { NodeId = 1, Name = "Chapel" };

            var result = await Controller().SaveSupportData(input);

            Assert.Equal(StatusCodes.Status201Created, ActionResults.StatusOf(result));
            Assert.Equal([nameof(ISupportDataService.AddSupportDataAsync)], _service.Calls);
            Assert.Same(input, _service.LastArgument);
        }

        [Theory]
        [InlineData(ErrorCodes.Conflict, StatusCodes.Status409Conflict)]
        [InlineData(ErrorCodes.InternalServerError, StatusCodes.Status500InternalServerError)]
        public async Task SaveSupportData_ServiceRefuses_ReturnsTheMappedStatus(int code, int http)
        {
            _service.Answer = new ResultArgs { StatusCode = code, StatusMessage = "x" };

            var result = await Controller().SaveSupportData(new SupportDataDTO());

            Assert.Equal(http, ActionResults.StatusOf(result));
        }

        [Fact]
        public async Task UpdateSupportData_ServiceSucceeds_ReturnsOkAndPassesTheIdAndBody()
        {
            var input = new SupportDataDTO { NodeId = 1, Name = "Chapel" };

            var result = await Controller().UpdateSupportData(4, input);

            Assert.Equal(StatusCodes.Status200OK, ActionResults.StatusOf(result));
            Assert.Equal([nameof(ISupportDataService.UpdateSupportDataAsync)], _service.Calls);
            Assert.Equal(4, _service.LastId);
            Assert.Same(input, _service.LastArgument);
        }

        [Theory]
        [InlineData(ErrorCodes.NotFound, StatusCodes.Status404NotFound)]
        [InlineData(ErrorCodes.Conflict, StatusCodes.Status409Conflict)]
        public async Task UpdateSupportData_ServiceRefuses_ReturnsTheMappedStatus(int code, int http)
        {
            _service.Answer = new ResultArgs { StatusCode = code, StatusMessage = "x" };

            var result = await Controller().UpdateSupportData(4, new SupportDataDTO());

            Assert.Equal(http, ActionResults.StatusOf(result));
        }

        [Fact]
        public async Task DeleteSupportData_ServiceSucceeds_ReturnsOkAndPassesTheKey()
        {
            var key = new SupportDataKeyDTO { NodeId = 3, Id = 4 };

            var result = await Controller().DeleteSupportData(key);

            Assert.Equal(StatusCodes.Status200OK, ActionResults.StatusOf(result));
            Assert.Equal([nameof(ISupportDataService.DeleteSupportDataAsync)], _service.Calls);
            Assert.Same(key, _service.LastArgument);
        }

        [Theory]
        [InlineData(ErrorCodes.NotFound, StatusCodes.Status404NotFound)]
        [InlineData(ErrorCodes.Conflict, StatusCodes.Status409Conflict)]
        public async Task DeleteSupportData_ServiceRefuses_ReturnsTheMappedStatus(int code, int http)
        {
            _service.Answer = new ResultArgs { StatusCode = code, StatusMessage = "x" };

            var result = await Controller().DeleteSupportData(new SupportDataKeyDTO { NodeId = 3, Id = 4 });

            Assert.Equal(http, ActionResults.StatusOf(result));
        }
    }
}
