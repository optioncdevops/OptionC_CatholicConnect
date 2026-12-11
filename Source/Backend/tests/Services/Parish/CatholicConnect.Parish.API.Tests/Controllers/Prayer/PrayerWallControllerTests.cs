namespace CatholicConnect.Parish.API.Tests.Controllers.Prayer
{
    /// <summary>
    /// Tests for <see cref="PrayerWallController"/>: the class is protected by the token and the Prayer Wall feature (131), no action overrides it or is anonymous,
    /// each action carries its verb and reads the JSON body or the query string, no request carries a parish, a user or an audit value, each action calls its service
    /// method once with the request value and maps the status of the ResultArgs to the HTTP answer.
    /// </summary>
    public class PrayerWallControllerTests
    {
        private static readonly string[] _actions =
        [
            nameof(PrayerWallController.GetPrayerWall), nameof(PrayerWallController.GetPrayerWallSummary), nameof(PrayerWallController.GetMyPrayerRequests),
            nameof(PrayerWallController.PrayForRequest), nameof(PrayerWallController.SavePrayerRequest), nameof(PrayerWallController.CloseMyPrayerRequest), nameof(PrayerWallController.DeleteMyPrayerRequest)
        ];

        private readonly FakePrayerWallService _service = new();

        /// <summary>Gets every action of the controller.</summary>
        public static TheoryData<string> Actions { get; } = [.. _actions];

        /// <summary>Creates the controller over the fake service with an HTTP context.</summary>
        /// <returns>The controller.</returns>
        private PrayerWallController Create()
        {
            return new PrayerWallController(_service) { ControllerContext = new ControllerContext { HttpContext = new DefaultHttpContext() } };
        }

        /// <summary>The controller requires a token and the Prayer Wall feature.</summary>
        [Fact]
        public void Class_RequiresATokenAndThePrayerWallFeature()
        {
            var controller = typeof(PrayerWallController);

            Assert.NotNull(controller.GetCustomAttribute<AuthorizeAttribute>());
            Assert.Null(controller.GetCustomAttribute<AllowAnonymousAttribute>());
            Assert.Equal(ParishFeature.PrayerWall, controller.GetCustomAttribute<FeatureAccessAttribute>()!.Feature);
            Assert.Equal(131, (int)ParishFeature.PrayerWall);
        }

        /// <summary>No action carries its own feature or is anonymous.</summary>
        /// <param name="action">The action name.</param>
        [Theory]
        [MemberData(nameof(Actions))]
        public void Actions_UseTheClassFeatureAndAreNotAnonymous(string action)
        {
            Assert.Empty(ActionResults.AttributesOf<FeatureAccessAttribute>(typeof(PrayerWallController), action));
            Assert.Empty(ActionResults.AttributesOf<AllowAnonymousAttribute>(typeof(PrayerWallController), action));
        }

        /// <summary>The controller declares exactly the six actions.</summary>
        [Fact]
        public void Class_DeclaresOnlyTheSixActions()
        {
            string[] actions = [.. typeof(PrayerWallController).GetMethods(BindingFlags.Public | BindingFlags.Instance | BindingFlags.DeclaredOnly).Select(method => method.Name)];

            Assert.Equal(_actions.Order(), actions.Order());
        }

        /// <summary>Each action carries its verb.</summary>
        [Fact]
        public void Actions_CarryTheirVerbs()
        {
            Assert.Single(ActionResults.AttributesOf<HttpGetAttribute>(typeof(PrayerWallController), nameof(PrayerWallController.GetPrayerWall)));
            Assert.Single(ActionResults.AttributesOf<HttpGetAttribute>(typeof(PrayerWallController), nameof(PrayerWallController.GetPrayerWallSummary)));
            Assert.Single(ActionResults.AttributesOf<HttpGetAttribute>(typeof(PrayerWallController), nameof(PrayerWallController.GetMyPrayerRequests)));
            Assert.Single(ActionResults.AttributesOf<HttpPostAttribute>(typeof(PrayerWallController), nameof(PrayerWallController.PrayForRequest)));
            Assert.Single(ActionResults.AttributesOf<HttpPostAttribute>(typeof(PrayerWallController), nameof(PrayerWallController.SavePrayerRequest)));
            Assert.Single(ActionResults.AttributesOf<HttpPutAttribute>(typeof(PrayerWallController), nameof(PrayerWallController.CloseMyPrayerRequest)));
            Assert.Single(ActionResults.AttributesOf<HttpDeleteAttribute>(typeof(PrayerWallController), nameof(PrayerWallController.DeleteMyPrayerRequest)));
        }

        /// <summary>The save reads its form from the JSON body and the others read the query string.</summary>
        [Fact]
        public void Parameters_AreBoundFromTheBodyOrTheQueryString()
        {
            Assert.NotNull(typeof(PrayerWallController).GetMethod(nameof(PrayerWallController.SavePrayerRequest))!.GetParameters().Single().GetCustomAttribute<FromBodyAttribute>());
            Assert.NotNull(typeof(PrayerWallController).GetMethod(nameof(PrayerWallController.GetPrayerWall))!.GetParameters().Single().GetCustomAttribute<FromQueryAttribute>());
            Assert.NotNull(typeof(PrayerWallController).GetMethod(nameof(PrayerWallController.GetMyPrayerRequests))!.GetParameters().Single().GetCustomAttribute<FromQueryAttribute>());
            Assert.NotNull(typeof(PrayerWallController).GetMethod(nameof(PrayerWallController.PrayForRequest))!.GetParameters().Single().GetCustomAttribute<FromQueryAttribute>());
            Assert.NotNull(typeof(PrayerWallController).GetMethod(nameof(PrayerWallController.CloseMyPrayerRequest))!.GetParameters().Single().GetCustomAttribute<FromQueryAttribute>());
            Assert.Empty(typeof(PrayerWallController).GetMethod(nameof(PrayerWallController.GetPrayerWallSummary))!.GetParameters());
        }

        /// <summary>No request carries a parish, a user, a member, a status or an audit value: they come from the token or the procedure.</summary>
        [Fact]
        public void Requests_DoNotCarryAParishAUserAMemberOrAnAuditValue()
        {
            Type[] requests = [typeof(PrayerWallRequestDTO), typeof(PrayerWallQueryDTO), typeof(PrayerMineQueryDTO)];
            string[] names = [.. requests.SelectMany(type => type.GetProperties()).Select(property => property.Name)];

            Assert.DoesNotContain("ParishId", names);
            Assert.DoesNotContain("UserId", names);
            Assert.DoesNotContain("MemberId", names);
            Assert.DoesNotContain("CreatedBy", names);
            Assert.DoesNotContain("Status", names);
        }

        /// <summary>Every action passes the request value to its service method, once and in order.</summary>
        /// <returns>A task.</returns>
        [Fact]
        public async Task EveryAction_PassesTheValues()
        {
            var controller = Create();
            var wall = new PrayerWallQueryDTO { Category = PrayerCategory.Healing };
            var mine = new PrayerMineQueryDTO();
            var form = new PrayerWallRequestDTO { PrayFor = "Lisa", Category = PrayerCategory.Healing, Intention = "Strength", Audience = PrayerAudience.PrayerWall };

            await controller.GetPrayerWall(wall);
            Assert.Same(wall, _service.LastArgument);
            await controller.GetPrayerWallSummary();
            Assert.Null(_service.LastArgument);
            await controller.GetMyPrayerRequests(mine);
            Assert.Same(mine, _service.LastArgument);
            await controller.PrayForRequest(7);
            Assert.Equal(7, _service.LastArgument);
            await controller.SavePrayerRequest(form);
            Assert.Same(form, _service.LastArgument);
            await controller.CloseMyPrayerRequest(3);
            Assert.Equal(3, _service.LastArgument);
            await controller.DeleteMyPrayerRequest(4);
            Assert.Equal(4, _service.LastArgument);

            Assert.Equal(
                [
                    nameof(IPrayerWallService.GetWallAsync), nameof(IPrayerWallService.GetSummaryAsync), nameof(IPrayerWallService.GetMineAsync),
                    nameof(IPrayerWallService.PrayAsync), nameof(IPrayerWallService.AddAsync), nameof(IPrayerWallService.CloseAsync), nameof(IPrayerWallService.DeleteAsync)
                ],
                _service.Calls);
        }

        /// <summary>The add answers 201 with the envelope holding the new identifier.</summary>
        /// <returns>A task.</returns>
        [Fact]
        public async Task SavePrayerRequest_Created_Returns201WithTheEnvelope()
        {
            _service.Answer = new ResultArgs { StatusCode = ErrorCodes.Created, StatusMessage = ErrorMessages.SavedSuccessfully, ResultData = 4 };

            var result = await Create().SavePrayerRequest(new PrayerWallRequestDTO());

            Assert.Equal(StatusCodes.Status201Created, ActionResults.StatusOf(result));
            Assert.Same(_service.Answer, Assert.IsAssignableFrom<ObjectResult>(result).Value);
        }

        /// <summary>Every action maps the service status to the HTTP answer.</summary>
        /// <param name="code">The service status.</param>
        /// <param name="http">The expected HTTP status.</param>
        /// <returns>A task.</returns>
        [Theory]
        [InlineData(ErrorCodes.Success, StatusCodes.Status200OK)]
        [InlineData(ErrorCodes.UnAuthorized, StatusCodes.Status401Unauthorized)]
        [InlineData(ErrorCodes.Forbidden, StatusCodes.Status403Forbidden)]
        [InlineData(ErrorCodes.NotFound, StatusCodes.Status404NotFound)]
        [InlineData(ErrorCodes.Conflict, StatusCodes.Status409Conflict)]
        [InlineData(ErrorCodes.InternalServerError, StatusCodes.Status500InternalServerError)]
        public async Task EveryAction_ServiceStatus_MapsToTheHttpStatus(int code, int http)
        {
            _service.Answer = new ResultArgs { StatusCode = code, StatusMessage = "x" };
            var controller = Create();

            IActionResult[] results =
            [
                await controller.GetPrayerWall(new PrayerWallQueryDTO()), await controller.GetPrayerWallSummary(), await controller.GetMyPrayerRequests(new PrayerMineQueryDTO()),
                await controller.PrayForRequest(7), await controller.SavePrayerRequest(new PrayerWallRequestDTO()), await controller.CloseMyPrayerRequest(3)
            ];

            Assert.All(results, result => Assert.Equal(http, ActionResults.StatusOf(result)));
        }
    }
}
