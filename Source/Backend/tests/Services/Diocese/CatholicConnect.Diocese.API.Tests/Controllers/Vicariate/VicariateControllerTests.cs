namespace CatholicConnect.Diocese.API.Tests.Controllers.Vicariate
{
    /// <summary>
    /// Tests for <see cref="VicariateController"/>: token and feature right required, each action has its verb, calls its service method
    /// once with the bound value and maps the status of the ResultArgs to the HTTP answer.
    /// </summary>
    public class VicariateControllerTests
    {
        private readonly FakeServices _service = new();

        [Fact]
        public void Class_RequiresATokenAndTheVicariateFeature()
        {
            Assert.NotNull(typeof(VicariateController).GetCustomAttribute<AuthorizeAttribute>());
            Assert.Equal(DioceseFeature.Vicariate, typeof(VicariateController).GetCustomAttribute<FeatureAccessAttribute>()!.Feature);
        }

        [Theory]
        [InlineData(nameof(VicariateController.GetVicariates), typeof(HttpGetAttribute))]
        [InlineData(nameof(VicariateController.GetVicariate), typeof(HttpGetAttribute))]
        [InlineData(nameof(VicariateController.GetVicariateOptions), typeof(HttpGetAttribute))]
        [InlineData(nameof(VicariateController.SaveVicariate), typeof(HttpPostAttribute))]
        [InlineData(nameof(VicariateController.UpdateVicariate), typeof(HttpPutAttribute))]
        [InlineData(nameof(VicariateController.DeleteVicariate), typeof(HttpDeleteAttribute))]
        [InlineData(nameof(VicariateController.GetVicariateParishOptions), typeof(HttpGetAttribute))]
        [InlineData(nameof(VicariateController.AddParishesToVicariate), typeof(HttpPutAttribute))]
        public void Action_HasItsVerb(string action, Type verb)
        {
            Assert.Contains(typeof(VicariateController).GetMethod(action)!.GetCustomAttributes(), attribute => attribute.GetType() == verb);
        }

        [Fact]
        public async Task GetVicariates_ServiceSucceeds_ReturnsOkAndPassesTheQuery()
        {
            var query = new VicariateQueryDTO { PageNumber = 2 };

            var result = await new VicariateController(_service).GetVicariates(query);

            Assert.Equal(StatusCodes.Status200OK, ActionResults.StatusOf(result));
            Assert.Equal([nameof(IVicariateService.GetVicariateListAsync)], _service.Calls);
            Assert.Same(query, _service.LastArgument);
        }

        [Fact]
        public async Task GetVicariate_ServiceAnswersNotFound_Returns404()
        {
            _service.Answer = new ResultArgs { StatusCode = ErrorCodes.NotFound, StatusMessage = ErrorMessages.NoRecordFound };

            var result = await new VicariateController(_service).GetVicariate(5);

            Assert.Equal(StatusCodes.Status404NotFound, ActionResults.StatusOf(result));
            Assert.Equal(5, _service.LastArgument);
        }

        [Fact]
        public async Task GetVicariateOptions_ServiceSucceeds_ReturnsOk()
        {
            var result = await new VicariateController(_service).GetVicariateOptions();

            Assert.Equal(StatusCodes.Status200OK, ActionResults.StatusOf(result));
            Assert.Equal([nameof(IVicariateService.GetVicariateOptionsAsync)], _service.Calls);
        }

        [Fact]
        public async Task SaveVicariate_ServiceAnswersCreated_Returns201()
        {
            _service.Answer = new ResultArgs { StatusCode = ErrorCodes.Created, StatusMessage = ErrorMessages.SavedSuccessfully, ResultData = 9 };

            var result = await new VicariateController(_service).SaveVicariate(new VicariateDTO());

            Assert.Equal(StatusCodes.Status201Created, ActionResults.StatusOf(result));
            Assert.Equal([nameof(IVicariateService.AddVicariateAsync)], _service.Calls);
        }

        [Fact]
        public async Task SaveVicariate_ServiceAnswersConflict_Returns409()
        {
            _service.Answer = new ResultArgs { StatusCode = ErrorCodes.Conflict, StatusMessage = DioceseMessages.VicariateNameExists };

            var result = await new VicariateController(_service).SaveVicariate(new VicariateDTO());

            Assert.Equal(StatusCodes.Status409Conflict, ActionResults.StatusOf(result));
        }

        [Fact]
        public async Task UpdateVicariate_ServiceSucceeds_ReturnsOkAndPassesTheBody()
        {
            var input = new VicariateUpdateDTO { Id = 5 };

            var result = await new VicariateController(_service).UpdateVicariate(input);

            Assert.Equal(StatusCodes.Status200OK, ActionResults.StatusOf(result));
            Assert.Same(input, _service.LastArgument);
        }

        [Fact]
        public async Task DeleteVicariate_ServiceAnswersForbidden_Returns403()
        {
            _service.Answer = new ResultArgs { StatusCode = ErrorCodes.Forbidden, StatusMessage = ErrorMessages.Forbidden };

            var result = await new VicariateController(_service).DeleteVicariate(5);

            Assert.Equal(StatusCodes.Status403Forbidden, ActionResults.StatusOf(result));
            Assert.Equal([nameof(IVicariateService.DeleteVicariateAsync)], _service.Calls);
        }

        [Fact]
        public async Task GetVicariateParishOptions_ServiceSucceeds_ReturnsOkAndPassesTheId()
        {
            var result = await new VicariateController(_service).GetVicariateParishOptions(5);

            Assert.Equal(StatusCodes.Status200OK, ActionResults.StatusOf(result));
            Assert.Equal([nameof(IVicariateService.GetVicariateParishOptionsAsync)], _service.Calls);
            Assert.Equal(5, _service.LastArgument);
        }

        [Fact]
        public async Task AddParishesToVicariate_ServiceSucceeds_ReturnsOkAndPassesTheBody()
        {
            var input = new VicariateParishDTO { VicariateId = 5, ParishIds = [11, 12] };

            var result = await new VicariateController(_service).AddParishesToVicariate(input);

            Assert.Equal(StatusCodes.Status200OK, ActionResults.StatusOf(result));
            Assert.Equal([nameof(IVicariateService.AddParishesToVicariateAsync)], _service.Calls);
            Assert.Same(input, _service.LastArgument);
        }

        [Fact]
        public async Task AddParishesToVicariate_ServiceAnswersUnprocessable_Returns422()
        {
            _service.Answer = new ResultArgs { StatusCode = ErrorCodes.UnprocessableEntity, StatusMessage = DioceseMessages.VicariateParishInvalid };

            var result = await new VicariateController(_service).AddParishesToVicariate(new VicariateParishDTO { VicariateId = 5, ParishIds = [11] });

            Assert.Equal(StatusCodes.Status422UnprocessableEntity, ActionResults.StatusOf(result));
        }
    }
}
