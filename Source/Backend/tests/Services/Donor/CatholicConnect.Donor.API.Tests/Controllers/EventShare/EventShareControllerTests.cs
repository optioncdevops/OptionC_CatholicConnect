namespace CatholicConnect.Donor.API.Tests.Controllers.EventShare
{
    /// <summary>
    /// Tests of EventShareController: a token on the class, every action with its own role and Resolve the only anonymous action (legacy
    /// GetEncryptedLink, ShareEventsToEmail and save-eventshare-treeview were anonymous, defects 2 and 3), the verbs (writes are POSTs, the
    /// token in the body), no user, sharer, receiver or organisation in the inputs (defects 4 and 9), the service call and the status mapping.
    /// </summary>
    public class EventShareControllerTests
    {
        private readonly FakeEventShareService _service = new();

        /// <summary>Builds the controller with an empty HTTP context.</summary>
        /// <returns>The controller.</returns>
        private EventShareController Controller()
        {
            return new EventShareController(_service) { ControllerContext = new ControllerContext { HttpContext = new DefaultHttpContext() } };
        }

        /// <summary>The class needs a token and carries no role (each action has its own); only Resolve is anonymous and it has no role.</summary>
        [Fact]
        public void Class_NeedsATokenAndOnlyResolveIsAnonymous()
        {
            var controller = typeof(EventShareController);
            var actions = controller.GetMethods(BindingFlags.Public | BindingFlags.Instance | BindingFlags.DeclaredOnly);

            Assert.NotNull(controller.GetCustomAttribute<AuthorizeAttribute>());
            Assert.Null(controller.GetCustomAttribute<AllowAnonymousAttribute>());
            Assert.Null(controller.GetCustomAttribute<DonorRoleAccessAttribute>());
            Assert.Equal([nameof(EventShareController.Resolve)], actions.Where(method => method.GetCustomAttribute<AllowAnonymousAttribute>() is not null).Select(method => method.Name));
            Assert.Null(controller.GetMethod(nameof(EventShareController.Resolve))!.GetCustomAttribute<DonorRoleAccessAttribute>());
            Assert.All(actions.Where(method => method.Name != nameof(EventShareController.Resolve)), method => Assert.NotNull(method.GetCustomAttribute<DonorRoleAccessAttribute>()));
        }

        /// <summary>Each action has its roles: Donor, and Donor or Admin for the e-mail share (Invite Donors).</summary>
        /// <param name="action">The action.</param>
        /// <param name="admin">Whether the Admin is also allowed.</param>
        [Theory]
        [InlineData(nameof(EventShareController.GetGroups), false)]
        [InlineData(nameof(EventShareController.GetGroupSharedEvents), false)]
        [InlineData(nameof(EventShareController.CreateLink), false)]
        [InlineData(nameof(EventShareController.ShareByEmail), true)]
        [InlineData(nameof(EventShareController.ShareToGroups), false)]
        [InlineData(nameof(EventShareController.Accept), false)]
        public void Actions_HaveTheirRoles(string action, bool admin)
        {
            var roles = Assert.Single(ActionResults.AttributesOf<DonorRoleAccessAttribute>(typeof(EventShareController), action)).Roles;

            Assert.Equal(admin ? [DonorRole.Donor, DonorRole.Admin] : [DonorRole.Donor], roles);
        }

        /// <summary>No input names a user, a sharer, a receiver, an organisation, a level or a token hash.</summary>
        [Fact]
        public void Inputs_CarryNoUserSharerOrOrganization()
        {
            Type[] inputs = [typeof(EventShareKeyDTO), typeof(ShareLinkDTO), typeof(ShareEmailDTO), typeof(ShareGroupsDTO), typeof(ShareTokenDTO), typeof(GroupSharedEventQueryDTO)];

            Assert.DoesNotContain(inputs.SelectMany(type => type.GetProperties()), property => property.Name is "UserId" or "DonorId" or "SharedBy" or "SharedTo" or "OrgId" or "OrganizationId" or "SharedOrgId" or "Level" or "TokenHash" or "RoleId");
        }

        /// <summary>The reads are GETs and every write, Resolve and Accept are POSTs.</summary>
        /// <param name="action">The action.</param>
        /// <param name="verb">The verb attribute.</param>
        [Theory]
        [InlineData(nameof(EventShareController.GetGroups), typeof(HttpGetAttribute))]
        [InlineData(nameof(EventShareController.GetGroupSharedEvents), typeof(HttpGetAttribute))]
        [InlineData(nameof(EventShareController.CreateLink), typeof(HttpPostAttribute))]
        [InlineData(nameof(EventShareController.ShareByEmail), typeof(HttpPostAttribute))]
        [InlineData(nameof(EventShareController.ShareToGroups), typeof(HttpPostAttribute))]
        [InlineData(nameof(EventShareController.Resolve), typeof(HttpPostAttribute))]
        [InlineData(nameof(EventShareController.Accept), typeof(HttpPostAttribute))]
        public void Actions_HaveTheirVerb(string action, Type verb)
        {
            Assert.Contains(ActionResults.AttributesOf<HttpMethodAttribute>(typeof(EventShareController), action), attribute => attribute.GetType() == verb);
        }

        /// <summary>The token of Resolve and Accept is bound from the body, never from the URL.</summary>
        /// <param name="action">The action.</param>
        [Theory]
        [InlineData(nameof(EventShareController.Resolve))]
        [InlineData(nameof(EventShareController.Accept))]
        public void Token_IsReadFromTheBody(string action)
        {
            var parameter = Assert.Single(typeof(EventShareController).GetMethod(action)!.GetParameters());

            Assert.NotNull(parameter.GetCustomAttribute<FromBodyAttribute>());
        }

        /// <summary>Every action passes its input to its service method and answers the service status.</summary>
        /// <param name="status">The service status.</param>
        /// <param name="http">The HTTP status.</param>
        [Theory]
        [InlineData(ErrorCodes.Success, StatusCodes.Status200OK)]
        [InlineData(ErrorCodes.Created, StatusCodes.Status201Created)]
        [InlineData(ErrorCodes.NotFound, StatusCodes.Status404NotFound)]
        [InlineData(ErrorCodes.Forbidden, StatusCodes.Status403Forbidden)]
        [InlineData(ErrorCodes.UnprocessableEntity, StatusCodes.Status422UnprocessableEntity)]
        [InlineData(ErrorCodes.InternalServerError, StatusCodes.Status500InternalServerError)]
        public async Task Actions_ServiceStatus_BecomesTheHttpStatus(int status, int http)
        {
            _service.Answer = new ResultArgs { StatusCode = status, StatusMessage = ErrorMessages.Success };
            var key = new EventShareKeyDTO { EventId = 27 };
            var query = new GroupSharedEventQueryDTO { GroupId = 17 };
            var link = new ShareLinkDTO { EventId = 27, Channel = 1 };
            var email = new ShareEmailDTO { EventId = 27, Emails = ["a@e2e.catholicconnect.local"], Content = "Join us" };
            var groups = new ShareGroupsDTO { EventId = 27, GroupIds = [17] };
            var token = new ShareTokenDTO { Token = "abc" };

            IActionResult[] results =
            [
                await Controller().GetGroups(key),
                await Controller().GetGroupSharedEvents(query),
                await Controller().CreateLink(link),
                await Controller().ShareByEmail(email),
                await Controller().ShareToGroups(groups),
                await Controller().Resolve(token),
                await Controller().Accept(token)
            ];

            Assert.All(results, result => Assert.Equal(http, ActionResults.StatusOf(result)));
            Assert.Equal([nameof(IEventShareService.GetGroupsAsync), nameof(IEventShareService.GetGroupSharedEventsAsync), nameof(IEventShareService.CreateLinkAsync), nameof(IEventShareService.ShareByEmailAsync), nameof(IEventShareService.ShareToGroupsAsync), nameof(IEventShareService.ResolveAsync), nameof(IEventShareService.AcceptAsync)], _service.Calls);
            Assert.Same(token, _service.LastArguments[0]);
        }
    }
}
