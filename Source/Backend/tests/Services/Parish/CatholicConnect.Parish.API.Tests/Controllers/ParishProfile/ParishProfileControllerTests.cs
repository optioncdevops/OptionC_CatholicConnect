namespace CatholicConnect.Parish.API.Tests.Controllers.ParishProfile
{
    /// <summary>
    /// Tests for <see cref="ParishProfileController"/>: the class is protected by the token and the Parish right, GetPastors carries the Our Pastors right,
    /// each action has its verb, the update reads a form, no request carries a parish, a diocese or a code, each action calls its service method once with
    /// the bound argument and maps the status of the ResultArgs to the HTTP answer, and the logo action answers the file itself.
    /// </summary>
    public class ParishProfileControllerTests
    {
        private readonly FakeParishProfileService _service = new();

        private ParishProfileController Controller()
        {
            return new ParishProfileController(_service) { ControllerContext = new ControllerContext { HttpContext = new DefaultHttpContext() } };
        }

        [Fact]
        public void Class_RequiresATokenAndTheParishRight_PastorsTheOurPastorsRight()
        {
            Assert.NotNull(typeof(ParishProfileController).GetCustomAttribute<AuthorizeAttribute>());
            Assert.Equal(ParishFeature.Parish, typeof(ParishProfileController).GetCustomAttribute<FeatureAccessAttribute>()!.Feature);
            Assert.Equal(ParishFeature.OurPastors, Assert.Single(ActionResults.AttributesOf<FeatureAccessAttribute>(typeof(ParishProfileController), nameof(ParishProfileController.GetPastors))).Feature);
        }

        [Fact]
        public void Actions_HaveTheExpectedVerbs()
        {
            Assert.Single(ActionResults.AttributesOf<HttpGetAttribute>(typeof(ParishProfileController), nameof(ParishProfileController.GetProfile)));
            Assert.Single(ActionResults.AttributesOf<HttpGetAttribute>(typeof(ParishProfileController), nameof(ParishProfileController.GetOptions)));
            Assert.Single(ActionResults.AttributesOf<HttpGetAttribute>(typeof(ParishProfileController), nameof(ParishProfileController.GetLogo)));
            Assert.Single(ActionResults.AttributesOf<HttpGetAttribute>(typeof(ParishProfileController), nameof(ParishProfileController.GetPastors)));
            Assert.Single(ActionResults.AttributesOf<HttpGetAttribute>(typeof(ParishProfileController), nameof(ParishProfileController.GetParishCluster)));
            Assert.Single(ActionResults.AttributesOf<HttpPutAttribute>(typeof(ParishProfileController), nameof(ParishProfileController.UpdateParish)));
        }

        [Fact]
        public void UpdateParish_ReadsItsBodyAsAForm()
        {
            var parameter = typeof(ParishProfileController).GetMethod(nameof(ParishProfileController.UpdateParish))!.GetParameters().Single();

            Assert.NotNull(parameter.GetCustomAttribute<FromFormAttribute>());
        }

        [Fact]
        public void Request_DoesNotCarryTheParishTheDioceseOrTheCode()
        {
            string[] names = [.. typeof(ParishProfileUpdateDTO).GetProperties().Select(property => property.Name)];

            Assert.DoesNotContain("Id", names);
            Assert.DoesNotContain("ParishId", names);
            Assert.DoesNotContain("DioceseId", names);
            Assert.DoesNotContain("Code", names);
            Assert.DoesNotContain("UpdatedBy", names);
            Assert.DoesNotContain("LogoFileName", names);
        }

        [Fact]
        public async Task GetProfile_ServiceSucceeds_ReturnsOk()
        {
            var result = await Controller().GetProfile();

            Assert.Equal(StatusCodes.Status200OK, ActionResults.StatusOf(result));
            Assert.Equal([nameof(IParishProfileService.GetProfileAsync)], _service.Calls);
        }

        [Fact]
        public async Task GetProfile_ServiceAnswersNotFound_Returns404()
        {
            _service.Answer = new ResultArgs { StatusCode = ErrorCodes.NotFound, StatusMessage = ErrorMessages.NoRecordFound };

            var result = await Controller().GetProfile();

            Assert.Equal(StatusCodes.Status404NotFound, ActionResults.StatusOf(result));
        }

        [Fact]
        public async Task GetOptions_ServiceSucceeds_ReturnsOk()
        {
            var result = await Controller().GetOptions();

            Assert.Equal(StatusCodes.Status200OK, ActionResults.StatusOf(result));
            Assert.Equal([nameof(IParishProfileService.GetOptionsAsync)], _service.Calls);
        }

        [Fact]
        public async Task GetLogo_ServiceReturnsAFile_ReturnsTheImageFile()
        {
            byte[] content = [1, 2, 3];
            _service.Answer = new ResultArgs { StatusCode = ErrorCodes.Success, ResultData = new FileDownloadResult { Content = content, ContentType = "image/png" } };

            var result = await Controller().GetLogo();

            var file = Assert.IsType<FileContentResult>(result);
            Assert.Equal("image/png", file.ContentType);
            Assert.Equal(content, file.FileContents);
        }

        [Fact]
        public async Task GetLogo_ServiceAnswersNotFound_Returns404()
        {
            _service.Answer = new ResultArgs { StatusCode = ErrorCodes.NotFound, StatusMessage = ErrorMessages.NoRecordFound };

            var result = await Controller().GetLogo();

            Assert.Equal(StatusCodes.Status404NotFound, ActionResults.StatusOf(result));
        }

        [Fact]
        public async Task GetPastors_ServiceSucceeds_ReturnsOk()
        {
            var result = await Controller().GetPastors();

            Assert.Equal(StatusCodes.Status200OK, ActionResults.StatusOf(result));
            Assert.Equal([nameof(IParishProfileService.GetPastorsAsync)], _service.Calls);
        }

        [Fact]
        public async Task GetParishCluster_ServiceSucceeds_ReturnsOk()
        {
            var result = await Controller().GetParishCluster();

            Assert.Equal(StatusCodes.Status200OK, ActionResults.StatusOf(result));
            Assert.Equal([nameof(IParishProfileService.GetClusterAsync)], _service.Calls);
        }

        [Fact]
        public void GetParishCluster_TakesNoParameter()
        {
            Assert.Empty(typeof(ParishProfileController).GetMethod(nameof(ParishProfileController.GetParishCluster))!.GetParameters());
        }

        [Fact]
        public async Task GetPastorHistory_ServiceSucceeds_ReturnsOkAndPassesTheQuery()
        {
            var query = new PastorHistoryQueryDTO { PageNumber = 2, PageSize = 10 };

            var result = await Controller().GetPastorHistory(query);

            Assert.Equal(StatusCodes.Status200OK, ActionResults.StatusOf(result));
            Assert.Equal([nameof(IParishProfileService.GetPastorHistoryAsync)], _service.Calls);
            Assert.Same(query, _service.LastArgument);
        }

        [Fact]
        public void GetPastorHistory_IsAGetUnderTheParishRightAndReadsTheQueryString()
        {
            Assert.Single(ActionResults.AttributesOf<HttpGetAttribute>(typeof(ParishProfileController), nameof(ParishProfileController.GetPastorHistory)));
            Assert.Empty(ActionResults.AttributesOf<FeatureAccessAttribute>(typeof(ParishProfileController), nameof(ParishProfileController.GetPastorHistory)));
            var parameter = typeof(ParishProfileController).GetMethod(nameof(ParishProfileController.GetPastorHistory))!.GetParameters().Single();
            Assert.NotNull(parameter.GetCustomAttribute<FromQueryAttribute>());
        }

        [Fact]
        public async Task UpdateParish_ServiceSucceeds_ReturnsOkAndPassesTheBody()
        {
            var input = new ParishProfileUpdateDTO { Name = "St. Mary" };

            var result = await Controller().UpdateParish(input);

            Assert.Equal(StatusCodes.Status200OK, ActionResults.StatusOf(result));
            Assert.Equal([nameof(IParishProfileService.UpdateParishAsync)], _service.Calls);
            Assert.Same(input, _service.LastArgument);
        }

        [Theory]
        [InlineData(ErrorCodes.NotFound, StatusCodes.Status404NotFound)]
        [InlineData(ErrorCodes.Conflict, StatusCodes.Status409Conflict)]
        [InlineData(ErrorCodes.UnprocessableEntity, StatusCodes.Status422UnprocessableEntity)]
        [InlineData(ErrorCodes.InternalServerError, StatusCodes.Status500InternalServerError)]
        public async Task UpdateParish_ServiceRefuses_ReturnsTheMappedStatus(int code, int http)
        {
            _service.Answer = new ResultArgs { StatusCode = code, StatusMessage = "x" };

            var result = await Controller().UpdateParish(new ParishProfileUpdateDTO());

            Assert.Equal(http, ActionResults.StatusOf(result));
        }
    }
}
