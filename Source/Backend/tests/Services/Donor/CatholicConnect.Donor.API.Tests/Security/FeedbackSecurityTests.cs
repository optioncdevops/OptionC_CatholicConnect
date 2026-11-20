namespace CatholicConnect.Donor.API.Tests.Security
{
    /// <summary>
    /// Security tests of FeedbackController (the legacy feedback APIs took the donor, the organisation and the replier from the browser and had
    /// no role check, defect 1): DonorRoleAccessFilter with the real AuthenticationService runs with the metadata of each endpoint. Every action
    /// refuses an anonymous call with 401 and a wrong role with 403.
    /// </summary>
    public class FeedbackSecurityTests
    {
        /// <summary>Runs DonorRoleAccessFilter for an action of FeedbackController as the given user.</summary>
        /// <param name="action">The action name.</param>
        /// <param name="user">The signed-in user.</param>
        /// <returns>Whether the action ran and the refusal.</returns>
        private static async Task<(bool Ran, ObjectResult? Refusal)> Run(string action, UserContextData user)
        {
            var service = new AuthenticationService(new FakeAccessRepository(true), new FakeTokenGenerator(), new FakeCfrLaunchClient(), new FakeCfrLaunchRouter(), user, NullLogger<AuthenticationService>.Instance);
            List<object> metadata = [.. CatholicConnect.Donor.API.Tests.Controllers.ActionResults.AttributesOf<DonorRoleAccessAttribute>(typeof(FeedbackController), action)];
            var context = new ActionExecutingContext(new ActionContext(new DefaultHttpContext(), new RouteData(), new ActionDescriptor { EndpointMetadata = metadata }), [], new Dictionary<string, object?>(), new object());
            bool ran = false;

            await new DonorRoleAccessFilter(service).OnActionExecutionAsync(context, () =>
            {
                ran = true;
                return Task.FromResult<ActionExecutedContext>(null!);
            });

            return (ran, context.Result as ObjectResult);
        }

        /// <summary>Every action refuses an anonymous call with 401.</summary>
        /// <param name="action">The action.</param>
        [Theory]
        [InlineData(nameof(FeedbackController.GetMyOrganizations))]
        [InlineData(nameof(FeedbackController.GetEvents))]
        [InlineData(nameof(FeedbackController.GetMine))]
        [InlineData(nameof(FeedbackController.Save))]
        [InlineData(nameof(FeedbackController.GetDonorSummary))]
        [InlineData(nameof(FeedbackController.GetList))]
        [InlineData(nameof(FeedbackController.GetDonors))]
        [InlineData(nameof(FeedbackController.Reply))]
        public async Task Actions_Anonymous_AreRefusedWith401(string action)
        {
            var (ran, refusal) = await Run(action, new UserContextData());

            Assert.False(ran);
            Assert.Equal(StatusCodes.Status401Unauthorized, Assert.IsType<ObjectResult>(refusal).StatusCode);
        }

        /// <summary>The roles are checked on the server: a donor cannot reply or read the Admin lists; an Admin cannot post feedback.</summary>
        /// <param name="action">The action.</param>
        /// <param name="role">The role.</param>
        /// <param name="runs">Whether the action runs.</param>
        [Theory]
        [InlineData(nameof(FeedbackController.Save), DonorRole.Donor, true)]
        [InlineData(nameof(FeedbackController.Save), DonorRole.Admin, false)]
        [InlineData(nameof(FeedbackController.GetMine), DonorRole.SuperAdmin, false)]
        [InlineData(nameof(FeedbackController.GetEvents), DonorRole.Donor, true)]
        [InlineData(nameof(FeedbackController.GetEvents), DonorRole.Admin, true)]
        [InlineData(nameof(FeedbackController.GetEvents), DonorRole.SuperAdmin, false)]
        [InlineData(nameof(FeedbackController.Reply), DonorRole.Admin, true)]
        [InlineData(nameof(FeedbackController.Reply), DonorRole.Donor, false)]
        [InlineData(nameof(FeedbackController.GetList), DonorRole.Donor, false)]
        [InlineData(nameof(FeedbackController.GetDonorSummary), DonorRole.SuperAdmin, false)]
        public async Task Role_IsCheckedOnTheServer(string action, DonorRole role, bool runs)
        {
            var (ran, refusal) = await Run(action, new UserContextData { UserId = 7, OrganizationId = role == DonorRole.SuperAdmin ? 0 : 1047, RoleId = (int)role });

            Assert.Equal(runs, ran);
            Assert.Equal(runs ? null : StatusCodes.Status403Forbidden, refusal?.StatusCode);
        }
    }
}
