namespace CatholicConnect.Parish.API.Tests.Controllers.InstitutionMember
{
    /// <summary>
    /// Tests for <see cref="InstitutionMemberController"/>: the class is protected by the token and the Institutions feature (100), the saves read a JSON body, each action
    /// calls its service method once with the request value and maps the status of the ResultArgs to the HTTP answer.
    /// </summary>
    public class InstitutionMemberControllerTests
    {
        private readonly FakeInstitutionMemberService _service = new();

        private InstitutionMemberController Controller()
        {
            return new InstitutionMemberController(_service) { ControllerContext = new ControllerContext { HttpContext = new DefaultHttpContext() } };
        }

        [Fact]
        public void Class_RequiresATokenAndTheInstitutionsFeature()
        {
            Assert.NotNull(typeof(InstitutionMemberController).GetCustomAttribute<AuthorizeAttribute>());
            Assert.Equal(ParishFeature.Institutions, typeof(InstitutionMemberController).GetCustomAttribute<FeatureAccessAttribute>()!.Feature);
        }

        [Fact]
        public void Actions_CarryTheirVerbs()
        {
            Assert.Single(ActionResults.AttributesOf<HttpGetAttribute>(typeof(InstitutionMemberController), nameof(InstitutionMemberController.GetInstitutionMembers)));
            Assert.Single(ActionResults.AttributesOf<HttpGetAttribute>(typeof(InstitutionMemberController), nameof(InstitutionMemberController.GetInstitutionMember)));
            Assert.Single(ActionResults.AttributesOf<HttpGetAttribute>(typeof(InstitutionMemberController), nameof(InstitutionMemberController.SearchPeople)));
            Assert.Single(ActionResults.AttributesOf<HttpPostAttribute>(typeof(InstitutionMemberController), nameof(InstitutionMemberController.SaveInstitutionMember)));
            Assert.Single(ActionResults.AttributesOf<HttpPutAttribute>(typeof(InstitutionMemberController), nameof(InstitutionMemberController.UpdateInstitutionMember)));
            Assert.Single(ActionResults.AttributesOf<HttpDeleteAttribute>(typeof(InstitutionMemberController), nameof(InstitutionMemberController.DeleteInstitutionMember)));
        }

        [Theory]
        [InlineData(nameof(InstitutionMemberController.SaveInstitutionMember))]
        [InlineData(nameof(InstitutionMemberController.UpdateInstitutionMember))]
        public void Saves_ReadTheirBodiesAsJson(string action)
        {
            var parameter = typeof(InstitutionMemberController).GetMethod(action)!.GetParameters().Single();

            Assert.NotNull(parameter.GetCustomAttribute<FromBodyAttribute>());
        }

        [Fact]
        public async Task GetInstitutionMembers_ServiceSucceeds_ReturnsOkAndPassesTheId()
        {
            var result = await Controller().GetInstitutionMembers(7);

            Assert.Equal(StatusCodes.Status200OK, ActionResults.StatusOf(result));
            Assert.Equal([nameof(IInstitutionMemberService.GetMembersAsync)], _service.Calls);
            Assert.Equal(7, _service.LastArgument);
        }

        [Fact]
        public async Task GetInstitutionMembers_ServiceAnswersNotFound_Returns404()
        {
            _service.Answer = new ResultArgs { StatusCode = ErrorCodes.NotFound, StatusMessage = ErrorMessages.NoRecordFound };

            var result = await Controller().GetInstitutionMembers(7);

            Assert.Equal(StatusCodes.Status404NotFound, ActionResults.StatusOf(result));
        }

        [Fact]
        public async Task GetInstitutionMember_ServiceSucceeds_ReturnsOkAndPassesTheId()
        {
            var result = await Controller().GetInstitutionMember(7);

            Assert.Equal(StatusCodes.Status200OK, ActionResults.StatusOf(result));
            Assert.Equal([nameof(IInstitutionMemberService.GetMemberByIdAsync)], _service.Calls);
            Assert.Equal(7, _service.LastArgument);
        }

