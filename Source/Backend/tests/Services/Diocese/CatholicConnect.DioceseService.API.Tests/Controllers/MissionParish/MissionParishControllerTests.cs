namespace CatholicConnect.Diocese.API.Tests.Controllers.MissionParish
{
    /// <summary>
    /// Tests for <see cref="MissionParishController"/>: token and feature right required, each action has its verb, calls its service method
    /// once with the bound value and maps the status of the ResultArgs to the HTTP answer.
    /// </summary>
    public class MissionParishControllerTests
    {
        private readonly FakeServices _service = new();

        [Fact]
        public void Class_RequiresATokenAndTheMissionParishFeature()
        {
            Assert.NotNull(typeof(MissionParishController).GetCustomAttribute<AuthorizeAttribute>());
            Assert.Equal(DioceseFeature.MissionParish, typeof(MissionParishController).GetCustomAttribute<FeatureAccessAttribute>()!.Feature);
        }

        [Theory]
        [InlineData(nameof(MissionParishController.GetMissionParishes), typeof(HttpGetAttribute))]
        [InlineData(nameof(MissionParishController.GetMissionParish), typeof(HttpGetAttribute))]
        [InlineData(nameof(MissionParishController.GetMissionParishOptions), typeof(HttpGetAttribute))]
        [InlineData(nameof(MissionParishController.SaveMissionParish), typeof(HttpPostAttribute))]
        [InlineData(nameof(MissionParishController.UpdateMissionParish), typeof(HttpPutAttribute))]
        [InlineData(nameof(MissionParishController.DeleteMissionParish), typeof(HttpDeleteAttribute))]
        public void Action_HasItsVerb(string action, Type verb)
        {
            Assert.Contains(typeof(MissionParishController).GetMethod(action)!.GetCustomAttributes(), attribute => attribute.GetType() == verb);
        }

        [Fact]
        public async Task GetMissionParishes_ServiceSucceeds_ReturnsOkAndPassesTheQuery()
        {
            var query = new MissionParishQueryDTO { MainParishId = 4 };

            var result = await new MissionParishController(_service).GetMissionParishes(query);

            Assert.Equal(StatusCodes.Status200OK, ActionResults.StatusOf(result));
            Assert.Equal([nameof(IMissionParishService.GetMissionParishListAsync)], _service.Calls);
            Assert.Same(query, _service.LastArgument);
        }

        [Fact]
        public async Task GetMissionParish_ServiceAnswersNotFound_Returns404()
        {
            _service.Answer = new ResultArgs { StatusCode = ErrorCodes.NotFound, StatusMessage = ErrorMessages.NoRecordFound };

            var result = await new MissionParishController(_service).GetMissionParish(7);

            Assert.Equal(StatusCodes.Status404NotFound, ActionResults.StatusOf(result));
            Assert.Equal(7, _service.LastArgument);
        }

        [Fact]
        public async Task GetMissionParishOptions_ServiceSucceeds_ReturnsOk()
        {
            var result = await new MissionParishController(_service).GetMissionParishOptions();

            Assert.Equal(StatusCodes.Status200OK, ActionResults.StatusOf(result));
            Assert.Equal([nameof(IMissionParishService.GetMissionParishOptionsAsync)], _service.Calls);
        }

        [Fact]
        public async Task SaveMissionParish_ServiceAnswersCreated_Returns201()
        {
            _service.Answer = new ResultArgs { StatusCode = ErrorCodes.Created, StatusMessage = ErrorMessages.SavedSuccessfully, ResultData = 30 };

            var result = await new MissionParishController(_service).SaveMissionParish(new MissionParishDTO());

            Assert.Equal(StatusCodes.Status201Created, ActionResults.StatusOf(result));
            Assert.Equal([nameof(IMissionParishService.AddMissionParishAsync)], _service.Calls);
        }

        [Fact]
        public async Task SaveMissionParish_ServiceAnswersUnprocessable_Returns422()
        {
            _service.Answer = new ResultArgs { StatusCode = ErrorCodes.UnprocessableEntity, StatusMessage = DioceseMessages.MainParishInvalid };

            var result = await new MissionParishController(_service).SaveMissionParish(new MissionParishDTO());

            Assert.Equal(StatusCodes.Status422UnprocessableEntity, ActionResults.StatusOf(result));
        }

        [Fact]
        public async Task UpdateMissionParish_ServiceSucceeds_ReturnsOkAndPassesTheBody()
        {
            var input = new MissionParishUpdateDTO { Id = 7 };

            var result = await new MissionParishController(_service).UpdateMissionParish(input);

            Assert.Equal(StatusCodes.Status200OK, ActionResults.StatusOf(result));
            Assert.Same(input, _service.LastArgument);
        }

        [Fact]
        public async Task DeleteMissionParish_ServiceAnswersForbidden_Returns403()
        {
            _service.Answer = new ResultArgs { StatusCode = ErrorCodes.Forbidden, StatusMessage = ErrorMessages.Forbidden };

            var result = await new MissionParishController(_service).DeleteMissionParish(7);

            Assert.Equal(StatusCodes.Status403Forbidden, ActionResults.StatusOf(result));
            Assert.Equal([nameof(IMissionParishService.DeleteMissionParishAsync)], _service.Calls);
        }
    }
}
