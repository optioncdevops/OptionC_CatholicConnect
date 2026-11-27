namespace CatholicConnect.Donor.API.Tests.Security
{
    /// <summary>
    /// Security tests of the phase 2 controllers (Event, Category, InHand, Donation, Pledge: Admin; Commitment: Donor): every one needs a token
    /// and names its roles, none is anonymous, and
    /// <see cref="DonorRoleAccessFilter"/> with the real AuthenticationService, given each controller's own attribute, refuses an anonymous call
    /// with 401 and the SuperAdmin or a Donor with 403 before the action runs, and lets an Admin through. (Another organisation's event or
    /// category is refused by the procedure and answers 404, and the global category cannot be changed: EventServiceTests, CategoryServiceTests
    /// and the end-to-end script e2e-phase2.ps1.)
    /// </summary>
    public class DonationSecurityTests
    {
        private static readonly Type[] _controllers = [typeof(EventController), typeof(CategoryController), typeof(InHandController), typeof(DonationController), typeof(PledgeController)];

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
        public void Controllers_NeedATokenAndOnlyTheAdminRole()
        {
            foreach (var controller in _controllers)
            {
                Assert.NotNull(controller.GetCustomAttribute<AuthorizeAttribute>());
                Assert.Null(controller.GetCustomAttribute<AllowAnonymousAttribute>());
                Assert.Equal([DonorRole.Admin], controller.GetCustomAttribute<DonorRoleAccessAttribute>()!.Roles);
                Assert.DoesNotContain(controller.GetMethods(BindingFlags.Public | BindingFlags.Instance | BindingFlags.DeclaredOnly), method => method.GetCustomAttribute<AllowAnonymousAttribute>() is not null);
            }
        }

        [Theory]
        [InlineData(typeof(EventController))]
        [InlineData(typeof(CategoryController))]
        [InlineData(typeof(InHandController))]
        [InlineData(typeof(DonationController))]
        [InlineData(typeof(PledgeController))]
        [InlineData(typeof(CommitmentController))]
        public async Task Filter_Anonymous_IsRefusedWith401(Type controller)
        {
            var (ran, refusal) = await Run(controller, new UserContextData());

            Assert.False(ran);
            Assert.Equal(StatusCodes.Status401Unauthorized, Assert.IsType<ObjectResult>(refusal).StatusCode);
        }

        [Theory]
        [InlineData(typeof(EventController), DonorRole.SuperAdmin)]
        [InlineData(typeof(EventController), DonorRole.Donor)]
        [InlineData(typeof(CategoryController), DonorRole.SuperAdmin)]
        [InlineData(typeof(CategoryController), DonorRole.Donor)]
        [InlineData(typeof(InHandController), DonorRole.SuperAdmin)]
        [InlineData(typeof(InHandController), DonorRole.Donor)]
        [InlineData(typeof(DonationController), DonorRole.SuperAdmin)]
        [InlineData(typeof(DonationController), DonorRole.Donor)]
        [InlineData(typeof(PledgeController), DonorRole.SuperAdmin)]
        [InlineData(typeof(PledgeController), DonorRole.Donor)]
        [InlineData(typeof(CommitmentController), DonorRole.SuperAdmin)]
        [InlineData(typeof(CommitmentController), DonorRole.Admin)]
        public async Task Filter_WrongRole_IsRefusedWith403(Type controller, DonorRole role)
        {
            var (ran, refusal) = await Run(controller, User(role));

            Assert.False(ran);
            Assert.Equal(StatusCodes.Status403Forbidden, Assert.IsType<ObjectResult>(refusal).StatusCode);
        }

        [Theory]
        [InlineData(typeof(EventController))]
        [InlineData(typeof(CategoryController))]
        [InlineData(typeof(InHandController))]
        [InlineData(typeof(DonationController))]
        [InlineData(typeof(PledgeController))]
        public async Task Filter_Admin_RunsTheAction(Type controller)
        {
            var (ran, refusal) = await Run(controller, User(DonorRole.Admin));

            Assert.True(ran);
            Assert.Null(refusal);
        }

        /// <summary>The Commitment controller (the donor's own pledges) needs a token and only the Donor role, and no action is anonymous.</summary>
        [Fact]
        public void Commitment_NeedsATokenAndOnlyTheDonorRole()
        {
            var controller = typeof(CommitmentController);

            Assert.NotNull(controller.GetCustomAttribute<AuthorizeAttribute>());
            Assert.Null(controller.GetCustomAttribute<AllowAnonymousAttribute>());
            Assert.Equal([DonorRole.Donor], controller.GetCustomAttribute<DonorRoleAccessAttribute>()!.Roles);
            Assert.DoesNotContain(controller.GetMethods(BindingFlags.Public | BindingFlags.Instance | BindingFlags.DeclaredOnly), method => method.GetCustomAttribute<AllowAnonymousAttribute>() is not null);
        }

        /// <summary>A Donor runs the Commitment actions.</summary>
        [Fact]
        public async Task Filter_Donor_RunsTheCommitmentActions()
        {
            var (ran, refusal) = await Run(typeof(CommitmentController), User(DonorRole.Donor));

            Assert.True(ran);
            Assert.Null(refusal);
        }
    }
}
