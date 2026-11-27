namespace CatholicConnect.Donor.API.Tests.Security
{
    /// <summary>
    /// Security tests of EventTreeController (legacy get-invited-tree and get-giving-tree took the donor and the organisation from the browser,
    /// defect 9): DonorRoleAccessFilter with the real AuthenticationService and the metadata of each action: anonymous 401; the Invited Tree a
    /// Donor only; the Giving Tree an Admin only; the wrong role 403.
    /// </summary>
    public class EventTreeSecurityTests
    {
        /// <summary>Runs DonorRoleAccessFilter for an action of EventTreeController as the given user.</summary>
        /// <param name="action">The action name.</param>
        /// <param name="user">The signed-in user.</param>
        /// <returns>Whether the action ran and the refusal.</returns>
        private static async Task<(bool Ran, ObjectResult? Refusal)> Run(string action, UserContextData user)
        {
            var service = new AuthenticationService(new FakeAccessRepository(true), new FakeTokenGenerator(), new FakeCfrLaunchClient(), new FakeCfrLaunchRouter(), user, NullLogger<AuthenticationService>.Instance);
            List<object> metadata = [.. CatholicConnect.Donor.API.Tests.Controllers.ActionResults.AttributesOf<DonorRoleAccessAttribute>(typeof(EventTreeController), action)];
            var context = new ActionExecutingContext(new ActionContext(new DefaultHttpContext(), new RouteData(), new ActionDescriptor { EndpointMetadata = metadata }), [], new Dictionary<string, object?>(), new object());
            bool ran = false;

            await new DonorRoleAccessFilter(service).OnActionExecutionAsync(context, () =>
            {
                ran = true;
                return Task.FromResult<ActionExecutedContext>(null!);
            });

            return (ran, context.Result as ObjectResult);
        }

        /// <summary>An anonymous call of any tree action is refused with 401.</summary>
        /// <param name="action">The action.</param>
        [Theory]
        [InlineData(nameof(EventTreeController.GetInvitedEvents))]
        [InlineData(nameof(EventTreeController.GetInvitedTree))]
        [InlineData(nameof(EventTreeController.GetGivingTreeEvents))]
        [InlineData(nameof(EventTreeController.GetGivingTree))]
        public async Task Anonymous_IsRefusedWith401(string action)
        {
            var (ran, refusal) = await Run(action, new UserContextData());

            Assert.False(ran);
            Assert.Equal(StatusCodes.Status401Unauthorized, Assert.IsType<ObjectResult>(refusal).StatusCode);
        }

        /// <summary>The Invited Tree runs for a Donor only, the Giving Tree for an Admin only.</summary>
        /// <param name="action">The action.</param>
        /// <param name="role">The role.</param>
        /// <param name="runs">Whether the action runs.</param>
        [Theory]
        [InlineData(nameof(EventTreeController.GetInvitedTree), DonorRole.Donor, true)]
        [InlineData(nameof(EventTreeController.GetInvitedTree), DonorRole.Admin, false)]
        [InlineData(nameof(EventTreeController.GetInvitedEvents), DonorRole.SuperAdmin, false)]
        [InlineData(nameof(EventTreeController.GetGivingTree), DonorRole.Admin, true)]
        [InlineData(nameof(EventTreeController.GetGivingTree), DonorRole.Donor, false)]
        [InlineData(nameof(EventTreeController.GetGivingTreeEvents), DonorRole.SuperAdmin, false)]
        public async Task Role_IsCheckedOnTheServer(string action, DonorRole role, bool runs)
        {
            var (ran, refusal) = await Run(action, new UserContextData { UserId = 7, OrganizationId = role == DonorRole.SuperAdmin ? 0 : 1047, RoleId = (int)role });

            Assert.Equal(runs, ran);
            Assert.Equal(runs ? null : StatusCodes.Status403Forbidden, refusal?.StatusCode);
        }
    }
}
