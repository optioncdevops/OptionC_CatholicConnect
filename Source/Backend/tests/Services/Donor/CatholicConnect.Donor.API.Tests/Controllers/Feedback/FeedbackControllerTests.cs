namespace CatholicConnect.Donor.API.Tests.Controllers.Feedback
{
    /// <summary>
    /// Tests of FeedbackController: a token on the class, every action with its own role (the legacy feedback APIs had no role check and took
    /// every id from the browser, defect 1), the verbs (writes are POSTs; the legacy saved and replied by GET, defect 5), no donor, replier or
    /// organisation scope in the write inputs, the service call and the status mapping.
    /// </summary>
    public class FeedbackControllerTests
    {
        private readonly FakeFeedbackService _service = new();

        /// <summary>Builds the controller with an empty HTTP context.</summary>
        /// <returns>The controller.</returns>
        private FeedbackController Controller()
        {
            return new FeedbackController(_service) { ControllerContext = new ControllerContext { HttpContext = new DefaultHttpContext() } };
        }

        /// <summary>The class needs a token, nothing is anonymous, and every action carries its own role.</summary>
        [Fact]
        public void Class_NeedsATokenAndEveryActionHasARole()
        {
            var controller = typeof(FeedbackController);
            var actions = controller.GetMethods(BindingFlags.Public | BindingFlags.Instance | BindingFlags.DeclaredOnly);

            Assert.NotNull(controller.GetCustomAttribute<AuthorizeAttribute>());
            Assert.Null(controller.GetCustomAttribute<AllowAnonymousAttribute>());
            Assert.All(actions, method => Assert.Null(method.GetCustomAttribute<AllowAnonymousAttribute>()));
            Assert.All(actions, method => Assert.NotNull(method.GetCustomAttribute<DonorRoleAccessAttribute>()));
        }

        /// <summary>Add Feedback is Donor, the replies page is Admin, and the Events select serves both.</summary>
        /// <param name="action">The action.</param>
        /// <param name="donor">Whether the Donor is allowed.</param>
        /// <param name="admin">Whether the Admin is allowed.</param>
        [Theory]
        [InlineData(nameof(FeedbackController.GetMyOrganizations), true, false)]
        [InlineData(nameof(FeedbackController.GetEvents), true, true)]
        [InlineData(nameof(FeedbackController.GetMine), true, false)]
        [InlineData(nameof(FeedbackController.Save), true, false)]
        [InlineData(nameof(FeedbackController.GetDonorSummary), false, true)]
        [InlineData(nameof(FeedbackController.GetList), false, true)]
        [InlineData(nameof(FeedbackController.GetDonors), false, true)]
        [InlineData(nameof(FeedbackController.Reply), false, true)]
        public void Actions_HaveTheirRoles(string action, bool donor, bool admin)
        {
            var roles = Assert.Single(ActionResults.AttributesOf<DonorRoleAccessAttribute>(typeof(FeedbackController), action)).Roles;

            Assert.Equal(donor, roles.Contains(DonorRole.Donor));
            Assert.Equal(admin, roles.Contains(DonorRole.Admin));
            Assert.DoesNotContain(DonorRole.SuperAdmin, roles);
        }

        /// <summary>The reads are GETs and the two writes are POSTs.</summary>
        /// <param name="action">The action.</param>
        /// <param name="verb">The verb attribute.</param>
        [Theory]
        [InlineData(nameof(FeedbackController.GetMyOrganizations), typeof(HttpGetAttribute))]
        [InlineData(nameof(FeedbackController.GetEvents), typeof(HttpGetAttribute))]
        [InlineData(nameof(FeedbackController.GetMine), typeof(HttpGetAttribute))]
        [InlineData(nameof(FeedbackController.GetDonorSummary), typeof(HttpGetAttribute))]
        [InlineData(nameof(FeedbackController.GetList), typeof(HttpGetAttribute))]
        [InlineData(nameof(FeedbackController.GetDonors), typeof(HttpGetAttribute))]
        [InlineData(nameof(FeedbackController.Save), typeof(HttpPostAttribute))]
        [InlineData(nameof(FeedbackController.Reply), typeof(HttpPostAttribute))]
        public void Actions_HaveTheirVerb(string action, Type verb)
        {
            Assert.Contains(ActionResults.AttributesOf<HttpMethodAttribute>(typeof(FeedbackController), action), attribute => attribute.GetType() == verb);
        }

        /// <summary>No write input names the donor, the replier, the token organisation or a role.</summary>
        [Fact]
        public void WriteInputs_CarryNoUserOrScope()
        {
            Type[] inputs = [typeof(FeedbackDTO), typeof(FeedbackReplyDTO)];

            Assert.DoesNotContain(inputs.SelectMany(type => type.GetProperties()), property => property.Name is "UserId" or "DonorId" or "RespondedBy" or "OrgId" or "RoleId" or "CreatedBy");
        }

        /// <summary>Every action passes its input to its service method and answers the service status.</summary>
        /// <param name="status">The service status.</param>
        /// <param name="http">The HTTP status.</param>
        [Theory]
        [InlineData(ErrorCodes.Success, StatusCodes.Status200OK)]
        [InlineData(ErrorCodes.Created, StatusCodes.Status201Created)]
        [InlineData(ErrorCodes.NotFound, StatusCodes.Status404NotFound)]
        [InlineData(ErrorCodes.Conflict, StatusCodes.Status409Conflict)]
        [InlineData(ErrorCodes.InternalServerError, StatusCodes.Status500InternalServerError)]
        public async Task Actions_ServiceStatus_BecomesTheHttpStatus(int status, int http)
        {
            _service.Answer = new ResultArgs { StatusCode = status, StatusMessage = ErrorMessages.Success };
            var key = new FeedbackOrganizationKeyDTO { OrganizationId = 1040 };
            var mine = new MyFeedbackQueryDTO { OrganizationId = 1040 };
            var filter = new FeedbackFilterQueryDTO { DonorId = 7 };
            var save = new FeedbackDTO { OrganizationId = 1040, FeedbackTypeId = 1, Feedback = "Thank you" };
            var reply = new FeedbackReplyDTO { FeedbackId = 5, Response = "Thanks" };

            IActionResult[] results =
            [
                await Controller().GetMyOrganizations(),
                await Controller().GetEvents(key),
                await Controller().GetMine(mine),
                await Controller().GetDonorSummary(filter),
                await Controller().GetList(filter),
                await Controller().GetDonors(),
                await Controller().Save(save),
                await Controller().Reply(reply)
            ];

            Assert.All(results, result => Assert.Equal(http, ActionResults.StatusOf(result)));
            Assert.Equal([nameof(IFeedbackService.GetMyOrganizationsAsync), nameof(IFeedbackService.GetEventsAsync), nameof(IFeedbackService.GetMineAsync), nameof(IFeedbackService.GetDonorSummaryAsync), nameof(IFeedbackService.GetListAsync), nameof(IFeedbackService.GetDonorsAsync), nameof(IFeedbackService.SaveAsync), nameof(IFeedbackService.ReplyAsync)], _service.Calls);
            Assert.Same(reply, _service.LastArguments[0]);
        }
    }
}
