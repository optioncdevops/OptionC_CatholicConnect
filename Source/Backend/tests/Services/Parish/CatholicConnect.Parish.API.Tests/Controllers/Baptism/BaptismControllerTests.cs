namespace CatholicConnect.Parish.API.Tests.Controllers.Baptism
{
    /// <summary>
    /// Tests for <see cref="BaptismController"/>: the class is protected by the token and the Baptism feature (9), the saves read a JSON body, each action calls its
    /// service method once with the request value (the member picker through the shared member service) and maps the status of the ResultArgs to the HTTP answer.
    /// </summary>
    public class BaptismControllerTests
    {
        private readonly FakeBaptismService _service = new();

        private readonly FakeSacramentMemberService _members = new();

        private BaptismController Controller()
        {
            return new BaptismController(_service, _members) { ControllerContext = new ControllerContext { HttpContext = new DefaultHttpContext() } };
        }

        [Fact]
        public void Class_RequiresATokenAndTheBaptismFeature()
        {
            Assert.NotNull(typeof(BaptismController).GetCustomAttribute<AuthorizeAttribute>());
            Assert.Equal(ParishFeature.Baptism, typeof(BaptismController).GetCustomAttribute<FeatureAccessAttribute>()!.Feature);
        }

        [Fact]
        public void Actions_CarryTheirVerbs()
        {
            Assert.Single(ActionResults.AttributesOf<HttpGetAttribute>(typeof(BaptismController), nameof(BaptismController.GetBaptisms)));
            Assert.Single(ActionResults.AttributesOf<HttpGetAttribute>(typeof(BaptismController), nameof(BaptismController.GetBaptism)));
            Assert.Single(ActionResults.AttributesOf<HttpGetAttribute>(typeof(BaptismController), nameof(BaptismController.GetBaptismOptions)));
            Assert.Single(ActionResults.AttributesOf<HttpGetAttribute>(typeof(BaptismController), nameof(BaptismController.SearchBaptismMembers)));
            Assert.Single(ActionResults.AttributesOf<HttpGetAttribute>(typeof(BaptismController), nameof(BaptismController.GetBaptismMember)));
            Assert.Single(ActionResults.AttributesOf<HttpGetAttribute>(typeof(BaptismController), nameof(BaptismController.GetBaptismCertificate)));
            Assert.Single(ActionResults.AttributesOf<HttpPostAttribute>(typeof(BaptismController), nameof(BaptismController.SaveBaptism)));
            Assert.Single(ActionResults.AttributesOf<HttpPutAttribute>(typeof(BaptismController), nameof(BaptismController.UpdateBaptism)));
            Assert.Single(ActionResults.AttributesOf<HttpDeleteAttribute>(typeof(BaptismController), nameof(BaptismController.DeleteBaptism)));
        }

        [Theory]
        [InlineData(nameof(BaptismController.SaveBaptism))]
        [InlineData(nameof(BaptismController.UpdateBaptism))]
        public void Saves_ReadTheirBodiesAsJson(string action)
        {
            var parameter = typeof(BaptismController).GetMethod(action)!.GetParameters().Single();

            Assert.NotNull(parameter.GetCustomAttribute<FromBodyAttribute>());
        }

        [Fact]
        public async Task GetBaptisms_ServiceSucceeds_ReturnsTheStatusAndPassesTheValue()
        {
            var input = new SacramentQueryDTO();

            var result = await Controller().GetBaptisms(input);

            Assert.Equal(StatusCodes.Status200OK, ActionResults.StatusOf(result));
            Assert.Equal([nameof(IBaptismService.GetBaptismListAsync)], _service.Calls);
            Assert.Same(input, _service.LastArgument);
        }

        [Fact]
        public async Task GetBaptism_ServiceSucceeds_ReturnsOkAndPassesTheId()
        {
            var result = await Controller().GetBaptism(7);

            Assert.Equal(StatusCodes.Status200OK, ActionResults.StatusOf(result));
            Assert.Equal([nameof(IBaptismService.GetBaptismByIdAsync)], _service.Calls);
            Assert.Equal(7, _service.LastArgument);
        }

        [Fact]
        public async Task GetBaptism_ServiceAnswersNotFound_Returns404()
        {
            _service.Answer = new ResultArgs { StatusCode = ErrorCodes.NotFound, StatusMessage = ErrorMessages.NoRecordFound };

            var result = await Controller().GetBaptism(7);

            Assert.Equal(StatusCodes.Status404NotFound, ActionResults.StatusOf(result));
        }

        [Fact]
        public async Task GetBaptismOptions_ServiceSucceeds_ReturnsOk()
        {
            var result = await Controller().GetBaptismOptions();

            Assert.Equal(StatusCodes.Status200OK, ActionResults.StatusOf(result));
            Assert.Equal([nameof(IBaptismService.GetOptionsAsync)], _service.Calls);
        }

        [Fact]
        public async Task SearchBaptismMembers_MemberServiceSucceeds_ReturnsOkAndPassesTheQuery()
        {
            var query = new SacramentMemberQueryDTO { Search = "Pl" };

            var result = await Controller().SearchBaptismMembers(query);

            Assert.Equal(StatusCodes.Status200OK, ActionResults.StatusOf(result));
            Assert.Equal([nameof(ISacramentMemberService.SearchMembersAsync)], _members.Calls);
            Assert.Same(query, _members.LastArgument);
            Assert.Empty(_service.Calls);
        }

        [Fact]
        public async Task SearchBaptismMembers_MemberServiceAnswersForbidden_Returns403()
        {
            _members.Answer = new ResultArgs { StatusCode = ErrorCodes.Forbidden, StatusMessage = ErrorMessages.Forbidden };

            var result = await Controller().SearchBaptismMembers(new SacramentMemberQueryDTO());

            Assert.Equal(StatusCodes.Status403Forbidden, ActionResults.StatusOf(result));
        }

        [Fact]
        public async Task GetBaptismMember_MemberServiceSucceeds_ReturnsOkAndPassesTheId()
        {
            var result = await Controller().GetBaptismMember(11);

            Assert.Equal(StatusCodes.Status200OK, ActionResults.StatusOf(result));
            Assert.Equal([nameof(ISacramentMemberService.GetMemberAsync)], _members.Calls);
            Assert.Equal(11, _members.LastArgument);
        }

        [Fact]
        public async Task GetBaptismCertificate_ServiceSucceeds_ReturnsOkAndPassesTheId()
        {
            var result = await Controller().GetBaptismCertificate(7);

            Assert.Equal(StatusCodes.Status200OK, ActionResults.StatusOf(result));
            Assert.Equal([nameof(IBaptismService.GetCertificateAsync)], _service.Calls);
            Assert.Equal(7, _service.LastArgument);
        }

        [Fact]
        public async Task GetBaptismCertificate_ServiceAnswersNotFound_Returns404()
        {
            _service.Answer = new ResultArgs { StatusCode = ErrorCodes.NotFound, StatusMessage = ErrorMessages.NoRecordFound };

            var result = await Controller().GetBaptismCertificate(7);

            Assert.Equal(StatusCodes.Status404NotFound, ActionResults.StatusOf(result));
        }

        [Fact]
        public async Task SaveBaptism_ServiceSucceeds_ReturnsTheStatusAndPassesTheValue()
        {
            _service.Answer = new ResultArgs { StatusCode = ErrorCodes.Created, StatusMessage = ErrorMessages.Success };
            var input = new BaptismDTO { FirstName = "Anna" };

            var result = await Controller().SaveBaptism(input);

            Assert.Equal(StatusCodes.Status201Created, ActionResults.StatusOf(result));
            Assert.Equal([nameof(IBaptismService.AddBaptismAsync)], _service.Calls);
            Assert.Same(input, _service.LastArgument);
        }

        [Fact]
        public async Task SaveBaptism_ServiceAnswersConflict_Returns409()
        {
            _service.Answer = new ResultArgs { StatusCode = ErrorCodes.Conflict, StatusMessage = ErrorMessages.Success };

            var result = await Controller().SaveBaptism(new BaptismDTO());

            Assert.Equal(StatusCodes.Status409Conflict, ActionResults.StatusOf(result));
        }

        [Fact]
        public async Task UpdateBaptism_ServiceSucceeds_ReturnsTheStatusAndPassesTheValue()
        {
            var input = new BaptismUpdateDTO { Id = 7 };

            var result = await Controller().UpdateBaptism(input);

            Assert.Equal(StatusCodes.Status200OK, ActionResults.StatusOf(result));
            Assert.Equal([nameof(IBaptismService.UpdateBaptismAsync)], _service.Calls);
            Assert.Same(input, _service.LastArgument);
        }

        [Fact]
        public async Task UpdateBaptism_ServiceAnswersUnprocessable_Returns422()
        {
            _service.Answer = new ResultArgs { StatusCode = ErrorCodes.UnprocessableEntity, StatusMessage = ErrorMessages.Success };

            var result = await Controller().UpdateBaptism(new BaptismUpdateDTO { Id = 7 });

            Assert.Equal(StatusCodes.Status422UnprocessableEntity, ActionResults.StatusOf(result));
        }

        [Fact]
        public async Task DeleteBaptism_ServiceSucceeds_ReturnsOkAndPassesTheId()
        {
            var result = await Controller().DeleteBaptism(7);

            Assert.Equal(StatusCodes.Status200OK, ActionResults.StatusOf(result));
            Assert.Equal([nameof(IBaptismService.DeleteBaptismAsync)], _service.Calls);
            Assert.Equal(7, _service.LastArgument);
        }

        [Fact]
        public async Task DeleteBaptism_ServiceAnswersNotFound_Returns404()
        {
            _service.Answer = new ResultArgs { StatusCode = ErrorCodes.NotFound, StatusMessage = ErrorMessages.NoRecordFound };

            var result = await Controller().DeleteBaptism(7);

            Assert.Equal(StatusCodes.Status404NotFound, ActionResults.StatusOf(result));
        }
    }
}
