namespace CatholicConnect.Diocese.API.Tests.Controllers.Priest
{
    /// <summary>
    /// Tests for <see cref="PriestController"/>: token and feature right required, each action has its verb, calls its service method
    /// once with the bound value and maps the status of the ResultArgs to the HTTP answer.
    /// </summary>
    public class PriestControllerTests
    {
        private readonly FakePriestService _service = new();

        private PriestController Controller()
        {
            return new PriestController(_service) { ControllerContext = new ControllerContext { HttpContext = new DefaultHttpContext() } };
        }

        [Fact]
        public void Class_RequiresATokenAndThePastorsFeature()
        {
            Assert.NotNull(typeof(PriestController).GetCustomAttribute<AuthorizeAttribute>());
            Assert.Equal(DioceseFeature.Pastors, typeof(PriestController).GetCustomAttribute<FeatureAccessAttribute>()!.Feature);
            Assert.Equal(14, (int)DioceseFeature.Pastors);
        }

        [Theory]
        [InlineData(nameof(PriestController.GetPriests), typeof(HttpGetAttribute))]
        [InlineData(nameof(PriestController.GetPriest), typeof(HttpGetAttribute))]
        [InlineData(nameof(PriestController.GetPriestOptions), typeof(HttpGetAttribute))]
        [InlineData(nameof(PriestController.GetPriestPhoto), typeof(HttpGetAttribute))]
        [InlineData(nameof(PriestController.GetPriestSignature), typeof(HttpGetAttribute))]
        [InlineData(nameof(PriestController.SavePriest), typeof(HttpPostAttribute))]
        [InlineData(nameof(PriestController.UpdatePriest), typeof(HttpPutAttribute))]
        [InlineData(nameof(PriestController.SavePriestPhoto), typeof(HttpPutAttribute))]
        [InlineData(nameof(PriestController.SavePriestSignature), typeof(HttpPutAttribute))]
        [InlineData(nameof(PriestController.DeletePriest), typeof(HttpDeleteAttribute))]
        [InlineData(nameof(PriestController.DeletePriestPhoto), typeof(HttpDeleteAttribute))]
        [InlineData(nameof(PriestController.DeletePriestSignature), typeof(HttpDeleteAttribute))]
        public void Action_HasItsVerb(string action, Type verb)
        {
            Assert.Contains(typeof(PriestController).GetMethod(action)!.GetCustomAttributes(), attribute => attribute.GetType() == verb);
        }

        [Fact]
        public void Controller_PublicActionsAreExactlyTheTwelvePriestActions()
        {
            string[] actions = [.. typeof(PriestController).GetMethods(BindingFlags.Public | BindingFlags.Instance | BindingFlags.DeclaredOnly).Select(method => method.Name)];

            Assert.Equal(12, actions.Length);
            string[] expected =
            [
                nameof(PriestController.DeletePriest), nameof(PriestController.DeletePriestPhoto), nameof(PriestController.DeletePriestSignature), nameof(PriestController.GetPriest),
                nameof(PriestController.GetPriestOptions), nameof(PriestController.GetPriestPhoto), nameof(PriestController.GetPriestSignature), nameof(PriestController.GetPriests),
                nameof(PriestController.SavePriest), nameof(PriestController.SavePriestPhoto), nameof(PriestController.SavePriestSignature), nameof(PriestController.UpdatePriest)
            ];
            Assert.Equal(expected.Order(), actions.Order());
        }

        [Fact]
        public async Task GetPriests_ServiceSucceeds_ReturnsOkAndPassesTheQuery()
        {
            var query = new PriestQueryDTO { PageNumber = 2 };

            var result = await Controller().GetPriests(query);

            Assert.Equal(StatusCodes.Status200OK, ActionResults.StatusOf(result));
            Assert.Equal([nameof(IPriestService.GetPriestListAsync)], _service.Calls);
            Assert.Same(query, _service.LastArgument);
        }

        [Fact]
        public async Task GetPriest_ServiceAnswersNotFound_Returns404()
        {
            _service.Answer = new ResultArgs { StatusCode = ErrorCodes.NotFound, StatusMessage = ErrorMessages.NoRecordFound };

            var result = await Controller().GetPriest(5);

            Assert.Equal(StatusCodes.Status404NotFound, ActionResults.StatusOf(result));
            Assert.Equal([nameof(IPriestService.GetPriestByIdAsync)], _service.Calls);
            Assert.Equal(5, _service.LastArgument);
        }

        [Fact]
        public async Task GetPriestOptions_ServiceSucceeds_ReturnsOk()
        {
            var result = await Controller().GetPriestOptions();

            Assert.Equal(StatusCodes.Status200OK, ActionResults.StatusOf(result));
            Assert.Equal([nameof(IPriestService.GetPriestOptionsAsync)], _service.Calls);
        }

        [Fact]
        public async Task GetPriestPhoto_ServiceAnswersNotFound_Returns404AndPassesTheId()
        {
            _service.Answer = new ResultArgs { StatusCode = ErrorCodes.NotFound, StatusMessage = ErrorMessages.NoRecordFound };

            var result = await Controller().GetPriestPhoto(7);

            Assert.Equal(StatusCodes.Status404NotFound, ActionResults.StatusOf(result));
            Assert.Equal([nameof(IPriestService.GetPhotoAsync)], _service.Calls);
            Assert.Equal(7, _service.LastArgument);
        }

