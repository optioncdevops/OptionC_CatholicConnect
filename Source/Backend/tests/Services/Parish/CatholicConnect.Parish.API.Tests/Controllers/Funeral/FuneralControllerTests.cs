namespace CatholicConnect.Parish.API.Tests.Controllers.Funeral
{
    /// <summary>
    /// Tests for <see cref="FuneralController"/>: the class is protected by the token and the Funeral feature (10), the saves read a JSON body, each action calls its
    /// service method once with the request value (the member picker through the shared member service) and maps the status of the ResultArgs to the HTTP answer.
    /// </summary>
    public class FuneralControllerTests
    {
        private readonly FakeFuneralService _service = new();

        private readonly FakeSacramentMemberService _members = new();

        private FuneralController Controller()
        {
            return new FuneralController(_service, _members) { ControllerContext = new ControllerContext { HttpContext = new DefaultHttpContext() } };
        }

        [Fact]
        public void Class_RequiresATokenAndTheFuneralFeature()
        {
            Assert.NotNull(typeof(FuneralController).GetCustomAttribute<AuthorizeAttribute>());
            Assert.Equal(ParishFeature.Funerals, typeof(FuneralController).GetCustomAttribute<FeatureAccessAttribute>()!.Feature);
        }

        [Fact]
        public void Actions_CarryTheirVerbs()
        {
            Assert.Single(ActionResults.AttributesOf<HttpGetAttribute>(typeof(FuneralController), nameof(FuneralController.GetFunerals)));
            Assert.Single(ActionResults.AttributesOf<HttpGetAttribute>(typeof(FuneralController), nameof(FuneralController.GetFuneral)));
            Assert.Single(ActionResults.AttributesOf<HttpGetAttribute>(typeof(FuneralController), nameof(FuneralController.GetFuneralOptions)));
            Assert.Single(ActionResults.AttributesOf<HttpGetAttribute>(typeof(FuneralController), nameof(FuneralController.SearchFuneralMembers)));
            Assert.Single(ActionResults.AttributesOf<HttpGetAttribute>(typeof(FuneralController), nameof(FuneralController.GetFuneralMember)));
            Assert.Single(ActionResults.AttributesOf<HttpGetAttribute>(typeof(FuneralController), nameof(FuneralController.GetFuneralCertificate)));
            Assert.Single(ActionResults.AttributesOf<HttpPostAttribute>(typeof(FuneralController), nameof(FuneralController.SaveFuneral)));
            Assert.Single(ActionResults.AttributesOf<HttpPutAttribute>(typeof(FuneralController), nameof(FuneralController.UpdateFuneral)));
            Assert.Single(ActionResults.AttributesOf<HttpDeleteAttribute>(typeof(FuneralController), nameof(FuneralController.DeleteFuneral)));
        }

        [Theory]
        [InlineData(nameof(FuneralController.SaveFuneral))]
        [InlineData(nameof(FuneralController.UpdateFuneral))]
        public void Saves_ReadTheirBodiesAsJson(string action)
        {
            var parameter = typeof(FuneralController).GetMethod(action)!.GetParameters().Single();

            Assert.NotNull(parameter.GetCustomAttribute<FromBodyAttribute>());
        }

        [Fact]
        public async Task GetFunerals_ServiceSucceeds_ReturnsTheStatusAndPassesTheValue()
        {
            var input = new SacramentQueryDTO();

            var result = await Controller().GetFunerals(input);

            Assert.Equal(StatusCodes.Status200OK, ActionResults.StatusOf(result));
            Assert.Equal([nameof(IFuneralService.GetFuneralListAsync)], _service.Calls);
            Assert.Same(input, _service.LastArgument);
        }

        [Fact]
        public async Task GetFuneral_ServiceSucceeds_ReturnsOkAndPassesTheId()
        {
            var result = await Controller().GetFuneral(7);

            Assert.Equal(StatusCodes.Status200OK, ActionResults.StatusOf(result));
            Assert.Equal([nameof(IFuneralService.GetFuneralByIdAsync)], _service.Calls);
            Assert.Equal(7, _service.LastArgument);
        }

        [Fact]
        public async Task GetFuneral_ServiceAnswersNotFound_Returns404()
        {
            _service.Answer = new ResultArgs { StatusCode = ErrorCodes.NotFound, StatusMessage = ErrorMessages.NoRecordFound };

            var result = await Controller().GetFuneral(7);

            Assert.Equal(StatusCodes.Status404NotFound, ActionResults.StatusOf(result));
        }

        [Fact]
        public async Task GetFuneralOptions_ServiceSucceeds_ReturnsOk()
        {
            var result = await Controller().GetFuneralOptions();

            Assert.Equal(StatusCodes.Status200OK, ActionResults.StatusOf(result));
            Assert.Equal([nameof(IFuneralService.GetOptionsAsync)], _service.Calls);
        }

        [Fact]
        public async Task SearchFuneralMembers_MemberServiceSucceeds_ReturnsOkAndPassesTheQuery()
        {
            var query = new SacramentMemberQueryDTO { Search = "Pl" };

            var result = await Controller().SearchFuneralMembers(query);

            Assert.Equal(StatusCodes.Status200OK, ActionResults.StatusOf(result));
            Assert.Equal([nameof(ISacramentMemberService.SearchMembersAsync)], _members.Calls);
            Assert.Same(query, _members.LastArgument);
            Assert.Empty(_service.Calls);
        }

        [Fact]
        public async Task SearchFuneralMembers_MemberServiceAnswersForbidden_Returns403()
        {
            _members.Answer = new ResultArgs { StatusCode = ErrorCodes.Forbidden, StatusMessage = ErrorMessages.Forbidden };

            var result = await Controller().SearchFuneralMembers(new SacramentMemberQueryDTO());

            Assert.Equal(StatusCodes.Status403Forbidden, ActionResults.StatusOf(result));
        }

        [Fact]
        public async Task GetFuneralMember_MemberServiceSucceeds_ReturnsOkAndPassesTheId()
        {
            var result = await Controller().GetFuneralMember(11);

            Assert.Equal(StatusCodes.Status200OK, ActionResults.StatusOf(result));
            Assert.Equal([nameof(ISacramentMemberService.GetMemberAsync)], _members.Calls);
            Assert.Equal(11, _members.LastArgument);
        }

        [Fact]
        public async Task GetFuneralCertificate_ServiceSucceeds_ReturnsOkAndPassesTheId()
        {
            var result = await Controller().GetFuneralCertificate(7);

            Assert.Equal(StatusCodes.Status200OK, ActionResults.StatusOf(result));
            Assert.Equal([nameof(IFuneralService.GetCertificateAsync)], _service.Calls);
            Assert.Equal(7, _service.LastArgument);
        }

        [Fact]
        public async Task GetFuneralCertificate_ServiceAnswersNotFound_Returns404()
        {
            _service.Answer = new ResultArgs { StatusCode = ErrorCodes.NotFound, StatusMessage = ErrorMessages.NoRecordFound };

            var result = await Controller().GetFuneralCertificate(7);

            Assert.Equal(StatusCodes.Status404NotFound, ActionResults.StatusOf(result));
        }

        [Fact]
        public async Task SaveFuneral_ServiceSucceeds_ReturnsTheStatusAndPassesTheValue()
        {
            _service.Answer = new ResultArgs { StatusCode = ErrorCodes.Created, StatusMessage = ErrorMessages.Success };
            var input = new FuneralDTO { FirstName = "Anna" };

            var result = await Controller().SaveFuneral(input);

            Assert.Equal(StatusCodes.Status201Created, ActionResults.StatusOf(result));
            Assert.Equal([nameof(IFuneralService.AddFuneralAsync)], _service.Calls);
            Assert.Same(input, _service.LastArgument);
        }

        [Fact]
        public async Task SaveFuneral_ServiceAnswersConflict_Returns409()
        {
            _service.Answer = new ResultArgs { StatusCode = ErrorCodes.Conflict, StatusMessage = ErrorMessages.Success };

            var result = await Controller().SaveFuneral(new FuneralDTO());

            Assert.Equal(StatusCodes.Status409Conflict, ActionResults.StatusOf(result));
        }

        [Fact]
        public async Task UpdateFuneral_ServiceSucceeds_ReturnsTheStatusAndPassesTheValue()
        {
            var input = new FuneralUpdateDTO { Id = 7 };

            var result = await Controller().UpdateFuneral(input);

            Assert.Equal(StatusCodes.Status200OK, ActionResults.StatusOf(result));
            Assert.Equal([nameof(IFuneralService.UpdateFuneralAsync)], _service.Calls);
            Assert.Same(input, _service.LastArgument);
        }

        [Fact]
        public async Task UpdateFuneral_ServiceAnswersUnprocessable_Returns422()
        {
            _service.Answer = new ResultArgs { StatusCode = ErrorCodes.UnprocessableEntity, StatusMessage = ErrorMessages.Success };

            var result = await Controller().UpdateFuneral(new FuneralUpdateDTO { Id = 7 });

            Assert.Equal(StatusCodes.Status422UnprocessableEntity, ActionResults.StatusOf(result));
        }

        [Fact]
        public async Task DeleteFuneral_ServiceSucceeds_ReturnsOkAndPassesTheId()
        {
            var result = await Controller().DeleteFuneral(7);

            Assert.Equal(StatusCodes.Status200OK, ActionResults.StatusOf(result));
            Assert.Equal([nameof(IFuneralService.DeleteFuneralAsync)], _service.Calls);
            Assert.Equal(7, _service.LastArgument);
        }

        [Fact]
        public async Task DeleteFuneral_ServiceAnswersNotFound_Returns404()
        {
            _service.Answer = new ResultArgs { StatusCode = ErrorCodes.NotFound, StatusMessage = ErrorMessages.NoRecordFound };

            var result = await Controller().DeleteFuneral(7);

            Assert.Equal(StatusCodes.Status404NotFound, ActionResults.StatusOf(result));
        }
    }
}
