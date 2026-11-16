namespace CatholicConnect.Diocese.API.Tests.Controllers.Institute
{
    /// <summary>
    /// Tests for <see cref="InstituteController"/>: token and feature right required, each action has its verb, calls its service method
    /// once with the bound value and maps the status of the ResultArgs to the HTTP answer.
    /// </summary>
    public class InstituteControllerTests
    {
        private readonly FakeInstituteService _service = new();

        [Fact]
        public void Class_RequiresATokenAndTheInstitutesFeature()
        {
            Assert.NotNull(typeof(InstituteController).GetCustomAttribute<AuthorizeAttribute>());
            Assert.Equal(DioceseFeature.Institutes, typeof(InstituteController).GetCustomAttribute<FeatureAccessAttribute>()!.Feature);
        }

        [Theory]
        [InlineData(nameof(InstituteController.GetInstitutes), typeof(HttpGetAttribute))]
        [InlineData(nameof(InstituteController.GetInstitute), typeof(HttpGetAttribute))]
        [InlineData(nameof(InstituteController.SaveInstitute), typeof(HttpPostAttribute))]
        [InlineData(nameof(InstituteController.UpdateInstitute), typeof(HttpPutAttribute))]
        [InlineData(nameof(InstituteController.DeleteInstitute), typeof(HttpDeleteAttribute))]
        public void Action_HasItsVerb(string action, Type verb)
        {
            Assert.Contains(typeof(InstituteController).GetMethod(action)!.GetCustomAttributes(), attribute => attribute.GetType() == verb);
        }

        [Fact]
        public void Controller_PublicActionsAreExactlyTheFiveInstituteActions()
        {
            string[] actions = [.. typeof(InstituteController).GetMethods(BindingFlags.Public | BindingFlags.Instance | BindingFlags.DeclaredOnly).Select(method => method.Name)];

            Assert.Equal([nameof(InstituteController.DeleteInstitute), nameof(InstituteController.GetInstitute), nameof(InstituteController.GetInstitutes), nameof(InstituteController.SaveInstitute), nameof(InstituteController.UpdateInstitute)], actions.Order());
        }

        [Fact]
        public async Task GetInstitutes_ServiceSucceeds_ReturnsOkAndPassesTheQuery()
        {
            var query = new InstituteQueryDTO { PageNumber = 2 };

            var result = await new InstituteController(_service).GetInstitutes(query);

            Assert.Equal(StatusCodes.Status200OK, ActionResults.StatusOf(result));
            Assert.Equal([nameof(IInstituteService.GetInstituteListAsync)], _service.Calls);
            Assert.Same(query, _service.LastArgument);
        }

        [Fact]
        public async Task GetInstitute_ServiceAnswersNotFound_Returns404()
        {
            _service.Answer = new ResultArgs { StatusCode = ErrorCodes.NotFound, StatusMessage = ErrorMessages.NoRecordFound };

            var result = await new InstituteController(_service).GetInstitute(5);

            Assert.Equal(StatusCodes.Status404NotFound, ActionResults.StatusOf(result));
            Assert.Equal([nameof(IInstituteService.GetInstituteByIdAsync)], _service.Calls);
            Assert.Equal(5, _service.LastArgument);
        }

        [Fact]
        public async Task SaveInstitute_ServiceAnswersCreated_Returns201()
        {
            _service.Answer = new ResultArgs { StatusCode = ErrorCodes.Created, StatusMessage = ErrorMessages.SavedSuccessfully, ResultData = 9 };
            var input = new InstituteDTO();

            var result = await new InstituteController(_service).SaveInstitute(input);

            Assert.Equal(StatusCodes.Status201Created, ActionResults.StatusOf(result));
            Assert.Equal([nameof(IInstituteService.AddInstituteAsync)], _service.Calls);
            Assert.Same(input, _service.LastArgument);
        }

        [Fact]
        public async Task SaveInstitute_ServiceAnswersConflict_Returns409()
        {
            _service.Answer = new ResultArgs { StatusCode = ErrorCodes.Conflict, StatusMessage = DioceseMessages.InstituteNameExists };

            var result = await new InstituteController(_service).SaveInstitute(new InstituteDTO());

            Assert.Equal(StatusCodes.Status409Conflict, ActionResults.StatusOf(result));
        }

        [Fact]
        public async Task UpdateInstitute_ServiceSucceeds_ReturnsOkAndPassesTheBody()
        {
            var input = new InstituteUpdateDTO { Id = 5 };

            var result = await new InstituteController(_service).UpdateInstitute(input);

            Assert.Equal(StatusCodes.Status200OK, ActionResults.StatusOf(result));
            Assert.Equal([nameof(IInstituteService.UpdateInstituteAsync)], _service.Calls);
            Assert.Same(input, _service.LastArgument);
        }

        [Fact]
        public async Task UpdateInstitute_ServiceAnswersNotFound_Returns404()
        {
            _service.Answer = new ResultArgs { StatusCode = ErrorCodes.NotFound, StatusMessage = ErrorMessages.NoRecordFound };

            var result = await new InstituteController(_service).UpdateInstitute(new InstituteUpdateDTO { Id = 5 });

            Assert.Equal(StatusCodes.Status404NotFound, ActionResults.StatusOf(result));
        }

        [Fact]
        public async Task DeleteInstitute_ServiceSucceeds_ReturnsOkAndPassesTheId()
        {
            var result = await new InstituteController(_service).DeleteInstitute(5);

            Assert.Equal(StatusCodes.Status200OK, ActionResults.StatusOf(result));
            Assert.Equal([nameof(IInstituteService.DeleteInstituteAsync)], _service.Calls);
            Assert.Equal(5, _service.LastArgument);
        }

        [Fact]
        public async Task DeleteInstitute_ServiceAnswersForbidden_Returns403()
        {
            _service.Answer = new ResultArgs { StatusCode = ErrorCodes.Forbidden, StatusMessage = ErrorMessages.Forbidden };

            var result = await new InstituteController(_service).DeleteInstitute(5);

            Assert.Equal(StatusCodes.Status403Forbidden, ActionResults.StatusOf(result));
        }
    }
}