        [Fact]
        public async Task GetPriestSignature_ServiceAnswersAFile_ReturnsTheFile()
        {
            _service.Answer = new ResultArgs { StatusCode = ErrorCodes.Success, StatusMessage = ErrorMessages.DataRetrievedSuccessfully, ResultData = new FileDownloadResult { Content = [1, 2, 3], ContentType = "image/png" } };

            var result = await Controller().GetPriestSignature(7);

            var file = Assert.IsType<FileContentResult>(result);
            Assert.Equal("image/png", file.ContentType);
            Assert.Equal([nameof(IPriestService.GetSignatureAsync)], _service.Calls);
            Assert.Equal(7, _service.LastArgument);
        }

        [Fact]
        public async Task SavePriest_ServiceAnswersCreated_Returns201()
        {
            _service.Answer = new ResultArgs { StatusCode = ErrorCodes.Created, StatusMessage = ErrorMessages.SavedSuccessfully, ResultData = 9 };
            var input = new PriestDTO();

            var result = await Controller().SavePriest(input);

            Assert.Equal(StatusCodes.Status201Created, ActionResults.StatusOf(result));
            Assert.Equal([nameof(IPriestService.AddPriestAsync)], _service.Calls);
            Assert.Same(input, _service.LastArgument);
        }

        [Fact]
        public async Task SavePriest_ServiceAnswersConflict_Returns409()
        {
            _service.Answer = new ResultArgs { StatusCode = ErrorCodes.Conflict, StatusMessage = DioceseMessages.PriestBishopExists };

            var result = await Controller().SavePriest(new PriestDTO());

            Assert.Equal(StatusCodes.Status409Conflict, ActionResults.StatusOf(result));
        }

        [Fact]
        public async Task SavePriest_ServiceAnswersUnprocessable_Returns422()
        {
            _service.Answer = new ResultArgs { StatusCode = ErrorCodes.UnprocessableEntity, StatusMessage = DioceseMessages.PriestParishInvalid };

            var result = await Controller().SavePriest(new PriestDTO());

            Assert.Equal(StatusCodes.Status422UnprocessableEntity, ActionResults.StatusOf(result));
        }

        [Fact]
        public async Task UpdatePriest_ServiceSucceeds_ReturnsOkAndPassesTheBody()
        {
            var input = new PriestUpdateDTO { Id = 5 };

            var result = await Controller().UpdatePriest(input);

            Assert.Equal(StatusCodes.Status200OK, ActionResults.StatusOf(result));
            Assert.Equal([nameof(IPriestService.UpdatePriestAsync)], _service.Calls);
            Assert.Same(input, _service.LastArgument);
        }

        [Fact]
        public async Task UpdatePriest_ServiceAnswersNotFound_Returns404()
        {
            _service.Answer = new ResultArgs { StatusCode = ErrorCodes.NotFound, StatusMessage = ErrorMessages.NoRecordFound };

            var result = await Controller().UpdatePriest(new PriestUpdateDTO { Id = 5 });

            Assert.Equal(StatusCodes.Status404NotFound, ActionResults.StatusOf(result));
        }

        [Fact]
        public async Task SavePriestPhoto_ServiceSucceeds_ReturnsOkAndPassesTheForm()
        {
            var input = new PriestPhotoDTO { Id = 5 };

            var result = await Controller().SavePriestPhoto(input);

            Assert.Equal(StatusCodes.Status200OK, ActionResults.StatusOf(result));
            Assert.Equal([nameof(IPriestService.SavePhotoAsync)], _service.Calls);
            Assert.Same(input, _service.LastArgument);
        }

        [Fact]
        public async Task SavePriestSignature_ServiceSucceeds_ReturnsOkAndPassesTheForm()
        {
            var input = new PriestSignatureDTO { Id = 5 };

            var result = await Controller().SavePriestSignature(input);

            Assert.Equal(StatusCodes.Status200OK, ActionResults.StatusOf(result));
            Assert.Equal([nameof(IPriestService.SaveSignatureAsync)], _service.Calls);
            Assert.Same(input, _service.LastArgument);
        }

        [Fact]
        public async Task DeletePriest_ServiceSucceeds_ReturnsOkAndPassesTheId()
        {
            var result = await Controller().DeletePriest(5);

            Assert.Equal(StatusCodes.Status200OK, ActionResults.StatusOf(result));
            Assert.Equal([nameof(IPriestService.DeletePriestAsync)], _service.Calls);
            Assert.Equal(5, _service.LastArgument);
        }

        [Fact]
        public async Task DeletePriest_ServiceAnswersConflict_Returns409()
        {
            _service.Answer = new ResultArgs { StatusCode = ErrorCodes.Conflict, StatusMessage = DioceseMessages.PriestReferred };

            var result = await Controller().DeletePriest(5);

            Assert.Equal(StatusCodes.Status409Conflict, ActionResults.StatusOf(result));
        }

        [Fact]
        public async Task DeletePriestPhoto_ServiceSucceeds_ReturnsOkAndPassesTheId()
        {
            var result = await Controller().DeletePriestPhoto(5);

            Assert.Equal(StatusCodes.Status200OK, ActionResults.StatusOf(result));
            Assert.Equal([nameof(IPriestService.DeletePhotoAsync)], _service.Calls);
            Assert.Equal(5, _service.LastArgument);
        }

        [Fact]
        public async Task DeletePriestSignature_ServiceAnswersForbidden_Returns403()
        {
            _service.Answer = new ResultArgs { StatusCode = ErrorCodes.Forbidden, StatusMessage = ErrorMessages.Forbidden };

            var result = await Controller().DeletePriestSignature(5);

            Assert.Equal(StatusCodes.Status403Forbidden, ActionResults.StatusOf(result));
            Assert.Equal([nameof(IPriestService.DeleteSignatureAsync)], _service.Calls);
        }
    }
}
