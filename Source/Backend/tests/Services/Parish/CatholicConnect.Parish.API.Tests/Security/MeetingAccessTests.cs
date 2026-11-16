namespace CatholicConnect.Parish.API.Tests.Security
{
    /// <summary>
    /// End-to-end tests of the server-side rights of the meeting controllers: the real FeatureAccessFilter and AuthenticationService run against the attributes of
    /// CouncilMeetingController, AssociationMeetingController and CommunityMeetingController with the actions inherited from MeetingControllerBase. Each
    /// controller checks the menu feature of its ministry page (40, 42, 43; decision P44): Read Only reads (the attachment file included), only Read/Write
    /// writes (the attachment upload and removal included), another feature's right is refused, no user is refused.
    /// </summary>
    public class MeetingAccessTests
    {
        private static readonly string[] _reads =
        [
            nameof(MeetingControllerBase.GetMeetings), nameof(MeetingControllerBase.GetMeeting), nameof(MeetingControllerBase.GetMeetingOptions),
            nameof(MeetingControllerBase.GetMeetingAttachment)
        ];

        private static readonly string[] _writes =
        [
            nameof(MeetingControllerBase.SaveMeeting), nameof(MeetingControllerBase.SaveMeetingAttachment), nameof(MeetingControllerBase.UpdateMeeting),
            nameof(MeetingControllerBase.DeleteMeeting), nameof(MeetingControllerBase.DeleteMeetingAttachment)
        ];

        private static readonly Dictionary<string, (Type Controller, ParishFeature Feature)> _controllers = new()
        {
            [nameof(CouncilMeetingController)] = (typeof(CouncilMeetingController), ParishFeature.Councils),
            [nameof(AssociationMeetingController)] = (typeof(AssociationMeetingController), ParishFeature.Associations),
            [nameof(CommunityMeetingController)] = (typeof(CommunityMeetingController), ParishFeature.Communities)
        };

        /// <summary>Gets every read action of every controller with its feature.</summary>
        public static TheoryData<string, ParishFeature, string> Reads { get; } = Cross(_reads);

        /// <summary>Gets every write action of every controller with its feature.</summary>
        public static TheoryData<string, ParishFeature, string> Writes { get; } = Cross(_writes);

        /// <summary>Gets every action of every controller with its feature.</summary>
        public static TheoryData<string, ParishFeature, string> All { get; } = Cross([.. _reads, .. _writes]);

        /// <summary>Crosses every controller with the actions.</summary>
        /// <param name="actions">The action names.</param>
        /// <returns>The theory data.</returns>
        private static TheoryData<string, ParishFeature, string> Cross(string[] actions)
        {
            var data = new TheoryData<string, ParishFeature, string>();
            foreach (var entry in _controllers)
            {
                foreach (string action in actions)
                {
                    data.Add(entry.Key, entry.Value.Feature, action);
                }
            }

            return data;
        }

        /// <summary>Runs the real feature filter for one action of one controller with a user holding one right on one feature.</summary>
        /// <param name="controllerName">The controller name.</param>
        /// <param name="action">The action name.</param>
        /// <param name="feature">The feature the user has a right on.</param>
        /// <param name="accessRight">The right.</param>
        /// <param name="userId">The user, 0 for none.</param>
        /// <returns>Whether the action ran, the refusal and the feature checked.</returns>
        private static async Task<(bool Ran, ObjectResult? Refusal, int? Checked)> Run(string controllerName, string action, ParishFeature feature, int accessRight, int userId = 7)
        {
            var controller = _controllers[controllerName].Controller;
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

        /// <summary>A read runs with Read Only on the controller's feature, and that feature is the one checked.</summary>
        /// <param name="controller">The controller name.</param>
        /// <param name="feature">The controller's feature.</param>
        /// <param name="action">The action name.</param>
        /// <returns>A task.</returns>
        [Theory]
        [MemberData(nameof(Reads))]
        public async Task Read_ReadOnlyOnItsFeature_RunsAndChecksTheFeature(string controller, ParishFeature feature, string action)
        {
            var (ran, refusal, checkedFeature) = await Run(controller, action, feature, (int)AccessRight.ReadOnly);

            Assert.True(ran);
            Assert.Null(refusal);
            Assert.Equal((int)feature, checkedFeature);
        }

        /// <summary>A write is refused with Read Only on the controller's feature.</summary>
        /// <param name="controller">The controller name.</param>
        /// <param name="feature">The controller's feature.</param>
        /// <param name="action">The action name.</param>
        /// <returns>A task.</returns>
        [Theory]
        [MemberData(nameof(Writes))]
        public async Task Write_ReadOnlyOnItsFeature_Gets403(string controller, ParishFeature feature, string action)
        {
            var (ran, refusal, _) = await Run(controller, action, feature, (int)AccessRight.ReadOnly);

            Assert.False(ran);
            Assert.Equal(StatusCodes.Status403Forbidden, refusal!.StatusCode);
            Assert.Equal(ErrorMessages.Forbidden, Assert.IsType<ResultArgs>(refusal.Value).StatusMessage);
        }

        /// <summary>A write runs with Read/Write on the controller's feature, and that feature is the one checked.</summary>
        /// <param name="controller">The controller name.</param>
        /// <param name="feature">The controller's feature.</param>
        /// <param name="action">The action name.</param>
        /// <returns>A task.</returns>
        [Theory]
        [MemberData(nameof(Writes))]
        public async Task Write_ReadWriteOnItsFeature_RunsAndChecksTheFeature(string controller, ParishFeature feature, string action)
        {
            var (ran, refusal, checkedFeature) = await Run(controller, action, feature, (int)AccessRight.ReadWrite);

            Assert.True(ran);
            Assert.Null(refusal);
            Assert.Equal((int)feature, checkedFeature);
        }

        /// <summary>Any action is refused when the user has a right on another feature only.</summary>
        /// <param name="controller">The controller name.</param>
        /// <param name="feature">The controller's feature.</param>
        /// <param name="action">The action name.</param>
        /// <returns>A task.</returns>
        [Theory]
        [MemberData(nameof(All))]
        public async Task Any_RightOnAnotherFeatureOnly_Gets403(string controller, ParishFeature feature, string action)
        {
            var other = feature == ParishFeature.Activities ? ParishFeature.Councils : ParishFeature.Activities;

            var (ran, refusal, _) = await Run(controller, action, other, (int)AccessRight.ReadWrite);

            Assert.False(ran);
            Assert.Equal(StatusCodes.Status403Forbidden, refusal!.StatusCode);
        }

        /// <summary>Any action is refused without a user.</summary>
        /// <param name="controller">The controller name.</param>
        /// <param name="feature">The controller's feature.</param>
        /// <param name="action">The action name.</param>
        /// <returns>A task.</returns>
        [Theory]
        [MemberData(nameof(All))]
        public async Task Any_NoUser_Gets401(string controller, ParishFeature feature, string action)
        {
            var (ran, refusal, _) = await Run(controller, action, feature, (int)AccessRight.ReadWrite, userId: 0);

            Assert.False(ran);
            Assert.Equal(StatusCodes.Status401Unauthorized, refusal!.StatusCode);
        }

        /// <summary>Every public action of the base is covered and the derived controllers add none.</summary>
        [Fact]
        public void Base_EveryPublicActionIsCovered()
        {
            string[] actions = [.. typeof(MeetingControllerBase).GetMethods(BindingFlags.Public | BindingFlags.Instance | BindingFlags.DeclaredOnly).Select(method => method.Name)];

            Assert.Equal(_reads.Concat(_writes).Order(), actions.Order());
            foreach (var entry in _controllers)
            {
                Assert.Empty(entry.Value.Controller.GetMethods(BindingFlags.Public | BindingFlags.Instance | BindingFlags.DeclaredOnly));
            }
        }
    }
}
