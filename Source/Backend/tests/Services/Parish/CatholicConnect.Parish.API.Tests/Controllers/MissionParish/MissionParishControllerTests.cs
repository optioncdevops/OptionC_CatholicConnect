namespace CatholicConnect.Parish.API.Tests.Controllers.MissionParish
{
    /// <summary>
    /// Tests for <see cref="MissionParishController"/>: the class is protected by the token and the Mission Parishes right, each action has its verb, no
    /// request carries a parish or a diocese, each action calls its service method once with the bound argument and maps the status of the ResultArgs to the HTTP answer.
    /// </summary>
    public class MissionParishControllerTests
    {
        private readonly FakeMissionParishService _service = new();

        private MissionParishController Controller()
        {
            return new MissionParishController(_service) { ControllerContext = new ControllerContext { HttpContext = new DefaultHttpContext() } };
        }

        [Fact]
        public void Class_RequiresATokenAndTheMissionParishesRight()
        {
            Assert.NotNull(typeof(MissionParishController).GetCustomAttribute<AuthorizeAttribute>());
            Assert.Equal(ParishFeature.MissionParishes, typeof(MissionParishController).GetCustomAttribute<FeatureAccessAttribute>()!.Feature);
        }

        [Fact]
        public void Actions_HaveTheExpectedVerbs()
        {
            Assert.Single(ActionResults.AttributesOf<HttpGetAttribute>(typeof(MissionParishController), nameof(MissionParishController.GetMissionParishes)));
            Assert.Single(ActionResults.AttributesOf<HttpGetAttribute>(typeof(MissionParishController), nameof(MissionParishController.GetMissionParish)));
            Assert.Single(ActionResults.AttributesOf<HttpGetAttribute>(typeof(MissionParishController), nameof(MissionParishController.GetOptions)));
            Assert.Single(ActionResults.AttributesOf<HttpPostAttribute>(typeof(MissionParishController), nameof(MissionParishController.SaveMissionParish)));
            Assert.Single(ActionResults.AttributesOf<HttpPutAttribute>(typeof(MissionParishController), nameof(MissionParishController.UpdateMissionParish)));
            Assert.Single(ActionResults.AttributesOf<HttpDeleteAttribute>(typeof(MissionParishController), nameof(MissionParishController.DeleteMissionParish)));
        }

        [Fact]
        public void Requests_DoNotCarryAParishADioceseOrAnAuditValue()
        {
            foreach (var type in new[] { typeof(MissionParishDTO), typeof(MissionParishUpdateDTO), typeof(MissionParishQueryDTO) })
            {
                string[] names = [.. type.GetProperties().Select(property => property.Name)];

                Assert.DoesNotContain("ParishId", names);
                Assert.DoesNotContain("MainParishId", names);
                Assert.DoesNotContain("DioceseId", names);
                Assert.DoesNotContain("CreatedBy", names);
                Assert.DoesNotContain("UpdatedBy", names);
            }
        }

        [Fact]
        public async Task GetMissionParishes_ServiceSucceeds_ReturnsOkAndPassesTheQuery()
        {
            var query = new MissionParishQueryDTO { PageNumber = 2, PageSize = 5, Search = "st" };

            var result = await Controller().GetMissionParishes(query);

            Assert.Equal(StatusCodes.Status200OK, ActionResults.StatusOf(result));
            Assert.Equal([nameof(IMissionParishService.GetMissionParishListAsync)], _service.Calls);
            Assert.Same(query, _service.LastArgument);
        }

        [Fact]
        public async Task GetMissionParish_ServiceSucceeds_ReturnsOkAndPassesTheId()
        {
            var result = await Controller().GetMissionParish(4);

            Assert.Equal(StatusCodes.Status200OK, ActionResults.StatusOf(result));
            Assert.Equal(4, _service.LastArgument);
        }

        [Fact]
        public async Task GetMissionParish_ServiceAnswersNotFound_Returns404()
        {
            _service.Answer = new ResultArgs { StatusCode = ErrorCodes.NotFound, StatusMessage = ErrorMessages.NoRecordFound };

            var result = await Controller().GetMissionParish(4);

            Assert.Equal(StatusCodes.Status404NotFound, ActionResults.StatusOf(result));
        }

        [Fact]
        public async Task GetOptions_ServiceSucceeds_ReturnsOk()
        {
            var result = await Controller().GetOptions();

            Assert.Equal(StatusCodes.Status200OK, ActionResults.StatusOf(result));
            Assert.Equal([nameof(IMissionParishService.GetOptionsAsync)], _service.Calls);
        }

        [Fact]
        public async Task SaveMissionParish_ServiceCreates_Returns201AndPassesTheBody()
        {
            _service.Answer = new ResultArgs { StatusCode = ErrorCodes.Created, StatusMessage = ErrorMessages.SavedSuccessfully, ResultData = 12 };
            var input = new MissionParishDTO { Name = "St. Joseph Mission" };

            var result = await Controller().SaveMissionParish(input);

            Assert.Equal(StatusCodes.Status201Created, ActionResults.StatusOf(result));
            Assert.Same(input, _service.LastArgument);
        }

        [Theory]
        [InlineData(ErrorCodes.Conflict, StatusCodes.Status409Conflict)]
        [InlineData(ErrorCodes.UnprocessableEntity, StatusCodes.Status422UnprocessableEntity)]
        [InlineData(ErrorCodes.InternalServerError, StatusCodes.Status500InternalServerError)]
        public async Task SaveMissionParish_ServiceRefuses_ReturnsTheMappedStatus(int code, int http)
        {
            _service.Answer = new ResultArgs { StatusCode = code, StatusMessage = "x" };

            var result = await Controller().SaveMissionParish(new MissionParishDTO());

            Assert.Equal(http, ActionResults.StatusOf(result));
        }

        [Fact]
        public async Task UpdateMissionParish_ServiceSucceeds_ReturnsOkAndPassesTheBody()
        {
            var input = new MissionParishUpdateDTO { Id = 4, Name = "St. Joseph Mission" };

            var result = await Controller().UpdateMissionParish(input);

            Assert.Equal(StatusCodes.Status200OK, ActionResults.StatusOf(result));
            Assert.Same(input, _service.LastArgument);
        }

        [Theory]
        [InlineData(ErrorCodes.NotFound, StatusCodes.Status404NotFound)]
        [InlineData(ErrorCodes.Conflict, StatusCodes.Status409Conflict)]
        [InlineData(ErrorCodes.UnprocessableEntity, StatusCodes.Status422UnprocessableEntity)]
        public async Task UpdateMissionParish_ServiceRefuses_ReturnsTheMappedStatus(int code, int http)
        {
            _service.Answer = new ResultArgs { StatusCode = code, StatusMessage = "x" };

            var result = await Controller().UpdateMissionParish(new MissionParishUpdateDTO());

            Assert.Equal(http, ActionResults.StatusOf(result));
        }

        [Fact]
        public async Task DeleteMissionParish_ServiceSucceeds_ReturnsOkAndPassesTheId()
        {
            var result = await Controller().DeleteMissionParish(7);

            Assert.Equal(StatusCodes.Status200OK, ActionResults.StatusOf(result));
            Assert.Equal([nameof(IMissionParishService.DeleteMissionParishAsync)], _service.Calls);
            Assert.Equal(7, _service.LastArgument);
        }

        [Theory]
        [InlineData(ErrorCodes.NotFound, StatusCodes.Status404NotFound)]
        [InlineData(ErrorCodes.Conflict, StatusCodes.Status409Conflict)]
        public async Task DeleteMissionParish_ServiceRefuses_ReturnsTheMappedStatus(int code, int http)
        {
            _service.Answer = new ResultArgs { StatusCode = code, StatusMessage = "x" };

            var result = await Controller().DeleteMissionParish(7);

            Assert.Equal(http, ActionResults.StatusOf(result));
        }
    }
}
