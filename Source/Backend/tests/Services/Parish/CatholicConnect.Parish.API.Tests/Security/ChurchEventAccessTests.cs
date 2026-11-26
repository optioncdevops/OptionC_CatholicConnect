namespace CatholicConnect.Parish.API.Tests.Security
{
    /// <summary>
    /// End-to-end tests of the server-side rights of the church event controller: the real FeatureAccessFilter and AuthenticationService run against the attributes of the real ChurchEventController (Parish feature Events). Read Only reads (the list, one event, the options, the calendar, the banner and a file), only Read/Write writes (the add, the update, the banner and file uploads and removals and the delete), a right on another feature only is refused, a Deny right is refused, no user is refused.
    /// </summary>
    public class ChurchEventAccessTests
    {
        private static readonly string[] _reads = [nameof(ChurchEventController.GetEventList), nameof(ChurchEventController.GetEventById), nameof(ChurchEventController.GetEventOptions), nameof(ChurchEventController.GetEventCalendar), nameof(ChurchEventController.GetBanner), nameof(ChurchEventController.GetFile)];

        private static readonly string[] _writes = [nameof(ChurchEventController.SaveEvent), nameof(ChurchEventController.UploadBanner), nameof(ChurchEventController.UploadFile), nameof(ChurchEventController.UpdateEvent), nameof(ChurchEventController.DeleteEvent), nameof(ChurchEventController.RemoveBanner), nameof(ChurchEventController.DeleteFile)];

        /// <summary>Gets every read action.</summary>
        public static TheoryData<string> Reads { get; } = [.. _reads];

        /// <summary>Gets every write action.</summary>
        public static TheoryData<string> Writes { get; } = [.. _writes];

        /// <summary>Gets every action.</summary>
        public static TheoryData<string> All { get; } = [.. _reads, .. _writes];

        /// <summary>Gets the features near the church events a user may hold a right on instead.</summary>
        public static TheoryData<ParishFeature> OtherFeatures { get; } = [ParishFeature.Announcements, ParishFeature.News, ParishFeature.Newsletters, ParishFeature.Circulars];

        /// <summary>Runs the real feature filter for one action with a user holding one right on one feature.</summary>
        /// <param name="action">The action name.</param>
        /// <param name="feature">The feature the user has a right on.</param>
        /// <param name="accessRight">The right.</param>
        /// <param name="userId">The user, 0 for none.</param>
        /// <returns>Whether the action ran, the refusal and the feature checked.</returns>
        private static async Task<(bool Ran, ObjectResult? Refusal, int? Checked)> Run(string action, ParishFeature feature, int accessRight, int userId = 7)
        {
            var controller = typeof(ChurchEventController);
            var method = controller.GetMethod(action)!;
            object[] metadata = [.. controller.GetCustomAttributes(true), .. method.GetCustomAttributes(true)];
            var http = new DefaultHttpContext();
            http.Request.Method = method.GetCustomAttributes(true).Any(attribute => attribute is HttpGetAttribute) ? HttpMethods.Get
                : method.GetCustomAttributes(true).Any(attribute => attribute is HttpPutAttribute) ? HttpMethods.Put
                : method.GetCustomAttributes(true).Any(attribute => attribute is HttpDeleteAttribute) ? HttpMethods.Delete : HttpMethods.Post;
            var context = new ActionExecutingContext(new ActionContext(http, new RouteData(), new ActionDescriptor { EndpointMetadata = metadata }), [], new Dictionary<string, object?>(), new object());
            var repository = new FakeFeatureAccessRepository((int)feature, accessRight);
            var service = new AuthenticationService(repository, new FakeTokenGenerator(), new UserContextData { UserId = userId, ParishId = 12, RoleId = 2 }, Microsoft.Extensions.Logging.Abstractions.NullLogger<AuthenticationService>.Instance);
            bool ran = false;

            await new FeatureAccessFilter(service).OnActionExecutionAsync(context, () =>
            {
                ran = true;
                return Task.FromResult<ActionExecutedContext>(null!);
            });

            return (ran, context.Result as ObjectResult, repository.CheckedFeatureId);
        }

        /// <summary>Every read runs with Read Only on Events, and Events is the feature checked.</summary>
        /// <param name="action">The action name.</param>
        /// <returns>A task.</returns>
        [Theory]
        [MemberData(nameof(Reads))]
        public async Task Read_ReadOnly_RunsAndChecksEvents(string action)
        {
            var (ran, refusal, checkedFeature) = await Run(action, ParishFeature.Events, (int)AccessRight.ReadOnly);

            Assert.True(ran);
            Assert.Null(refusal);
            Assert.Equal((int)ParishFeature.Events, checkedFeature);
        }

        /// <summary>Every write is refused with Read Only on Events (the acknowledgment among them).</summary>
        /// <param name="action">The action name.</param>
        /// <returns>A task.</returns>
        [Theory]
        [MemberData(nameof(Writes))]
        public async Task Write_ReadOnly_Gets403(string action)
        {
            var (ran, refusal, _) = await Run(action, ParishFeature.Events, (int)AccessRight.ReadOnly);

            Assert.False(ran);
            Assert.Equal(StatusCodes.Status403Forbidden, refusal!.StatusCode);
            Assert.Equal(ErrorMessages.Forbidden, Assert.IsType<ResultArgs>(refusal.Value).StatusMessage);
        }

        /// <summary>Every action runs with Read/Write on Events.</summary>
        /// <param name="action">The action name.</param>
        /// <returns>A task.</returns>
        [Theory]
        [MemberData(nameof(All))]
        public async Task Any_ReadWrite_RunsAndChecksEvents(string action)
        {
            var (ran, refusal, checkedFeature) = await Run(action, ParishFeature.Events, (int)AccessRight.ReadWrite);

            Assert.True(ran);
            Assert.Null(refusal);
            Assert.Equal((int)ParishFeature.Events, checkedFeature);
        }

        /// <summary>Every action is refused when the user has a right on another feature only, and Events is still the feature checked.</summary>
        /// <param name="other">The feature the user has a right on.</param>
        /// <returns>A task.</returns>
        [Theory]
        [MemberData(nameof(OtherFeatures))]
        public async Task Any_RightOnAnotherFeatureOnly_Gets403(ParishFeature other)
        {
            foreach (string action in _reads.Concat(_writes))
            {
                var (ran, refusal, checkedFeature) = await Run(action, other, (int)AccessRight.ReadWrite);

                Assert.False(ran);
                Assert.Equal(StatusCodes.Status403Forbidden, refusal!.StatusCode);
                Assert.Equal((int)ParishFeature.Events, checkedFeature);
            }
        }

        /// <summary>Every action is refused with Deny on Events.</summary>
        /// <param name="action">The action name.</param>
        /// <returns>A task.</returns>
        [Theory]
        [MemberData(nameof(All))]
        public async Task Any_Deny_Gets403(string action)
        {
            var (ran, refusal, _) = await Run(action, ParishFeature.Events, (int)AccessRight.Deny);

            Assert.False(ran);
            Assert.Equal(StatusCodes.Status403Forbidden, refusal!.StatusCode);
        }

        /// <summary>Every action is refused without a user.</summary>
        /// <param name="action">The action name.</param>
        /// <returns>A task.</returns>
        [Theory]
        [MemberData(nameof(All))]
        public async Task Any_NoUser_Gets401(string action)
        {
            var (ran, refusal, _) = await Run(action, ParishFeature.Events, (int)AccessRight.ReadWrite, userId: 0);

            Assert.False(ran);
            Assert.Equal(StatusCodes.Status401Unauthorized, refusal!.StatusCode);
        }

        /// <summary>The controller carries Events without ReadIsEnough and the token requirement, every public action is covered and none is anonymous; reads are GETs.</summary>
        [Fact]
        public void Controller_EveryPublicActionIsCoveredAndNoneIsAnonymous()
        {
            var controller = typeof(ChurchEventController);
            string[] actions = [.. controller.GetMethods(BindingFlags.Public | BindingFlags.Instance | BindingFlags.DeclaredOnly).Select(method => method.Name)];

            Assert.Equal(_reads.Concat(_writes).Order(), actions.Order());
            Assert.Equal(ParishFeature.Events, controller.GetCustomAttribute<FeatureAccessAttribute>()!.Feature);
            Assert.False(controller.GetCustomAttribute<FeatureAccessAttribute>()!.ReadIsEnough);
            Assert.Null(controller.GetCustomAttribute<AllowAnonymousAttribute>());
            Assert.NotNull(controller.GetCustomAttribute<AuthorizeAttribute>());
            foreach (string action in actions)
            {
                Assert.Empty(controller.GetMethod(action)!.GetCustomAttributes<AllowAnonymousAttribute>(true));
                Assert.Empty(controller.GetMethod(action)!.GetCustomAttributes<FeatureAccessAttribute>(true));
                Assert.Equal(_reads.Contains(action), controller.GetMethod(action)!.GetCustomAttribute<HttpGetAttribute>() is not null);
            }
        }
    }
}
