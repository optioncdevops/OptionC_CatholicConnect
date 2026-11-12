namespace CatholicConnect.Parish.API.Tests.Controllers.ChurchProfile
{
    /// <summary>
    /// Tests for <see cref="ChurchProfileController"/>: the class is protected by the token, each action carries its own feature right (Diocese, Vicariate),
    /// both are GET, each calls its service method once and maps the status of the ResultArgs to the HTTP answer.
    /// </summary>
    public class ChurchProfileControllerTests
    {
        private readonly FakeChurchProfileService _service = new();

        private ChurchProfileController Controller()
        {
            return new ChurchProfileController(_service) { ControllerContext = new ControllerContext { HttpContext = new DefaultHttpContext() } };
        }

        [Fact]
        public void Class_RequiresATokenAndEachActionItsFeature()
        {
            Assert.NotNull(typeof(ChurchProfileController).GetCustomAttribute<AuthorizeAttribute>());
            Assert.Null(typeof(ChurchProfileController).GetCustomAttribute<FeatureAccessAttribute>());
            Assert.Equal(ParishFeature.Diocese, Assert.Single(ActionResults.AttributesOf<FeatureAccessAttribute>(typeof(ChurchProfileController), nameof(ChurchProfileController.GetDiocese))).Feature);
            Assert.Equal(ParishFeature.Vicariate, Assert.Single(ActionResults.AttributesOf<FeatureAccessAttribute>(typeof(ChurchProfileController), nameof(ChurchProfileController.GetVicariate))).Feature);
        }

        [Fact]
        public void Actions_AreGetsAndNoneIsAnonymous()
        {
            Assert.Single(ActionResults.AttributesOf<HttpGetAttribute>(typeof(ChurchProfileController), nameof(ChurchProfileController.GetDiocese)));
            Assert.Single(ActionResults.AttributesOf<HttpGetAttribute>(typeof(ChurchProfileController), nameof(ChurchProfileController.GetVicariate)));
            Assert.Empty(ActionResults.AttributesOf<AllowAnonymousAttribute>(typeof(ChurchProfileController), nameof(ChurchProfileController.GetDiocese)));
            Assert.Empty(ActionResults.AttributesOf<AllowAnonymousAttribute>(typeof(ChurchProfileController), nameof(ChurchProfileController.GetVicariate)));
        }

        [Fact]
        public async Task GetDiocese_ServiceSucceeds_ReturnsOk()
        {
            var result = await Controller().GetDiocese();

            Assert.Equal(StatusCodes.Status200OK, ActionResults.StatusOf(result));
            Assert.Equal([nameof(IChurchProfileService.GetDioceseAsync)], _service.Calls);
        }

        [Fact]
        public async Task GetDiocese_ServiceAnswersNotFound_Returns404()
        {
            _service.Answer = new ResultArgs { StatusCode = ErrorCodes.NotFound, StatusMessage = ErrorMessages.NoRecordFound };

            var result = await Controller().GetDiocese();

            Assert.Equal(StatusCodes.Status404NotFound, ActionResults.StatusOf(result));
        }

        [Fact]
        public async Task GetVicariate_ServiceSucceeds_ReturnsOk()
        {
            var result = await Controller().GetVicariate();

            Assert.Equal(StatusCodes.Status200OK, ActionResults.StatusOf(result));
            Assert.Equal([nameof(IChurchProfileService.GetVicariateAsync)], _service.Calls);
        }

        [Fact]
        public async Task GetVicariate_ServiceAnswersNoVicariate_Returns404WithTheBody()
        {
            _service.Answer = new ResultArgs { StatusCode = ErrorCodes.NotFound, StatusMessage = ParishMessages.NoVicariate };

            var result = await Controller().GetVicariate();

            Assert.Equal(StatusCodes.Status404NotFound, ActionResults.StatusOf(result));
            Assert.Same(_service.Answer, Assert.IsType<NotFoundObjectResult>(result).Value);
        }
    }
}
