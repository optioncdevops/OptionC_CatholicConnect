namespace CatholicConnect.Parish.API.Tests.Controllers.Eucharist
{
    /// <summary>
    /// Tests for <see cref="EucharistController"/>: the class is protected by the token and the Eucharist feature (10), the saves read a JSON body, each action calls its
    /// service method once with the request value (the member picker through the shared member service) and maps the status of the ResultArgs to the HTTP answer.
    /// </summary>
    public class EucharistControllerTests
    {
        private readonly FakeEucharistService _service = new();

        private readonly FakeSacramentMemberService _members = new();

        private EucharistController Controller()
        {
            return new EucharistController(_service, _members) { ControllerContext = new ControllerContext { HttpContext = new DefaultHttpContext() } };
        }

        [Fact]
        public void Class_RequiresATokenAndTheEucharistFeature()
        {
            Assert.NotNull(typeof(EucharistController).GetCustomAttribute<AuthorizeAttribute>());
            Assert.Equal(ParishFeature.Eucharist, typeof(EucharistController).GetCustomAttribute<FeatureAccessAttribute>()!.Feature);
        }

        [Fact]
        public void Actions_CarryTheirVerbs()
        {
            Assert.Single(ActionResults.AttributesOf<HttpGetAttribute>(typeof(EucharistController), nameof(EucharistController.GetEucharists)));
            Assert.Single(ActionResults.AttributesOf<HttpGetAttribute>(typeof(EucharistController), nameof(EucharistController.GetEucharist)));
            Assert.Single(ActionResults.AttributesOf<HttpGetAttribute>(typeof(EucharistController), nameof(EucharistController.GetEucharistOptions)));
            Assert.Single(ActionResults.AttributesOf<HttpGetAttribute>(typeof(EucharistController), nameof(EucharistController.SearchEucharistMembers)));
            Assert.Single(ActionResults.AttributesOf<HttpGetAttribute>(typeof(EucharistController), nameof(EucharistController.GetEucharistMember)));
            Assert.Single(ActionResults.AttributesOf<HttpGetAttribute>(typeof(EucharistController), nameof(EucharistController.GetEucharistCertificate)));
            Assert.Single(ActionResults.AttributesOf<HttpPostAttribute>(typeof(EucharistController), nameof(EucharistController.SaveEucharist)));
            Assert.Single(ActionResults.AttributesOf<HttpPutAttribute>(typeof(EucharistController), nameof(EucharistController.UpdateEucharist)));
            Assert.Single(ActionResults.AttributesOf<HttpDeleteAttribute>(typeof(EucharistController), nameof(EucharistController.DeleteEucharist)));
        }

        [Theory]
        [InlineData(nameof(EucharistController.SaveEucharist))]
        [InlineData(nameof(EucharistController.UpdateEucharist))]
        public void Saves_ReadTheirBodiesAsJson(string action)
        {
            var parameter = typeof(EucharistController).GetMethod(action)!.GetParameters().Single();

            Assert.NotNull(parameter.GetCustomAttribute<FromBodyAttribute>());
        }

        [Fact]
        public async Task GetEucharists_ServiceSucceeds_ReturnsTheStatusAndPassesTheValue()
        {
            var input = new SacramentQueryDTO();

            var result = await Controller().GetEucharists(input);

            Assert.Equal(StatusCodes.Status200OK, ActionResults.StatusOf(result));
            Assert.Equal([nameof(IEucharistService.GetEucharistListAsync)], _service.Calls);
            Assert.Same(input, _service.LastArgument);
        }

        [Fact]
        public async Task GetEucharist_ServiceSucceeds_ReturnsOkAndPassesTheId()
        {
            var result = await Controller().GetEucharist(7);

            Assert.Equal(StatusCodes.Status200OK, ActionResults.StatusOf(result));
            Assert.Equal([nameof(IEucharistService.GetEucharistByIdAsync)], _service.Calls);
            Assert.Equal(7, _service.LastArgument);
        }

        [Fact]
        public async Task GetEucharist_ServiceAnswersNotFound_Returns404()
        {
            _service.Answer = new ResultArgs { StatusCode = ErrorCodes.NotFound, StatusMessage = ErrorMessages.NoRecordFound };

            var result = await Controller().GetEucharist(7);

            Assert.Equal(StatusCodes.Status404NotFound, ActionResults.StatusOf(result));
        }

        [Fact]
        public async Task GetEucharistOptions_ServiceSucceeds_ReturnsOk()
        {
            var result = await Controller().GetEucharistOptions();

            Assert.Equal(StatusCodes.Status200OK, ActionResults.StatusOf(result));
            Assert.Equal([nameof(IEucharistService.GetOptionsAsync)], _service.Calls);
        }

        [Fact]
        public async Task SearchEucharistMembers_MemberServiceSucceeds_ReturnsOkAndPassesTheQuery()
        {
            var query = new SacramentMemberQueryDTO { Search = "Pl" };

            var result = await Controller().SearchEucharistMembers(query);

            Assert.Equal(StatusCodes.Status200OK, ActionResults.StatusOf(result));
            Assert.Equal([nameof(ISacramentMemberService.SearchMembersAsync)], _members.Calls);
            Assert.Same(query, _members.LastArgument);
            Assert.Empty(_service.Calls);
        }

        [Fact]
        public async Task SearchEucharistMembers_MemberServiceAnswersForbidden_Returns403()
        {
            _members.Answer = new ResultArgs { StatusCode = ErrorCodes.Forbidden, StatusMessage = ErrorMessages.Forbidden };

            var result = await Controller().SearchEucharistMembers(new SacramentMemberQueryDTO());

            Assert.Equal(StatusCodes.Status403Forbidden, ActionResults.StatusOf(result));
        }

        [Fact]
        public async Task GetEucharistMember_MemberServiceSucceeds_ReturnsOkAndPassesTheId()
        {
            var result = await Controller().GetEucharistMember(11);

            Assert.Equal(StatusCodes.Status200OK, ActionResults.StatusOf(result));
            Assert.Equal([nameof(ISacramentMemberService.GetMemberAsync)], _members.Calls);
            Assert.Equal(11, _members.LastArgument);
        }

        [Fact]
        public async Task GetEucharistCertificate_ServiceSucceeds_ReturnsOkAndPassesTheId()
        {
            var result = await Controller().GetEucharistCertificate(7);

            Assert.Equal(StatusCodes.Status200OK, ActionResults.StatusOf(result));
            Assert.Equal([nameof(IEucharistService.GetCertificateAsync)], _service.Calls);
            Assert.Equal(7, _service.LastArgument);
        }

        [Fact]
        public async Task GetEucharistCertificate_ServiceAnswersNotFound_Returns404()
        {
            _service.Answer = new ResultArgs { StatusCode = ErrorCodes.NotFound, StatusMessage = ErrorMessages.NoRecordFound };

            var result = await Controller().GetEucharistCertificate(7);

            Assert.Equal(StatusCodes.Status404NotFound, ActionResults.StatusOf(result));
        }

        [Fact]
        public async Task SaveEucharist_ServiceSucceeds_ReturnsTheStatusAndPassesTheValue()
        {
            _service.Answer = new ResultArgs { StatusCode = ErrorCodes.Created, StatusMessage = ErrorMessages.Success };
            var input = new EucharistDTO { FirstName = "Anna" };

            var result = await Controller().SaveEucharist(input);

            Assert.Equal(StatusCodes.Status201Created, ActionResults.StatusOf(result));
            Assert.Equal([nameof(IEucharistService.AddEucharistAsync)], _service.Calls);
            Assert.Same(input, _service.LastArgument);
        }

        [Fact]
        public async Task SaveEucharist_ServiceAnswersConflict_Returns409()
        {
            _service.Answer = new ResultArgs { StatusCode = ErrorCodes.Conflict, StatusMessage = ErrorMessages.Success };

            var result = await Controller().SaveEucharist(new EucharistDTO());

            Assert.Equal(StatusCodes.Status409Conflict, ActionResults.StatusOf(result));
        }

        [Fact]
        public async Task UpdateEucharist_ServiceSucceeds_ReturnsTheStatusAndPassesTheValue()
        {
            var input = new EucharistUpdateDTO { Id = 7 };

            var result = await Controller().UpdateEucharist(input);

            Assert.Equal(StatusCodes.Status200OK, ActionResults.StatusOf(result));
            Assert.Equal([nameof(IEucharistService.UpdateEucharistAsync)], _service.Calls);
            Assert.Same(input, _service.LastArgument);
        }

        [Fact]
        public async Task UpdateEucharist_ServiceAnswersUnprocessable_Returns422()
        {
            _service.Answer = new ResultArgs { StatusCode = ErrorCodes.UnprocessableEntity, StatusMessage = ErrorMessages.Success };

            var result = await Controller().UpdateEucharist(new EucharistUpdateDTO { Id = 7 });

            Assert.Equal(StatusCodes.Status422UnprocessableEntity, ActionResults.StatusOf(result));
        }

        [Fact]
        public async Task DeleteEucharist_ServiceSucceeds_ReturnsOkAndPassesTheId()
        {
            var result = await Controller().DeleteEucharist(7);

            Assert.Equal(StatusCodes.Status200OK, ActionResults.StatusOf(result));
            Assert.Equal([nameof(IEucharistService.DeleteEucharistAsync)], _service.Calls);
            Assert.Equal(7, _service.LastArgument);
        }

        [Fact]
        public async Task DeleteEucharist_ServiceAnswersNotFound_Returns404()
        {
            _service.Answer = new ResultArgs { StatusCode = ErrorCodes.NotFound, StatusMessage = ErrorMessages.NoRecordFound };

            var result = await Controller().DeleteEucharist(7);

            Assert.Equal(StatusCodes.Status404NotFound, ActionResults.StatusOf(result));
        }
    }
}
