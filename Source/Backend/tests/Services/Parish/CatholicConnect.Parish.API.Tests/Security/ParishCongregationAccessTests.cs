namespace CatholicConnect.Parish.API.Tests.Security
{
    /// <summary>
    /// End-to-end tests of the server-side rights of the Religious Congregations page (phase RC5, decision RC12): the real FeatureAccessFilter and AuthenticationService
    /// run against the attributes of the real ParishCongregationController actions. A role without the right gets 403, Read Only and Read/Write read, a request without
    /// a user gets 401, the feature checked is 113, and no action is anonymous.
    /// </summary>
    public class ParishCongregationAccessTests
    {
        /// <summary>Gets every action of the controller (all reads).</summary>
        public static TheoryData<string> Actions { get; } = new() { nameof(ParishCongregationController.GetCongregations), nameof(ParishCongregationController.GetReligiousServing), nameof(ParishCongregationController.GetCongregation) };

        private static async Task<(bool Ran, ObjectResult? Refusal)> Run(string action, IAuthenticationRepository repository, int userId = 7)
        {
            var method = typeof(ParishCongregationController).GetMethod(action)!;
            object[] metadata = [.. typeof(ParishCongregationController).GetCustomAttributes(true), .. method.GetCustomAttributes(true)];
            var http = new DefaultHttpContext();
            http.Request.Method = HttpMethods.Get;
            var context = new ActionExecutingContext(new ActionContext(http, new RouteData(), new ActionDescriptor { EndpointMetadata = metadata }), [], new Dictionary<string, object?>(), new object());
            var service = new AuthenticationService(repository, new FakeTokenGenerator(), new UserContextData { UserId = userId, ParishId = 12, RoleId = 7 }, Microsoft.Extensions.Logging.Abstractions.NullLogger<AuthenticationService>.Instance);
            bool ran = false;

            await new FeatureAccessFilter(service).OnActionExecutionAsync(context, () =>
            {
                ran = true;
                return Task.FromResult<ActionExecutedContext>(null!);
            });

            return (ran, context.Result as ObjectResult);
        }

        [Theory]
        [MemberData(nameof(Actions))]
        public async Task Action_RoleWithoutTheRight_Gets403AndTheActionDoesNotRun(string action)
        {
            var (ran, refusal) = await Run(action, new FakeAccessRepository((int)AccessRight.Deny));

            Assert.False(ran);
            Assert.Equal(StatusCodes.Status403Forbidden, refusal!.StatusCode);
        }

        [Theory]
        [MemberData(nameof(Actions))]
        public async Task Action_ReadOnlyOrReadWriteRole_Runs(string action)
        {
            var (readOnlyRan, readOnlyRefusal) = await Run(action, new FakeAccessRepository((int)AccessRight.ReadOnly));
            var (readWriteRan, readWriteRefusal) = await Run(action, new FakeAccessRepository((int)AccessRight.ReadWrite));

            Assert.True(readOnlyRan);
            Assert.Null(readOnlyRefusal);
            Assert.True(readWriteRan);
            Assert.Null(readWriteRefusal);
        }

        [Theory]
        [MemberData(nameof(Actions))]
        public async Task Action_ChecksTheFeature113(string action)
        {
            var repository = new FakeFeatureAccessRepository((int)ParishFeature.ReligiousCongregations, (int)AccessRight.ReadOnly);

            var (ran, _) = await Run(action, repository);

            Assert.True(ran);
            Assert.Equal(113, repository.CheckedFeatureId);
        }

        [Theory]
        [MemberData(nameof(Actions))]
        public async Task Action_NoUser_Gets401AndTheActionDoesNotRun(string action)
        {
            var (ran, refusal) = await Run(action, new FakeAccessRepository((int)AccessRight.ReadWrite), userId: 0);

            Assert.False(ran);
            Assert.Equal(StatusCodes.Status401Unauthorized, refusal!.StatusCode);
        }

        [Fact]
        public void Controller_NoActionIsAnonymous()
        {
            Assert.Null(typeof(ParishCongregationController).GetCustomAttribute<AllowAnonymousAttribute>());
            Assert.NotNull(typeof(ParishCongregationController).GetCustomAttribute<AuthorizeAttribute>());
            foreach (var method in typeof(ParishCongregationController).GetMethods(BindingFlags.Public | BindingFlags.Instance | BindingFlags.DeclaredOnly))
            {
                Assert.Empty(ActionResults.AttributesOf<AllowAnonymousAttribute>(typeof(ParishCongregationController), method.Name));
            }
        }
    }
}
