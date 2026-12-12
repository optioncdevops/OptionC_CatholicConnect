namespace CatholicConnect.AIAssistant.API.Tests.Security
{
    /// <summary>
    /// Tests for <see cref="StaffAccessFilter"/>: the refusal cases (anonymous, a portal token whose user id could equal a staff id, no right, read only on a write) and
    /// the allowed cases, and for the registration that makes the staff pages need the filter's check before model binding.
    /// </summary>
    public class StaffAccessFilterTests
    {
        private const string StaffAudience = "CatholicConnect.Clients.ParishAcutis";
        private const string PortalAudience = "CatholicConnect.Clients";

        private readonly FakeStaffAccessService _service = new();

        private StaffAccessFilter Filter(int userId = 7)
        {
            return new StaffAccessFilter(_service, new UserContextData { UserId = userId }, NullLogger<StaffAccessFilter>.Instance);
        }

        private static AuthorizationFilterContext Context(string method, string? audience, bool withAttribute = true)
        {
            var http = new DefaultHttpContext();
            http.Request.Method = method;
            if (audience is not null)
            {
                http.User = new ClaimsPrincipal(new ClaimsIdentity([new Claim("aud", audience), new Claim("UserId", "7")], "test"));
            }

            List<object> metadata = withAttribute ? [new StaffAccessAttribute(AIAssistantFeature.Customers)] : [];
            var action = new ActionContext(http, new RouteData(), new ActionDescriptor { EndpointMetadata = metadata });
            return new AuthorizationFilterContext(action, []);
        }

        /// <summary>
        /// An action without the attribute is not checked: the filter only acts on the staff pages.
        /// </summary>
        /// <returns>A task that completes when the check is done.</returns>
        [Fact]
        public async Task OnAuthorizationAsync_NoAttribute_LetsTheCallThroughWithoutACheck()
        {
            var context = Context("GET", PortalAudience, withAttribute: false);

            await Filter().OnAuthorizationAsync(context);

            Assert.Equal(0, _service.Calls);
            Assert.Null(context.Result);
        }

        /// <summary>
        /// A token of the Diocese or Parish portal is refused with 403 and the staff-only message, and the right is never looked up for its user id.
        /// </summary>
        /// <returns>A task that completes when the check is done.</returns>
        [Fact]
        public async Task OnAuthorizationAsync_PortalToken_ReturnsForbiddenWithoutLookingUpTheRight()
        {
            var context = Context("GET", PortalAudience);

            await Filter().OnAuthorizationAsync(context);

            var refusal = Assert.IsType<ObjectResult>(context.Result);
            Assert.Equal(StatusCodes.Status403Forbidden, refusal.StatusCode);
            Assert.Equal(AIAssistantMessages.StaffOnly, ((ResultArgs)refusal.Value!).StatusMessage);
            Assert.Equal(0, _service.Calls);
        }

        /// <summary>
        /// A request with no token at all is refused with 403 as well (the authorization middleware answers 401 first in the real pipeline).
        /// </summary>
        /// <returns>A task that completes when the check is done.</returns>
        [Fact]
        public async Task OnAuthorizationAsync_NoToken_ReturnsForbidden()
        {
            var context = Context("GET", null);

            await Filter(0).OnAuthorizationAsync(context);

            Assert.Equal(StatusCodes.Status403Forbidden, Assert.IsType<ObjectResult>(context.Result).StatusCode);
            Assert.Equal(0, _service.Calls);
        }

        /// <summary>
        /// A staff token with the right is let through; a read asks for a read right and a change asks for a write right.
        /// </summary>
        /// <param name="method">The HTTP method.</param>
        /// <param name="expectedWrite">Whether the check should ask for a write right.</param>
        /// <returns>A task that completes when the check is done.</returns>
        [Theory]
        [InlineData("GET", false)]
        [InlineData("HEAD", false)]
        [InlineData("POST", true)]
        [InlineData("PUT", true)]
        [InlineData("DELETE", true)]
        public async Task OnAuthorizationAsync_StaffTokenWithRight_LetsTheCallThrough(string method, bool expectedWrite)
        {
            var context = Context(method, StaffAudience);

            await Filter().OnAuthorizationAsync(context);

            Assert.Null(context.Result);
            Assert.Equal(AIAssistantFeature.Customers, _service.LastFeature);
            Assert.Equal(expectedWrite, _service.LastRequiresWrite);
        }

        /// <summary>
        /// A staff token without the right is refused with the status of the service answer.
        /// </summary>
        /// <returns>A task that completes when the check is done.</returns>
        [Fact]
        public async Task OnAuthorizationAsync_StaffTokenWithoutRight_ReturnsTheRefusal()
        {
            _service.Answer = new ResultArgs { StatusCode = ErrorCodes.Forbidden, StatusMessage = ErrorMessages.Forbidden };
            var context = Context("POST", StaffAudience);

            await Filter().OnAuthorizationAsync(context);

            var refusal = Assert.IsType<ObjectResult>(context.Result);
            Assert.Equal(StatusCodes.Status403Forbidden, refusal.StatusCode);
        }

        /// <summary>
        /// The filter is an authorization filter registered first, so the right is checked before model binding, the automatic 400 and the validation filter.
        /// </summary>
        [Fact]
        public void AddStaffAccessFilter_RegistersAnAuthorizationFilterThatRunsFirst()
        {
            var services = new ServiceCollection();
            services.AddStaffAccessFilter();
            using var provider = services.BuildServiceProvider();

            var options = provider.GetRequiredService<IOptions<MvcOptions>>().Value;

            Assert.Contains(options.Filters, filter => filter is ServiceFilterAttribute { ServiceType: var type, Order: StaffAccessFilter.FilterOrder } && type == typeof(StaffAccessFilter));
            Assert.True(StaffAccessFilter.FilterOrder < 0);
            Assert.True(typeof(IAsyncAuthorizationFilter).IsAssignableFrom(typeof(StaffAccessFilter)));
        }

        /// <summary>
        /// Every controller that serves a staff page of this API requires a token and a staff right (a new controller without them fails this test).
        /// </summary>
        [Fact]
        public void Controllers_EveryManagementControllerRequiresATokenAndAStaffRight()
        {
            var controllers = typeof(AICustomerController).Assembly.GetTypes().Where(type => typeof(ControllerBase).IsAssignableFrom(type) && !type.IsAbstract && type != typeof(AIAssistantController) && type != typeof(AIChatController)).ToList();

            Assert.Contains(typeof(AICustomerKeyController), controllers);
            foreach (var controller in controllers)
            {
                Assert.True(controller.GetCustomAttribute<AuthorizeAttribute>() is not null, controller.Name);
                Assert.True(controller.GetCustomAttribute<StaffAccessAttribute>() is not null, controller.Name);
            }
        }

        /// <summary>
        /// The only controllers without a staff right are the two portal ones (AIAssistantController and AIChatController): it needs a token and nothing else, because its users are Diocese and Parish portal users.
        /// The keys controller has its own right (AI Keys), not the AI Customers right.
        /// </summary>
        [Fact]
        public void Controllers_OnlyThePortalControllerIsWithoutAStaffRightAndKeysHaveTheirOwn()
        {
            Assert.NotNull(typeof(AIAssistantController).GetCustomAttribute<AuthorizeAttribute>());
            Assert.Null(typeof(AIAssistantController).GetCustomAttribute<StaffAccessAttribute>());
            Assert.NotNull(typeof(AIChatController).GetCustomAttribute<AuthorizeAttribute>());
            Assert.Null(typeof(AIChatController).GetCustomAttribute<StaffAccessAttribute>());
            Assert.Equal(AIAssistantFeature.Keys, typeof(AICustomerKeyController).GetCustomAttribute<StaffAccessAttribute>()!.Feature);
            Assert.Equal(AIAssistantFeature.Customers, typeof(AICustomerController).GetCustomAttribute<StaffAccessAttribute>()!.Feature);
        }

        /// <summary>
        /// A token of the Diocese or Parish portal is refused by the keys controller's metadata (403, staff only) and a staff token is checked against the Keys feature.
        /// </summary>
        /// <returns>A task that completes when the check is done.</returns>
        [Fact]
        public async Task OnAuthorizationAsync_KeysController_RefusesAPortalTokenAndChecksTheKeysFeatureForStaff()
        {
            var attribute = typeof(AICustomerKeyController).GetCustomAttribute<StaffAccessAttribute>()!;
            var portal = new DefaultHttpContext { User = new ClaimsPrincipal(new ClaimsIdentity([new Claim("aud", PortalAudience)], "test")) };
            portal.Request.Method = "POST";
            var portalContext = new AuthorizationFilterContext(new ActionContext(portal, new RouteData(), new ActionDescriptor { EndpointMetadata = [attribute] }), []);
            var staff = new DefaultHttpContext { User = new ClaimsPrincipal(new ClaimsIdentity([new Claim("aud", StaffAudience)], "test")) };
            staff.Request.Method = "POST";
            var staffContext = new AuthorizationFilterContext(new ActionContext(staff, new RouteData(), new ActionDescriptor { EndpointMetadata = [attribute] }), []);

            await Filter().OnAuthorizationAsync(portalContext);
            await Filter().OnAuthorizationAsync(staffContext);

            Assert.Equal(StatusCodes.Status403Forbidden, Assert.IsType<ObjectResult>(portalContext.Result).StatusCode);
            Assert.Null(staffContext.Result);
            Assert.Equal(AIAssistantFeature.Keys, _service.LastFeature);
            Assert.True(_service.LastRequiresWrite);
            Assert.Equal(1, _service.Calls);
        }
    }
}
