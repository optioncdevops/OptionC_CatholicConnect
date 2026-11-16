namespace CatholicConnect.Parish.API.Tests.Controllers.Anointing
{
    /// <summary>
    /// Tests for <see cref="AnointingController"/>: the class is protected by the token and the Anointing feature (10), the saves read a JSON body, each action calls its
    /// service method once with the request value (the member picker through the shared member service) and maps the status of the ResultArgs to the HTTP answer.
    /// </summary>
    public class AnointingControllerTests
    {
        private readonly FakeAnointingService _service = new();

        private readonly FakeSacramentMemberService _members = new();

        private AnointingController Controller()
        {
            return new AnointingController(_service, _members) { ControllerContext = new ControllerContext { HttpContext = new DefaultHttpContext() } };
        }

        [Fact]
        public void Class_RequiresATokenAndTheAnointingFeature()
        {
            Assert.NotNull(typeof(AnointingController).GetCustomAttribute<AuthorizeAttribute>());
            Assert.Equal(ParishFeature.AnointingOfTheSick, typeof(AnointingController).GetCustomAttribute<FeatureAccessAttribute>()!.Feature);
        }

        [Fact]
        public void Actions_CarryTheirVerbs()
        {
            Assert.Single(ActionResults.AttributesOf<HttpGetAttribute>(typeof(AnointingController), nameof(AnointingController.GetAnointings)));
            Assert.Single(ActionResults.AttributesOf<HttpGetAttribute>(typeof(AnointingController), nameof(AnointingController.GetAnointing)));
            Assert.Single(ActionResults.AttributesOf<HttpGetAttribute>(typeof(AnointingController), nameof(AnointingController.GetAnointingOptions)));
            Assert.Single(ActionResults.AttributesOf<HttpGetAttribute>(typeof(AnointingController), nameof(AnointingController.SearchAnointingMembers)));
            Assert.Single(ActionResults.AttributesOf<HttpGetAttribute>(typeof(AnointingController), nameof(AnointingController.GetAnointingMember)));
            Assert.Single(ActionResults.AttributesOf<HttpPostAttribute>(typeof(AnointingController), nameof(AnointingController.SaveAnointing)));
            Assert.Single(ActionResults.AttributesOf<HttpPutAttribute>(typeof(AnointingController), nameof(AnointingController.UpdateAnointing)));
            Assert.Single(ActionResults.AttributesOf<HttpDeleteAttribute>(typeof(AnointingController), nameof(AnointingController.DeleteAnointing)));
        }

        [Theory]
        [InlineData(nameof(AnointingController.SaveAnointing))]
        [InlineData(nameof(AnointingController.UpdateAnointing))]
        public void Saves_ReadTheirBodiesAsJson(string action)
        {
            var parameter = typeof(AnointingController).GetMethod(action)!.GetParameters().Single();

            Assert.NotNull(parameter.GetCustomAttribute<FromBodyAttribute>());
        }

        [Fact]
        public async Task GetAnointings_ServiceSucceeds_ReturnsTheStatusAndPassesTheValue()
        {
            var input = new SacramentQueryDTO();

            var result = await Controller().GetAnointings(input);

            Assert.Equal(StatusCodes.Status200OK, ActionResults.StatusOf(result));
            Assert.Equal([nameof(IAnointingService.GetAnointingListAsync)], _service.Calls);
            Assert.Same(input, _service.LastArgument);
        }

        [Fact]
        public async Task GetAnointing_ServiceSucceeds_ReturnsOkAndPassesTheId()
        {
            var result = await Controller().GetAnointing(7);

            Assert.Equal(StatusCodes.Status200OK, ActionResults.StatusOf(result));
            Assert.Equal([nameof(IAnointingService.GetAnointingByIdAsync)], _service.Calls);
            Assert.Equal(7, _service.LastArgument);
        }

        [Fact]
        public async Task GetAnointing_ServiceAnswersNotFound_Returns404()
        {
            _service.Answer = new ResultArgs { StatusCode = ErrorCodes.NotFound, StatusMessage = ErrorMessages.NoRecordFound };

            var result = await Controller().GetAnointing(7);

            Assert.Equal(StatusCodes.Status404NotFound, ActionResults.StatusOf(result));
        }

        [Fact]
        public async Task GetAnointingOptions_ServiceSucceeds_ReturnsOk()
        {
            var result = await Controller().GetAnointingOptions();

            Assert.Equal(StatusCodes.Status200OK, ActionResults.StatusOf(result));
            Assert.Equal([nameof(IAnointingService.GetOptionsAsync)], _service.Calls);
        }

        [Fact]
        public async Task SearchAnointingMembers_MemberServiceSucceeds_ReturnsOkAndPassesTheQuery()
        {
            var query = new SacramentMemberQueryDTO { Search = "Pl" };

            var result = await Controller().SearchAnointingMembers(query);

            Assert.Equal(StatusCodes.Status200OK, ActionResults.StatusOf(result));
            Assert.Equal([nameof(ISacramentMemberService.SearchMembersAsync)], _members.Calls);
            Assert.Same(query, _members.LastArgument);
            Assert.Empty(_service.Calls);
        }

        [Fact]
        public async Task SearchAnointingMembers_MemberServiceAnswersForbidden_Returns403()
        {
            _members.Answer = new ResultArgs { StatusCode = ErrorCodes.Forbidden, StatusMessage = ErrorMessages.Forbidden };

            var result = await Controller().SearchAnointingMembers(new SacramentMemberQueryDTO());

            Assert.Equal(StatusCodes.Status403Forbidden, ActionResults.StatusOf(result));
        }

        [Fact]
        public async Task GetAnointingMember_MemberServiceSucceeds_ReturnsOkAndPassesTheId()
        {
            var result = await Controller().GetAnointingMember(11);

            Assert.Equal(StatusCodes.Status200OK, ActionResults.StatusOf(result));
            Assert.Equal([nameof(ISacramentMemberService.GetMemberAsync)], _members.Calls);
            Assert.Equal(11, _members.LastArgument);
        }

        [Fact]
        public async Task SaveAnointing_ServiceSucceeds_ReturnsTheStatusAndPassesTheValue()
        {
            _service.Answer = new ResultArgs { StatusCode = ErrorCodes.Created, StatusMessage = ErrorMessages.Success };
            var input = new AnointingDTO { FirstName = "Anna" };

            var result = await Controller().SaveAnointing(input);

            Assert.Equal(StatusCodes.Status201Created, ActionResults.StatusOf(result));
            Assert.Equal([nameof(IAnointingService.AddAnointingAsync)], _service.Calls);
            Assert.Same(input, _service.LastArgument);
        }

        [Fact]
        public async Task SaveAnointing_ServiceAnswersConflict_Returns409()
        {
            _service.Answer = new ResultArgs { StatusCode = ErrorCodes.Conflict, StatusMessage = ErrorMessages.Success };

            var result = await Controller().SaveAnointing(new AnointingDTO());

            Assert.Equal(StatusCodes.Status409Conflict, ActionResults.StatusOf(result));
        }

        [Fact]
        public async Task UpdateAnointing_ServiceSucceeds_ReturnsTheStatusAndPassesTheValue()
        {
            var input = new AnointingUpdateDTO { Id = 7 };

            var result = await Controller().UpdateAnointing(input);

            Assert.Equal(StatusCodes.Status200OK, ActionResults.StatusOf(result));
            Assert.Equal([nameof(IAnointingService.UpdateAnointingAsync)], _service.Calls);
            Assert.Same(input, _service.LastArgument);
        }

        [Fact]
        public async Task UpdateAnointing_ServiceAnswersUnprocessable_Returns422()
        {
            _service.Answer = new ResultArgs { StatusCode = ErrorCodes.UnprocessableEntity, StatusMessage = ErrorMessages.Success };

            var result = await Controller().UpdateAnointing(new AnointingUpdateDTO { Id = 7 });

            Assert.Equal(StatusCodes.Status422UnprocessableEntity, ActionResults.StatusOf(result));
        }

        [Fact]
        public async Task DeleteAnointing_ServiceSucceeds_ReturnsOkAndPassesTheId()
        {
            var result = await Controller().DeleteAnointing(7);

            Assert.Equal(StatusCodes.Status200OK, ActionResults.StatusOf(result));
            Assert.Equal([nameof(IAnointingService.DeleteAnointingAsync)], _service.Calls);
            Assert.Equal(7, _service.LastArgument);
        }

        [Fact]
        public async Task DeleteAnointing_ServiceAnswersNotFound_Returns404()
        {
            _service.Answer = new ResultArgs { StatusCode = ErrorCodes.NotFound, StatusMessage = ErrorMessages.NoRecordFound };

            var result = await Controller().DeleteAnointing(7);

            Assert.Equal(StatusCodes.Status404NotFound, ActionResults.StatusOf(result));
        }
    }
}
