namespace CatholicConnect.Donor.API.Tests.Controllers.SurveySetting
{
    /// <summary>
    /// Tests of SurveySettingController: a token and the Admin role on the class (the legacy page and its GETs had none, defects 1, 3 and 15),
    /// Get a GET (nothing written) and Save a PUT, the service call and the status mapping.
    /// </summary>
    public class SurveySettingControllerTests
    {
        private readonly FakeSurveySettingService _service = new();

        /// <summary>Builds the controller with an empty HTTP context.</summary>
        /// <returns>The controller.</returns>
        private SurveySettingController Controller()
        {
            return new SurveySettingController(_service) { ControllerContext = new ControllerContext { HttpContext = new DefaultHttpContext() } };
        }

        /// <summary>The class needs a token and the Admin role; Get is a GET and Save a PUT.</summary>
        [Fact]
        public void Class_IsAdminOnlyWithItsVerbs()
        {
            Assert.NotNull(typeof(SurveySettingController).GetCustomAttribute<AuthorizeAttribute>());
            Assert.Equal([DonorRole.Admin], typeof(SurveySettingController).GetCustomAttribute<DonorRoleAccessAttribute>()!.Roles);
            Assert.NotEmpty(ActionResults.AttributesOf<HttpGetAttribute>(typeof(SurveySettingController), nameof(SurveySettingController.Get)));
            Assert.NotEmpty(ActionResults.AttributesOf<HttpPutAttribute>(typeof(SurveySettingController), nameof(SurveySettingController.Save)));
        }

        /// <summary>Both actions call their service method and answer its status.</summary>
        /// <param name="status">The service status.</param>
        /// <param name="http">The HTTP status.</param>
        [Theory]
        [InlineData(ErrorCodes.Success, StatusCodes.Status200OK)]
        [InlineData(ErrorCodes.NotFound, StatusCodes.Status404NotFound)]
        [InlineData(ErrorCodes.InternalServerError, StatusCodes.Status500InternalServerError)]
        public async Task Actions_ServiceStatus_BecomesTheHttpStatus(int status, int http)
        {
            _service.Answer = new ResultArgs { StatusCode = status, StatusMessage = ErrorMessages.Success };
            var input = new SurveySettingDTO { IsDefaultEnabled = true };

            Assert.Equal(http, ActionResults.StatusOf(await Controller().Get()));
            Assert.Equal(http, ActionResults.StatusOf(await Controller().Save(input)));
            Assert.Equal([nameof(ISurveySettingService.GetAsync), nameof(ISurveySettingService.SaveAsync)], _service.Calls);
            Assert.Same(input, _service.LastArguments[0]);
        }
    }
}
