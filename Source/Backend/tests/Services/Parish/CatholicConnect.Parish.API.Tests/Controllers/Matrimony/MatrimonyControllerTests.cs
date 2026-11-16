namespace CatholicConnect.Parish.API.Tests.Controllers.Matrimony
{
    /// <summary>
    /// Tests for <see cref="MatrimonyController"/>: the class is protected by the token and the Matrimony feature (10), the saves read a JSON body, each action calls its
    /// service method once with the request value (the member picker through the shared member service) and maps the status of the ResultArgs to the HTTP answer.
    /// </summary>
    public class MatrimonyControllerTests
    {
        private readonly FakeMatrimonyService _service = new();

        private readonly FakeSacramentMemberService _members = new();

        private MatrimonyController Controller()
        {
            return new MatrimonyController(_service, _members) { ControllerContext = new ControllerContext { HttpContext = new DefaultHttpContext() } };
        }

        [Fact]
        public void Class_RequiresATokenAndTheMatrimonyFeature()
        {
            Assert.NotNull(typeof(MatrimonyController).GetCustomAttribute<AuthorizeAttribute>());
            Assert.Equal(ParishFeature.Matrimony, typeof(MatrimonyController).GetCustomAttribute<FeatureAccessAttribute>()!.Feature);
        }

        [Fact]
        public void Actions_CarryTheirVerbs()
        {
            Assert.Single(ActionResults.AttributesOf<HttpGetAttribute>(typeof(MatrimonyController), nameof(MatrimonyController.GetMatrimonies)));
            Assert.Single(ActionResults.AttributesOf<HttpGetAttribute>(typeof(MatrimonyController), nameof(MatrimonyController.GetMatrimony)));
            Assert.Single(ActionResults.AttributesOf<HttpGetAttribute>(typeof(MatrimonyController), nameof(MatrimonyController.GetMatrimonyOptions)));
            Assert.Single(ActionResults.AttributesOf<HttpGetAttribute>(typeof(MatrimonyController), nameof(MatrimonyController.SearchMatrimonyMembers)));
            Assert.Single(ActionResults.AttributesOf<HttpGetAttribute>(typeof(MatrimonyController), nameof(MatrimonyController.GetMatrimonyMember)));
            Assert.Single(ActionResults.AttributesOf<HttpGetAttribute>(typeof(MatrimonyController), nameof(MatrimonyController.GetMatrimonyCertificate)));
            Assert.Single(ActionResults.AttributesOf<HttpPostAttribute>(typeof(MatrimonyController), nameof(MatrimonyController.SaveMatrimony)));
            Assert.Single(ActionResults.AttributesOf<HttpPutAttribute>(typeof(MatrimonyController), nameof(MatrimonyController.UpdateMatrimony)));
            Assert.Single(ActionResults.AttributesOf<HttpDeleteAttribute>(typeof(MatrimonyController), nameof(MatrimonyController.DeleteMatrimony)));
        }

        [Theory]
        [InlineData(nameof(MatrimonyController.SaveMatrimony))]
        [InlineData(nameof(MatrimonyController.UpdateMatrimony))]
        public void Saves_ReadTheirBodiesAsJson(string action)
        {
            var parameter = typeof(MatrimonyController).GetMethod(action)!.GetParameters().Single();

            Assert.NotNull(parameter.GetCustomAttribute<FromBodyAttribute>());
        }

        [Fact]
        public async Task GetMatrimonies_ServiceSucceeds_ReturnsTheStatusAndPassesTheValue()
        {
            var input = new SacramentQueryDTO();

            var result = await Controller().GetMatrimonies(input);

            Assert.Equal(StatusCodes.Status200OK, ActionResults.StatusOf(result));
            Assert.Equal([nameof(IMatrimonyService.GetMatrimonyListAsync)], _service.Calls);
            Assert.Same(input, _service.LastArgument);
        }

        [Fact]
        public async Task GetMatrimony_ServiceSucceeds_ReturnsOkAndPassesTheId()
        {
            var result = await Controller().GetMatrimony(7);

            Assert.Equal(StatusCodes.Status200OK, ActionResults.StatusOf(result));
            Assert.Equal([nameof(IMatrimonyService.GetMatrimonyByIdAsync)], _service.Calls);
            Assert.Equal(7, _service.LastArgument);
        }

        [Fact]
        public async Task GetMatrimony_ServiceAnswersNotFound_Returns404()
        {
            _service.Answer = new ResultArgs { StatusCode = ErrorCodes.NotFound, StatusMessage = ErrorMessages.NoRecordFound };

            var result = await Controller().GetMatrimony(7);

            Assert.Equal(StatusCodes.Status404NotFound, ActionResults.StatusOf(result));
        }

        [Fact]
        public async Task GetMatrimonyOptions_ServiceSucceeds_ReturnsOk()
        {
            var result = await Controller().GetMatrimonyOptions();

            Assert.Equal(StatusCodes.Status200OK, ActionResults.StatusOf(result));
            Assert.Equal([nameof(IMatrimonyService.GetOptionsAsync)], _service.Calls);
        }

        [Fact]
        public async Task SearchMatrimonyMembers_MemberServiceSucceeds_ReturnsOkAndPassesTheQuery()
        {
            var query = new SacramentMemberQueryDTO { Search = "Pl" };

            var result = await Controller().SearchMatrimonyMembers(query);

            Assert.Equal(StatusCodes.Status200OK, ActionResults.StatusOf(result));
            Assert.Equal([nameof(ISacramentMemberService.SearchMembersAsync)], _members.Calls);
            Assert.Same(query, _members.LastArgument);
            Assert.Empty(_service.Calls);
        }

        [Fact]
        public async Task SearchMatrimonyMembers_MemberServiceAnswersForbidden_Returns403()
        {
            _members.Answer = new ResultArgs { StatusCode = ErrorCodes.Forbidden, StatusMessage = ErrorMessages.Forbidden };

            var result = await Controller().SearchMatrimonyMembers(new SacramentMemberQueryDTO());

            Assert.Equal(StatusCodes.Status403Forbidden, ActionResults.StatusOf(result));
        }

        [Fact]
        public async Task GetMatrimonyMember_MemberServiceSucceeds_ReturnsOkAndPassesTheId()
        {
            var result = await Controller().GetMatrimonyMember(11);

            Assert.Equal(StatusCodes.Status200OK, ActionResults.StatusOf(result));
            Assert.Equal([nameof(ISacramentMemberService.GetMemberAsync)], _members.Calls);
            Assert.Equal(11, _members.LastArgument);
        }

        [Fact]
        public async Task GetMatrimonyCertificate_ServiceSucceeds_ReturnsOkAndPassesTheId()
        {
            var result = await Controller().GetMatrimonyCertificate(7);

            Assert.Equal(StatusCodes.Status200OK, ActionResults.StatusOf(result));
            Assert.Equal([nameof(IMatrimonyService.GetCertificateAsync)], _service.Calls);
            Assert.Equal(7, _service.LastArgument);
        }

        [Fact]
        public async Task GetMatrimonyCertificate_ServiceAnswersNotFound_Returns404()
        {
            _service.Answer = new ResultArgs { StatusCode = ErrorCodes.NotFound, StatusMessage = ErrorMessages.NoRecordFound };

            var result = await Controller().GetMatrimonyCertificate(7);

            Assert.Equal(StatusCodes.Status404NotFound, ActionResults.StatusOf(result));
        }

        [Fact]
        public async Task SaveMatrimony_ServiceSucceeds_ReturnsTheStatusAndPassesTheValue()
        {
            _service.Answer = new ResultArgs { StatusCode = ErrorCodes.Created, StatusMessage = ErrorMessages.Success };
            var input = new MatrimonyDTO { GroomFirstName = "Paul", BrideFirstName = "Anna" };

            var result = await Controller().SaveMatrimony(input);

            Assert.Equal(StatusCodes.Status201Created, ActionResults.StatusOf(result));
            Assert.Equal([nameof(IMatrimonyService.AddMatrimonyAsync)], _service.Calls);
            Assert.Same(input, _service.LastArgument);
        }

        [Fact]
        public async Task SaveMatrimony_ServiceAnswersConflict_Returns409()
        {
            _service.Answer = new ResultArgs { StatusCode = ErrorCodes.Conflict, StatusMessage = ErrorMessages.Success };

            var result = await Controller().SaveMatrimony(new MatrimonyDTO());

            Assert.Equal(StatusCodes.Status409Conflict, ActionResults.StatusOf(result));
        }

        [Fact]
        public async Task UpdateMatrimony_ServiceSucceeds_ReturnsTheStatusAndPassesTheValue()
        {
            var input = new MatrimonyUpdateDTO { Id = 7 };

            var result = await Controller().UpdateMatrimony(input);

            Assert.Equal(StatusCodes.Status200OK, ActionResults.StatusOf(result));
            Assert.Equal([nameof(IMatrimonyService.UpdateMatrimonyAsync)], _service.Calls);
            Assert.Same(input, _service.LastArgument);
        }

        [Fact]
        public async Task UpdateMatrimony_ServiceAnswersUnprocessable_Returns422()
        {
            _service.Answer = new ResultArgs { StatusCode = ErrorCodes.UnprocessableEntity, StatusMessage = ErrorMessages.Success };

            var result = await Controller().UpdateMatrimony(new MatrimonyUpdateDTO { Id = 7 });

            Assert.Equal(StatusCodes.Status422UnprocessableEntity, ActionResults.StatusOf(result));
        }

        [Fact]
        public async Task DeleteMatrimony_ServiceSucceeds_ReturnsOkAndPassesTheId()
        {
            var result = await Controller().DeleteMatrimony(7);

            Assert.Equal(StatusCodes.Status200OK, ActionResults.StatusOf(result));
            Assert.Equal([nameof(IMatrimonyService.DeleteMatrimonyAsync)], _service.Calls);
            Assert.Equal(7, _service.LastArgument);
        }

        [Fact]
        public async Task DeleteMatrimony_ServiceAnswersNotFound_Returns404()
        {
            _service.Answer = new ResultArgs { StatusCode = ErrorCodes.NotFound, StatusMessage = ErrorMessages.NoRecordFound };

            var result = await Controller().DeleteMatrimony(7);

            Assert.Equal(StatusCodes.Status404NotFound, ActionResults.StatusOf(result));
        }
    }
}
