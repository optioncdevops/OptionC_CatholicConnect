namespace CatholicConnect.Parish.API.Tests.Controllers.Prayer
{
    /// <summary>
    /// Tests for <see cref="JournalController"/>: protected by the token and the Prayer Wall feature (131), three actions with their verbs and binding, no request carries a parish or a user,
    /// each action calls its service method once with the request value and maps the status to the HTTP answer.
    /// </summary>
    public class JournalControllerTests
    {
        private readonly FakePrayerDayServices _service = new();

        /// <summary>Creates the controller over the fake service with an HTTP context.</summary>
        /// <returns>The controller.</returns>
        private JournalController Create()
        {
            return new JournalController(_service) { ControllerContext = new ControllerContext { HttpContext = new DefaultHttpContext() } };
        }

        /// <summary>The controller requires a token and the Prayer Wall feature, declares exactly three actions and no action is anonymous or has its own feature.</summary>
        [Fact]
        public void Class_RequiresATokenAndThePrayerWallFeature_AndDeclaresThreeActions()
        {
            var controller = typeof(JournalController);
            string[] actions = [.. controller.GetMethods(BindingFlags.Public | BindingFlags.Instance | BindingFlags.DeclaredOnly).Select(method => method.Name)];

            Assert.NotNull(controller.GetCustomAttribute<AuthorizeAttribute>());
            Assert.Null(controller.GetCustomAttribute<AllowAnonymousAttribute>());
            Assert.Equal(ParishFeature.PrayerWall, controller.GetCustomAttribute<FeatureAccessAttribute>()!.Feature);
            Assert.Equal([nameof(JournalController.DeleteJournalEntry), nameof(JournalController.GetJournalEntries), nameof(JournalController.SaveJournalEntry)], actions.Order());
            foreach (string action in actions)
            {
                Assert.Empty(ActionResults.AttributesOf<FeatureAccessAttribute>(controller, action));
                Assert.Empty(ActionResults.AttributesOf<AllowAnonymousAttribute>(controller, action));
            }
        }

        /// <summary>Each action carries its verb and binds the body or the query string.</summary>
        [Fact]
        public void Actions_CarryTheirVerbsAndBindings()
        {
            var controller = typeof(JournalController);

            Assert.Single(ActionResults.AttributesOf<HttpGetAttribute>(controller, nameof(JournalController.GetJournalEntries)));
            Assert.Single(ActionResults.AttributesOf<HttpPostAttribute>(controller, nameof(JournalController.SaveJournalEntry)));
            Assert.Single(ActionResults.AttributesOf<HttpDeleteAttribute>(controller, nameof(JournalController.DeleteJournalEntry)));
            Assert.NotNull(controller.GetMethod(nameof(JournalController.GetJournalEntries))!.GetParameters().Single().GetCustomAttribute<FromQueryAttribute>());
            Assert.NotNull(controller.GetMethod(nameof(JournalController.SaveJournalEntry))!.GetParameters().Single().GetCustomAttribute<FromBodyAttribute>());
            Assert.NotNull(controller.GetMethod(nameof(JournalController.DeleteJournalEntry))!.GetParameters().Single().GetCustomAttribute<FromQueryAttribute>());
        }

        /// <summary>No request carries a parish, a user or an audit value.</summary>
        [Fact]
        public void Requests_DoNotCarryAParishAUserOrAnAuditValue()
        {
            string[] names = [.. new[] { typeof(JournalEntryDTO), typeof(JournalQueryDTO) }.SelectMany(type => type.GetProperties()).Select(property => property.Name)];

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
            var query = new JournalQueryDTO();
            var entry = new JournalEntryDTO { Entry = "Grateful today" };

            await controller.GetJournalEntries(query);
            Assert.Same(query, _service.LastArgument);
            await controller.SaveJournalEntry(entry);
            Assert.Same(entry, _service.LastArgument);
            await controller.DeleteJournalEntry(4);
            Assert.Equal(4, _service.LastArgument);

            Assert.Equal([nameof(IJournalService.GetEntriesAsync), nameof(IJournalService.AddAsync), nameof(IJournalService.DeleteAsync)], _service.Calls);
        }

        /// <summary>The save answers 201 with the envelope and a missing entry answers 404.</summary>
        /// <returns>A task.</returns>
        [Fact]
        public async Task StatusOfTheEnvelope_MapsToTheHttpAnswer()
        {
            _service.Answer = new ResultArgs { StatusCode = ErrorCodes.Created, StatusMessage = ErrorMessages.SavedSuccessfully, ResultData = 6 };
            var created = await Create().SaveJournalEntry(new JournalEntryDTO());
            Assert.Equal(StatusCodes.Status201Created, ActionResults.StatusOf(created));
            Assert.Same(_service.Answer, Assert.IsAssignableFrom<ObjectResult>(created).Value);

            _service.Answer = new ResultArgs { StatusCode = ErrorCodes.NotFound, StatusMessage = ParishMessages.JournalEntryNotFound };
            Assert.Equal(StatusCodes.Status404NotFound, ActionResults.StatusOf(await Create().DeleteJournalEntry(9)));
        }
    }
}
