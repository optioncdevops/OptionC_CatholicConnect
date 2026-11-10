namespace CatholicConnect.Diocese.API.Tests.Controllers.Diocese
{
    /// <summary>
    /// Tests for <see cref="DioceseController"/>: token and feature right required, each action calls its service method once and maps
    /// the status of the ResultArgs to the HTTP answer.
    /// </summary>
    public class DioceseControllerTests
    {
        private readonly FakeServices _service = new();

        [Fact]
        public void Class_RequiresATokenAndTheDioceseFeature()
        {
            Assert.NotNull(typeof(DioceseController).GetCustomAttribute<AuthorizeAttribute>());
            Assert.Equal(DioceseFeature.Diocese, typeof(DioceseController).GetCustomAttribute<FeatureAccessAttribute>()!.Feature);
        }

        [Fact]
        public async Task GetDiocese_ServiceSucceeds_ReturnsOk()
        {
            var result = await new DioceseController(_service).GetDiocese();

            Assert.Equal(StatusCodes.Status200OK, ActionResults.StatusOf(result));
            Assert.Equal([nameof(IDioceseService.GetDioceseAsync)], _service.Calls);
        }

        [Fact]
        public async Task GetDiocese_ServiceAnswersNotFound_Returns404()
        {
            _service.Answer = new ResultArgs { StatusCode = ErrorCodes.NotFound, StatusMessage = ErrorMessages.NoRecordFound };

            var result = await new DioceseController(_service).GetDiocese();

            Assert.Equal(StatusCodes.Status404NotFound, ActionResults.StatusOf(result));
        }

        [Fact]
        public async Task GetDioceseOptions_ServiceSucceeds_ReturnsOk()
        {
            var result = await new DioceseController(_service).GetDioceseOptions();

            Assert.Equal(StatusCodes.Status200OK, ActionResults.StatusOf(result));
            Assert.Equal([nameof(IDioceseService.GetDioceseOptionsAsync)], _service.Calls);
        }

        [Fact]
        public async Task UpdateDiocese_IsAPutThatPassesTheBody()
        {
            var input = new DioceseDTO { Name = "Diocese" };

            var result = await new DioceseController(_service).UpdateDiocese(input);

            Assert.Single(ActionResults.AttributesOf<HttpPutAttribute>(typeof(DioceseController), nameof(DioceseController.UpdateDiocese)));
            Assert.Equal(StatusCodes.Status200OK, ActionResults.StatusOf(result));
            Assert.Same(input, _service.LastArgument);
        }

        [Fact]
        public async Task UpdateDiocese_ServiceAnswersNameConflict_Returns409WithTheBody()
        {
            _service.Answer = new ResultArgs { StatusCode = ErrorCodes.Conflict, StatusMessage = DioceseMessages.DioceseNameExists };

            var result = await new DioceseController(_service).UpdateDiocese(new DioceseDTO { Name = "Taken" });

            Assert.Equal(StatusCodes.Status409Conflict, ActionResults.StatusOf(result));
            Assert.Same(_service.Answer, Assert.IsType<ConflictObjectResult>(result).Value);
        }

        [Fact]
        public async Task UpdateDiocese_ServiceAnswersUnprocessable_Returns422()
        {
            _service.Answer = new ResultArgs { StatusCode = ErrorCodes.UnprocessableEntity, StatusMessage = DioceseMessages.StateNotInCountry };

            var result = await new DioceseController(_service).UpdateDiocese(new DioceseDTO());

            Assert.Equal(StatusCodes.Status422UnprocessableEntity, ActionResults.StatusOf(result));
        }
    }
}
