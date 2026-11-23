namespace CatholicConnect.Donor.API.Tests.Security
{
    /// <summary>
    /// Security tests of EventDonorController and EventSettingController (legacy GetEventInformation, get-explore-event-details,
    /// get-upcoming-event-details, GetAllevents and SaveEventFundstatus took the donor or the organisation from the browser, defect 9): DonorRoleAccessFilter
    /// with the real AuthenticationService runs with the metadata the endpoint gets (the class attribute, then the action's, the last one wins):
    /// anonymous 401; the cards Donor only; the details and the image Donor or Admin; Upcoming Events and Event Settings Admin only.
    /// </summary>
    public class EventDonorSecurityTests
    {
        /// <summary>Runs DonorRoleAccessFilter for an action as the given user, with the class and action attributes in endpoint order.</summary>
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

        /// <summary>A user of the given role in organisation 1047 (the SuperAdmin has none).</summary>
        /// <param name="role">The role.</param>
        /// <returns>The user.</returns>
        private static UserContextData As(DonorRole role)
        {
            return new UserContextData { UserId = 7, OrganizationId = role == DonorRole.SuperAdmin ? 0 : 1047, RoleId = (int)role };
        }

        /// <summary>Every action of both controllers refuses an anonymous call with 401.</summary>
        /// <param name="controller">The controller.</param>
        /// <param name="action">The action.</param>
        [Theory]
        [InlineData(typeof(EventDonorController), nameof(EventDonorController.GetEvents))]
        [InlineData(typeof(EventDonorController), nameof(EventDonorController.GetEventDetails))]
        [InlineData(typeof(EventDonorController), nameof(EventDonorController.GetImage))]
        [InlineData(typeof(EventSettingController), nameof(EventSettingController.GetUpcoming))]
        [InlineData(typeof(EventSettingController), nameof(EventSettingController.GetSettings))]
        [InlineData(typeof(EventSettingController), nameof(EventSettingController.SaveSettings))]
        public async Task Anonymous_IsRefusedWith401(Type controller, string action)
        {
            var (ran, refusal) = await Run(controller, action, new UserContextData());

            Assert.False(ran);
            Assert.Equal(StatusCodes.Status401Unauthorized, Assert.IsType<ObjectResult>(refusal).StatusCode);
        }

        /// <summary>The roles of each action are checked on the server; a wrong role is refused with 403.</summary>
        /// <param name="controller">The controller.</param>
        /// <param name="action">The action.</param>
        /// <param name="role">The role.</param>
        /// <param name="runs">Whether the action runs.</param>
        [Theory]
        [InlineData(typeof(EventDonorController), nameof(EventDonorController.GetEvents), DonorRole.Donor, true)]
        [InlineData(typeof(EventDonorController), nameof(EventDonorController.GetEvents), DonorRole.Admin, false)]
        [InlineData(typeof(EventDonorController), nameof(EventDonorController.GetEvents), DonorRole.SuperAdmin, false)]
        [InlineData(typeof(EventDonorController), nameof(EventDonorController.GetEventDetails), DonorRole.Donor, true)]
        [InlineData(typeof(EventDonorController), nameof(EventDonorController.GetEventDetails), DonorRole.Admin, true)]
        [InlineData(typeof(EventDonorController), nameof(EventDonorController.GetEventDetails), DonorRole.SuperAdmin, false)]
        [InlineData(typeof(EventDonorController), nameof(EventDonorController.GetImage), DonorRole.Admin, true)]
        [InlineData(typeof(EventDonorController), nameof(EventDonorController.GetImage), DonorRole.SuperAdmin, false)]
        [InlineData(typeof(EventSettingController), nameof(EventSettingController.GetUpcoming), DonorRole.Admin, true)]
        [InlineData(typeof(EventSettingController), nameof(EventSettingController.GetUpcoming), DonorRole.Donor, false)]
        [InlineData(typeof(EventSettingController), nameof(EventSettingController.GetSettings), DonorRole.Donor, false)]
        [InlineData(typeof(EventSettingController), nameof(EventSettingController.SaveSettings), DonorRole.Admin, true)]
        [InlineData(typeof(EventSettingController), nameof(EventSettingController.SaveSettings), DonorRole.Donor, false)]
        [InlineData(typeof(EventSettingController), nameof(EventSettingController.SaveSettings), DonorRole.SuperAdmin, false)]
        public async Task Role_IsCheckedOnTheServer(Type controller, string action, DonorRole role, bool runs)
        {
            var (ran, refusal) = await Run(controller, action, As(role));

            Assert.Equal(runs, ran);
            Assert.Equal(runs ? null : StatusCodes.Status403Forbidden, refusal?.StatusCode);
        }
    }
}
