namespace CatholicConnect.Diocese.API.Tests.Controllers.Program
{
    /// <summary>
    /// Tests for <see cref="ProgramController"/>: token and feature right required, each action has its verb, calls its service method
    /// once with the bound value and maps the status of the ResultArgs to the HTTP answer.
    /// </summary>
    public class ProgramControllerTests
    {
        private readonly FakeProgramService _service = new();

        [Fact]
        public void Class_RequiresATokenAndTheProgramsFeature()
        {
            Assert.NotNull(typeof(ProgramController).GetCustomAttribute<AuthorizeAttribute>());
            Assert.Equal(DioceseFeature.Programs, typeof(ProgramController).GetCustomAttribute<FeatureAccessAttribute>()!.Feature);
            Assert.Equal(41, (int)DioceseFeature.Programs);
        }

        [Theory]
        [InlineData(nameof(ProgramController.GetPrograms), typeof(HttpGetAttribute))]
        [InlineData(nameof(ProgramController.GetProgram), typeof(HttpGetAttribute))]
        [InlineData(nameof(ProgramController.SaveProgram), typeof(HttpPostAttribute))]
        [InlineData(nameof(ProgramController.UpdateProgram), typeof(HttpPutAttribute))]
        [InlineData(nameof(ProgramController.DeleteProgram), typeof(HttpDeleteAttribute))]
        public void Action_HasItsVerb(string action, Type verb)
        {
            Assert.Contains(typeof(ProgramController).GetMethod(action)!.GetCustomAttributes(), attribute => attribute.GetType() == verb);
        }

        [Fact]
        public void Controller_PublicActionsAreExactlyTheFiveProgramActions()
        {
            string[] actions = [.. typeof(ProgramController).GetMethods(BindingFlags.Public | BindingFlags.Instance | BindingFlags.DeclaredOnly).Select(method => method.Name)];

            Assert.Equal([nameof(ProgramController.DeleteProgram), nameof(ProgramController.GetProgram), nameof(ProgramController.GetPrograms), nameof(ProgramController.SaveProgram), nameof(ProgramController.UpdateProgram)], actions.Order());
        }

        [Fact]
        public async Task GetPrograms_ServiceSucceeds_ReturnsOkAndPassesTheQuery()
        {
            var query = new ProgramQueryDTO { PageNumber = 2 };

            var result = await new ProgramController(_service).GetPrograms(query);

            Assert.Equal(StatusCodes.Status200OK, ActionResults.StatusOf(result));
            Assert.Equal([nameof(IProgramService.GetProgramListAsync)], _service.Calls);
            Assert.Same(query, _service.LastArgument);
        }

        [Fact]
        public async Task GetProgram_ServiceAnswersNotFound_Returns404()
        {
            _service.Answer = new ResultArgs { StatusCode = ErrorCodes.NotFound, StatusMessage = ErrorMessages.NoRecordFound };

            var result = await new ProgramController(_service).GetProgram(5);

            Assert.Equal(StatusCodes.Status404NotFound, ActionResults.StatusOf(result));
            Assert.Equal([nameof(IProgramService.GetProgramByIdAsync)], _service.Calls);
            Assert.Equal(5, _service.LastArgument);
        }

        [Fact]
        public async Task SaveProgram_ServiceAnswersCreated_Returns201()
        {
            _service.Answer = new ResultArgs { StatusCode = ErrorCodes.Created, StatusMessage = ErrorMessages.SavedSuccessfully, ResultData = 9 };
            var input = new ProgramDTO();

            var result = await new ProgramController(_service).SaveProgram(input);

            Assert.Equal(StatusCodes.Status201Created, ActionResults.StatusOf(result));
            Assert.Equal([nameof(IProgramService.AddProgramAsync)], _service.Calls);
            Assert.Same(input, _service.LastArgument);
        }

        [Fact]
        public async Task SaveProgram_ServiceAnswersConflict_Returns409()
        {
            _service.Answer = new ResultArgs { StatusCode = ErrorCodes.Conflict, StatusMessage = DioceseMessages.ProgramNameExists };

            var result = await new ProgramController(_service).SaveProgram(new ProgramDTO());

            Assert.Equal(StatusCodes.Status409Conflict, ActionResults.StatusOf(result));
        }

        [Fact]
        public async Task UpdateProgram_ServiceSucceeds_ReturnsOkAndPassesTheBody()
        {
            var input = new ProgramUpdateDTO { Id = 5 };

            var result = await new ProgramController(_service).UpdateProgram(input);

            Assert.Equal(StatusCodes.Status200OK, ActionResults.StatusOf(result));
            Assert.Equal([nameof(IProgramService.UpdateProgramAsync)], _service.Calls);
            Assert.Same(input, _service.LastArgument);
        }

        [Fact]
        public async Task DeleteProgram_ServiceSucceeds_ReturnsOkAndPassesTheId()
        {
            var result = await new ProgramController(_service).DeleteProgram(5);

            Assert.Equal(StatusCodes.Status200OK, ActionResults.StatusOf(result));
            Assert.Equal([nameof(IProgramService.DeleteProgramAsync)], _service.Calls);
            Assert.Equal(5, _service.LastArgument);
        }

        [Fact]
        public async Task DeleteProgram_ProgramHasActivities_Returns409()
        {
            _service.Answer = new ResultArgs { StatusCode = ErrorCodes.Conflict, StatusMessage = DioceseMessages.ProgramHasActivities };

            var result = await new ProgramController(_service).DeleteProgram(5);

            Assert.Equal(StatusCodes.Status409Conflict, ActionResults.StatusOf(result));
        }
    }
}
