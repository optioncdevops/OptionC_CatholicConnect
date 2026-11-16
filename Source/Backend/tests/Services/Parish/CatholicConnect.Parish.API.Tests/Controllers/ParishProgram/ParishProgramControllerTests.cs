namespace CatholicConnect.Parish.API.Tests.Controllers.ParishProgram
{
    /// <summary>
    /// Tests for <see cref="ParishProgramController"/>: the class is protected by the token and the Programs feature (106), no action overrides it or is anonymous,
    /// the saves read a JSON body, each action calls its service method once with the request value and maps the status of the ResultArgs to the HTTP answer.
    /// </summary>
    public class ParishProgramControllerTests
    {
        private static readonly string[] _actions =
        [
            nameof(ParishProgramController.GetPrograms), nameof(ParishProgramController.GetProgram), nameof(ParishProgramController.SaveProgram),
            nameof(ParishProgramController.UpdateProgram), nameof(ParishProgramController.DeleteProgram)
        ];

        private readonly FakeParishProgramService _service = new();

        /// <summary>Gets every action of the controller.</summary>
        public static TheoryData<string> Actions { get; } = [.. _actions];

        private ParishProgramController Controller()
        {
            return new ParishProgramController(_service) { ControllerContext = new ControllerContext { HttpContext = new DefaultHttpContext() } };
        }

        [Fact]
        public void Class_RequiresATokenAndTheProgramsFeature()
        {
            Assert.NotNull(typeof(ParishProgramController).GetCustomAttribute<AuthorizeAttribute>());
            Assert.Null(typeof(ParishProgramController).GetCustomAttribute<AllowAnonymousAttribute>());
            Assert.Equal(ParishFeature.Programs, typeof(ParishProgramController).GetCustomAttribute<FeatureAccessAttribute>()!.Feature);
        }

        [Theory]
        [MemberData(nameof(Actions))]
        public void Actions_UseTheClassFeatureAndAreNotAnonymous(string action)
        {
            Assert.Empty(ActionResults.AttributesOf<FeatureAccessAttribute>(typeof(ParishProgramController), action));
            Assert.Empty(ActionResults.AttributesOf<AllowAnonymousAttribute>(typeof(ParishProgramController), action));
        }

        [Fact]
        public void Actions_CarryTheirVerbs()
        {
            Assert.Single(ActionResults.AttributesOf<HttpGetAttribute>(typeof(ParishProgramController), nameof(ParishProgramController.GetPrograms)));
            Assert.Single(ActionResults.AttributesOf<HttpGetAttribute>(typeof(ParishProgramController), nameof(ParishProgramController.GetProgram)));
            Assert.Single(ActionResults.AttributesOf<HttpPostAttribute>(typeof(ParishProgramController), nameof(ParishProgramController.SaveProgram)));
            Assert.Single(ActionResults.AttributesOf<HttpPutAttribute>(typeof(ParishProgramController), nameof(ParishProgramController.UpdateProgram)));
            Assert.Single(ActionResults.AttributesOf<HttpDeleteAttribute>(typeof(ParishProgramController), nameof(ParishProgramController.DeleteProgram)));
        }

        [Theory]
        [InlineData(nameof(ParishProgramController.SaveProgram))]
        [InlineData(nameof(ParishProgramController.UpdateProgram))]
        public void Saves_ReadTheirBodiesAsJson(string action)
        {
            Assert.NotNull(typeof(ParishProgramController).GetMethod(action)!.GetParameters().Single().GetCustomAttribute<FromBodyAttribute>());
        }

        [Fact]
        public async Task GetPrograms_ServiceSucceeds_ReturnsOkAndPassesTheQuery()
        {
            var query = new ParishProgramQueryDTO { Search = "Yo" };

            var result = await Controller().GetPrograms(query);

            Assert.Equal(StatusCodes.Status200OK, ActionResults.StatusOf(result));
            Assert.Equal([nameof(IParishProgramService.GetProgramsAsync)], _service.Calls);
            Assert.Same(query, _service.LastArgument);
        }

        [Fact]
        public async Task GetProgram_ServiceSucceeds_ReturnsOkAndPassesTheId()
        {
            var result = await Controller().GetProgram(7);

            Assert.Equal(StatusCodes.Status200OK, ActionResults.StatusOf(result));
            Assert.Equal([nameof(IParishProgramService.GetProgramAsync)], _service.Calls);
            Assert.Equal(7, _service.LastArgument);
        }

        [Fact]
        public async Task GetProgram_ServiceAnswersNotFound_Returns404()
        {
            _service.Answer = new ResultArgs { StatusCode = ErrorCodes.NotFound, StatusMessage = ErrorMessages.NoRecordFound };

            var result = await Controller().GetProgram(7);

            Assert.Equal(StatusCodes.Status404NotFound, ActionResults.StatusOf(result));
        }

        [Fact]
        public async Task SaveProgram_Created_Returns201AndPassesTheForm()
        {
            _service.Answer = new ResultArgs { StatusCode = ErrorCodes.Created, StatusMessage = ErrorMessages.SavedSuccessfully, ResultData = 4 };
            var input = new ParishProgramDTO { Name = "Youth Camp" };

            var result = await Controller().SaveProgram(input);

            Assert.Equal(StatusCodes.Status201Created, ActionResults.StatusOf(result));
            Assert.Equal([nameof(IParishProgramService.AddProgramAsync)], _service.Calls);
            Assert.Same(input, _service.LastArgument);
        }

        [Fact]
        public async Task SaveProgram_ServiceAnswersConflict_Returns409()
        {
            _service.Answer = new ResultArgs { StatusCode = ErrorCodes.Conflict, StatusMessage = ParishMessages.ProgramNameExists };

            var result = await Controller().SaveProgram(new ParishProgramDTO { Name = "Youth Camp" });

            Assert.Equal(StatusCodes.Status409Conflict, ActionResults.StatusOf(result));
        }

        [Fact]
        public async Task UpdateProgram_ServiceSucceeds_ReturnsOkAndPassesTheForm()
        {
            var input = new ParishProgramUpdateDTO { Id = 3 };

            var result = await Controller().UpdateProgram(input);

            Assert.Equal(StatusCodes.Status200OK, ActionResults.StatusOf(result));
            Assert.Equal([nameof(IParishProgramService.UpdateProgramAsync)], _service.Calls);
            Assert.Same(input, _service.LastArgument);
        }

        [Fact]
        public async Task UpdateProgram_ServiceAnswersConflict_Returns409()
        {
            _service.Answer = new ResultArgs { StatusCode = ErrorCodes.Conflict, StatusMessage = ParishMessages.ProgramNameExists };

            var result = await Controller().UpdateProgram(new ParishProgramUpdateDTO { Id = 3 });

            Assert.Equal(StatusCodes.Status409Conflict, ActionResults.StatusOf(result));
        }

        [Fact]
        public async Task DeleteProgram_ServiceSucceeds_ReturnsOkAndPassesTheId()
        {
            var result = await Controller().DeleteProgram(3);

            Assert.Equal(StatusCodes.Status200OK, ActionResults.StatusOf(result));
            Assert.Equal([nameof(IParishProgramService.DeleteProgramAsync)], _service.Calls);
            Assert.Equal(3, _service.LastArgument);
        }

        [Fact]
        public async Task DeleteProgram_ServiceAnswersNotFound_Returns404()
        {
            _service.Answer = new ResultArgs { StatusCode = ErrorCodes.NotFound, StatusMessage = ErrorMessages.NoRecordFound };

            var result = await Controller().DeleteProgram(3);

            Assert.Equal(StatusCodes.Status404NotFound, ActionResults.StatusOf(result));
        }
    }
}
