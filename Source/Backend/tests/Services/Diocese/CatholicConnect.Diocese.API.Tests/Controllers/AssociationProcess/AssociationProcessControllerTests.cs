namespace CatholicConnect.Diocese.API.Tests.Controllers.AssociationProcess
{
    /// <summary>
    /// Tests for <see cref="AssociationProcessController"/>: token and Associations feature right required, each action has its verb, calls its service method once with the bound
    /// values and maps the status of the ResultArgs to the HTTP answer.
    /// </summary>
    public class AssociationProcessControllerTests
    {
        private readonly FakeAssociationProcessService _service = new();

        [Fact]
        public void Class_RequiresATokenAndTheAssociationsFeature()
        {
            Assert.NotNull(typeof(AssociationProcessController).GetCustomAttribute<AuthorizeAttribute>());
            Assert.Equal(DioceseFeature.Associations, typeof(AssociationProcessController).GetCustomAttribute<FeatureAccessAttribute>()!.Feature);
        }

        [Theory]
        [InlineData(nameof(AssociationProcessController.GetAssociationProcesses), typeof(HttpGetAttribute))]
        [InlineData(nameof(AssociationProcessController.SaveAssociationProcess), typeof(HttpPostAttribute))]
        [InlineData(nameof(AssociationProcessController.UpdateAssociationProcess), typeof(HttpPutAttribute))]
        [InlineData(nameof(AssociationProcessController.ActivateAssociationProcess), typeof(HttpPutAttribute))]
        [InlineData(nameof(AssociationProcessController.DeactivateAssociationProcess), typeof(HttpPutAttribute))]
        [InlineData(nameof(AssociationProcessController.DeleteAssociationProcess), typeof(HttpDeleteAttribute))]
        public void Action_HasItsVerb(string action, Type verb)
        {
            Assert.Contains(typeof(AssociationProcessController).GetMethod(action)!.GetCustomAttributes(), attribute => attribute.GetType() == verb);
        }

        [Fact]
        public void Controller_PublicActionsAreExactlyTheSixProcessActions()
        {
            string[] actions = [.. typeof(AssociationProcessController).GetMethods(BindingFlags.Public | BindingFlags.Instance | BindingFlags.DeclaredOnly).Select(method => method.Name)];

            Assert.Equal(
                [nameof(AssociationProcessController.ActivateAssociationProcess), nameof(AssociationProcessController.DeactivateAssociationProcess), nameof(AssociationProcessController.DeleteAssociationProcess),
                 nameof(AssociationProcessController.GetAssociationProcesses), nameof(AssociationProcessController.SaveAssociationProcess), nameof(AssociationProcessController.UpdateAssociationProcess)],
                actions.Order());
        }

        [Fact]
        public async Task GetAssociationProcesses_PassesTheAssociation()
        {
            var result = await new AssociationProcessController(_service).GetAssociationProcesses(4);

            Assert.Equal(StatusCodes.Status200OK, ActionResults.StatusOf(result));
            Assert.Equal([nameof(IAssociationProcessService.GetProcessesAsync)], _service.Calls);
            Assert.Equal([4], _service.LastArguments);
        }

        [Fact]
        public async Task SaveAssociationProcess_ServiceAnswersCreated_Returns201()
        {
            _service.Answer = new ResultArgs { StatusCode = ErrorCodes.Created, StatusMessage = ErrorMessages.SavedSuccessfully, ResultData = 9 };
            var input = new AssociationProcessDTO();

            var result = await new AssociationProcessController(_service).SaveAssociationProcess(input);

            Assert.Equal(StatusCodes.Status201Created, ActionResults.StatusOf(result));
            Assert.Equal([nameof(IAssociationProcessService.AddProcessAsync)], _service.Calls);
            Assert.Same(input, _service.LastArguments.Single());
        }

        [Fact]
        public async Task SaveAssociationProcess_ServiceAnswersConflict_Returns409()
        {
            _service.Answer = new ResultArgs { StatusCode = ErrorCodes.Conflict, StatusMessage = DioceseMessages.ProcessTitleExists };

            var result = await new AssociationProcessController(_service).SaveAssociationProcess(new AssociationProcessDTO());

            Assert.Equal(StatusCodes.Status409Conflict, ActionResults.StatusOf(result));
        }

        [Fact]
        public async Task UpdateAssociationProcess_PassesTheBody()
        {
            var input = new AssociationProcessUpdateDTO { Id = 3 };

            var result = await new AssociationProcessController(_service).UpdateAssociationProcess(input);

            Assert.Equal(StatusCodes.Status200OK, ActionResults.StatusOf(result));
            Assert.Equal([nameof(IAssociationProcessService.UpdateProcessAsync)], _service.Calls);
            Assert.Same(input, _service.LastArguments.Single());
        }

        [Fact]
        public async Task ActivateAssociationProcess_PassesTheBody()
        {
            var input = new AssociationProcessSwitchDTO { AssociationId = 1, Id = 2 };

            var result = await new AssociationProcessController(_service).ActivateAssociationProcess(input);

            Assert.Equal(StatusCodes.Status200OK, ActionResults.StatusOf(result));
            Assert.Equal([nameof(IAssociationProcessService.ActivateProcessAsync)], _service.Calls);
            Assert.Same(input, _service.LastArguments.Single());
        }

        [Fact]
        public async Task DeactivateAssociationProcess_PassesTheBody()
        {
            var input = new AssociationProcessSwitchDTO { AssociationId = 1, Id = 2 };

            var result = await new AssociationProcessController(_service).DeactivateAssociationProcess(input);

            Assert.Equal(StatusCodes.Status200OK, ActionResults.StatusOf(result));
            Assert.Equal([nameof(IAssociationProcessService.DeactivateProcessAsync)], _service.Calls);
            Assert.Same(input, _service.LastArguments.Single());
        }

        [Fact]
        public async Task DeleteAssociationProcess_PassesTheAssociationAndTheProcess()
        {
            var result = await new AssociationProcessController(_service).DeleteAssociationProcess(4, 7);

            Assert.Equal(StatusCodes.Status200OK, ActionResults.StatusOf(result));
            Assert.Equal([nameof(IAssociationProcessService.DeleteProcessAsync)], _service.Calls);
            Assert.Equal([4, 7], _service.LastArguments);
        }

        [Fact]
        public async Task DeleteAssociationProcess_ServiceAnswersUnprocessable_Returns422()
        {
            _service.Answer = new ResultArgs { StatusCode = ErrorCodes.UnprocessableEntity, StatusMessage = DioceseMessages.ProcessActiveCannotDelete };

            var result = await new AssociationProcessController(_service).DeleteAssociationProcess(4, 7);

            Assert.Equal(StatusCodes.Status422UnprocessableEntity, ActionResults.StatusOf(result));
        }
    }
}
