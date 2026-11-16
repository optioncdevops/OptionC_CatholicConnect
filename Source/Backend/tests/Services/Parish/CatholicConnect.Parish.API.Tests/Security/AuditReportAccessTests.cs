namespace CatholicConnect.Parish.API.Tests.Security
{
    /// <summary>
    /// End-to-end tests of the server-side rights of AuditReportController: the real FeatureAccessFilter and AuthenticationService run against the attributes of
    /// the real action. The Audit Report feature (88) is checked: Read Only reads, a right on the Survey feature (87) only is refused, no user is refused.
    /// </summary>
    public class AuditReportAccessTests
    {
        /// <summary>Runs the real feature filter for the action with a user holding one right on one feature.</summary>
        /// <param name="feature">The feature the user has a right on.</param>
        /// <param name="accessRight">The right.</param>
        /// <param name="userId">The user, 0 for none.</param>
        /// <returns>Whether the action ran, the refusal and the feature checked.</returns>
        private static async Task<(bool Ran, ObjectResult? Refusal, int? Checked)> Run(ParishFeature feature, int accessRight, int userId = 7)
        {
            var controller = typeof(AuditReportController);
            object[] metadata = [.. controller.GetCustomAttributes(true), .. controller.GetMethod(nameof(AuditReportController.GetAuditReport))!.GetCustomAttributes(true)];
            var http = new DefaultHttpContext();
            http.Request.Method = HttpMethods.Get;
            var context = new ActionExecutingContext(new ActionContext(http, new RouteData(), new ActionDescriptor { EndpointMetadata = metadata }), [], new Dictionary<string, object?>(), new object());
            var repository = new FakeFeatureAccessRepository((int)feature, accessRight);
            var service = new AuthenticationService(repository, new FakeTokenGenerator(), new UserContextData { UserId = userId, ParishId = 12, RoleId = 2 }, Microsoft.Extensions.Logging.Abstractions.NullLogger<AuthenticationService>.Instance);
            bool ran = false;

            await new FeatureAccessFilter(service).OnActionExecutionAsync(context, () =>
            {
                ran = true;
                return Task.FromResult<ActionExecutedContext>(null!);
            });

            return (ran, context.Result as ObjectResult, repository.CheckedFeatureId);
        }

        /// <summary>Read Only on the Audit Report runs the report, and that feature is the one checked.</summary>
        /// <returns>A task.</returns>
        [Fact]
        public async Task ReadOnlyOnTheAuditReport_RunsAndChecksTheFeature()
        {
            var (ran, refusal, checkedFeature) = await Run(ParishFeature.AuditReport, (int)AccessRight.ReadOnly);

            Assert.True(ran);
            Assert.Null(refusal);
            Assert.Equal((int)ParishFeature.AuditReport, checkedFeature);
        }

        /// <summary>A right on the Survey feature only is refused.</summary>
        /// <returns>A task.</returns>
        [Fact]
        public async Task RightOnTheSurveysOnly_Gets403()
        {
            var (ran, refusal, _) = await Run(ParishFeature.Surveys, (int)AccessRight.ReadWrite);

            Assert.False(ran);
            Assert.Equal(StatusCodes.Status403Forbidden, refusal!.StatusCode);
        }

        /// <summary>No user is refused.</summary>
        /// <returns>A task.</returns>
        [Fact]
        public async Task NoUser_Gets401()
        {
            var (ran, refusal, _) = await Run(ParishFeature.AuditReport, (int)AccessRight.ReadWrite, userId: 0);

            Assert.False(ran);
            Assert.Equal(StatusCodes.Status401Unauthorized, refusal!.StatusCode);
        }
    }
}
