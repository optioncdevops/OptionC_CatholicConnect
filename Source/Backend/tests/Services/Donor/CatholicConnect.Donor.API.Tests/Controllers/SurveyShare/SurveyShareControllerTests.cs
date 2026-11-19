namespace CatholicConnect.Donor.API.Tests.Controllers.SurveyShare
{
    /// <summary>
    /// Tests of SurveyShareController: a token on the class, Resolve the only anonymous action, the Admin's pickers and Send Survey, the Donor's
    /// Open; the writes are POSTs with the token in the body (legacy share-survey was a GET with ids in the link, defects 5 and 16); no
    /// organisation, sharer or hash in the inputs; the service call and the status mapping.
    /// </summary>
    public class SurveyShareControllerTests
    {
        private readonly FakeSurveyShareService _service = new();

        /// <summary>Builds the controller with an empty HTTP context.</summary>
        /// <returns>The controller.</returns>
        private SurveyShareController Controller()
        {
            return new SurveyShareController(_service) { ControllerContext = new ControllerContext { HttpContext = new DefaultHttpContext() } };
        }

        /// <summary>The class needs a token; only Resolve is anonymous and has no role; the others have theirs.</summary>
        [Fact]
        public void Class_OnlyResolveIsAnonymous()
        {
            var actions = typeof(SurveyShareController).GetMethods(BindingFlags.Public | BindingFlags.Instance | BindingFlags.DeclaredOnly);

            Assert.NotNull(typeof(SurveyShareController).GetCustomAttribute<AuthorizeAttribute>());
            Assert.Equal([nameof(SurveyShareController.Resolve)], actions.Where(method => method.GetCustomAttribute<AllowAnonymousAttribute>() is not null).Select(method => method.Name));
            Assert.Null(typeof(SurveyShareController).GetMethod(nameof(SurveyShareController.Resolve))!.GetCustomAttribute<DonorRoleAccessAttribute>());
            Assert.Equal([DonorRole.Donor], typeof(SurveyShareController).GetMethod(nameof(SurveyShareController.Open))!.GetCustomAttribute<DonorRoleAccessAttribute>()!.Roles);
            string[] adminActions = [nameof(SurveyShareController.GetDonors), nameof(SurveyShareController.GetGroups), nameof(SurveyShareController.Share)];
            Assert.All(adminActions, action => Assert.Equal([DonorRole.Admin], typeof(SurveyShareController).GetMethod(action)!.GetCustomAttribute<DonorRoleAccessAttribute>()!.Roles));
        }

        /// <summary>The writes are POSTs, the token is read from the body, and no input names the organisation, the sharer or a hash.</summary>
        [Fact]
        public void Writes_ArePostsWithTheTokenInTheBody()
        {
            Type[] inputs = [typeof(SurveyShareDTO), typeof(SurveySharePickerQueryDTO)];

            string[] writes = [nameof(SurveyShareController.Share), nameof(SurveyShareController.Resolve), nameof(SurveyShareController.Open)];
            Assert.All(writes, action => Assert.NotNull(typeof(SurveyShareController).GetMethod(action)!.GetCustomAttribute<HttpPostAttribute>()));
            Assert.NotNull(Assert.Single(typeof(SurveyShareController).GetMethod(nameof(SurveyShareController.Resolve))!.GetParameters()).GetCustomAttribute<FromBodyAttribute>());
            Assert.DoesNotContain(inputs.SelectMany(type => type.GetProperties()), property => property.Name is "OrgId" or "OrganizationId" or "SharedBy" or "TokenHash" or "UserId" or "Url" or "SurveyName");
        }

        /// <summary>Every action calls its service method and answers its status.</summary>
        /// <param name="status">The service status.</param>
        /// <param name="http">The HTTP status.</param>
        [Theory]
        [InlineData(ErrorCodes.Success, StatusCodes.Status200OK)]
        [InlineData(ErrorCodes.Created, StatusCodes.Status201Created)]
        [InlineData(ErrorCodes.NotFound, StatusCodes.Status404NotFound)]
        public async Task Actions_ServiceStatus_BecomesTheHttpStatus(int status, int http)
        {
            _service.Answer = new ResultArgs { StatusCode = status, StatusMessage = ErrorMessages.Success };
            var query = new SurveySharePickerQueryDTO { SurveyId = 4 };
            var token = new ShareTokenDTO { Token = "abc" };

            IActionResult[] results = [await Controller().GetDonors(query), await Controller().GetGroups(query), await Controller().Share(new SurveyShareDTO { SurveyId = 4, DonorIds = [7] }), await Controller().Resolve(token), await Controller().Open(token)];

            Assert.All(results, result => Assert.Equal(http, ActionResults.StatusOf(result)));
            Assert.Equal([nameof(ISurveyShareService.GetDonorsAsync), nameof(ISurveyShareService.GetGroupsAsync), nameof(ISurveyShareService.ShareAsync), nameof(ISurveyShareService.ResolveAsync), nameof(ISurveyShareService.OpenAsync)], _service.Calls);
            Assert.Same(token, _service.LastArguments[0]);
        }
    }
}
