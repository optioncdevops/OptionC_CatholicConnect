namespace CatholicConnect.Parish.API.Tests.Security
{
    /// <summary>
    /// Access tests of <see cref="DocumentCenterController"/> through the real FeatureAccessFilter: every action runs with Read Only on the Documents Center
    /// feature (321, the default right of every role, decision D2): the reads, and the save and unsave of the user's own saved list (POST and DELETE marked
    /// ReadIsEnough, phase DC2); Deny, a right on another feature only (Document Library 320 included) and no user are refused.
    /// </summary>
    public class DocumentCenterAccessTests
    {
        /// <summary>The read actions.</summary>
        private static readonly string[] _reads =
        [
            nameof(DocumentCenterController.GetDocumentCenterSummary), nameof(DocumentCenterController.GetCenterDocuments),
            nameof(DocumentCenterController.PreviewDocument), nameof(DocumentCenterController.DownloadDocument), nameof(DocumentCenterController.GetMyDownloads),
            nameof(DocumentCenterController.GetCenterForm), nameof(DocumentCenterController.GetMyFormSubmissions)
        ];

        /// <summary>The actions that change only the user's own saved list or submit the user's own answers (phase DC3).</summary>
        private static readonly string[] _ownList = [nameof(DocumentCenterController.SaveCenterDocument), nameof(DocumentCenterController.UnsaveCenterDocument), nameof(DocumentCenterController.SubmitCenterForm)];

        /// <summary>Every action.</summary>
        private static readonly string[] _actions = [.. _reads, .. _ownList];

        /// <summary>Gets every action.</summary>
        public static TheoryData<string> All { get; } = [.. _actions];

        /// <summary>Gets features whose right must not open the Documents Center.</summary>
        public static TheoryData<ParishFeature> OtherFeatures { get; } = [ParishFeature.DocumentLibrary, ParishFeature.CommunityDirectory];

        /// <summary>Runs the filter for one action with the given right.</summary>
        /// <param name="action">The action name.</param>
        /// <param name="feature">The feature the user holds the right on.</param>
        /// <param name="accessRight">The right.</param>
        /// <param name="userId">The signed-in user (0 for none).</param>
        /// <returns>Whether the action ran, the refusal and the feature checked.</returns>
        private static async Task<(bool Ran, ObjectResult? Refusal, int? Checked)> Run(string action, ParishFeature feature, int accessRight, int userId = 7)
        {
            var controller = typeof(DocumentCenterController);
            var method = controller.GetMethod(action)!;
            object[] metadata = [.. controller.GetCustomAttributes(true), .. method.GetCustomAttributes(true)];
            var http = new DefaultHttpContext();
            http.Request.Method = method.GetCustomAttribute<HttpPostAttribute>() is not null ? HttpMethods.Post : method.GetCustomAttribute<HttpDeleteAttribute>() is not null ? HttpMethods.Delete : HttpMethods.Get;
            var context = new ActionExecutingContext(new ActionContext(http, new RouteData(), new ActionDescriptor { EndpointMetadata = metadata }), [], new Dictionary<string, object?>(), new object());
            var repository = new FakeFeatureAccessRepository((int)feature, accessRight);
            var service = new AuthenticationService(repository, new FakeTokenGenerator(), new UserContextData { UserId = userId, ParishId = 12, RoleId = 10 }, Microsoft.Extensions.Logging.Abstractions.NullLogger<AuthenticationService>.Instance);
            bool ran = false;

            await new FeatureAccessFilter(service).OnActionExecutionAsync(context, () =>
            {
                ran = true;
                return Task.FromResult<ActionExecutedContext>(null!);
            });

            return (ran, context.Result as ObjectResult, repository.CheckedFeatureId);
        }

        /// <summary>Every action runs with Read Only and checks the Documents Center feature.</summary>
        /// <param name="action">The action name.</param>
        /// <returns>A task.</returns>
        [Theory]
        [MemberData(nameof(All))]
        public async Task Any_ReadOnly_RunsAndChecksDocumentsCenter(string action)
        {
            var (ran, refusal, checkedFeature) = await Run(action, ParishFeature.DocumentsCenter, (int)AccessRight.ReadOnly);

            Assert.True(ran);
            Assert.Null(refusal);
            Assert.Equal((int)ParishFeature.DocumentsCenter, checkedFeature);
        }

        /// <summary>A right on another feature only is refused with 403.</summary>
        /// <param name="other">The other feature.</param>
        /// <returns>A task.</returns>
        [Theory]
        [MemberData(nameof(OtherFeatures))]
        public async Task Any_RightOnAnotherFeatureOnly_Gets403(ParishFeature other)
        {
            foreach (string action in _actions)
            {
                var (ran, refusal, checkedFeature) = await Run(action, other, (int)AccessRight.ReadWrite);

                Assert.False(ran);
                Assert.Equal(StatusCodes.Status403Forbidden, refusal!.StatusCode);
                Assert.Equal((int)ParishFeature.DocumentsCenter, checkedFeature);
            }
        }

        /// <summary>Deny is refused with 403.</summary>
        /// <param name="action">The action name.</param>
        /// <returns>A task.</returns>
        [Theory]
        [MemberData(nameof(All))]
        public async Task Any_Deny_Gets403(string action)
        {
            var (ran, refusal, _) = await Run(action, ParishFeature.DocumentsCenter, (int)AccessRight.Deny);

            Assert.False(ran);
            Assert.Equal(StatusCodes.Status403Forbidden, refusal!.StatusCode);
        }

        /// <summary>No signed-in user is refused with 401.</summary>
        /// <param name="action">The action name.</param>
        /// <returns>A task.</returns>
        [Theory]
        [MemberData(nameof(All))]
        public async Task Any_NoUser_Gets401(string action)
        {
            var (ran, refusal, _) = await Run(action, ParishFeature.DocumentsCenter, (int)AccessRight.ReadOnly, userId: 0);

            Assert.False(ran);
            Assert.Equal(StatusCodes.Status401Unauthorized, refusal!.StatusCode);
        }

        /// <summary>Every public action is covered; the reads are GETs, the save is a POST and the unsave a DELETE, both on feature 321 with ReadIsEnough.</summary>
        [Fact]
        public void Controller_EveryPublicActionIsCovered()
        {
            string[] actions = [.. typeof(DocumentCenterController).GetMethods(BindingFlags.Public | BindingFlags.Instance | BindingFlags.DeclaredOnly).Select(method => method.Name)];

            Assert.Equal(_actions.Order(), actions.Order());
            Assert.All(_reads, action => Assert.NotNull(typeof(DocumentCenterController).GetMethod(action)!.GetCustomAttribute<HttpGetAttribute>()));
            Assert.NotNull(typeof(DocumentCenterController).GetMethod(nameof(DocumentCenterController.SaveCenterDocument))!.GetCustomAttribute<HttpPostAttribute>());
            Assert.NotNull(typeof(DocumentCenterController).GetMethod(nameof(DocumentCenterController.UnsaveCenterDocument))!.GetCustomAttribute<HttpDeleteAttribute>());
            Assert.NotNull(typeof(DocumentCenterController).GetMethod(nameof(DocumentCenterController.SubmitCenterForm))!.GetCustomAttribute<HttpPostAttribute>());
            Assert.All(_ownList, action =>
            {
                var access = typeof(DocumentCenterController).GetMethod(action)!.GetCustomAttribute<FeatureAccessAttribute>()!;
                Assert.Equal(ParishFeature.DocumentsCenter, access.Feature);
                Assert.True(access.ReadIsEnough);
                Assert.False(access.WriteRequired);
            });
        }
    }
}
