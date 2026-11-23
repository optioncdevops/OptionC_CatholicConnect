namespace CatholicConnect.Event.API.Tests.Security
{
    /// <summary>
    /// End-to-end tests of the server-side rights of the pages of phase 4 (tickets, discounts, registration settings and form, marketing and invitations): the real FeatureAccessFilter and
    /// AuthenticationService run against the attributes of the real actions of the four controllers. A role without the right gets 403, Read Only can read but not write, Read/Write can do everything, a request
    /// without a user gets 401, and every controller demands a token.
    /// </summary>
    public class TicketingAccessTests
    {
        private static readonly Type[] _controllers = [typeof(TicketController), typeof(DiscountController), typeof(RegistrationController), typeof(InvitationController)];

        /// <summary>Gets every read action of the phase 4 controllers.</summary>
        public static TheoryData<Type, string> ReadActions { get; } = Actions<HttpGetAttribute>();

        /// <summary>Gets every write action of the phase 4 controllers.</summary>
        public static TheoryData<Type, string> WriteActions { get; } = Actions<HttpPostAttribute>(Actions<HttpPutAttribute>(Actions<HttpDeleteAttribute>()));

        private static TheoryData<Type, string> Actions<T>(TheoryData<Type, string>? into = null)
            where T : Attribute
        {
            var data = into ?? [];
            foreach (var controller in _controllers)
            {
                foreach (var method in controller.GetMethods(BindingFlags.Public | BindingFlags.Instance | BindingFlags.DeclaredOnly).Where(method => method.GetCustomAttribute<T>() is not null))
                {
                    data.Add(controller, method.Name);
                }
            }

            return data;
        }

        private static async Task<(bool Ran, ObjectResult? Refusal, List<int> Asked)> Run(Type controller, string action, Dictionary<int, int> rights, int userId = 7)
        {
            var method = controller.GetMethod(action)!;
            object[] metadata = [.. controller.GetCustomAttributes(true), .. method.GetCustomAttributes(true)];
            var http = new DefaultHttpContext();
            http.Request.Method = method.GetCustomAttribute<HttpGetAttribute>() is not null ? HttpMethods.Get : method.GetCustomAttribute<HttpPutAttribute>() is not null ? HttpMethods.Put : method.GetCustomAttribute<HttpDeleteAttribute>() is not null ? HttpMethods.Delete : HttpMethods.Post;
            var context = new ActionExecutingContext(new ActionContext(http, new RouteData(), new ActionDescriptor { EndpointMetadata = metadata }), [], new Dictionary<string, object?>(), new object());
            var repository = new FakeAccessRepository();
            foreach (var right in rights)
            {
                repository.Rights[right.Key] = right.Value;
            }

            var service = new AuthenticationService(repository, new FakeTokenGenerator(), new FakeCfrLaunchClient(), new FakeCfrLaunchRouter(), new UserContextData { UserId = userId, ParishId = 12, RoleId = 7 }, Microsoft.Extensions.Logging.Abstractions.NullLogger<AuthenticationService>.Instance);
            bool ran = false;

            await new FeatureAccessFilter(service).OnActionExecutionAsync(context, () =>
            {
                ran = true;
                return Task.FromResult<ActionExecutedContext>(null!);
            });

            return (ran, context.Result as ObjectResult, repository.Asked);
        }

        [Fact]
        public void Controllers_EveryOneRequiresATokenAndNamesItsFeature()
        {
            foreach (var controller in _controllers)
            {
                Assert.NotNull(controller.GetCustomAttribute<AuthorizeAttribute>());
                Assert.Null(controller.GetCustomAttribute<AllowAnonymousAttribute>());
                Assert.NotNull(controller.GetCustomAttribute<FeatureAccessAttribute>());
                Assert.DoesNotContain(controller.GetMethods(BindingFlags.Public | BindingFlags.Instance | BindingFlags.DeclaredOnly), method => method.GetCustomAttribute<AllowAnonymousAttribute>() is not null);
            }
        }

        [Theory]
        [MemberData(nameof(ReadActions))]
        [MemberData(nameof(WriteActions))]
        public async Task Action_RoleWithoutTheRight_Gets403AndTheActionDoesNotRun(Type controller, string action)
        {
            ArgumentNullException.ThrowIfNull(controller);
            var (ran, refusal, _) = await Run(controller, action, []);

            Assert.False(ran);
            Assert.Equal(StatusCodes.Status403Forbidden, refusal!.StatusCode);
            Assert.Equal(ErrorMessages.Forbidden, Assert.IsType<ResultArgs>(refusal.Value).StatusMessage);
        }

        [Theory]
        [MemberData(nameof(ReadActions))]
        [MemberData(nameof(WriteActions))]
        public async Task Action_DenyRight_Gets403(Type controller, string action)
        {
            ArgumentNullException.ThrowIfNull(controller);
            int feature = (int)controller.GetCustomAttribute<FeatureAccessAttribute>()!.Feature;

            var (ran, refusal, _) = await Run(controller, action, new Dictionary<int, int> { [feature] = (int)AccessRight.Deny });

            Assert.False(ran);
            Assert.Equal(StatusCodes.Status403Forbidden, refusal!.StatusCode);
        }

        [Theory]
        [MemberData(nameof(ReadActions))]
        public async Task ReadAction_ReadOnlyRole_RunsAndChecksItsOwnFeature(Type controller, string action)
        {
            ArgumentNullException.ThrowIfNull(controller);
            int feature = (int)controller.GetCustomAttribute<FeatureAccessAttribute>()!.Feature;

            var (ran, refusal, asked) = await Run(controller, action, new Dictionary<int, int> { [feature] = (int)AccessRight.ReadOnly });

            Assert.True(ran);
            Assert.Null(refusal);
            Assert.Equal([feature], asked);
        }

        [Theory]
        [MemberData(nameof(WriteActions))]
        public async Task WriteAction_ReadOnlyRole_Gets403AndTheActionDoesNotRun(Type controller, string action)
        {
            ArgumentNullException.ThrowIfNull(controller);
            int feature = (int)controller.GetCustomAttribute<FeatureAccessAttribute>()!.Feature;

            var (ran, refusal, _) = await Run(controller, action, new Dictionary<int, int> { [feature] = (int)AccessRight.ReadOnly });

            Assert.False(ran);
            Assert.Equal(StatusCodes.Status403Forbidden, refusal!.StatusCode);
        }

        [Theory]
        [MemberData(nameof(ReadActions))]
        [MemberData(nameof(WriteActions))]
        public async Task Action_ReadWriteRole_Runs(Type controller, string action)
        {
            ArgumentNullException.ThrowIfNull(controller);
            int feature = (int)controller.GetCustomAttribute<FeatureAccessAttribute>()!.Feature;

            var (ran, refusal, _) = await Run(controller, action, new Dictionary<int, int> { [feature] = (int)AccessRight.ReadWrite });

            Assert.True(ran);
            Assert.Null(refusal);
        }

        [Theory]
        [MemberData(nameof(ReadActions))]
        [MemberData(nameof(WriteActions))]
        public async Task Action_NoUser_Gets401AndTheActionDoesNotRun(Type controller, string action)
        {
            ArgumentNullException.ThrowIfNull(controller);
            var (ran, refusal, _) = await Run(controller, action, [], userId: 0);

            Assert.False(ran);
            Assert.Equal(StatusCodes.Status401Unauthorized, refusal!.StatusCode);
        }

        [Fact]
        public void Features_AreTheOnesOfTheirPages()
        {
            Assert.Equal(EventFeature.Tickets, typeof(TicketController).GetCustomAttribute<FeatureAccessAttribute>()!.Feature);
            Assert.Equal(EventFeature.Discounts, typeof(DiscountController).GetCustomAttribute<FeatureAccessAttribute>()!.Feature);
            Assert.Equal(EventFeature.RegistrationForm, typeof(RegistrationController).GetCustomAttribute<FeatureAccessAttribute>()!.Feature);
            Assert.Equal(EventFeature.Events, typeof(InvitationController).GetCustomAttribute<FeatureAccessAttribute>()!.Feature);
        }
    }
}
