namespace CatholicConnect.Donor.API.Tests.Security
{
    /// <summary>
    /// Security tests of the phase 1 directory controllers (Lookup, Organization, Donor, Profile, Group, Membership, Subscription, DonorImport): every one
    /// needs a token and names its roles, none is anonymous, and <see cref="DonorRoleAccessFilter"/> with the real AuthenticationService, given
    /// each controller's own attribute, refuses an anonymous call with 401 and a wrong role with 403 before the action runs. (Another
    /// organisation's donor is refused by the procedure and answers 404: DonorServiceTests and the end-to-end script; a group the caller does
    /// not administer answers 403 from the procedure's outcome: GroupServiceTests and the end-to-end script.)
    /// </summary>
    public class DirectorySecurityTests
    {
        private static readonly Type[] _controllers = [typeof(LookupController), typeof(OrganizationController), typeof(DonorController), typeof(ProfileController), typeof(GroupController), typeof(MembershipController), typeof(SubscriptionController), typeof(DonorImportController)];

        private static async Task<(bool Ran, ObjectResult? Refusal)> Run(Type controller, UserContextData user)
        {
            var service = new AuthenticationService(new FakeAccessRepository(true), new FakeTokenGenerator(), new FakeCfrLaunchClient(), new FakeCfrLaunchRouter(), user, NullLogger<AuthenticationService>.Instance);
            var http = new DefaultHttpContext();
            var action = new ActionContext(http, new RouteData(), new ActionDescriptor { EndpointMetadata = [controller.GetCustomAttribute<DonorRoleAccessAttribute>()!] });
            var context = new ActionExecutingContext(action, [], new Dictionary<string, object?>(), new object());
            bool ran = false;

            await new DonorRoleAccessFilter(service).OnActionExecutionAsync(context, () =>
            {
                ran = true;
                return Task.FromResult<ActionExecutedContext>(null!);
            });

            return (ran, context.Result as ObjectResult);
        }

        private static UserContextData User(DonorRole role)
        {
            return new UserContextData { UserId = 7, OrganizationId = role == DonorRole.SuperAdmin ? 0 : 1047, RoleId = (int)role };
        }

        [Fact]
        public void Controllers_NeedATokenAndNameTheirRoles()
        {
            foreach (var controller in _controllers)
            {
                Assert.NotNull(controller.GetCustomAttribute<AuthorizeAttribute>());
                Assert.Null(controller.GetCustomAttribute<AllowAnonymousAttribute>());
                Assert.NotEmpty(controller.GetCustomAttribute<DonorRoleAccessAttribute>()!.Roles);
                Assert.DoesNotContain(controller.GetMethods(BindingFlags.Public | BindingFlags.Instance | BindingFlags.DeclaredOnly), method => method.GetCustomAttribute<AllowAnonymousAttribute>() is not null);
            }
        }

        [Theory]
        [InlineData(typeof(LookupController))]
        [InlineData(typeof(OrganizationController))]
        [InlineData(typeof(DonorController))]
        [InlineData(typeof(ProfileController))]
        [InlineData(typeof(GroupController))]
        [InlineData(typeof(MembershipController))]
        [InlineData(typeof(SubscriptionController))]
        [InlineData(typeof(DonorImportController))]
        public async Task Filter_Anonymous_IsRefusedWith401(Type controller)
        {
            var (ran, refusal) = await Run(controller, new UserContextData());

            Assert.False(ran);
            Assert.Equal(StatusCodes.Status401Unauthorized, Assert.IsType<ObjectResult>(refusal).StatusCode);
        }

        [Theory]
        [InlineData(typeof(OrganizationController), DonorRole.Admin)]
        [InlineData(typeof(OrganizationController), DonorRole.Donor)]
        [InlineData(typeof(DonorController), DonorRole.SuperAdmin)]
        [InlineData(typeof(DonorController), DonorRole.Donor)]
        [InlineData(typeof(ProfileController), DonorRole.SuperAdmin)]
        [InlineData(typeof(GroupController), DonorRole.SuperAdmin)]
        [InlineData(typeof(GroupController), DonorRole.Admin)]
        [InlineData(typeof(MembershipController), DonorRole.Admin)]
        [InlineData(typeof(SubscriptionController), DonorRole.SuperAdmin)]
        [InlineData(typeof(SubscriptionController), DonorRole.Admin)]
        [InlineData(typeof(DonorImportController), DonorRole.SuperAdmin)]
        [InlineData(typeof(DonorImportController), DonorRole.Donor)]
        public async Task Filter_WrongRole_IsRefusedWith403(Type controller, DonorRole role)
        {
            var (ran, refusal) = await Run(controller, User(role));

            Assert.False(ran);
            Assert.Equal(StatusCodes.Status403Forbidden, Assert.IsType<ObjectResult>(refusal).StatusCode);
        }

        [Theory]
        [InlineData(typeof(LookupController), DonorRole.SuperAdmin)]
        [InlineData(typeof(LookupController), DonorRole.Donor)]
        [InlineData(typeof(OrganizationController), DonorRole.SuperAdmin)]
        [InlineData(typeof(DonorController), DonorRole.Admin)]
        [InlineData(typeof(ProfileController), DonorRole.Admin)]
        [InlineData(typeof(ProfileController), DonorRole.Donor)]
        [InlineData(typeof(GroupController), DonorRole.Donor)]
        [InlineData(typeof(MembershipController), DonorRole.Donor)]
        [InlineData(typeof(SubscriptionController), DonorRole.Donor)]
        [InlineData(typeof(DonorImportController), DonorRole.Admin)]
        public async Task Filter_AllowedRole_RunsTheAction(Type controller, DonorRole role)
        {
            var (ran, refusal) = await Run(controller, User(role));

            Assert.True(ran);
            Assert.Null(refusal);
        }
    }
}
