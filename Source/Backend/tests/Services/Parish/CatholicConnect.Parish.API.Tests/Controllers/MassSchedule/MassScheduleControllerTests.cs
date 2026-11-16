namespace CatholicConnect.Parish.API.Tests.Controllers.MassSchedule
{
    /// <summary>
    /// Tests for <see cref="MassScheduleController"/>: the class is protected by the token and the Mass Schedule feature (57), no action overrides it or is
    /// anonymous, each action carries its verb, the saves read a JSON body and the other actions the query string (or nothing), no request carries a parish or
    /// an audit value, each action calls its service method once with the request value and maps the status of the ResultArgs to the HTTP answer (the place
    /// save answers 201 for an add and 200 for a rename).
    /// </summary>
    public class MassScheduleControllerTests
    {
        private static readonly string[] _actions =
        [
            nameof(MassScheduleController.GetMassChurches), nameof(MassScheduleController.GetMassSchedule), nameof(MassScheduleController.GetMassScheduleEntry),
            nameof(MassScheduleController.GetMassScheduleOptions), nameof(MassScheduleController.GetMassPlaces), nameof(MassScheduleController.SaveMassSchedule),
            nameof(MassScheduleController.SaveMassPlace), nameof(MassScheduleController.UpdateMassSchedule), nameof(MassScheduleController.DeleteMassSchedule),
            nameof(MassScheduleController.DeleteMassPlace)
        ];

        private readonly FakeMassScheduleService _service = new();

        /// <summary>Gets every action of the controller.</summary>
        public static TheoryData<string> Actions { get; } = [.. _actions];

        /// <summary>Creates the controller over the fake service with an HTTP context.</summary>
        /// <returns>The controller.</returns>
        private MassScheduleController Create()
        {
            return new MassScheduleController(_service) { ControllerContext = new ControllerContext { HttpContext = new DefaultHttpContext() } };
        }

        /// <summary>A valid add form: a weekly schedule of the parish with one time.</summary>
        /// <returns>The form.</returns>
        private static MassScheduleDTO Form()
        {
            return new MassScheduleDTO { ChurchId = 12, TypeId = 2, DayIds = [1, 7], Times = [new MassScheduleTimeDTO { StartsAt = new TimeSpan(7, 30, 0), PlaceId = 2, LanguageId = 1 }] };
        }

        /// <summary>The controller requires a token and the Mass Schedule feature.</summary>
        [Fact]
        public void Class_RequiresATokenAndTheMassScheduleFeature()
        {
            var controller = typeof(MassScheduleController);

            Assert.NotNull(controller.GetCustomAttribute<AuthorizeAttribute>());
            Assert.Null(controller.GetCustomAttribute<AllowAnonymousAttribute>());
            Assert.Equal(ParishFeature.MassSchedule, controller.GetCustomAttribute<FeatureAccessAttribute>()!.Feature);
            Assert.Equal(57, (int)ParishFeature.MassSchedule);
        }

        /// <summary>No action carries its own feature or is anonymous.</summary>
        /// <param name="action">The action name.</param>
        [Theory]
        [MemberData(nameof(Actions))]
        public void Actions_UseTheClassFeatureAndAreNotAnonymous(string action)
        {
            Assert.Empty(ActionResults.AttributesOf<FeatureAccessAttribute>(typeof(MassScheduleController), action));
            Assert.Empty(ActionResults.AttributesOf<AllowAnonymousAttribute>(typeof(MassScheduleController), action));
        }

        /// <summary>The controller declares exactly the ten actions.</summary>
        [Fact]
        public void Class_DeclaresOnlyTheTenActions()
        {
            string[] actions = [.. typeof(MassScheduleController).GetMethods(BindingFlags.Public | BindingFlags.Instance | BindingFlags.DeclaredOnly).Select(method => method.Name)];

            Assert.Equal(_actions.Order(), actions.Order());
        }

        /// <summary>Each action carries its verb.</summary>
        [Fact]
        public void Actions_CarryTheirVerbs()
        {
            Assert.Single(ActionResults.AttributesOf<HttpGetAttribute>(typeof(MassScheduleController), nameof(MassScheduleController.GetMassChurches)));
            Assert.Single(ActionResults.AttributesOf<HttpGetAttribute>(typeof(MassScheduleController), nameof(MassScheduleController.GetMassSchedule)));
            Assert.Single(ActionResults.AttributesOf<HttpGetAttribute>(typeof(MassScheduleController), nameof(MassScheduleController.GetMassScheduleEntry)));
            Assert.Single(ActionResults.AttributesOf<HttpGetAttribute>(typeof(MassScheduleController), nameof(MassScheduleController.GetMassScheduleOptions)));
            Assert.Single(ActionResults.AttributesOf<HttpGetAttribute>(typeof(MassScheduleController), nameof(MassScheduleController.GetMassPlaces)));
            Assert.Single(ActionResults.AttributesOf<HttpPostAttribute>(typeof(MassScheduleController), nameof(MassScheduleController.SaveMassSchedule)));
            Assert.Single(ActionResults.AttributesOf<HttpPostAttribute>(typeof(MassScheduleController), nameof(MassScheduleController.SaveMassPlace)));
            Assert.Single(ActionResults.AttributesOf<HttpPutAttribute>(typeof(MassScheduleController), nameof(MassScheduleController.UpdateMassSchedule)));
            Assert.Single(ActionResults.AttributesOf<HttpDeleteAttribute>(typeof(MassScheduleController), nameof(MassScheduleController.DeleteMassSchedule)));
            Assert.Single(ActionResults.AttributesOf<HttpDeleteAttribute>(typeof(MassScheduleController), nameof(MassScheduleController.DeleteMassPlace)));
        }

        /// <summary>The saves read their form from the JSON body.</summary>
        /// <param name="action">The action name.</param>
        [Theory]
        [InlineData(nameof(MassScheduleController.SaveMassSchedule))]
        [InlineData(nameof(MassScheduleController.SaveMassPlace))]
        [InlineData(nameof(MassScheduleController.UpdateMassSchedule))]
        public void Saves_ReadTheirBodiesAsJson(string action)
        {
            Assert.NotNull(typeof(MassScheduleController).GetMethod(action)!.GetParameters().Single().GetCustomAttribute<FromBodyAttribute>());
        }

        /// <summary>The reads and the deletes that take a value read it from the query string.</summary>
        /// <param name="action">The action name.</param>
        [Theory]
        [InlineData(nameof(MassScheduleController.GetMassSchedule))]
        [InlineData(nameof(MassScheduleController.GetMassScheduleEntry))]
        [InlineData(nameof(MassScheduleController.DeleteMassSchedule))]
        [InlineData(nameof(MassScheduleController.DeleteMassPlace))]
        public void Others_ReadTheQueryString(string action)
        {
            Assert.NotNull(typeof(MassScheduleController).GetMethod(action)!.GetParameters().Single().GetCustomAttribute<FromQueryAttribute>());
        }

        /// <summary>The churches, options and places reads take no value: they are the token's parish.</summary>
        /// <param name="action">The action name.</param>
        [Theory]
        [InlineData(nameof(MassScheduleController.GetMassChurches))]
        [InlineData(nameof(MassScheduleController.GetMassScheduleOptions))]
        [InlineData(nameof(MassScheduleController.GetMassPlaces))]
        public void ParishReads_TakeNoValue(string action)
        {
            Assert.Empty(typeof(MassScheduleController).GetMethod(action)!.GetParameters());
        }

        /// <summary>No request carries a parish, a user or an audit value.</summary>
        [Fact]
        public void Requests_DoNotCarryAParishOrAnAuditValue()
        {
            Type[] requests = [typeof(MassScheduleDTO), typeof(MassScheduleUpdateDTO), typeof(MassScheduleBaseDTO), typeof(MassScheduleTimeDTO), typeof(MassPlaceDTO)];
            string[] names = [.. requests.SelectMany(type => type.GetProperties()).Select(property => property.Name)];

            Assert.DoesNotContain("ParishId", names);
            Assert.DoesNotContain("UserId", names);
            Assert.DoesNotContain("CreatedBy", names);
            Assert.DoesNotContain("UpdatedBy", names);
            Assert.All(
                typeof(MassScheduleController).GetMethods(BindingFlags.Public | BindingFlags.Instance | BindingFlags.DeclaredOnly).SelectMany(method => method.GetParameters()),
                parameter => Assert.False(parameter.Name is "parishId" or "userId"));
        }

        /// <summary>Every action passes the request value to its service method, once and in order.</summary>
        /// <returns>A task.</returns>
        [Fact]
        public async Task EveryAction_PassesTheValues()
        {
            var controller = Create();
            var form = Form();
            var place = new MassPlaceDTO { Name = "Main Church" };
            var update = new MassScheduleUpdateDTO { Id = 3, Times = form.Times };

            await controller.GetMassChurches();
            Assert.Null(_service.LastArgument);
            await controller.GetMassSchedule(12);
            Assert.Equal(12, _service.LastArgument);
            await controller.GetMassScheduleEntry(7);
            Assert.Equal(7, _service.LastArgument);
            await controller.GetMassScheduleOptions();
            Assert.Null(_service.LastArgument);
            await controller.GetMassPlaces();
            Assert.Null(_service.LastArgument);
            await controller.SaveMassSchedule(form);
            Assert.Same(form, _service.LastArgument);
            await controller.SaveMassPlace(place);
            Assert.Same(place, _service.LastArgument);
            await controller.UpdateMassSchedule(update);
            Assert.Same(update, _service.LastArgument);
            await controller.DeleteMassSchedule(3);
            Assert.Equal(3, _service.LastArgument);
            await controller.DeleteMassPlace(4);
            Assert.Equal(4, _service.LastArgument);

            Assert.Equal(
                [
                    nameof(IMassScheduleService.GetChurchesAsync), nameof(IMassScheduleService.GetScheduleAsync), nameof(IMassScheduleService.GetMassScheduleAsync),
                    nameof(IMassScheduleService.GetOptionsAsync), nameof(IMassScheduleService.GetPlacesAsync), nameof(IMassScheduleService.AddMassScheduleAsync),
                    nameof(IMassScheduleService.SavePlaceAsync), nameof(IMassScheduleService.UpdateMassScheduleAsync), nameof(IMassScheduleService.DeleteMassScheduleAsync),
                    nameof(IMassScheduleService.DeletePlaceAsync)
                ],
                _service.Calls);
        }

        /// <summary>The two adds answer 201 with the envelope holding the new identifier.</summary>
        /// <returns>A task.</returns>
        [Fact]
        public async Task Adds_Created_Return201WithTheEnvelope()
        {
            _service.Answer = new ResultArgs { StatusCode = ErrorCodes.Created, StatusMessage = ErrorMessages.SavedSuccessfully, ResultData = 4 };
            var controller = Create();

            IActionResult[] results = [await controller.SaveMassSchedule(Form()), await controller.SaveMassPlace(new MassPlaceDTO { Name = "Main Church" })];

            Assert.All(results, result => Assert.Equal(StatusCodes.Status201Created, ActionResults.StatusOf(result)));
            Assert.All(results, result => Assert.Same(_service.Answer, Assert.IsAssignableFrom<ObjectResult>(result).Value));
        }

        /// <summary>A place rename answers 200 with the envelope.</summary>
        /// <returns>A task.</returns>
        [Fact]
        public async Task SaveMassPlace_Renamed_Returns200WithTheEnvelope()
        {
            _service.Answer = new ResultArgs { StatusCode = ErrorCodes.Success, StatusMessage = ErrorMessages.UpdatedSuccessfully };

            var result = await Create().SaveMassPlace(new MassPlaceDTO { Id = 4, Name = "Chapel" });

            Assert.Equal(StatusCodes.Status200OK, ActionResults.StatusOf(result));
            Assert.Same(_service.Answer, Assert.IsAssignableFrom<ObjectResult>(result).Value);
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
        [InlineData(ErrorCodes.Conflict, StatusCodes.Status409Conflict)]
        [InlineData(ErrorCodes.UnprocessableEntity, StatusCodes.Status422UnprocessableEntity)]
        [InlineData(ErrorCodes.InternalServerError, StatusCodes.Status500InternalServerError)]
        public async Task EveryAction_ServiceStatus_MapsToTheHttpStatus(int code, int http)
        {
            _service.Answer = new ResultArgs { StatusCode = code, StatusMessage = "x" };
            var controller = Create();

            IActionResult[] results =
            [
                await controller.GetMassChurches(), await controller.GetMassSchedule(12), await controller.GetMassScheduleEntry(7), await controller.GetMassScheduleOptions(),
                await controller.GetMassPlaces(), await controller.SaveMassSchedule(Form()), await controller.SaveMassPlace(new MassPlaceDTO { Name = "Main Church" }),
                await controller.UpdateMassSchedule(new MassScheduleUpdateDTO { Id = 3 }), await controller.DeleteMassSchedule(3), await controller.DeleteMassPlace(4)
            ];

            Assert.All(results, result => Assert.Equal(http, ActionResults.StatusOf(result)));
            Assert.All(results, result => Assert.Same(_service.Answer, Assert.IsAssignableFrom<ObjectResult>(result).Value));
            Assert.Equal("x", _service.Answer.StatusMessage);
        }
    }
}
