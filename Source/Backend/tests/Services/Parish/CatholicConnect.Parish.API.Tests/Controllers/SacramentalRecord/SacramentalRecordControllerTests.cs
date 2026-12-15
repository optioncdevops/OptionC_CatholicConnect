namespace CatholicConnect.Parish.API.Tests.Controllers.SacramentalRecord
{
    /// <summary>
    /// Tests for <see cref="SacramentalRecordController"/>: the class is protected by the token and the Sacramental Records feature, each action is a GET that
    /// calls its service method once with the request values and maps the status of the ResultArgs to the HTTP answer.
    /// </summary>
    public class SacramentalRecordControllerTests
    {
        private readonly FakeSacramentalRecordService _service = new();

        private SacramentalRecordController Controller()
        {
            return new SacramentalRecordController(_service) { ControllerContext = new ControllerContext { HttpContext = new DefaultHttpContext() } };
        }

        [Fact]
        public void Class_RequiresATokenAndTheSacramentalRecordsFeature()
        {
            Assert.NotNull(typeof(SacramentalRecordController).GetCustomAttribute<AuthorizeAttribute>());
            Assert.Equal(ParishFeature.SacramentalRecords, typeof(SacramentalRecordController).GetCustomAttribute<FeatureAccessAttribute>()!.Feature);
        }

        [Fact]
        public void Actions_AreGets()
        {
            Assert.Single(ActionResults.AttributesOf<HttpGetAttribute>(typeof(SacramentalRecordController), nameof(SacramentalRecordController.GetMySacramentalRecordMembers)));
            Assert.Single(ActionResults.AttributesOf<HttpGetAttribute>(typeof(SacramentalRecordController), nameof(SacramentalRecordController.GetMySacramentalRecords)));
            Assert.Single(ActionResults.AttributesOf<HttpGetAttribute>(typeof(SacramentalRecordController), nameof(SacramentalRecordController.GetMySacramentStatus)));
        }

        [Fact]
        public async Task GetMySacramentalRecordMembers_ServiceSucceeds_ReturnsOk()
        {
            var result = await Controller().GetMySacramentalRecordMembers();

            Assert.Equal(StatusCodes.Status200OK, ActionResults.StatusOf(result));
            Assert.Equal([nameof(ISacramentalRecordService.GetViewableMembersAsync)], _service.Calls);
        }

        [Fact]
        public async Task GetMySacramentalRecordMembers_NoMember_Returns404()
        {
            _service.Answer = new ResultArgs { StatusCode = ErrorCodes.NotFound, StatusMessage = ParishMessages.MemberPortalNotAMember };

            var result = await Controller().GetMySacramentalRecordMembers();

            Assert.Equal(StatusCodes.Status404NotFound, ActionResults.StatusOf(result));
        }

        [Fact]
        public async Task GetMySacramentalRecords_ServiceSucceeds_ReturnsOkAndPassesTheFilter()
        {
            var query = new SacramentalRecordQueryDTO { MemberId = 4 };

            var result = await Controller().GetMySacramentalRecords(query);

            Assert.Equal(StatusCodes.Status200OK, ActionResults.StatusOf(result));
            Assert.Equal([nameof(ISacramentalRecordService.GetRecordsAsync)], _service.Calls);
            Assert.Same(query, _service.LastArgument);
        }

        /// <summary>The sacrament status answers 200 and calls its service method once.</summary>
        /// <returns>A task.</returns>
        [Fact]
        public async Task GetMySacramentStatus_ServiceSucceeds_ReturnsOk()
        {
            var result = await Controller().GetMySacramentStatus();

            Assert.Equal(StatusCodes.Status200OK, ActionResults.StatusOf(result));
            Assert.Equal([nameof(ISacramentalRecordService.GetSacramentStatusAsync)], _service.Calls);
        }

        /// <summary>An account without a member answers 404.</summary>
        /// <returns>A task.</returns>
        [Fact]
        public async Task GetMySacramentStatus_NoMember_Returns404()
        {
            _service.Answer = new ResultArgs { StatusCode = ErrorCodes.NotFound, StatusMessage = ParishMessages.MemberPortalNotAMember };

            var result = await Controller().GetMySacramentStatus();

            Assert.Equal(StatusCodes.Status404NotFound, ActionResults.StatusOf(result));
        }
    }
}
