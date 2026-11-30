namespace CatholicConnect.Donor.API.Tests.Security
{
    /// <summary>
    /// Security tests of SurveyShareController and SurveyReportController (the legacy share and report APIs took the organisation from the
    /// browser and had no role check, defects 1 and 16): DonorRoleAccessFilter with the real AuthenticationService runs with the metadata of each
    /// endpoint. Resolve, the one anonymous action, runs without a user; every other action refuses an anonymous call with 401 and a wrong role
    /// with 403.
    /// </summary>
    public class SurveyShareSecurityTests
    {
        /// <summary>Runs DonorRoleAccessFilter for an action as the given user.</summary>
        /// <param name="controller">The controller type.</param>
        /// <param name="action">The action name.</param>
        /// <param name="user">The signed-in user.</param>
        /// <returns>Whether the action ran and the refusal.</returns>
        private static async Task<(bool Ran, ObjectResult? Refusal)> Run(Type controller, string action, UserContextData user)
        {
            var service = new AuthenticationService(new FakeAccessRepository(true), new FakeTokenGenerator(), new FakeCfrLaunchClient(), new FakeCfrLaunchRouter(), user, NullLogger<AuthenticationService>.Instance);
            List<object> metadata = [.. controller.GetCustomAttributes<DonorRoleAccessAttribute>(), .. CatholicConnect.Donor.API.Tests.Controllers.ActionResults.AttributesOf<DonorRoleAccessAttribute>(controller, action)];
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
            var (ran, refusal) = await Run(typeof(SurveyShareController), nameof(SurveyShareController.Resolve), new UserContextData());

            Assert.True(ran);
            Assert.Null(refusal);
        }

        /// <summary>Every other action refuses an anonymous call with 401.</summary>
        /// <param name="controller">The controller type.</param>
        /// <param name="action">The action.</param>
        [Theory]
        [InlineData(typeof(SurveyShareController), nameof(SurveyShareController.GetDonors))]
        [InlineData(typeof(SurveyShareController), nameof(SurveyShareController.Share))]
        [InlineData(typeof(SurveyShareController), nameof(SurveyShareController.Open))]
        [InlineData(typeof(SurveyReportController), nameof(SurveyReportController.GetSummary))]
        [InlineData(typeof(SurveyReportController), nameof(SurveyReportController.Export))]
        public async Task Others_Anonymous_AreRefusedWith401(Type controller, string action)
        {
            var (ran, refusal) = await Run(controller, action, new UserContextData());

            Assert.False(ran);
            Assert.Equal(StatusCodes.Status401Unauthorized, Assert.IsType<ObjectResult>(refusal).StatusCode);
        }

        /// <summary>The roles are checked on the server.</summary>
        /// <param name="controller">The controller type.</param>
        /// <param name="action">The action.</param>
        /// <param name="role">The role.</param>
        /// <param name="runs">Whether the action runs.</param>
        [Theory]
        [InlineData(typeof(SurveyShareController), nameof(SurveyShareController.Share), DonorRole.Admin, true)]
        [InlineData(typeof(SurveyShareController), nameof(SurveyShareController.Share), DonorRole.Donor, false)]
        [InlineData(typeof(SurveyShareController), nameof(SurveyShareController.GetGroups), DonorRole.SuperAdmin, false)]
        [InlineData(typeof(SurveyShareController), nameof(SurveyShareController.Open), DonorRole.Donor, true)]
        [InlineData(typeof(SurveyShareController), nameof(SurveyShareController.Open), DonorRole.Admin, false)]
        [InlineData(typeof(SurveyReportController), nameof(SurveyReportController.GetSummary), DonorRole.SuperAdmin, false)]
        [InlineData(typeof(SurveyReportController), nameof(SurveyReportController.GetRespondents), DonorRole.Admin, true)]
        [InlineData(typeof(SurveyReportController), nameof(SurveyReportController.Export), DonorRole.Donor, false)]
        public async Task Role_IsCheckedOnTheServer(Type controller, string action, DonorRole role, bool runs)
        {
            var (ran, refusal) = await Run(controller, action, new UserContextData { UserId = 7, OrganizationId = role == DonorRole.SuperAdmin ? 0 : 1047, RoleId = (int)role });

            Assert.Equal(runs, ran);
            Assert.Equal(runs ? null : StatusCodes.Status403Forbidden, refusal?.StatusCode);
        }
    }
}