        [Fact]
        public async Task GetInstitutionMember_ServiceAnswersNotFound_Returns404()
        {
            _service.Answer = new ResultArgs { StatusCode = ErrorCodes.NotFound, StatusMessage = ErrorMessages.NoRecordFound };

            var result = await Controller().GetInstitutionMember(7);

            Assert.Equal(StatusCodes.Status404NotFound, ActionResults.StatusOf(result));
        }

        [Fact]
        public async Task SearchPeople_ServiceSucceeds_ReturnsTheStatusAndPassesTheValue()
        {
            _service.Answer = new ResultArgs { StatusCode = ErrorCodes.Success, StatusMessage = ErrorMessages.Success };
            var input = new PersonSearchQueryDTO { PersonType = InstitutionPersonType.Member };

            var result = await Controller().SearchPeople(input);

            Assert.Equal(StatusCodes.Status200OK, ActionResults.StatusOf(result));
            Assert.Equal([nameof(IInstitutionMemberService.SearchPeopleAsync)], _service.Calls);
            Assert.Same(input, _service.LastArgument);
        }

        [Fact]
        public async Task SaveInstitutionMember_ServiceSucceeds_ReturnsTheStatusAndPassesTheValue()
        {
            _service.Answer = new ResultArgs { StatusCode = ErrorCodes.Created, StatusMessage = ErrorMessages.Success };
            var input = new InstitutionMemberDTO { InstitutionId = 7 };

            var result = await Controller().SaveInstitutionMember(input);

            Assert.Equal(StatusCodes.Status201Created, ActionResults.StatusOf(result));
            Assert.Equal([nameof(IInstitutionMemberService.AddMemberAsync)], _service.Calls);
            Assert.Same(input, _service.LastArgument);
        }

        [Fact]
        public async Task SaveInstitutionMember_ServiceAnswersConflict_Returns409WithTheBody()
        {
            _service.Answer = new ResultArgs { StatusCode = ErrorCodes.Conflict, StatusMessage = ErrorMessages.Success };

            var result = await Controller().SaveInstitutionMember(new InstitutionMemberDTO { InstitutionId = 7 });

            Assert.Equal(StatusCodes.Status409Conflict, ActionResults.StatusOf(result));
        }

        [Fact]
        public async Task UpdateInstitutionMember_ServiceSucceeds_ReturnsTheStatusAndPassesTheValue()
        {
            _service.Answer = new ResultArgs { StatusCode = ErrorCodes.Success, StatusMessage = ErrorMessages.Success };
            var input = new InstitutionMemberUpdateDTO { Id = 7 };

            var result = await Controller().UpdateInstitutionMember(input);

            Assert.Equal(StatusCodes.Status200OK, ActionResults.StatusOf(result));
            Assert.Equal([nameof(IInstitutionMemberService.UpdateMemberAsync)], _service.Calls);
            Assert.Same(input, _service.LastArgument);
        }

        [Fact]
        public async Task UpdateInstitutionMember_ServiceAnswersConflict_Returns409WithTheBody()
        {
            _service.Answer = new ResultArgs { StatusCode = ErrorCodes.Conflict, StatusMessage = ErrorMessages.Success };

            var result = await Controller().UpdateInstitutionMember(new InstitutionMemberUpdateDTO { Id = 7 });

            Assert.Equal(StatusCodes.Status409Conflict, ActionResults.StatusOf(result));
        }

        [Fact]
        public async Task DeleteInstitutionMember_ServiceSucceeds_ReturnsOkAndPassesTheId()
        {
            var result = await Controller().DeleteInstitutionMember(7);

            Assert.Equal(StatusCodes.Status200OK, ActionResults.StatusOf(result));
            Assert.Equal([nameof(IInstitutionMemberService.DeleteMemberAsync)], _service.Calls);
            Assert.Equal(7, _service.LastArgument);
        }

        [Fact]
        public async Task DeleteInstitutionMember_ServiceAnswersNotFound_Returns404()
        {
            _service.Answer = new ResultArgs { StatusCode = ErrorCodes.NotFound, StatusMessage = ErrorMessages.NoRecordFound };

            var result = await Controller().DeleteInstitutionMember(7);

            Assert.Equal(StatusCodes.Status404NotFound, ActionResults.StatusOf(result));
        }
    }
}
