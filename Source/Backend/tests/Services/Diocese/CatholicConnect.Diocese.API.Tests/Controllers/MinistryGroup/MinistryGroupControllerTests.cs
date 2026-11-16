namespace CatholicConnect.Diocese.API.Tests.Controllers.MinistryGroup
{
    /// <summary>
    /// Tests for <see cref="MinistryGroupController"/>: token and feature right required, every action is a read, calls its service method once with the bound value and maps the status of
    /// the ResultArgs to the HTTP answer. There is no write action and no action takes the person: the person is the signed-in user.
    /// </summary>
    public class MinistryGroupControllerTests
    {
        private readonly FakeMinistryGroupService _service = new();

        [Fact]
        public void Class_RequiresATokenAndTheGroupsFeature()
        {
            Assert.NotNull(typeof(MinistryGroupController).GetCustomAttribute<AuthorizeAttribute>());
            Assert.Equal(DioceseFeature.Groups, typeof(MinistryGroupController).GetCustomAttribute<FeatureAccessAttribute>()!.Feature);
            Assert.Equal(39, (int)DioceseFeature.Groups);
        }

        [Fact]
        public void Controller_EveryActionIsAGetAndNoParameterIsAPerson()
        {
            var methods = typeof(MinistryGroupController).GetMethods(BindingFlags.Public | BindingFlags.Instance | BindingFlags.DeclaredOnly);

            Assert.Equal(5, methods.Length);
            Assert.All(methods, method => Assert.Contains(method.GetCustomAttributes(), attribute => attribute is HttpGetAttribute));
            Assert.DoesNotContain(methods.SelectMany(method => method.GetParameters()), parameter => parameter.Name is "userId" or "callerId" or "personId");
            Assert.DoesNotContain(typeof(MinistryGroupQueryDTO).GetProperties(), property => property.Name is "UserId" or "CallerId" or "PersonId");
            Assert.DoesNotContain(typeof(MinistryGroupDetailQueryDTO).GetProperties(), property => property.Name is "UserId" or "CallerId" or "PersonId");
        }

        [Fact]
        public async Task GetMyGroups_ServiceSucceeds_ReturnsOkAndPassesTheQuery()
        {
            var query = new MinistryGroupQueryDTO { PageNumber = 2 };

            var result = await new MinistryGroupController(_service).GetMyGroups(query);

            Assert.Equal(StatusCodes.Status200OK, ActionResults.StatusOf(result));
            Assert.Equal([nameof(IMinistryGroupService.GetMyGroupsAsync)], _service.Calls);
            Assert.Same(query, _service.LastArgument);
        }

        [Fact]
        public async Task GetGroup_ServiceAnswersNotFound_Returns404()
        {
            _service.Answer = new ResultArgs { StatusCode = ErrorCodes.NotFound, StatusMessage = ErrorMessages.NoRecordFound };

            var result = await new MinistryGroupController(_service).GetGroup(5);

            Assert.Equal(StatusCodes.Status404NotFound, ActionResults.StatusOf(result));
            Assert.Equal([nameof(IMinistryGroupService.GetGroupAsync)], _service.Calls);
            Assert.Equal(5, _service.LastArgument);
        }

        [Fact]
        public async Task GetGroupMembers_PassesTheQuery()
        {
            var query = new MinistryGroupDetailQueryDTO { MinistryId = 5 };

            var result = await new MinistryGroupController(_service).GetGroupMembers(query);

            Assert.Equal(StatusCodes.Status200OK, ActionResults.StatusOf(result));
            Assert.Equal([nameof(IMinistryGroupService.GetMembersAsync)], _service.Calls);
            Assert.Same(query, _service.LastArgument);
        }

        [Fact]
        public async Task GetGroupActivities_PassesTheQuery()
        {
            var query = new MinistryGroupDetailQueryDTO { MinistryId = 5 };

            var result = await new MinistryGroupController(_service).GetGroupActivities(query);

            Assert.Equal(StatusCodes.Status200OK, ActionResults.StatusOf(result));
            Assert.Equal([nameof(IMinistryGroupService.GetActivitiesAsync)], _service.Calls);
            Assert.Same(query, _service.LastArgument);
        }

        [Fact]
        public async Task GetGroupMeetings_PassesTheQuery()
        {
            var query = new MinistryGroupDetailQueryDTO { MinistryId = 5 };

            var result = await new MinistryGroupController(_service).GetGroupMeetings(query);

            Assert.Equal(StatusCodes.Status200OK, ActionResults.StatusOf(result));
            Assert.Equal([nameof(IMinistryGroupService.GetMeetingsAsync)], _service.Calls);
            Assert.Same(query, _service.LastArgument);
        }

        [Fact]
        public async Task GetMyGroups_ServiceAnswersForbidden_Returns403()
        {
            _service.Answer = new ResultArgs { StatusCode = ErrorCodes.Forbidden, StatusMessage = ErrorMessages.Forbidden };

            var result = await new MinistryGroupController(_service).GetMyGroups(new MinistryGroupQueryDTO());

            Assert.Equal(StatusCodes.Status403Forbidden, ActionResults.StatusOf(result));
        }
    }
}
