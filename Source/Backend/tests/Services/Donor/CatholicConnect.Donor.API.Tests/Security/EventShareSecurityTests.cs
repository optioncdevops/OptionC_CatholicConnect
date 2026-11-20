namespace CatholicConnect.Donor.API.Tests.Security
{
    /// <summary>
    /// Security tests of EventShareController (legacy GetEncryptedLink, ShareEventsToEmail and save-eventshare-treeview were anonymous and took
    /// every id from the browser, defects 2 to 4 and 9): DonorRoleAccessFilter with the real AuthenticationService runs with the metadata of each
    /// endpoint. Resolve, the one anonymous action, runs without a user; every other action refuses an anonymous call with 401 and a wrong role
    /// with 403 (the e-mail share also serves the Admin's Invite Donors).
    /// </summary>
    public class EventShareSecurityTests
    {
        /// <summary>Runs DonorRoleAccessFilter for an action of EventShareController as the given user.</summary>
        /// <param name="action">The action name.</param>
        /// <param name="user">The signed-in user.</param>
        /// <returns>Whether the action ran and the refusal.</returns>
        private static async Task<(bool Ran, ObjectResult? Refusal)> Run(string action, UserContextData user)
        {
            var service = new AuthenticationService(new FakeAccessRepository(true), new FakeTokenGenerator(), new FakeCfrLaunchClient(), new FakeCfrLaunchRouter(), user, NullLogger<AuthenticationService>.Instance);
            List<object> metadata = [.. CatholicConnect.Donor.API.Tests.Controllers.ActionResults.AttributesOf<DonorRoleAccessAttribute>(typeof(EventShareController), action)];
            var context = new ActionExecutingContext(new ActionContext(new DefaultHttpContext(), new RouteData(), new ActionDescriptor { EndpointMetadata = metadata }), [], new Dictionary<string, object?>(), new object());
            bool ran = false;

            await new DonorRoleAccessFilter(service).OnActionExecutionAsync(context, () =>
            {
                ran = true;
                return Task.FromResult<ActionExecutedContext>(null!);
            });

            return (ran, context.Result as ObjectResult);
        }

        /// <summary>Resolve runs for an anonymous visitor (it answers only the two names of a valid link).</summary>
        [Fact]
        public async Task Resolve_Anonymous_Runs()
        {
            var (ran, refusal) = await Run(nameof(EventShareController.Resolve), new UserContextData());

            Assert.True(ran);
            Assert.Null(refusal);
        }

        /// <summary>Every other action refuses an anonymous call with 401.</summary>
        /// <param name="action">The action.</param>
        [Theory]
        [InlineData(nameof(EventShareController.GetGroups))]
        [InlineData(nameof(EventShareController.GetGroupSharedEvents))]
        [InlineData(nameof(EventShareController.CreateLink))]
        [InlineData(nameof(EventShareController.ShareByEmail))]
        [InlineData(nameof(EventShareController.ShareToGroups))]
        [InlineData(nameof(EventShareController.Accept))]
        public async Task Others_Anonymous_AreRefusedWith401(string action)
        {
            var (ran, refusal) = await Run(action, new UserContextData());

            Assert.False(ran);
            Assert.Equal(StatusCodes.Status401Unauthorized, Assert.IsType<ObjectResult>(refusal).StatusCode);
        }

        /// <summary>The roles are checked on the server: Donor actions refuse the Admin and the SuperAdmin; the e-mail share takes the Admin.</summary>
        /// <param name="action">The action.</param>
        /// <param name="role">The role.</param>
        /// <param name="runs">Whether the action runs.</param>
        [Theory]
        [InlineData(nameof(EventShareController.CreateLink), DonorRole.Donor, true)]
        [InlineData(nameof(EventShareController.CreateLink), DonorRole.Admin, false)]
        [InlineData(nameof(EventShareController.ShareByEmail), DonorRole.Donor, true)]
        [InlineData(nameof(EventShareController.ShareByEmail), DonorRole.Admin, true)]
        [InlineData(nameof(EventShareController.ShareByEmail), DonorRole.SuperAdmin, false)]
        [InlineData(nameof(EventShareController.ShareToGroups), DonorRole.Admin, false)]
        [InlineData(nameof(EventShareController.GetGroups), DonorRole.SuperAdmin, false)]
        [InlineData(nameof(EventShareController.GetGroupSharedEvents), DonorRole.Admin, false)]
        [InlineData(nameof(EventShareController.Accept), DonorRole.Donor, true)]
        [InlineData(nameof(EventShareController.Accept), DonorRole.Admin, false)]
        public async Task Role_IsCheckedOnTheServer(string action, DonorRole role, bool runs)
        {
            var (ran, refusal) = await Run(action, new UserContextData { UserId = 7, OrganizationId = role == DonorRole.SuperAdmin ? 0 : 1047, RoleId = (int)role });

            Assert.Equal(runs, ran);
            Assert.Equal(runs ? null : StatusCodes.Status403Forbidden, refusal?.StatusCode);
        }
    }
}
