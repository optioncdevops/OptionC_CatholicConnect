namespace CatholicConnect.Diocese.API.Tests.Controllers.Congregation
{
    /// <summary>
    /// Tests for <see cref="MenCongregationApprovalController"/> and <see cref="WomenCongregationApprovalController"/> over <see cref="CongregationApprovalControllerBase"/>
    /// (phase RC8): each class is protected by the token and its own menu feature, the actions carry their verbs and no action-level feature, the decisions read a JSON
    /// body, and each action calls its shared service method once with the controller's type and maps the status.
    /// </summary>
    public class CongregationApprovalControllerTests
    {
        private readonly FakeCongregationApprovalService _service = new();

        /// <summary>Gets the two controllers with their type.</summary>
        public static TheoryData<string, CongregationType> Controllers { get; } = new() { { nameof(MenCongregationApprovalController), CongregationType.Men }, { nameof(WomenCongregationApprovalController), CongregationType.Women } };

        private CongregationApprovalControllerBase Controller(string name)
        {
            CongregationApprovalControllerBase controller = name == nameof(MenCongregationApprovalController) ? new MenCongregationApprovalController(_service) : new WomenCongregationApprovalController(_service);
            controller.ControllerContext = new ControllerContext { HttpContext = new DefaultHttpContext() };
            return controller;
        }

        /// <summary>Both classes need a token and carry their own feature; the base carries none.</summary>
        [Fact]
        public void Classes_RequireATokenAndTheirOwnFeature()
        {
            Assert.NotNull(typeof(MenCongregationApprovalController).GetCustomAttribute<AuthorizeAttribute>());
            Assert.NotNull(typeof(WomenCongregationApprovalController).GetCustomAttribute<AuthorizeAttribute>());
            Assert.Equal(DioceseFeature.ReligiousMenCongregations, typeof(MenCongregationApprovalController).GetCustomAttribute<FeatureAccessAttribute>()!.Feature);
            Assert.Equal(DioceseFeature.ReligiousWomenCongregations, typeof(WomenCongregationApprovalController).GetCustomAttribute<FeatureAccessAttribute>()!.Feature);
            Assert.Null(typeof(CongregationApprovalControllerBase).GetCustomAttribute<FeatureAccessAttribute>());
        }

        /// <summary>The reads are GET, the decisions PUT with a JSON body, and no action carries a feature of its own.</summary>
        [Fact]
        public void Actions_CarryTheirVerbsBodiesAndNoActionLevelFeature()
        {
            var type = typeof(CongregationApprovalControllerBase);
            Assert.Single(ActionResults.AttributesOf<HttpGetAttribute>(type, nameof(CongregationApprovalControllerBase.GetApprovals)));
            Assert.Single(ActionResults.AttributesOf<HttpGetAttribute>(type, nameof(CongregationApprovalControllerBase.GetApproval)));
            Assert.Single(ActionResults.AttributesOf<HttpGetAttribute>(type, nameof(CongregationApprovalControllerBase.GetPendingCounts)));
            Assert.Single(ActionResults.AttributesOf<HttpGetAttribute>(type, nameof(CongregationApprovalControllerBase.GetPortalManaged)));
            Assert.Single(ActionResults.AttributesOf<HttpPutAttribute>(type, nameof(CongregationApprovalControllerBase.ApproveItem)));
            Assert.Single(ActionResults.AttributesOf<HttpPutAttribute>(type, nameof(CongregationApprovalControllerBase.DeclineItem)));
            foreach (string action in new[] { nameof(CongregationApprovalControllerBase.ApproveItem), nameof(CongregationApprovalControllerBase.DeclineItem) })
            {
                Assert.NotNull(type.GetMethod(action)!.GetParameters().Single().GetCustomAttribute<FromBodyAttribute>());
            }

            foreach (var method in type.GetMethods(BindingFlags.Public | BindingFlags.Instance | BindingFlags.DeclaredOnly))
            {
                Assert.Null(method.GetCustomAttribute<FeatureAccessAttribute>());
            }
        }

        /// <summary>GetApprovals passes the type and the query.</summary>
        /// <param name="name">The controller.</param>
        /// <param name="type">Its type.</param>
        /// <returns>A task.</returns>
        [Theory]
        [MemberData(nameof(Controllers))]
        public async Task GetApprovals_PassesTheTypeAndQuery(string name, CongregationType type)
        {
            var query = new CongregationApprovalQueryDTO { ApprovalStatus = 1 };

            var result = await Controller(name).GetApprovals(query);

            Assert.Equal(StatusCodes.Status200OK, ActionResults.StatusOf(result));
            Assert.Equal([nameof(ICongregationApprovalService.GetListAsync)], _service.Calls);
            Assert.Equal(type, _service.LastKind);
            Assert.Same(query, _service.LastArgument);
        }

        /// <summary>GetApproval passes the type and the item; a 404 of the service is kept.</summary>
        /// <param name="name">The controller.</param>
        /// <param name="type">Its type.</param>
        /// <returns>A task.</returns>
        [Theory]
        [MemberData(nameof(Controllers))]
        public async Task GetApproval_PassesTheTypeAndItemAndKeepsTheStatus(string name, CongregationType type)
        {
            var item = new CongregationApprovalItemDTO { ItemKind = 1, Id = 5 };
            _service.Answer = new ResultArgs { StatusCode = ErrorCodes.NotFound, StatusMessage = ErrorMessages.NoRecordFound };

            var result = await Controller(name).GetApproval(item);

            Assert.Equal(StatusCodes.Status404NotFound, ActionResults.StatusOf(result));
            Assert.Equal([nameof(ICongregationApprovalService.GetAsync)], _service.Calls);
            Assert.Equal(type, _service.LastKind);
            Assert.Same(item, _service.LastArgument);
        }

        /// <summary>GetPendingCounts and GetPortalManaged pass the type (and the presence).</summary>
        /// <param name="name">The controller.</param>
        /// <param name="type">Its type.</param>
        /// <returns>A task.</returns>
        [Theory]
        [MemberData(nameof(Controllers))]
        public async Task Counts_AndSwitch_PassTheType(string name, CongregationType type)
        {
            var controller = Controller(name);

            var counts = await controller.GetPendingCounts();
            var portal = await controller.GetPortalManaged(new CongregationPortalManagedQueryDTO { PresenceId = 9 });

            Assert.Equal(StatusCodes.Status200OK, ActionResults.StatusOf(counts));
            Assert.Equal(StatusCodes.Status200OK, ActionResults.StatusOf(portal));
            Assert.Equal([nameof(ICongregationApprovalService.GetPendingCountsAsync), nameof(ICongregationApprovalService.GetPortalManagedAsync)], _service.Calls);
            Assert.Equal(type, _service.LastKind);
            Assert.Equal(9, _service.LastArgument);
        }

        /// <summary>ApproveItem and DeclineItem call their service method with the type; a 409 of the service is kept.</summary>
        /// <param name="name">The controller.</param>
        /// <param name="type">Its type.</param>
        /// <returns>A task.</returns>
        [Theory]
        [MemberData(nameof(Controllers))]
        public async Task Decisions_CallTheirServiceMethodAndKeepTheStatus(string name, CongregationType type)
        {
            var approve = new CongregationApprovalDecisionDTO { ItemKind = 1, Id = 5 };
            var decline = new CongregationApprovalDeclineDTO { ItemKind = 2, Id = 6, ApprovalNote = "No." };
            _service.Answer = new ResultArgs { StatusCode = ErrorCodes.Conflict, StatusMessage = DPCommonMessages.ApprovalNotPending };
            var controller = Controller(name);

            var approved = await controller.ApproveItem(approve);
            Assert.Same(approve, _service.LastArgument);
            var declined = await controller.DeclineItem(decline);

            Assert.Equal(StatusCodes.Status409Conflict, ActionResults.StatusOf(approved));
            Assert.Equal(StatusCodes.Status409Conflict, ActionResults.StatusOf(declined));
            Assert.Equal([nameof(ICongregationApprovalService.ApproveAsync), nameof(ICongregationApprovalService.DeclineAsync)], _service.Calls);
            Assert.Equal(type, _service.LastKind);
            Assert.Same(decline, _service.LastArgument);
        }
    }
}
