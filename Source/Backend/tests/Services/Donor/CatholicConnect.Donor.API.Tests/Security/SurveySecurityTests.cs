namespace CatholicConnect.Donor.API.Tests.Security
{
    /// <summary>
    /// Security tests of SurveyController, SurveySettingController and SurveyAnswerController (the legacy survey pages and uploads were
    /// anonymous and every API took the ids from the browser, defects 1 and 3): DonorRoleAccessFilter with the real AuthenticationService runs
    /// with the metadata of each endpoint. Every action refuses an anonymous call with 401 and a wrong role with 403.
    /// </summary>
    public class SurveySecurityTests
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

        /// <summary>Every action refuses an anonymous call with 401.</summary>
        /// <param name="controller">The controller type.</param>
        /// <param name="action">The action.</param>
        [Theory]
        [InlineData(typeof(SurveyController), nameof(SurveyController.GetList))]
        [InlineData(typeof(SurveyController), nameof(SurveyController.Create))]
        [InlineData(typeof(SurveyController), nameof(SurveyController.UploadImage))]
        [InlineData(typeof(SurveyController), nameof(SurveyController.GetImage))]
        [InlineData(typeof(SurveySettingController), nameof(SurveySettingController.Save))]
        [InlineData(typeof(SurveyAnswerController), nameof(SurveyAnswerController.Save))]
        [InlineData(typeof(SurveyAnswerController), nameof(SurveyAnswerController.GetForEvent))]
        public async Task Actions_Anonymous_AreRefusedWith401(Type controller, string action)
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
        [InlineData(typeof(SurveyController), nameof(SurveyController.GetList), DonorRole.Admin, true)]
        [InlineData(typeof(SurveyController), nameof(SurveyController.GetList), DonorRole.Donor, false)]
        [InlineData(typeof(SurveyController), nameof(SurveyController.Create), DonorRole.SuperAdmin, true)]
        [InlineData(typeof(SurveyController), nameof(SurveyController.Create), DonorRole.Donor, false)]
        [InlineData(typeof(SurveyController), nameof(SurveyController.Delete), DonorRole.SuperAdmin, false)]
        [InlineData(typeof(SurveyController), nameof(SurveyController.GetDefault), DonorRole.Admin, false)]
        [InlineData(typeof(SurveyController), nameof(SurveyController.GetImage), DonorRole.Donor, true)]
        [InlineData(typeof(SurveySettingController), nameof(SurveySettingController.Save), DonorRole.Admin, true)]
        [InlineData(typeof(SurveySettingController), nameof(SurveySettingController.Get), DonorRole.Donor, false)]
        [InlineData(typeof(SurveyAnswerController), nameof(SurveyAnswerController.Save), DonorRole.Donor, true)]
        [InlineData(typeof(SurveyAnswerController), nameof(SurveyAnswerController.Save), DonorRole.Admin, false)]
        public async Task Role_IsCheckedOnTheServer(Type controller, string action, DonorRole role, bool runs)
        {
            var (ran, refusal) = await Run(controller, action, new UserContextData { UserId = 7, OrganizationId = role == DonorRole.SuperAdmin ? 0 : 1047, RoleId = (int)role });

            Assert.Equal(runs, ran);
            Assert.Equal(runs ? null : StatusCodes.Status403Forbidden, refusal?.StatusCode);
        }
    }
}
