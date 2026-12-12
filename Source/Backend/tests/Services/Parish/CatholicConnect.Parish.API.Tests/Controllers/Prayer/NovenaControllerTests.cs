namespace CatholicConnect.Parish.API.Tests.Controllers.Prayer
{
    /// <summary>
    /// Tests for <see cref="NovenaController"/>: protected by the token and the Prayer Wall feature (131), five actions with their verbs and binding, no request carries a
    /// parish or a user, each action calls its service method once with the request value and maps the status to the HTTP answer.
    /// </summary>
    public class NovenaControllerTests
    {
        private static readonly string[] _actions =
        [
            nameof(NovenaController.GetNovenas), nameof(NovenaController.JoinNovena), nameof(NovenaController.CheckNovenaDay),
            nameof(NovenaController.UpdateNovenaJoin), nameof(NovenaController.LeaveNovena)
        ];

        private readonly FakeNovenaService _service = new();

        /// <summary>Gets every action of the controller.</summary>
        public static TheoryData<string> Actions { get; } = [.. _actions];

        /// <summary>Creates the controller over the fake service with an HTTP context.</summary>
        /// <returns>The controller.</returns>
        private NovenaController Create()
        {
            return new NovenaController(_service) { ControllerContext = new ControllerContext { HttpContext = new DefaultHttpContext() } };
        }

        /// <summary>The controller requires a token and the Prayer Wall feature.</summary>
        [Fact]
        public void Class_RequiresATokenAndThePrayerWallFeature()
        {
            var controller = typeof(NovenaController);

            Assert.NotNull(controller.GetCustomAttribute<AuthorizeAttribute>());
            Assert.Null(controller.GetCustomAttribute<AllowAnonymousAttribute>());
            Assert.Equal(ParishFeature.PrayerWall, controller.GetCustomAttribute<FeatureAccessAttribute>()!.Feature);
        }

        /// <summary>No action carries its own feature or is anonymous.</summary>
        /// <param name="action">The action name.</param>
        [Theory]
        [MemberData(nameof(Actions))]
        public void Actions_UseTheClassFeatureAndAreNotAnonymous(string action)
        {
            Assert.Empty(ActionResults.AttributesOf<FeatureAccessAttribute>(typeof(NovenaController), action));
            Assert.Empty(ActionResults.AttributesOf<AllowAnonymousAttribute>(typeof(NovenaController), action));
        }

        /// <summary>The controller declares exactly the five actions.</summary>
        [Fact]
        public void Class_DeclaresOnlyTheFiveActions()
        {
            string[] actions = [.. typeof(NovenaController).GetMethods(BindingFlags.Public | BindingFlags.Instance | BindingFlags.DeclaredOnly).Select(method => method.Name)];

            Assert.Equal(_actions.Order(), actions.Order());
        }

        /// <summary>Each action carries its verb and binds the body or the query string.</summary>
        [Fact]
        public void Actions_CarryTheirVerbsAndBindings()
        {
            Assert.Single(ActionResults.AttributesOf<HttpGetAttribute>(typeof(NovenaController), nameof(NovenaController.GetNovenas)));
            Assert.Single(ActionResults.AttributesOf<HttpPostAttribute>(typeof(NovenaController), nameof(NovenaController.JoinNovena)));
            Assert.Single(ActionResults.AttributesOf<HttpPostAttribute>(typeof(NovenaController), nameof(NovenaController.CheckNovenaDay)));
            Assert.Single(ActionResults.AttributesOf<HttpPutAttribute>(typeof(NovenaController), nameof(NovenaController.UpdateNovenaJoin)));
            Assert.Single(ActionResults.AttributesOf<HttpDeleteAttribute>(typeof(NovenaController), nameof(NovenaController.LeaveNovena)));
            Assert.NotNull(typeof(NovenaController).GetMethod(nameof(NovenaController.GetNovenas))!.GetParameters().Single().GetCustomAttribute<FromQueryAttribute>());
            Assert.NotNull(typeof(NovenaController).GetMethod(nameof(NovenaController.JoinNovena))!.GetParameters().Single().GetCustomAttribute<FromBodyAttribute>());
            Assert.NotNull(typeof(NovenaController).GetMethod(nameof(NovenaController.CheckNovenaDay))!.GetParameters().Single().GetCustomAttribute<FromBodyAttribute>());
            Assert.NotNull(typeof(NovenaController).GetMethod(nameof(NovenaController.UpdateNovenaJoin))!.GetParameters().Single().GetCustomAttribute<FromBodyAttribute>());
            Assert.NotNull(typeof(NovenaController).GetMethod(nameof(NovenaController.LeaveNovena))!.GetParameters().Single().GetCustomAttribute<FromQueryAttribute>());
        }

        /// <summary>No request carries a parish, a user or an audit value.</summary>
        [Fact]
        public void Requests_DoNotCarryAParishAUserOrAnAuditValue()
        {
            string[] names = [.. new[] { typeof(NovenaJoinDTO), typeof(NovenaDayDTO), typeof(NovenaQueryDTO) }.SelectMany(type => type.GetProperties()).Select(property => property.Name)];

            Assert.DoesNotContain("ParishId", names);
            Assert.DoesNotContain("UserId", names);
            Assert.DoesNotContain("CreatedBy", names);
        }

        /// <summary>Every action passes the request value to its service method, once and in order.</summary>
        /// <returns>A task.</returns>
        [Fact]
        public async Task EveryAction_PassesTheValues()
        {
            var controller = Create();
            var query = new NovenaQueryDTO();
            var join = new NovenaJoinDTO { Id = 2, ReminderTime = "19:00", Intention = "Peace" };
            var day = new NovenaDayDTO { Id = 2, DayNo = 3 };

            await controller.GetNovenas(query);
            Assert.Same(query, _service.LastArgument);
            await controller.JoinNovena(join);
            Assert.Same(join, _service.LastArgument);
            await controller.CheckNovenaDay(day);
            Assert.Same(day, _service.LastArgument);
            await controller.UpdateNovenaJoin(join);
            Assert.Same(join, _service.LastArgument);
            await controller.LeaveNovena(2);
            Assert.Equal(2, _service.LastArgument);

            Assert.Equal(
                [
                    nameof(INovenaService.GetNovenasAsync), nameof(INovenaService.JoinAsync), nameof(INovenaService.CheckDayAsync),
                    nameof(INovenaService.UpdateJoinAsync), nameof(INovenaService.LeaveAsync)
                ],
                _service.Calls);
        }

        /// <summary>The join answers 201, a conflict 409 and an unprocessable day 422.</summary>
        /// <returns>A task.</returns>
        [Fact]
        public async Task StatusOfTheEnvelope_MapsToTheHttpAnswer()
        {
            _service.Answer = new ResultArgs { StatusCode = ErrorCodes.Created, StatusMessage = ErrorMessages.SavedSuccessfully };
            Assert.Equal(StatusCodes.Status201Created, ActionResults.StatusOf(await Create().JoinNovena(new NovenaJoinDTO())));

            _service.Answer = new ResultArgs { StatusCode = ErrorCodes.Conflict, StatusMessage = ParishMessages.NovenaAlreadyJoined };
            Assert.Equal(StatusCodes.Status409Conflict, ActionResults.StatusOf(await Create().JoinNovena(new NovenaJoinDTO())));

            _service.Answer = new ResultArgs { StatusCode = ErrorCodes.UnprocessableEntity, StatusMessage = ParishMessages.NovenaDayNotYet };
            Assert.Equal(StatusCodes.Status422UnprocessableEntity, ActionResults.StatusOf(await Create().CheckNovenaDay(new NovenaDayDTO())));
        }
    }
}
