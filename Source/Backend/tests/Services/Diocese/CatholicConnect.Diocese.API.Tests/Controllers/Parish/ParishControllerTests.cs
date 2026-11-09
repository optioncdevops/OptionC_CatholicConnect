namespace CatholicConnect.Diocese.API.Tests.Controllers.Parish
{
    /// <summary>
    /// Tests for <see cref="ParishController"/>: token and feature right required, each action has its verb, calls its service method once
    /// with the bound value and maps the status of the ResultArgs to the HTTP answer.
    /// </summary>
    public class ParishControllerTests
    {
        private readonly FakeServices _service = new();

        [Fact]
        public void Class_RequiresATokenAndTheParishFeature()
        {
            Assert.NotNull(typeof(ParishController).GetCustomAttribute<AuthorizeAttribute>());
            Assert.Equal(DioceseFeature.Parish, typeof(ParishController).GetCustomAttribute<FeatureAccessAttribute>()!.Feature);
        }

        [Theory]
        [InlineData(nameof(ParishController.GetParishes), typeof(HttpGetAttribute))]
        [InlineData(nameof(ParishController.GetParish), typeof(HttpGetAttribute))]
        [InlineData(nameof(ParishController.GetParishOptions), typeof(HttpGetAttribute))]
        [InlineData(nameof(ParishController.SaveParish), typeof(HttpPostAttribute))]
        [InlineData(nameof(ParishController.UpdateParish), typeof(HttpPutAttribute))]
        [InlineData(nameof(ParishController.DeleteParish), typeof(HttpDeleteAttribute))]
        public void Action_HasItsVerb(string action, Type verb)
        {
            Assert.Contains(typeof(ParishController).GetMethod(action)!.GetCustomAttributes(), attribute => attribute.GetType() == verb);
        }

        [Fact]
        public async Task GetParishes_ServiceSucceeds_ReturnsOkAndPassesTheQuery()
        {
            var query = new ParishQueryDTO { VicariateId = 3 };

            var result = await new ParishController(_service).GetParishes(query);

            Assert.Equal(StatusCodes.Status200OK, ActionResults.StatusOf(result));
            Assert.Equal([nameof(IParishService.GetParishListAsync)], _service.Calls);
            Assert.Same(query, _service.LastArgument);
        }

        [Fact]
        public async Task GetParish_ServiceAnswersNotFound_Returns404()
        {
            _service.Answer = new ResultArgs { StatusCode = ErrorCodes.NotFound, StatusMessage = ErrorMessages.NoRecordFound };

            var result = await new ParishController(_service).GetParish(5);

            Assert.Equal(StatusCodes.Status404NotFound, ActionResults.StatusOf(result));
            Assert.Equal(5, _service.LastArgument);
        }

        [Fact]
        public async Task GetParishOptions_ServiceSucceeds_ReturnsOk()
        {
            var result = await new ParishController(_service).GetParishOptions();

            Assert.Equal(StatusCodes.Status200OK, ActionResults.StatusOf(result));
            Assert.Equal([nameof(IParishService.GetParishOptionsAsync)], _service.Calls);
        }

        [Fact]
        public async Task SaveParish_ServiceAnswersCreated_Returns201()
        {
            _service.Answer = new ResultArgs { StatusCode = ErrorCodes.Created, StatusMessage = ErrorMessages.SavedSuccessfully, ResultData = 9 };

            var result = await new ParishController(_service).SaveParish(new ParishDTO());

            Assert.Equal(StatusCodes.Status201Created, ActionResults.StatusOf(result));
            Assert.Equal([nameof(IParishService.AddParishAsync)], _service.Calls);
        }

        [Fact]
        public async Task SaveParish_ServiceAnswersConflict_Returns409()
        {
            _service.Answer = new ResultArgs { StatusCode = ErrorCodes.Conflict, StatusMessage = DioceseMessages.ParishAdminEmailExists };

            var result = await new ParishController(_service).SaveParish(new ParishDTO());

            Assert.Equal(StatusCodes.Status409Conflict, ActionResults.StatusOf(result));
        }

        [Fact]
        public async Task UpdateParish_ServiceSucceeds_ReturnsOkAndPassesTheBody()
        {
            var input = new ParishUpdateDTO { Id = 5 };

            var result = await new ParishController(_service).UpdateParish(input);

            Assert.Equal(StatusCodes.Status200OK, ActionResults.StatusOf(result));
            Assert.Same(input, _service.LastArgument);
        }

        [Fact]
        public async Task DeleteParish_ServiceAnswersConflict_Returns409()
        {
            _service.Answer = new ResultArgs { StatusCode = ErrorCodes.Conflict, StatusMessage = DioceseMessages.ParishHasMissionParishes };

            var result = await new ParishController(_service).DeleteParish(5);

            Assert.Equal(StatusCodes.Status409Conflict, ActionResults.StatusOf(result));
            Assert.Equal([nameof(IParishService.DeleteParishAsync)], _service.Calls);
        }
    }
}
