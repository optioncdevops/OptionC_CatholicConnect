namespace CatholicConnect.Event.API.Tests.Controllers.Registration
{
    /// <summary>
    /// Tests for <see cref="RegistrationController"/>: the class needs a token and the Registration Form right, each action has its verb, calls its service method
    /// once with the bound arguments and maps the status of the ResultArgs to the HTTP answer; no DTO carries the parish or an audit field.
    /// </summary>
    public class RegistrationControllerTests
    {
        private readonly FakeRegistrationService _service = new();

        private RegistrationController Controller()
        {
            return new RegistrationController(_service) { ControllerContext = new ControllerContext { HttpContext = new DefaultHttpContext() } };
        }

        [Fact]
        public void Class_RequiresATokenAndTheRegistrationFormRight()
        {
            Assert.NotNull(typeof(RegistrationController).GetCustomAttribute<AuthorizeAttribute>());
            Assert.Null(typeof(RegistrationController).GetCustomAttribute<AllowAnonymousAttribute>());
            Assert.Equal(EventFeature.RegistrationForm, typeof(RegistrationController).GetCustomAttribute<FeatureAccessAttribute>()!.Feature);
        }

        [Fact]
        public void Actions_HaveTheExpectedVerbs()
        {
            Assert.Single(ActionResults.AttributesOf<HttpGetAttribute>(typeof(RegistrationController), nameof(RegistrationController.GetRegistrationSettings)));
            Assert.Single(ActionResults.AttributesOf<HttpGetAttribute>(typeof(RegistrationController), nameof(RegistrationController.GetRegistrationForm)));
            Assert.Single(ActionResults.AttributesOf<HttpPutAttribute>(typeof(RegistrationController), nameof(RegistrationController.SaveRegistrationSettings)));
            Assert.Single(ActionResults.AttributesOf<HttpPutAttribute>(typeof(RegistrationController), nameof(RegistrationController.SaveRegistrationForm)));
            Assert.Single(ActionResults.AttributesOf<HttpDeleteAttribute>(typeof(RegistrationController), nameof(RegistrationController.DeleteRegistrationQuestion)));
        }

        [Fact]
        public void Dtos_CarryNoParishAndNoAuditField()
        {
            foreach (var type in new[] { typeof(RegistrationSettingDTO), typeof(RegistrationFormDTO), typeof(RegistrationQuestionDTO) })
            {
                string[] names = [.. type.GetProperties().Select(property => property.Name)];

                Assert.DoesNotContain("ParishId", names);
                Assert.DoesNotContain("CreatedBy", names);
                Assert.DoesNotContain("UpdatedBy", names);
            }
        }

        [Fact]
        public async Task GetRegistrationSettings_ServiceSucceeds_ReturnsOkAndPassesTheEvent()
        {
            var result = await Controller().GetRegistrationSettings(3);

            Assert.Equal(StatusCodes.Status200OK, ActionResults.StatusOf(result));
            Assert.Equal([nameof(IRegistrationService.GetRegistrationSettingAsync)], _service.Calls);
            Assert.Equal(3, _service.LastEventId);
        }

        [Fact]
        public async Task GetRegistrationForm_ServiceAnswersNotFound_Returns404()
        {
            _service.Answer = new ResultArgs { StatusCode = ErrorCodes.NotFound, StatusMessage = ErrorMessages.NoRecordFound };

            var result = await Controller().GetRegistrationForm(3);

            Assert.Equal(StatusCodes.Status404NotFound, ActionResults.StatusOf(result));
            Assert.Equal([nameof(IRegistrationService.GetRegistrationFormAsync)], _service.Calls);
        }

        [Theory]
        [InlineData(ErrorCodes.Success, StatusCodes.Status200OK)]
        [InlineData(ErrorCodes.Conflict, StatusCodes.Status409Conflict)]
        [InlineData(ErrorCodes.UnprocessableEntity, StatusCodes.Status422UnprocessableEntity)]
        public async Task SaveRegistrationSettings_MapsTheStatusAndPassesTheBody(int code, int http)
        {
            _service.Answer = new ResultArgs { StatusCode = code, StatusMessage = EventMessages.RegistrationPeriodInvalid };
            var input = new RegistrationSettingDTO { MaxRegistrations = 5 };

            var result = await Controller().SaveRegistrationSettings(3, input);

            Assert.Equal(http, ActionResults.StatusOf(result));
            Assert.Equal([nameof(IRegistrationService.SaveRegistrationSettingAsync)], _service.Calls);
            Assert.Same(input, _service.LastArgument);
        }

        [Fact]
        public async Task SaveRegistrationForm_ServiceSucceeds_ReturnsOkAndPassesTheBody()
        {
            var input = new RegistrationFormDTO { Title = "Sign Up" };

            var result = await Controller().SaveRegistrationForm(3, input);

            Assert.Equal(StatusCodes.Status200OK, ActionResults.StatusOf(result));
            Assert.Equal([nameof(IRegistrationService.SaveRegistrationFormAsync)], _service.Calls);
            Assert.Equal(3, _service.LastEventId);
            Assert.Same(input, _service.LastArgument);
        }

        [Fact]
        public async Task DeleteRegistrationQuestion_ServiceSucceeds_ReturnsOkAndPassesTheIds()
        {
            var result = await Controller().DeleteRegistrationQuestion(3, 4);

            Assert.Equal(StatusCodes.Status200OK, ActionResults.StatusOf(result));
            Assert.Equal([nameof(IRegistrationService.DeleteRegistrationQuestionAsync)], _service.Calls);
            Assert.Equal((3, 4), (_service.LastEventId, _service.LastId));
        }
    }
}
