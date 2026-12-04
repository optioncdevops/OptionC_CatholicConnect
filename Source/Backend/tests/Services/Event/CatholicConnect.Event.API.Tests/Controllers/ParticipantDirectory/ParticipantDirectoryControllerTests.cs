namespace CatholicConnect.Event.API.Tests.Controllers.ParticipantDirectory
{
    /// <summary>
    /// Tests for <see cref="ParticipantDirectoryController"/>: the class needs a token and the Participants right, the one action is a GET that calls its service method once with the
    /// bound query and maps the status of the ResultArgs to the HTTP answer; neither the query nor the result carries the organization or a password.
    /// </summary>
    public class ParticipantDirectoryControllerTests
    {
        private readonly FakeParticipantDirectoryService _service = new();

        private ParticipantDirectoryController Controller()
        {
            return new ParticipantDirectoryController(_service) { ControllerContext = new ControllerContext { HttpContext = new DefaultHttpContext() } };
        }

        [Fact]
        public void Class_RequiresATokenAndTheParticipantsRight()
        {
            Assert.NotNull(typeof(ParticipantDirectoryController).GetCustomAttribute<AuthorizeAttribute>());
            Assert.Null(typeof(ParticipantDirectoryController).GetCustomAttribute<AllowAnonymousAttribute>());
            Assert.Equal(EventFeature.Participants, typeof(ParticipantDirectoryController).GetCustomAttribute<FeatureAccessAttribute>()!.Feature);
            Assert.Equal(47, (int)EventFeature.Participants);
        }

        [Fact]
        public void Action_IsAGetAndTheOnlyAction()
        {
            Assert.Single(ActionResults.AttributesOf<HttpGetAttribute>(typeof(ParticipantDirectoryController), nameof(ParticipantDirectoryController.GetParticipants)));
            Assert.Single(typeof(ParticipantDirectoryController).GetMethods(BindingFlags.Public | BindingFlags.Instance | BindingFlags.DeclaredOnly));
        }

        [Fact]
        public void QueryAndResult_CarryNoOrganizationAndNoPassword()
        {
            string[] forbidden = ["ParishId", "OrgId", "OrganizationId", "UserId", "Password", "PasswordEncrypted"];
            foreach (var type in new[] { typeof(ParticipantDirectoryQueryDTO), typeof(ParticipantDirectoryResult) })
            {
                var names = type.GetProperties().Select(property => property.Name).ToList();
                Assert.Empty(names.Intersect(forbidden));
            }
        }

        [Fact]
        public async Task GetParticipants_ServiceSucceeds_ReturnsOkAndPassesTheQuery()
        {
            var query = new ParticipantDirectoryQueryDTO { Search = "an" };

            var result = await Controller().GetParticipants(query);

            Assert.Equal(StatusCodes.Status200OK, ActionResults.StatusOf(result));
            Assert.Equal([nameof(IParticipantDirectoryService.GetParticipantListAsync)], _service.Calls);
            Assert.Same(query, _service.LastArgument);
        }

        [Theory]
        [InlineData(ErrorCodes.UnAuthorized, StatusCodes.Status401Unauthorized)]
        [InlineData(ErrorCodes.InternalServerError, StatusCodes.Status500InternalServerError)]
        public async Task GetParticipants_ServiceRefuses_MapsTheStatus(int code, int http)
        {
            _service.Answer = new ResultArgs { StatusCode = code, StatusMessage = ErrorMessages.UnAuthorized };

            var result = await Controller().GetParticipants(new ParticipantDirectoryQueryDTO());

            Assert.Equal(http, ActionResults.StatusOf(result));
        }
    }
}
