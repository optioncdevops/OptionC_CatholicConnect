namespace CatholicConnect.Parish.API.Tests.Controllers.Announcement
{
    /// <summary>
    /// Tests for <see cref="AnnouncementController"/>: the class is protected by the token and the Announcements feature (21), no action overrides it or is
    /// anonymous, each action carries its verb and action name, the saves read a JSON body and the other actions the query string (the options read takes
    /// nothing), no request carries a parish, a user, a role or an audit value, each action calls its service method once with the request value and maps the
    /// status of the ResultArgs to the HTTP answer with the envelope unchanged (the add answers 201).
    /// </summary>
    public class AnnouncementControllerTests
    {
        private static readonly string[] _actions =
        [
            nameof(AnnouncementController.GetAnnouncements), nameof(AnnouncementController.GetAnnouncement), nameof(AnnouncementController.GetAnnouncementOptions),
            nameof(AnnouncementController.SaveAnnouncement), nameof(AnnouncementController.UpdateAnnouncement), nameof(AnnouncementController.DeleteAnnouncement)
        ];

        private readonly FakeAnnouncementService _service = new();

        /// <summary>Gets every action of the controller.</summary>
        public static TheoryData<string> Actions { get; } = [.. _actions];

        /// <summary>Creates the controller over the fake service with an HTTP context.</summary>
        /// <returns>The controller.</returns>
        private AnnouncementController Create()
        {
            return new AnnouncementController(_service) { ControllerContext = new ControllerContext { HttpContext = new DefaultHttpContext() } };
        }

        /// <summary>A valid add form: one week, two audiences.</summary>
        /// <returns>The form.</returns>
        private static AnnouncementDTO Form()
        {
            return new AnnouncementDTO { Title = "Parish Feast", Content = "Join us on Sunday.", DateFrom = new DateTime(2026, 11, 15), DateTo = new DateTime(2026, 11, 22), AudienceIds = [-1, 4] };
        }

        /// <summary>The controller requires a token and the Announcements feature.</summary>
        [Fact]
        public void Class_RequiresATokenAndTheAnnouncementsFeature()
        {
            var controller = typeof(AnnouncementController);

            Assert.NotNull(controller.GetCustomAttribute<AuthorizeAttribute>());
            Assert.Null(controller.GetCustomAttribute<AllowAnonymousAttribute>());
            Assert.Equal(ParishFeature.Announcements, controller.GetCustomAttribute<FeatureAccessAttribute>()!.Feature);
            Assert.Equal(21, (int)ParishFeature.Announcements);
        }

        /// <summary>No action carries its own feature or is anonymous.</summary>
        /// <param name="action">The action name.</param>
        [Theory]
        [MemberData(nameof(Actions))]
        public void Actions_UseTheClassFeatureAndAreNotAnonymous(string action)
        {
            Assert.Empty(ActionResults.AttributesOf<FeatureAccessAttribute>(typeof(AnnouncementController), action));
            Assert.Empty(ActionResults.AttributesOf<AllowAnonymousAttribute>(typeof(AnnouncementController), action));
        }

        /// <summary>Each action carries the action name of its method.</summary>
        /// <param name="action">The action name.</param>
        [Theory]
        [MemberData(nameof(Actions))]
        public void Actions_CarryTheirActionNames(string action)
        {
            Assert.Equal(action, Assert.Single(ActionResults.AttributesOf<ActionNameAttribute>(typeof(AnnouncementController), action)).Name);
        }

        /// <summary>The controller declares exactly the six actions.</summary>
        [Fact]
        public void Class_DeclaresOnlyTheSixActions()
        {
            string[] actions = [.. typeof(AnnouncementController).GetMethods(BindingFlags.Public | BindingFlags.Instance | BindingFlags.DeclaredOnly).Select(method => method.Name)];

            Assert.Equal(_actions.Order(), actions.Order());
        }

        /// <summary>Each action carries its verb.</summary>
        [Fact]
        public void Actions_CarryTheirVerbs()
        {
            Assert.Single(ActionResults.AttributesOf<HttpGetAttribute>(typeof(AnnouncementController), nameof(AnnouncementController.GetAnnouncements)));
            Assert.Single(ActionResults.AttributesOf<HttpGetAttribute>(typeof(AnnouncementController), nameof(AnnouncementController.GetAnnouncement)));
            Assert.Single(ActionResults.AttributesOf<HttpGetAttribute>(typeof(AnnouncementController), nameof(AnnouncementController.GetAnnouncementOptions)));
            Assert.Single(ActionResults.AttributesOf<HttpPostAttribute>(typeof(AnnouncementController), nameof(AnnouncementController.SaveAnnouncement)));
            Assert.Single(ActionResults.AttributesOf<HttpPutAttribute>(typeof(AnnouncementController), nameof(AnnouncementController.UpdateAnnouncement)));
            Assert.Single(ActionResults.AttributesOf<HttpDeleteAttribute>(typeof(AnnouncementController), nameof(AnnouncementController.DeleteAnnouncement)));
        }

        /// <summary>The saves read their form from the JSON body.</summary>
        /// <param name="action">The action name.</param>
        [Theory]
        [InlineData(nameof(AnnouncementController.SaveAnnouncement))]
        [InlineData(nameof(AnnouncementController.UpdateAnnouncement))]
        public void Saves_ReadTheirBodiesAsJson(string action)
        {
            Assert.NotNull(typeof(AnnouncementController).GetMethod(action)!.GetParameters().Single().GetCustomAttribute<FromBodyAttribute>());
        }

        /// <summary>The list, the read and the delete read their value from the query string.</summary>
        /// <param name="action">The action name.</param>
        [Theory]
        [InlineData(nameof(AnnouncementController.GetAnnouncements))]
        [InlineData(nameof(AnnouncementController.GetAnnouncement))]
        [InlineData(nameof(AnnouncementController.DeleteAnnouncement))]
        public void Others_ReadTheQueryString(string action)
        {
            Assert.NotNull(typeof(AnnouncementController).GetMethod(action)!.GetParameters().Single().GetCustomAttribute<FromQueryAttribute>());
        }

        /// <summary>The options read takes no value: the audiences are the token's parish.</summary>
        [Fact]
        public void GetAnnouncementOptions_TakesNoValue()
        {
            Assert.Empty(typeof(AnnouncementController).GetMethod(nameof(AnnouncementController.GetAnnouncementOptions))!.GetParameters());
        }

        /// <summary>No request carries a parish, a user, a role or an audit value, and no action takes one.</summary>
        [Fact]
        public void Requests_DoNotCarryAParishOrAnAuditValue()
        {
            Type[] requests = [typeof(AnnouncementBaseDTO), typeof(AnnouncementDTO), typeof(AnnouncementUpdateDTO), typeof(AnnouncementQueryDTO)];
            string[] names = [.. requests.SelectMany(type => type.GetProperties()).Select(property => property.Name)];

            Assert.DoesNotContain("ParishId", names);
            Assert.DoesNotContain("UserId", names);
            Assert.DoesNotContain("RoleId", names);
            Assert.DoesNotContain("AuthorId", names);
            Assert.DoesNotContain("CreatedBy", names);
            Assert.DoesNotContain("UpdatedBy", names);
            Assert.All(
                typeof(AnnouncementController).GetMethods(BindingFlags.Public | BindingFlags.Instance | BindingFlags.DeclaredOnly).SelectMany(method => method.GetParameters()),
                parameter => Assert.False(parameter.Name is "parishId" or "userId" or "roleId"));
        }

        /// <summary>The add form carries only the shared columns and the edit form adds the identifier.</summary>
        [Fact]
        public void Forms_CarryTheSharedColumnsAndTheUpdateId()
        {
            string[] shared = [nameof(AnnouncementBaseDTO.Title), nameof(AnnouncementBaseDTO.Content), nameof(AnnouncementBaseDTO.DateFrom), nameof(AnnouncementBaseDTO.DateTo), nameof(AnnouncementBaseDTO.AudienceIds)];

            string[] update = [.. shared, nameof(AnnouncementUpdateDTO.Id)];

            Assert.Equal(shared.Order(), typeof(AnnouncementDTO).GetProperties().Select(property => property.Name).Order());
            Assert.Equal(update.Order(), typeof(AnnouncementUpdateDTO).GetProperties().Select(property => property.Name).Order());
        }

        /// <summary>Every action passes the request value to its service method, once and in order.</summary>
        /// <returns>A task.</returns>
        [Fact]
        public async Task EveryAction_PassesTheValues()
        {
            var controller = Create();
            var query = new AnnouncementQueryDTO { Search = "Pa", FromDate = new DateTime(2026, 11, 1), ToDate = new DateTime(2026, 11, 30), SortBy = "title" };
            var form = Form();
            var update = new AnnouncementUpdateDTO { Id = 3, Title = "Parish Feast", Content = "Moved to Monday.", DateFrom = new DateTime(2026, 11, 16), AudienceIds = [-1] };

            await controller.GetAnnouncements(query);
            Assert.Same(query, _service.LastArgument);
            await controller.GetAnnouncement(7);
            Assert.Equal(7, _service.LastArgument);
            await controller.GetAnnouncementOptions();
            Assert.Null(_service.LastArgument);
            await controller.SaveAnnouncement(form);
            Assert.Same(form, _service.LastArgument);
            await controller.UpdateAnnouncement(update);
            Assert.Same(update, _service.LastArgument);
            await controller.DeleteAnnouncement(3);
            Assert.Equal(3, _service.LastArgument);

            Assert.Equal(
                [
                    nameof(IAnnouncementService.GetAnnouncementsAsync), nameof(IAnnouncementService.GetAnnouncementAsync), nameof(IAnnouncementService.GetOptionsAsync),
                    nameof(IAnnouncementService.AddAnnouncementAsync), nameof(IAnnouncementService.UpdateAnnouncementAsync), nameof(IAnnouncementService.DeleteAnnouncementAsync)
                ],
                _service.Calls);
        }

        /// <summary>The add answers 201 with the envelope holding the new identifier.</summary>
        /// <returns>A task.</returns>
        [Fact]
        public async Task SaveAnnouncement_Created_Returns201WithTheEnvelope()
        {
            _service.Answer = new ResultArgs { StatusCode = ErrorCodes.Created, StatusMessage = ErrorMessages.SavedSuccessfully, ResultData = 4 };

            var result = await Create().SaveAnnouncement(Form());

            Assert.Equal(StatusCodes.Status201Created, ActionResults.StatusOf(result));
            var envelope = Assert.IsType<ResultArgs>(Assert.IsAssignableFrom<ObjectResult>(result).Value);
            Assert.Same(_service.Answer, envelope);
            Assert.Equal(4, envelope.ResultData);
            Assert.Equal("Saved successfully.", envelope.StatusMessage);
        }

        /// <summary>Every action maps the service status to the HTTP answer and returns the envelope unchanged.</summary>
        /// <param name="code">The service status.</param>
        /// <param name="http">The expected HTTP status.</param>
        /// <returns>A task.</returns>
        [Theory]
        [InlineData(ErrorCodes.Success, StatusCodes.Status200OK)]
        [InlineData(ErrorCodes.Created, StatusCodes.Status201Created)]
        [InlineData(ErrorCodes.BadRequest, StatusCodes.Status400BadRequest)]
        [InlineData(ErrorCodes.UnAuthorized, StatusCodes.Status401Unauthorized)]
        [InlineData(ErrorCodes.Forbidden, StatusCodes.Status403Forbidden)]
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
                await controller.GetAnnouncements(new AnnouncementQueryDTO()), await controller.GetAnnouncement(7), await controller.GetAnnouncementOptions(),
                await controller.SaveAnnouncement(Form()), await controller.UpdateAnnouncement(new AnnouncementUpdateDTO { Id = 3 }), await controller.DeleteAnnouncement(3)
            ];

            Assert.All(results, result => Assert.Equal(http, ActionResults.StatusOf(result)));
            Assert.All(results, result => Assert.Same(_service.Answer, Assert.IsAssignableFrom<ObjectResult>(result).Value));
            Assert.Equal("x", _service.Answer.StatusMessage);
        }
    }
}
