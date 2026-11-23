namespace CatholicConnect.Parish.API.Tests.Security
{
    /// <summary>
    /// End-to-end tests of the server-side rights of Parish360Controller: the real FeatureAccessFilter and AuthenticationService run against the attributes of
    /// the real action. The Parish 360 View feature (111) is checked: Read Only reads (role 10 Member's default, script 148), a right on the Dashboard only is
    /// refused, no user is refused.
    /// </summary>
    public class Parish360AccessTests
    {
        /// <summary>Runs the real feature filter for GetParish360 with a user holding one right on one feature.</summary>
        /// <param name="feature">The feature the user has a right on.</param>
        /// <param name="accessRight">The right.</param>
        /// <param name="userId">The user, 0 for none.</param>
        /// <returns>Whether the action ran, the refusal and the feature checked.</returns>
        private static async Task<(bool Ran, ObjectResult? Refusal, int? Checked)> Run(ParishFeature feature, int accessRight, int userId = 7)
        {
            var controller = typeof(Parish360Controller);
            object[] metadata = [.. controller.GetCustomAttributes(true), .. controller.GetMethod(nameof(Parish360Controller.GetParish360))!.GetCustomAttributes(true)];
            var http = new DefaultHttpContext();
            http.Request.Method = HttpMethods.Get;
            var context = new ActionExecutingContext(new ActionContext(http, new RouteData(), new ActionDescriptor { EndpointMetadata = metadata }), [], new Dictionary<string, object?>(), new object());
            var repository = new FakeFeatureAccessRepository((int)feature, accessRight);
            var service = new AuthenticationService(repository, new FakeTokenGenerator(), new UserContextData { UserId = userId, ParishId = 12, RoleId = 10 }, Microsoft.Extensions.Logging.Abstractions.NullLogger<AuthenticationService>.Instance);
            bool ran = false;

            await new FeatureAccessFilter(service).OnActionExecutionAsync(context, () =>
            {
                ran = true;
                return Task.FromResult<ActionExecutedContext>(null!);
            });

            return (ran, context.Result as ObjectResult, repository.CheckedFeatureId);
        }

        /// <summary>Read Only on the Parish 360 View runs the action, and that feature is the one checked.</summary>
        /// <param name="accessRight">The right on the feature.</param>
        /// <returns>A task.</returns>
        [Theory]
        [InlineData((int)AccessRight.ReadOnly)]
        [InlineData((int)AccessRight.ReadWrite)]
        public async Task RightOnTheParish360View_RunsAndChecksTheFeature(int accessRight)
        {
            var (ran, refusal, checkedFeature) = await Run(ParishFeature.Parish360View, accessRight);

            Assert.True(ran);
            Assert.Null(refusal);
            Assert.Equal((int)ParishFeature.Parish360View, checkedFeature);
        }

        /// <summary>A right on the Dashboard only is refused.</summary>
        /// <returns>A task.</returns>
        [Fact]
        public async Task RightOnTheDashboardOnly_Gets403()
        {
            var (ran, refusal, _) = await Run(ParishFeature.Dashboard, (int)AccessRight.ReadWrite);

            Assert.False(ran);
            Assert.Equal(StatusCodes.Status403Forbidden, refusal!.StatusCode);
        }

        /// <summary>Deny on the Parish 360 View is refused.</summary>
        /// <returns>A task.</returns>
        [Fact]
        public async Task DenyOnTheParish360View_Gets403()
        {
            var (ran, refusal, _) = await Run(ParishFeature.Parish360View, (int)AccessRight.Deny);

            Assert.False(ran);
            Assert.Equal(StatusCodes.Status403Forbidden, refusal!.StatusCode);
        }

        /// <summary>No user is refused.</summary>
        /// <returns>A task.</returns>
        [Fact]
        public async Task NoUser_Gets401()
        {
            var (ran, refusal, _) = await Run(ParishFeature.Parish360View, (int)AccessRight.ReadOnly, userId: 0);

            Assert.False(ran);
            Assert.Equal(StatusCodes.Status401Unauthorized, refusal!.StatusCode);
        }
    }
}
