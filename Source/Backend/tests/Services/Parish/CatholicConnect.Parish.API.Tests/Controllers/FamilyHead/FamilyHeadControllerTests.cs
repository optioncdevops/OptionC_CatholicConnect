namespace CatholicConnect.Parish.API.Tests.Controllers.FamilyHead
{
    /// <summary>
    /// Tests for <see cref="FamilyHeadController"/>: the class is protected by the token and the Families feature, each action carries its verb, calls its
    /// service method once with the request values and maps the status of the ResultArgs to the HTTP answer.
    /// </summary>
    public class FamilyHeadControllerTests
    {
        private readonly FakeFamilyHeadService _service = new();

        private FamilyHeadController Controller()
        {
            return new FamilyHeadController(_service) { ControllerContext = new ControllerContext { HttpContext = new DefaultHttpContext() } };
        }

        [Fact]
        public void Class_RequiresATokenAndTheFamiliesFeature()
        {
            Assert.NotNull(typeof(FamilyHeadController).GetCustomAttribute<AuthorizeAttribute>());
            Assert.Equal(ParishFeature.Families, typeof(FamilyHeadController).GetCustomAttribute<FeatureAccessAttribute>()!.Feature);
        }

        [Fact]
        public void Actions_CarryTheirVerbs()
        {
            Assert.Single(ActionResults.AttributesOf<HttpGetAttribute>(typeof(FamilyHeadController), nameof(FamilyHeadController.GetFamilyHeadCandidates)));
            Assert.Single(ActionResults.AttributesOf<HttpGetAttribute>(typeof(FamilyHeadController), nameof(FamilyHeadController.GetFamilyHeadHistory)));
            Assert.Single(ActionResults.AttributesOf<HttpGetAttribute>(typeof(FamilyHeadController), nameof(FamilyHeadController.GetFamilyHeadIssues)));
            Assert.Single(ActionResults.AttributesOf<HttpPostAttribute>(typeof(FamilyHeadController), nameof(FamilyHeadController.ChangeFamilyHead)));
        }

        [Fact]
        public async Task GetFamilyHeadCandidates_ServiceSucceeds_ReturnsOkAndPassesTheFamily()
        {
            var result = await Controller().GetFamilyHeadCandidates(6);

            Assert.Equal(StatusCodes.Status200OK, ActionResults.StatusOf(result));
            Assert.Equal([nameof(IFamilyHeadService.GetCandidatesAsync)], _service.Calls);
            Assert.Equal(6, _service.LastArgument);
        }

        [Fact]
        public async Task GetFamilyHeadHistory_ServiceSucceeds_ReturnsOkAndPassesTheFamily()
        {
            var result = await Controller().GetFamilyHeadHistory(6);

            Assert.Equal(StatusCodes.Status200OK, ActionResults.StatusOf(result));
            Assert.Equal([nameof(IFamilyHeadService.GetHistoryAsync)], _service.Calls);
            Assert.Equal(6, _service.LastArgument);
        }

        [Fact]
        public async Task GetFamilyHeadIssues_ServiceSucceeds_ReturnsOkAndPassesTheQuery()
        {
            var query = new FamilyHeadIssueQueryDTO { IssueType = (byte)FamilyHeadIssueType.HeadUnderAge };

            var result = await Controller().GetFamilyHeadIssues(query);

            Assert.Equal(StatusCodes.Status200OK, ActionResults.StatusOf(result));
            Assert.Equal([nameof(IFamilyHeadService.GetIssuesAsync)], _service.Calls);
            Assert.Same(query, _service.LastArgument);
        }

        [Fact]
        public async Task ChangeFamilyHead_ServiceSucceeds_ReturnsOkAndPassesTheBody()
        {
            var input = new FamilyHeadChangeDTO { FamilyId = 6, MemberId = 4, EffectiveOn = new DateTime(2026, 12, 1, 0, 0, 0, DateTimeKind.Utc), Reason = "The father moved away." };

            var result = await Controller().ChangeFamilyHead(input);

            Assert.Equal(StatusCodes.Status200OK, ActionResults.StatusOf(result));
            Assert.Equal([nameof(IFamilyHeadService.ChangeHeadAsync)], _service.Calls);
            Assert.Same(input, _service.LastArgument);
        }

        [Fact]
        public async Task ChangeFamilyHead_ServiceAnswersNotFound_Returns404()
        {
            _service.Answer = new ResultArgs { StatusCode = ErrorCodes.NotFound, StatusMessage = ErrorMessages.NoRecordFound };

            var result = await Controller().ChangeFamilyHead(new FamilyHeadChangeDTO());

            Assert.Equal(StatusCodes.Status404NotFound, ActionResults.StatusOf(result));
        }

        [Fact]
        public async Task ChangeFamilyHead_ServiceAnswersUnprocessable_Returns422WithTheBody()
        {
            _service.Answer = new ResultArgs { StatusCode = ErrorCodes.UnprocessableEntity, StatusMessage = ParishMessages.HeadNotEligible };

            var result = await Controller().ChangeFamilyHead(new FamilyHeadChangeDTO());

            Assert.Equal(StatusCodes.Status422UnprocessableEntity, ActionResults.StatusOf(result));
        }
    }
}
