namespace CatholicConnect.Donor.API.Tests.Security
{
    /// <summary>
    /// Security tests of the phase 6 report controllers (DonorReport, DonationReport, FailedDonationReport, GroupReport; all Admin; the legacy
    /// report routes took the organisation from the query string and checked no role, defects 1 and 2): every one needs a token and names only the
    /// Admin role, none is anonymous, and DonorRoleAccessFilter with the real AuthenticationService refuses an anonymous call with 401 and the
    /// SuperAdmin or a Donor with 403 before the action runs, and lets an Admin through. (Another organisation's event, category, family group,
    /// donor or group answers 404: DonationReportServiceTests, GroupReportServiceTests and e2e-phase6.ps1.)
    /// </summary>
    public class ReportSecurityTests
    {
        private static readonly Type[] _controllers = [typeof(DonorReportController), typeof(DonationReportController), typeof(FailedDonationReportController), typeof(GroupReportController)];

        /// <summary>Runs DonorRoleAccessFilter with a controller's attribute as the given user.</summary>
        /// <param name="controller">The controller type.</param>
        /// <param name="user">The signed-in user.</param>
        /// <returns>Whether the action ran and the refusal.</returns>
        private static async Task<(bool Ran, ObjectResult? Refusal)> Run(Type controller, UserContextData user)
        {
            var service = new AuthenticationService(new FakeAccessRepository(true), new FakeTokenGenerator(), new FakeCfrLaunchClient(), new FakeCfrLaunchRouter(), user, NullLogger<AuthenticationService>.Instance);
            var action = new ActionContext(new DefaultHttpContext(), new RouteData(), new ActionDescriptor { EndpointMetadata = [controller.GetCustomAttribute<DonorRoleAccessAttribute>()!] });
            var context = new ActionExecutingContext(action, [], new Dictionary<string, object?>(), new object());
            bool ran = false;

            await new DonorRoleAccessFilter(service).OnActionExecutionAsync(context, () =>
            {
                ran = true;
                return Task.FromResult<ActionExecutedContext>(null!);
            });

            return (ran, context.Result as ObjectResult);
        }

        /// <summary>Builds a signed-in user of a role (the SuperAdmin has no organisation).</summary>
        /// <param name="role">The role.</param>
        /// <returns>The user.</returns>
        private static UserContextData User(DonorRole role)
        {
            return new UserContextData { UserId = 7, OrganizationId = role == DonorRole.SuperAdmin ? 0 : 1047, RoleId = (int)role };
        }

        /// <summary>Every report controller needs a token and only the Admin role, and no action is anonymous.</summary>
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

        /// <summary>An anonymous call is refused with 401.</summary>
        /// <param name="controller">The controller type.</param>
        [Theory]
        [InlineData(typeof(DonorReportController))]
        [InlineData(typeof(DonationReportController))]
        [InlineData(typeof(FailedDonationReportController))]
        [InlineData(typeof(GroupReportController))]
        public async Task Filter_Anonymous_IsRefusedWith401(Type controller)
        {
            var (ran, refusal) = await Run(controller, new UserContextData());

            Assert.False(ran);
            Assert.Equal(StatusCodes.Status401Unauthorized, Assert.IsType<ObjectResult>(refusal).StatusCode);
        }

        /// <summary>A Donor or the SuperAdmin is refused with 403.</summary>
        /// <param name="controller">The controller type.</param>
        /// <param name="role">The role.</param>
        [Theory]
        [InlineData(typeof(DonorReportController), DonorRole.Donor)]
        [InlineData(typeof(DonorReportController), DonorRole.SuperAdmin)]
        [InlineData(typeof(DonationReportController), DonorRole.Donor)]
        [InlineData(typeof(DonationReportController), DonorRole.SuperAdmin)]
        [InlineData(typeof(FailedDonationReportController), DonorRole.Donor)]
        [InlineData(typeof(FailedDonationReportController), DonorRole.SuperAdmin)]
        [InlineData(typeof(GroupReportController), DonorRole.Donor)]
        [InlineData(typeof(GroupReportController), DonorRole.SuperAdmin)]
        public async Task Filter_WrongRole_IsRefusedWith403(Type controller, DonorRole role)
        {
            var (ran, refusal) = await Run(controller, User(role));

            Assert.False(ran);
            Assert.Equal(StatusCodes.Status403Forbidden, Assert.IsType<ObjectResult>(refusal).StatusCode);
        }

        /// <summary>An Admin runs every report action.</summary>
        /// <param name="controller">The controller type.</param>
        [Theory]
        [InlineData(typeof(DonorReportController))]
        [InlineData(typeof(DonationReportController))]
        [InlineData(typeof(FailedDonationReportController))]
        [InlineData(typeof(GroupReportController))]
        public async Task Filter_Admin_RunsTheAction(Type controller)
        {
            var (ran, refusal) = await Run(controller, User(DonorRole.Admin));

            Assert.True(ran);
            Assert.Null(refusal);
        }
    }
}
