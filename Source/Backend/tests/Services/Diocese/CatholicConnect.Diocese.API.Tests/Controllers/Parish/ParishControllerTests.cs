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
        [InlineData(nameof(ParishController.GetParishLogo), typeof(HttpGetAttribute))]
        [InlineData(nameof(ParishController.SaveParishLogo), typeof(HttpPutAttribute))]
        [InlineData(nameof(ParishController.DeleteParishLogo), typeof(HttpDeleteAttribute))]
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

        [Fact]
        public void SaveParishLogo_ReadsItsBodyAsAForm()
        {
            var parameter = typeof(ParishController).GetMethod(nameof(ParishController.SaveParishLogo))!.GetParameters().Single();

            Assert.NotNull(parameter.GetCustomAttribute<FromFormAttribute>());
        }

        [Fact]
        public async Task GetParishLogo_ServiceAnswersAFile_ReturnsTheFileAndPassesTheId()
        {
            byte[] content = [1, 2, 3];
            _service.Answer = new ResultArgs { StatusCode = ErrorCodes.Success, ResultData = new FileDownloadResult { Content = content, ContentType = "image/png" } };

            var result = await new ParishController(_service) { ControllerContext = new ControllerContext { HttpContext = new DefaultHttpContext() } }.GetParishLogo(5);

            var file = Assert.IsType<FileContentResult>(result);
            Assert.Equal("image/png", file.ContentType);
            Assert.Equal(content, file.FileContents);
            Assert.Equal([nameof(IParishService.GetParishLogoAsync)], _service.Calls);
            Assert.Equal(5, _service.LastArgument);
        }

        [Fact]
        public async Task GetParishLogo_ServiceAnswersNotFound_Returns404()
        {
            _service.Answer = new ResultArgs { StatusCode = ErrorCodes.NotFound, StatusMessage = ErrorMessages.NoRecordFound };

            var result = await new ParishController(_service).GetParishLogo(5);

            Assert.Equal(StatusCodes.Status404NotFound, ActionResults.StatusOf(result));
        }

        [Fact]
        public async Task SaveParishLogo_ServiceSucceeds_ReturnsOkAndPassesTheBody()
        {
            var input = new ParishLogoDTO { Id = 5 };
            _service.Answer = new ResultArgs { StatusCode = ErrorCodes.Success, StatusMessage = DioceseMessages.ParishLogoUploaded };

            var result = await new ParishController(_service).SaveParishLogo(input);

            Assert.Equal(StatusCodes.Status200OK, ActionResults.StatusOf(result));
            Assert.Equal([nameof(IParishService.SaveParishLogoAsync)], _service.Calls);
            Assert.Same(input, _service.LastArgument);
        }

        [Theory]
        [InlineData(ErrorCodes.BadRequest, StatusCodes.Status400BadRequest)]
        [InlineData(ErrorCodes.NotFound, StatusCodes.Status404NotFound)]
        [InlineData(ErrorCodes.InternalServerError, StatusCodes.Status500InternalServerError)]
        public async Task SaveParishLogo_ServiceRefuses_ReturnsTheMappedStatus(int code, int http)
        {
            _service.Answer = new ResultArgs { StatusCode = code, StatusMessage = "x" };

            var result = await new ParishController(_service).SaveParishLogo(new ParishLogoDTO { Id = 5 });

            Assert.Equal(http, ActionResults.StatusOf(result));
        }

        [Fact]
        public async Task DeleteParishLogo_ServiceSucceeds_ReturnsOkAndPassesTheId()
        {
            var result = await new ParishController(_service).DeleteParishLogo(5);

            Assert.Equal(StatusCodes.Status200OK, ActionResults.StatusOf(result));
            Assert.Equal([nameof(IParishService.DeleteParishLogoAsync)], _service.Calls);
            Assert.Equal(5, _service.LastArgument);
        }

        [Fact]
        public async Task DeleteParishLogo_ServiceAnswersNotFound_Returns404()
        {
            _service.Answer = new ResultArgs { StatusCode = ErrorCodes.NotFound, StatusMessage = ErrorMessages.NoRecordFound };

            var result = await new ParishController(_service).DeleteParishLogo(5);

            Assert.Equal(StatusCodes.Status404NotFound, ActionResults.StatusOf(result));
        }
    }
}
