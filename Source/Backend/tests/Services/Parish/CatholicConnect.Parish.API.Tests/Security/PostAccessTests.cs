namespace CatholicConnect.Parish.API.Tests.Security
{
    /// <summary>
    /// End-to-end tests of the server-side rights of the blog and forum controllers: the real FeatureAccessFilter and AuthenticationService run against the
    /// attributes of the real BlogController and BlogInteractionController (Blogs, feature 109) and ForumController and ForumInteractionController (Forums,
    /// feature 110), the actions inherited from PostControllerBase and PostInteractionControllerBase. Each controller checks its own menu feature: on the post
    /// controllers Read Only reads and only Read/Write writes; on the interaction controllers (ReadIsEnough) Read Only may also comment and react with POST, PUT
    /// and DELETE; a right on the other page only, a Deny and no user are refused everywhere.
    /// </summary>
    public class PostAccessTests
    {
        private static readonly (string Controller, string Action)[] _reads =
        [
            (nameof(BlogController), nameof(PostControllerBase.GetPosts)),
            (nameof(BlogController), nameof(PostControllerBase.GetPost)),
            (nameof(BlogController), nameof(PostControllerBase.GetPostOptions)),
            (nameof(BlogController), nameof(PostControllerBase.GetPostImage)),
            (nameof(ForumController), nameof(PostControllerBase.GetPosts)),
            (nameof(ForumController), nameof(PostControllerBase.GetPost)),
            (nameof(ForumController), nameof(PostControllerBase.GetPostOptions)),
            (nameof(ForumController), nameof(PostControllerBase.GetPostImage))
        ];

        private static readonly (string Controller, string Action)[] _writes =
        [
            (nameof(BlogController), nameof(PostControllerBase.SavePost)),
            (nameof(BlogController), nameof(PostControllerBase.UpdatePost)),
            (nameof(BlogController), nameof(PostControllerBase.DeletePost)),
            (nameof(ForumController), nameof(PostControllerBase.SavePost)),
            (nameof(ForumController), nameof(PostControllerBase.UpdatePost)),
            (nameof(ForumController), nameof(PostControllerBase.DeletePost))
        ];

        private static readonly (string Controller, string Action)[] _interactions =
        [
            (nameof(BlogInteractionController), nameof(PostInteractionControllerBase.SavePostComment)),
            (nameof(BlogInteractionController), nameof(PostInteractionControllerBase.SavePostReaction)),
            (nameof(BlogInteractionController), nameof(PostInteractionControllerBase.UpdatePostComment)),
            (nameof(BlogInteractionController), nameof(PostInteractionControllerBase.DeletePostComment)),
            (nameof(BlogInteractionController), nameof(PostInteractionControllerBase.DeletePostReaction)),
            (nameof(ForumInteractionController), nameof(PostInteractionControllerBase.SavePostComment)),
            (nameof(ForumInteractionController), nameof(PostInteractionControllerBase.SavePostReaction)),
            (nameof(ForumInteractionController), nameof(PostInteractionControllerBase.UpdatePostComment)),
            (nameof(ForumInteractionController), nameof(PostInteractionControllerBase.DeletePostComment)),
            (nameof(ForumInteractionController), nameof(PostInteractionControllerBase.DeletePostReaction))
        ];

        private static readonly Dictionary<string, (Type Controller, Type Base, ParishFeature Feature)> _controllers = new()
        {
            [nameof(BlogController)] = (typeof(BlogController), typeof(PostControllerBase), ParishFeature.Blogs),
            [nameof(ForumController)] = (typeof(ForumController), typeof(PostControllerBase), ParishFeature.Forums),
            [nameof(BlogInteractionController)] = (typeof(BlogInteractionController), typeof(PostInteractionControllerBase), ParishFeature.Blogs),
            [nameof(ForumInteractionController)] = (typeof(ForumInteractionController), typeof(PostInteractionControllerBase), ParishFeature.Forums)
        };

        /// <summary>Gets every read action of the post controllers as controller name, its feature and action name.</summary>
        public static TheoryData<string, ParishFeature, string> Reads { get; } = Data(_reads);

        /// <summary>Gets every write action of the post controllers as controller name, its feature and action name.</summary>
        public static TheoryData<string, ParishFeature, string> Writes { get; } = Data(_writes);

        /// <summary>Gets every action of the interaction controllers as controller name, its feature and action name.</summary>
        public static TheoryData<string, ParishFeature, string> Interactions { get; } = Data(_interactions);

        /// <summary>Gets every action as controller name, its feature and action name.</summary>
        public static TheoryData<string, ParishFeature, string> All { get; } = Data([.. _reads, .. _writes, .. _interactions]);

        /// <summary>Gets each controller name with its menu feature.</summary>
        public static TheoryData<string, ParishFeature> Controllers { get; } = Features();

        /// <summary>Builds the theory rows of a list of actions.</summary>
        /// <param name="actions">The controller name and action pairs.</param>
        /// <returns>The rows: controller name, its feature and action name.</returns>
        private static TheoryData<string, ParishFeature, string> Data((string Controller, string Action)[] actions)
        {
            var data = new TheoryData<string, ParishFeature, string>();
            foreach (var (controller, action) in actions)
            {
                data.Add(controller, _controllers[controller].Feature, action);
            }

            return data;
        }

        /// <summary>Builds the controller names with their menu features.</summary>
        /// <returns>The rows: controller name and its feature.</returns>
        private static TheoryData<string, ParishFeature> Features()
        {
            var data = new TheoryData<string, ParishFeature>();
            foreach (var entry in _controllers)
            {
                data.Add(entry.Key, entry.Value.Feature);
            }

            return data;
        }

        /// <summary>The page other than the controller's: Forums for a blog controller, Blogs for a forum controller.</summary>
        /// <param name="feature">The controller's feature.</param>
        /// <returns>The other feature.</returns>
        private static ParishFeature Other(ParishFeature feature)
        {
            return feature == ParishFeature.Blogs ? ParishFeature.Forums : ParishFeature.Blogs;
        }

        /// <summary>Runs the real feature filter for one action with a user holding one right on one feature.</summary>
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

        /// <summary>Every read of the post controllers runs with Read Only on its feature, and that feature is the one checked.</summary>
        /// <param name="controller">The controller name.</param>
        /// <param name="feature">The feature of the controller.</param>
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

        /// <summary>Every write of the post controllers is refused with Read Only on its feature.</summary>
        /// <param name="controller">The controller name.</param>
        /// <param name="feature">The feature of the controller.</param>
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

        /// <summary>Every comment and reaction action (POST, PUT or DELETE) runs with Read Only on its feature because of ReadIsEnough.</summary>
        /// <param name="controller">The controller name.</param>
        /// <param name="feature">The feature of the controller.</param>
        /// <param name="action">The action name.</param>
        /// <returns>A task.</returns>
        [Theory]
        [MemberData(nameof(Interactions))]
        public async Task Interaction_ReadOnlyOnItsFeature_RunsBecauseReadIsEnough(string controller, ParishFeature feature, string action)
        {
            var (ran, refusal, checkedFeature) = await Run(controller, action, feature, (int)AccessRight.ReadOnly);

            Assert.True(ran);
            Assert.Null(refusal);
            Assert.Equal((int)feature, checkedFeature);
            Assert.Null(_controllers[controller].Controller.GetMethod(action)!.GetCustomAttribute<HttpGetAttribute>());
        }

        /// <summary>Every action runs with Read/Write on its feature, and that feature is the one checked.</summary>
        /// <param name="controller">The controller name.</param>
        /// <param name="feature">The feature of the controller.</param>
        /// <param name="action">The action name.</param>
        /// <returns>A task.</returns>
        [Theory]
        [MemberData(nameof(All))]
        public async Task Any_ReadWriteOnItsFeature_RunsAndChecksTheFeature(string controller, ParishFeature feature, string action)
        {
            var (ran, refusal, checkedFeature) = await Run(controller, action, feature, (int)AccessRight.ReadWrite);

            Assert.True(ran);
            Assert.Null(refusal);
            Assert.Equal((int)feature, checkedFeature);
        }

        /// <summary>Every action is refused when the user has a right on the other page only (Forums for the blogs, Blogs for the forums), Read Only included.</summary>
        /// <param name="controller">The controller name.</param>
        /// <param name="feature">The feature of the controller.</param>
        /// <param name="action">The action name.</param>
        /// <returns>A task.</returns>
        [Theory]
        [MemberData(nameof(All))]
        public async Task Any_RightOnTheOtherPageOnly_Gets403(string controller, ParishFeature feature, string action)
        {
            var (ran, refusal, checkedFeature) = await Run(controller, action, Other(feature), (int)AccessRight.ReadWrite);
            var (readOnlyRan, readOnlyRefusal, _) = await Run(controller, action, Other(feature), (int)AccessRight.ReadOnly);

            Assert.False(ran);
            Assert.Equal(StatusCodes.Status403Forbidden, refusal!.StatusCode);
            Assert.Equal(ErrorMessages.Forbidden, Assert.IsType<ResultArgs>(refusal.Value).StatusMessage);
            Assert.Equal((int)feature, checkedFeature);
            Assert.False(readOnlyRan);
            Assert.Equal(StatusCodes.Status403Forbidden, readOnlyRefusal!.StatusCode);
        }

        /// <summary>Every action, the comments and reactions included, is refused with Deny on its feature.</summary>
        /// <param name="controller">The controller name.</param>
        /// <param name="feature">The feature of the controller.</param>
        /// <param name="action">The action name.</param>
        /// <returns>A task.</returns>
        [Theory]
        [MemberData(nameof(All))]
        public async Task Any_DenyOnItsFeature_Gets403(string controller, ParishFeature feature, string action)
        {
            var (ran, refusal, _) = await Run(controller, action, feature, (int)AccessRight.Deny);

            Assert.False(ran);
            Assert.Equal(StatusCodes.Status403Forbidden, refusal!.StatusCode);
        }

        /// <summary>Every action is refused without a user.</summary>
        /// <param name="controller">The controller name.</param>
        /// <param name="feature">The feature of the controller.</param>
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

        /// <summary>Each controller carries its own feature (ReadIsEnough on the interaction controllers only) and the token requirement, every public action of
        /// its base is covered and none is anonymous.</summary>
        /// <param name="controllerName">The controller name.</param>
        /// <param name="feature">The feature of the controller.</param>
        [Theory]
        [MemberData(nameof(Controllers))]
        public void Controller_EveryPublicActionIsCoveredAndNoneIsAnonymous(string controllerName, ParishFeature feature)
        {
            var (controller, owner, _) = _controllers[controllerName];
            string[] actions = [.. owner.GetMethods(BindingFlags.Public | BindingFlags.Instance | BindingFlags.DeclaredOnly).Select(method => method.Name)];
            string[] covered = [.. _reads.Concat(_writes).Concat(_interactions).Where(item => item.Controller == controllerName).Select(item => item.Action)];
            var access = controller.GetCustomAttribute<FeatureAccessAttribute>()!;

            Assert.Equal(covered.Order(), actions.Order());
            Assert.Equal(feature, access.Feature);
            Assert.Equal(owner == typeof(PostInteractionControllerBase), access.ReadIsEnough);
            Assert.Null(controller.GetCustomAttribute<AllowAnonymousAttribute>());
            Assert.NotNull(controller.GetCustomAttribute<AuthorizeAttribute>());
            foreach (string action in actions)
            {
                Assert.Empty(controller.GetMethod(action)!.GetCustomAttributes<AllowAnonymousAttribute>(true));
                Assert.Empty(controller.GetMethod(action)!.GetCustomAttributes<FeatureAccessAttribute>(true));
            }
        }

        /// <summary>The reads are GETs and the writes and interactions are POST, PUT or DELETE, so the filter tells them apart; the twenty-four endpoints are covered.</summary>
        [Fact]
        public void Verbs_SeparateTheReadsFromTheWrites()
        {
            foreach (var (controllerName, action) in _reads)
            {
                Assert.NotNull(_controllers[controllerName].Controller.GetMethod(action)!.GetCustomAttribute<HttpGetAttribute>());
            }

            foreach (var (controllerName, action) in _writes.Concat(_interactions))
            {
                Assert.Null(_controllers[controllerName].Controller.GetMethod(action)!.GetCustomAttribute<HttpGetAttribute>());
            }

            Assert.Equal(24, _reads.Length + _writes.Length + _interactions.Length);
        }
    }
}
