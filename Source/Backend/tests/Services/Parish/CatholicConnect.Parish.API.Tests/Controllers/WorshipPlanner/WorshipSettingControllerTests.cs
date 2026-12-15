namespace CatholicConnect.Parish.API.Tests.Controllers.WorshipPlanner
{
    /// <summary>
    /// Tests for <see cref="WorshipSettingController"/>: the class is protected by the token and the Worship Settings feature (89), no action overrides it or is
    /// anonymous, the read is a GET without a value and the save a POST with a JSON body, the settings carry no parish or audit value, each action calls its
    /// service method once and maps the status of the ResultArgs to the HTTP answer.
    /// </summary>
    public class WorshipSettingControllerTests
    {
        private static readonly string[] _actions = [nameof(WorshipSettingController.GetWorshipSetting), nameof(WorshipSettingController.SaveWorshipSetting)];

        private readonly FakeWorshipSettingService _service = new();

        /// <summary>Gets every action of the controller.</summary>
        public static TheoryData<string> Actions { get; } = [.. _actions];

        /// <summary>Creates the controller over the fake service with an HTTP context.</summary>
        /// <returns>The controller.</returns>
        private WorshipSettingController Create()
        {
            return new WorshipSettingController(_service) { ControllerContext = new ControllerContext { HttpContext = new DefaultHttpContext() } };
        }

        /// <summary>The controller requires a token and the Worship Settings feature.</summary>
        [Fact]
        public void Class_RequiresATokenAndTheWorshipSettingsFeature()
        {
            var controller = typeof(WorshipSettingController);

            Assert.NotNull(controller.GetCustomAttribute<AuthorizeAttribute>());
            Assert.Null(controller.GetCustomAttribute<AllowAnonymousAttribute>());
            Assert.Equal(ParishFeature.WorshipSettings, controller.GetCustomAttribute<FeatureAccessAttribute>()!.Feature);
            Assert.Equal(89, (int)ParishFeature.WorshipSettings);
        }

        /// <summary>No action carries its own feature or is anonymous.</summary>
        /// <param name="action">The action name.</param>
        [Theory]
        [MemberData(nameof(Actions))]
        public void Actions_UseTheClassFeatureAndAreNotAnonymous(string action)
        {
            Assert.Empty(ActionResults.AttributesOf<FeatureAccessAttribute>(typeof(WorshipSettingController), action));
            Assert.Empty(ActionResults.AttributesOf<AllowAnonymousAttribute>(typeof(WorshipSettingController), action));
        }

        /// <summary>Each action carries the action name of its method.</summary>
        /// <param name="action">The action name.</param>
        [Theory]
        [MemberData(nameof(Actions))]
        public void Actions_CarryTheirActionNames(string action)
        {
            Assert.Equal(action, Assert.Single(ActionResults.AttributesOf<ActionNameAttribute>(typeof(WorshipSettingController), action)).Name);
        }

        /// <summary>The controller declares exactly the two actions.</summary>
        [Fact]
        public void Class_DeclaresOnlyTheTwoActions()
        {
            string[] actions = [.. typeof(WorshipSettingController).GetMethods(BindingFlags.Public | BindingFlags.Instance | BindingFlags.DeclaredOnly).Select(method => method.Name)];

            Assert.Equal(_actions.Order(), actions.Order());
        }

        /// <summary>The read is a GET and the save a POST.</summary>
        [Fact]
        public void Actions_CarryTheirVerbs()
        {
            Assert.Single(ActionResults.AttributesOf<HttpGetAttribute>(typeof(WorshipSettingController), nameof(WorshipSettingController.GetWorshipSetting)));
            Assert.Single(ActionResults.AttributesOf<HttpPostAttribute>(typeof(WorshipSettingController), nameof(WorshipSettingController.SaveWorshipSetting)));
        }

        /// <summary>The read takes no value (the settings are the token's parish) and the save reads a JSON body.</summary>
        [Fact]
        public void Bindings_AreTheTokensParishAndAJsonBody()
        {
            Assert.Empty(typeof(WorshipSettingController).GetMethod(nameof(WorshipSettingController.GetWorshipSetting))!.GetParameters());
            Assert.NotNull(typeof(WorshipSettingController).GetMethod(nameof(WorshipSettingController.SaveWorshipSetting))!.GetParameters().Single().GetCustomAttribute<FromBodyAttribute>());
        }

        /// <summary>The settings carry only the twelve times and the office periods (a day and two times each): no parish, user or audit value.</summary>
        [Fact]
        public void Requests_DoNotCarryAParishOrAnAuditValue()
        {
            var properties = typeof(WorshipSettingDTO).GetProperties();
            var times = properties.Where(property => property.Name != nameof(WorshipSettingDTO.OfficeTimings)).ToArray();
            var timing = typeof(OfficeTimingDTO).GetProperties();

            Assert.Equal(13, properties.Length);
            Assert.Equal(12, times.Length);
            Assert.All(times, property => Assert.Equal(typeof(TimeSpan?), property.PropertyType));
            Assert.Equal(typeof(List<OfficeTimingDTO>), typeof(WorshipSettingDTO).GetProperty(nameof(WorshipSettingDTO.OfficeTimings))!.PropertyType);
            Assert.Equal([nameof(OfficeTimingDTO.DayId), nameof(OfficeTimingDTO.OpensAt), nameof(OfficeTimingDTO.ClosesAt)], timing.Select(property => property.Name));
            Assert.DoesNotContain(properties.Concat(timing), property => property.Name is "ParishId" or "UserId" or "CreatedBy" or "UpdatedBy");
        }

        /// <summary>Every action passes the request value to its service method, once and in order.</summary>
        /// <returns>A task.</returns>
        [Fact]
        public async Task EveryAction_PassesTheValues()
        {
            var controller = Create();
            var form = new WorshipSettingDTO { SundayMassStartsAt = new TimeSpan(9, 0, 0), SundayMassEndsAt = new TimeSpan(10, 0, 0) };

            await controller.GetWorshipSetting();
            Assert.Null(_service.LastArgument);
            await controller.SaveWorshipSetting(form);
            Assert.Same(form, _service.LastArgument);

            Assert.Equal([nameof(IWorshipSettingService.GetSettingAsync), nameof(IWorshipSettingService.SaveSettingAsync)], _service.Calls);
        }

        /// <summary>Every action maps the service status to the HTTP answer and returns the envelope unchanged.</summary>
        /// <param name="code">The service status.</param>
        /// <param name="http">The expected HTTP status.</param>
        /// <returns>A task.</returns>
        [Theory]
        [InlineData(ErrorCodes.Success, StatusCodes.Status200OK)]
        [InlineData(ErrorCodes.BadRequest, StatusCodes.Status400BadRequest)]
        [InlineData(ErrorCodes.UnAuthorized, StatusCodes.Status401Unauthorized)]
        [InlineData(ErrorCodes.NotFound, StatusCodes.Status404NotFound)]
        [InlineData(ErrorCodes.InternalServerError, StatusCodes.Status500InternalServerError)]
        public async Task EveryAction_ServiceStatus_MapsToTheHttpStatus(int code, int http)
        {
            _service.Answer = new ResultArgs { StatusCode = code, StatusMessage = "x" };
            var controller = Create();

            IActionResult[] results = [await controller.GetWorshipSetting(), await controller.SaveWorshipSetting(new WorshipSettingDTO())];

            Assert.All(results, result => Assert.Equal(http, ActionResults.StatusOf(result)));
            Assert.All(results, result => Assert.Same(_service.Answer, Assert.IsAssignableFrom<ObjectResult>(result).Value));
            Assert.Equal("x", _service.Answer.StatusMessage);
        }
    }
}
