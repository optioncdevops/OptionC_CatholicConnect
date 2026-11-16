namespace CatholicConnect.Parish.API.Tests.Controllers.Confirmation
{
    /// <summary>
    /// Tests for <see cref="ConfirmationController"/>: the class is protected by the token and the Confirmation feature (11), the saves read a JSON body, each action calls its
    /// service method once with the request value (the member picker through the shared member service) and maps the status of the ResultArgs to the HTTP answer.
    /// </summary>
    public class ConfirmationControllerTests
    {
        private readonly FakeConfirmationService _service = new();

        private readonly FakeSacramentMemberService _members = new();

        private ConfirmationController Controller()
        {
            return new ConfirmationController(_service, _members) { ControllerContext = new ControllerContext { HttpContext = new DefaultHttpContext() } };
        }

        [Fact]
        public void Class_RequiresATokenAndTheConfirmationFeature()
        {
            Assert.NotNull(typeof(ConfirmationController).GetCustomAttribute<AuthorizeAttribute>());
            Assert.Equal(ParishFeature.Confirmation, typeof(ConfirmationController).GetCustomAttribute<FeatureAccessAttribute>()!.Feature);
        }

        [Fact]
        public void Actions_CarryTheirVerbs()
        {
            Assert.Single(ActionResults.AttributesOf<HttpGetAttribute>(typeof(ConfirmationController), nameof(ConfirmationController.GetConfirmations)));
            Assert.Single(ActionResults.AttributesOf<HttpGetAttribute>(typeof(ConfirmationController), nameof(ConfirmationController.GetConfirmation)));
            Assert.Single(ActionResults.AttributesOf<HttpGetAttribute>(typeof(ConfirmationController), nameof(ConfirmationController.GetConfirmationOptions)));
            Assert.Single(ActionResults.AttributesOf<HttpGetAttribute>(typeof(ConfirmationController), nameof(ConfirmationController.SearchConfirmationMembers)));
            Assert.Single(ActionResults.AttributesOf<HttpGetAttribute>(typeof(ConfirmationController), nameof(ConfirmationController.GetConfirmationMember)));
            Assert.Single(ActionResults.AttributesOf<HttpGetAttribute>(typeof(ConfirmationController), nameof(ConfirmationController.GetConfirmationCertificate)));
            Assert.Single(ActionResults.AttributesOf<HttpPostAttribute>(typeof(ConfirmationController), nameof(ConfirmationController.SaveConfirmation)));
            Assert.Single(ActionResults.AttributesOf<HttpPutAttribute>(typeof(ConfirmationController), nameof(ConfirmationController.UpdateConfirmation)));
            Assert.Single(ActionResults.AttributesOf<HttpDeleteAttribute>(typeof(ConfirmationController), nameof(ConfirmationController.DeleteConfirmation)));
        }

        [Theory]
        [InlineData(nameof(ConfirmationController.SaveConfirmation))]
        [InlineData(nameof(ConfirmationController.UpdateConfirmation))]
        public void Saves_ReadTheirBodiesAsJson(string action)
        {
            var parameter = typeof(ConfirmationController).GetMethod(action)!.GetParameters().Single();

            Assert.NotNull(parameter.GetCustomAttribute<FromBodyAttribute>());
        }

        [Fact]
        public async Task GetConfirmations_ServiceSucceeds_ReturnsTheStatusAndPassesTheValue()
        {
            var input = new SacramentQueryDTO();

            var result = await Controller().GetConfirmations(input);

            Assert.Equal(StatusCodes.Status200OK, ActionResults.StatusOf(result));
            Assert.Equal([nameof(IConfirmationService.GetConfirmationListAsync)], _service.Calls);
            Assert.Same(input, _service.LastArgument);
        }

        [Fact]
        public async Task GetConfirmation_ServiceSucceeds_ReturnsOkAndPassesTheId()
        {
            var result = await Controller().GetConfirmation(7);

            Assert.Equal(StatusCodes.Status200OK, ActionResults.StatusOf(result));
            Assert.Equal([nameof(IConfirmationService.GetConfirmationByIdAsync)], _service.Calls);
            Assert.Equal(7, _service.LastArgument);
        }

        [Fact]
        public async Task GetConfirmation_ServiceAnswersNotFound_Returns404()
        {
            _service.Answer = new ResultArgs { StatusCode = ErrorCodes.NotFound, StatusMessage = ErrorMessages.NoRecordFound };

            var result = await Controller().GetConfirmation(7);

            Assert.Equal(StatusCodes.Status404NotFound, ActionResults.StatusOf(result));
        }

        [Fact]
        public async Task GetConfirmationOptions_ServiceSucceeds_ReturnsOk()
        {
            var result = await Controller().GetConfirmationOptions();

            Assert.Equal(StatusCodes.Status200OK, ActionResults.StatusOf(result));
            Assert.Equal([nameof(IConfirmationService.GetOptionsAsync)], _service.Calls);
        }

        [Fact]
        public async Task SearchConfirmationMembers_MemberServiceSucceeds_ReturnsOkAndPassesTheQuery()
        {
            var query = new SacramentMemberQueryDTO { Search = "Pl" };

            var result = await Controller().SearchConfirmationMembers(query);

            Assert.Equal(StatusCodes.Status200OK, ActionResults.StatusOf(result));
            Assert.Equal([nameof(ISacramentMemberService.SearchMembersAsync)], _members.Calls);
            Assert.Same(query, _members.LastArgument);
            Assert.Empty(_service.Calls);
        }

        [Fact]
        public async Task SearchConfirmationMembers_MemberServiceAnswersForbidden_Returns403()
        {
            _members.Answer = new ResultArgs { StatusCode = ErrorCodes.Forbidden, StatusMessage = ErrorMessages.Forbidden };

            var result = await Controller().SearchConfirmationMembers(new SacramentMemberQueryDTO());

            Assert.Equal(StatusCodes.Status403Forbidden, ActionResults.StatusOf(result));
        }

        [Fact]
        public async Task GetConfirmationMember_MemberServiceSucceeds_ReturnsOkAndPassesTheId()
        {
            var result = await Controller().GetConfirmationMember(11);

            Assert.Equal(StatusCodes.Status200OK, ActionResults.StatusOf(result));
            Assert.Equal([nameof(ISacramentMemberService.GetMemberAsync)], _members.Calls);
            Assert.Equal(11, _members.LastArgument);
        }

        [Fact]
        public async Task GetConfirmationCertificate_ServiceSucceeds_ReturnsOkAndPassesTheId()
        {
            var result = await Controller().GetConfirmationCertificate(7);

            Assert.Equal(StatusCodes.Status200OK, ActionResults.StatusOf(result));
            Assert.Equal([nameof(IConfirmationService.GetCertificateAsync)], _service.Calls);
            Assert.Equal(7, _service.LastArgument);
        }

        [Fact]
        public async Task GetConfirmationCertificate_ServiceAnswersNotFound_Returns404()
        {
            _service.Answer = new ResultArgs { StatusCode = ErrorCodes.NotFound, StatusMessage = ErrorMessages.NoRecordFound };

            var result = await Controller().GetConfirmationCertificate(7);

            Assert.Equal(StatusCodes.Status404NotFound, ActionResults.StatusOf(result));
        }

        [Fact]
        public async Task SaveConfirmation_ServiceSucceeds_ReturnsTheStatusAndPassesTheValue()
        {
            _service.Answer = new ResultArgs { StatusCode = ErrorCodes.Created, StatusMessage = ErrorMessages.Success };
            var input = new ConfirmationDTO { FirstName = "Anna" };

            var result = await Controller().SaveConfirmation(input);

            Assert.Equal(StatusCodes.Status201Created, ActionResults.StatusOf(result));
            Assert.Equal([nameof(IConfirmationService.AddConfirmationAsync)], _service.Calls);
            Assert.Same(input, _service.LastArgument);
        }

        [Fact]
        public async Task SaveConfirmation_ServiceAnswersConflict_Returns409()
        {
            _service.Answer = new ResultArgs { StatusCode = ErrorCodes.Conflict, StatusMessage = ErrorMessages.Success };

            var result = await Controller().SaveConfirmation(new ConfirmationDTO());

            Assert.Equal(StatusCodes.Status409Conflict, ActionResults.StatusOf(result));
        }

        [Fact]
        public async Task UpdateConfirmation_ServiceSucceeds_ReturnsTheStatusAndPassesTheValue()
        {
            var input = new ConfirmationUpdateDTO { Id = 7 };

            var result = await Controller().UpdateConfirmation(input);

            Assert.Equal(StatusCodes.Status200OK, ActionResults.StatusOf(result));
            Assert.Equal([nameof(IConfirmationService.UpdateConfirmationAsync)], _service.Calls);
            Assert.Same(input, _service.LastArgument);
        }

        [Fact]
        public async Task UpdateConfirmation_ServiceAnswersUnprocessable_Returns422()
        {
            _service.Answer = new ResultArgs { StatusCode = ErrorCodes.UnprocessableEntity, StatusMessage = ErrorMessages.Success };

            var result = await Controller().UpdateConfirmation(new ConfirmationUpdateDTO { Id = 7 });

            Assert.Equal(StatusCodes.Status422UnprocessableEntity, ActionResults.StatusOf(result));
        }

        [Fact]
        public async Task DeleteConfirmation_ServiceSucceeds_ReturnsOkAndPassesTheId()
        {
            var result = await Controller().DeleteConfirmation(7);

            Assert.Equal(StatusCodes.Status200OK, ActionResults.StatusOf(result));
            Assert.Equal([nameof(IConfirmationService.DeleteConfirmationAsync)], _service.Calls);
            Assert.Equal(7, _service.LastArgument);
        }

        [Fact]
        public async Task DeleteConfirmation_ServiceAnswersNotFound_Returns404()
        {
            _service.Answer = new ResultArgs { StatusCode = ErrorCodes.NotFound, StatusMessage = ErrorMessages.NoRecordFound };

            var result = await Controller().DeleteConfirmation(7);

            Assert.Equal(StatusCodes.Status404NotFound, ActionResults.StatusOf(result));
        }
    }
}
