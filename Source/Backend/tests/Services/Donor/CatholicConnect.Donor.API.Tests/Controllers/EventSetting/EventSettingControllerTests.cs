namespace CatholicConnect.Donor.API.Tests.Controllers.EventSetting
{
    /// <summary>
    /// Tests of EventSettingController: Admin only, the verbs (the save is a PUT; legacy SaveEventFundstatus was a GET, defect 10), no
    /// organisation in the inputs (legacy defect 9), the service call and the status mapping.
    /// </summary>
    public class EventSettingControllerTests
    {
        private readonly FakeEventSettingService _service = new();

        /// <summary>Builds the controller with an empty HTTP context.</summary>
        /// <returns>The controller.</returns>
        private EventSettingController Controller()
        {
            return new EventSettingController(_service) { ControllerContext = new ControllerContext { HttpContext = new DefaultHttpContext() } };
        }

        /// <summary>The controller needs a token and the Admin role, and no action is anonymous or overrides the role.</summary>
        [Fact]
        public void Class_NeedsATokenAndTheAdminRole()
        {
            var controller = typeof(EventSettingController);

            Assert.NotNull(controller.GetCustomAttribute<AuthorizeAttribute>());
            Assert.Equal([DonorRole.Admin], controller.GetCustomAttribute<DonorRoleAccessAttribute>()!.Roles);
            Assert.DoesNotContain(controller.GetMethods(BindingFlags.Public | BindingFlags.Instance | BindingFlags.DeclaredOnly), method => method.GetCustomAttribute<AllowAnonymousAttribute>() is not null || method.GetCustomAttribute<DonorRoleAccessAttribute>() is not null);
        }

        /// <summary>No input names an organisation or a user.</summary>
        [Fact]
        public void Inputs_CarryNoOrganization()
        {
            Type[] inputs = [typeof(UpcomingEventQueryDTO), typeof(EventSettingQueryDTO), typeof(EventSettingSaveDTO), typeof(EventSettingLineDTO)];

            Assert.DoesNotContain(inputs.SelectMany(type => type.GetProperties()), property => property.Name is "UserId" or "OrgId" or "OrganizationId");
        }

        /// <summary>Each action has its verb.</summary>
        /// <param name="action">The action.</param>
        /// <param name="verb">The verb attribute.</param>
        [Theory]
        [InlineData(nameof(EventSettingController.GetUpcoming), typeof(HttpGetAttribute))]
        [InlineData(nameof(EventSettingController.GetSettings), typeof(HttpGetAttribute))]
        [InlineData(nameof(EventSettingController.SaveSettings), typeof(HttpPutAttribute))]
        public void Actions_HaveTheirVerb(string action, Type verb)
        {
            Assert.Contains(ActionResults.AttributesOf<HttpMethodAttribute>(typeof(EventSettingController), action), attribute => attribute.GetType() == verb);
        }

        /// <summary>The status of GetUpcoming is the service status, and the query reaches the service.</summary>
        /// <param name="status">The service status.</param>
        /// <param name="http">The HTTP status.</param>
        [Theory]
        [InlineData(ErrorCodes.Success, StatusCodes.Status200OK)]
        [InlineData(ErrorCodes.InternalServerError, StatusCodes.Status500InternalServerError)]
        public async Task GetUpcoming_ServiceStatus_BecomesTheHttpStatus(int status, int http)
        {
            _service.Answer = new ResultArgs { StatusCode = status, StatusMessage = ErrorMessages.Success };
            var query = new UpcomingEventQueryDTO { PageNumber = 1 };

            var result = await Controller().GetUpcoming(query);

            Assert.Equal(http, ActionResults.StatusOf(result));
            Assert.Equal([nameof(IEventSettingService.GetUpcomingAsync)], _service.Calls);
            Assert.Same(query, _service.LastArguments[0]);
        }

        /// <summary>The status of GetSettings is the service status, and the query reaches the service.</summary>
        /// <param name="status">The service status.</param>
        /// <param name="http">The HTTP status.</param>
        [Theory]
        [InlineData(ErrorCodes.Success, StatusCodes.Status200OK)]
        [InlineData(ErrorCodes.InternalServerError, StatusCodes.Status500InternalServerError)]
        public async Task GetSettings_ServiceStatus_BecomesTheHttpStatus(int status, int http)
        {
            _service.Answer = new ResultArgs { StatusCode = status, StatusMessage = ErrorMessages.Success };
            var query = new EventSettingQueryDTO { Search = "Ret" };

            var result = await Controller().GetSettings(query);

            Assert.Equal(http, ActionResults.StatusOf(result));
            Assert.Equal([nameof(IEventSettingService.GetSettingsAsync)], _service.Calls);
            Assert.Same(query, _service.LastArguments[0]);
        }

        /// <summary>The status of SaveSettings is the service status: 200 updated, 404 an event not of the organisation, 500.</summary>
        /// <param name="status">The service status.</param>
        /// <param name="http">The HTTP status.</param>
        [Theory]
        [InlineData(ErrorCodes.Success, StatusCodes.Status200OK)]
        [InlineData(ErrorCodes.NotFound, StatusCodes.Status404NotFound)]
        [InlineData(ErrorCodes.InternalServerError, StatusCodes.Status500InternalServerError)]
        public async Task SaveSettings_ServiceStatus_BecomesTheHttpStatus(int status, int http)
        {
            _service.Answer = new ResultArgs { StatusCode = status, StatusMessage = ErrorMessages.UpdatedSuccessfully };
            var input = new EventSettingSaveDTO { Settings = [new EventSettingLineDTO { EventId = 27, IsShowRaised = false, IsEventSurvey = true }] };

            var result = await Controller().SaveSettings(input);

            Assert.Equal(http, ActionResults.StatusOf(result));
            Assert.Equal([nameof(IEventSettingService.SaveSettingsAsync)], _service.Calls);
            Assert.Same(input, _service.LastArguments[0]);
        }
    }
}
