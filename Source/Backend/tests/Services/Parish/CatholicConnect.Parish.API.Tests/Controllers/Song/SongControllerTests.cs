namespace CatholicConnect.Parish.API.Tests.Controllers.Song
{
    /// <summary>
    /// Tests for <see cref="SongController"/>: the class is protected by the token and the Song Library feature (61), no action overrides it or is anonymous,
    /// each action carries its verb, the saves read a JSON body and the other actions the query string, no request carries a parish or an audit value, each
    /// action calls its service method once with the request value and maps the status of the ResultArgs to the HTTP answer.
    /// </summary>
    public class SongControllerTests
    {
        private static readonly string[] _actions =
        [
            nameof(SongController.GetSongs), nameof(SongController.GetSong), nameof(SongController.GetSongOptions), nameof(SongController.SaveSong),
            nameof(SongController.SaveSongCategory), nameof(SongController.UpdateSong), nameof(SongController.DeleteSong)
        ];

        private readonly FakeSongService _service = new();

        /// <summary>Gets every action of the controller.</summary>
        public static TheoryData<string> Actions { get; } = [.. _actions];

        /// <summary>Creates the controller over the fake service with an HTTP context.</summary>
        /// <returns>The controller.</returns>
        private SongController Create()
        {
            return new SongController(_service) { ControllerContext = new ControllerContext { HttpContext = new DefaultHttpContext() } };
        }

        /// <summary>A valid add form.</summary>
        /// <returns>The form.</returns>
        private static SongDTO Form()
        {
            return new SongDTO { CategoryId = 2, Title = "Amazing Grace", Link = "https://example.org/amazing-grace" };
        }

        /// <summary>The controller requires a token and the Song Library feature.</summary>
        [Fact]
        public void Class_RequiresATokenAndTheSongLibraryFeature()
        {
            var controller = typeof(SongController);

            Assert.NotNull(controller.GetCustomAttribute<AuthorizeAttribute>());
            Assert.Null(controller.GetCustomAttribute<AllowAnonymousAttribute>());
            Assert.Equal(ParishFeature.SongLibrary, controller.GetCustomAttribute<FeatureAccessAttribute>()!.Feature);
            Assert.Equal(61, (int)ParishFeature.SongLibrary);
        }

        /// <summary>No action carries its own feature or is anonymous.</summary>
        /// <param name="action">The action name.</param>
        [Theory]
        [MemberData(nameof(Actions))]
        public void Actions_UseTheClassFeatureAndAreNotAnonymous(string action)
        {
            Assert.Empty(ActionResults.AttributesOf<FeatureAccessAttribute>(typeof(SongController), action));
            Assert.Empty(ActionResults.AttributesOf<AllowAnonymousAttribute>(typeof(SongController), action));
        }

        /// <summary>The controller declares exactly the seven actions.</summary>
        [Fact]
        public void Class_DeclaresOnlyTheSevenActions()
        {
            string[] actions = [.. typeof(SongController).GetMethods(BindingFlags.Public | BindingFlags.Instance | BindingFlags.DeclaredOnly).Select(method => method.Name)];

            Assert.Equal(_actions.Order(), actions.Order());
        }

        /// <summary>Each action carries its verb.</summary>
        [Fact]
        public void Actions_CarryTheirVerbs()
        {
            Assert.Single(ActionResults.AttributesOf<HttpGetAttribute>(typeof(SongController), nameof(SongController.GetSongs)));
            Assert.Single(ActionResults.AttributesOf<HttpGetAttribute>(typeof(SongController), nameof(SongController.GetSong)));
            Assert.Single(ActionResults.AttributesOf<HttpGetAttribute>(typeof(SongController), nameof(SongController.GetSongOptions)));
            Assert.Single(ActionResults.AttributesOf<HttpPostAttribute>(typeof(SongController), nameof(SongController.SaveSong)));
            Assert.Single(ActionResults.AttributesOf<HttpPostAttribute>(typeof(SongController), nameof(SongController.SaveSongCategory)));
            Assert.Single(ActionResults.AttributesOf<HttpPutAttribute>(typeof(SongController), nameof(SongController.UpdateSong)));
            Assert.Single(ActionResults.AttributesOf<HttpDeleteAttribute>(typeof(SongController), nameof(SongController.DeleteSong)));
        }

        /// <summary>The saves read their form from the JSON body.</summary>
        /// <param name="action">The action name.</param>
        [Theory]
        [InlineData(nameof(SongController.SaveSong))]
        [InlineData(nameof(SongController.SaveSongCategory))]
        [InlineData(nameof(SongController.UpdateSong))]
        public void Saves_ReadTheirBodiesAsJson(string action)
        {
            Assert.NotNull(typeof(SongController).GetMethod(action)!.GetParameters().Single().GetCustomAttribute<FromBodyAttribute>());
        }

        /// <summary>The reads and the delete read their value from the query string; the options read takes none.</summary>
        /// <param name="action">The action name.</param>
        [Theory]
        [InlineData(nameof(SongController.GetSongs))]
        [InlineData(nameof(SongController.GetSong))]
        [InlineData(nameof(SongController.GetSongOptions))]
        [InlineData(nameof(SongController.DeleteSong))]
        public void Others_ReadTheQueryString(string action)
        {
            Assert.All(typeof(SongController).GetMethod(action)!.GetParameters(), parameter => Assert.NotNull(parameter.GetCustomAttribute<FromQueryAttribute>()));
        }

        /// <summary>The options read takes no value: the categories are the token's parish.</summary>
        [Fact]
        public void GetSongOptions_TakesNoValue()
        {
            Assert.Empty(typeof(SongController).GetMethod(nameof(SongController.GetSongOptions))!.GetParameters());
        }

        /// <summary>No request carries a parish, a user or an audit value.</summary>
        [Fact]
        public void Requests_DoNotCarryAParishOrAnAuditValue()
        {
            Type[] requests = [typeof(SongDTO), typeof(SongUpdateDTO), typeof(SongQueryDTO), typeof(SongCategoryDTO)];
            string[] names = [.. requests.SelectMany(type => type.GetProperties()).Select(property => property.Name)];

            Assert.DoesNotContain("ParishId", names);
            Assert.DoesNotContain("UserId", names);
            Assert.DoesNotContain("CreatedBy", names);
            Assert.DoesNotContain("UpdatedBy", names);
            Assert.All(
                typeof(SongController).GetMethods(BindingFlags.Public | BindingFlags.Instance | BindingFlags.DeclaredOnly).SelectMany(method => method.GetParameters()),
                parameter => Assert.False(parameter.Name is "parishId" or "userId"));
        }

        /// <summary>Every action passes the request value to its service method, once and in order.</summary>
        /// <returns>A task.</returns>
        [Fact]
        public async Task EveryAction_PassesTheValues()
        {
            var controller = Create();
            var query = new SongQueryDTO { Search = "Am", CategoryId = 2 };
            var form = Form();
            var category = new SongCategoryDTO { Name = "Hymns" };
            var update = new SongUpdateDTO { Id = 3, Title = "Amazing Grace" };

            await controller.GetSongs(query);
            Assert.Same(query, _service.LastArgument);
            await controller.GetSong(7);
            Assert.Equal(7, _service.LastArgument);
            await controller.GetSongOptions();
            Assert.Null(_service.LastArgument);
            await controller.SaveSong(form);
            Assert.Same(form, _service.LastArgument);
            await controller.SaveSongCategory(category);
            Assert.Same(category, _service.LastArgument);
            await controller.UpdateSong(update);
            Assert.Same(update, _service.LastArgument);
            await controller.DeleteSong(3);
            Assert.Equal(3, _service.LastArgument);

            Assert.Equal(
                [
                    nameof(ISongService.GetSongsAsync), nameof(ISongService.GetSongAsync), nameof(ISongService.GetOptionsAsync), nameof(ISongService.AddSongAsync),
                    nameof(ISongService.AddCategoryAsync), nameof(ISongService.UpdateSongAsync), nameof(ISongService.DeleteSongAsync)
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

            IActionResult[] results = [await controller.SaveSong(Form()), await controller.SaveSongCategory(new SongCategoryDTO { Name = "Hymns" })];

            Assert.All(results, result => Assert.Equal(StatusCodes.Status201Created, ActionResults.StatusOf(result)));
            Assert.All(results, result => Assert.Same(_service.Answer, Assert.IsAssignableFrom<ObjectResult>(result).Value));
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
                await controller.GetSongs(new SongQueryDTO()), await controller.GetSong(7), await controller.GetSongOptions(), await controller.SaveSong(Form()),
                await controller.SaveSongCategory(new SongCategoryDTO { Name = "Hymns" }), await controller.UpdateSong(new SongUpdateDTO { Id = 3 }),
                await controller.DeleteSong(3)
            ];

            Assert.All(results, result => Assert.Equal(http, ActionResults.StatusOf(result)));
            Assert.All(results, result => Assert.Same(_service.Answer, Assert.IsAssignableFrom<ObjectResult>(result).Value));
            Assert.Equal("x", _service.Answer.StatusMessage);
        }
    }
}
