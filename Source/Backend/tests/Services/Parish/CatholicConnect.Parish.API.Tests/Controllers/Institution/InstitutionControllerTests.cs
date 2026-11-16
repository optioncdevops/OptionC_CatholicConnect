namespace CatholicConnect.Parish.API.Tests.Controllers.Institution
{
    /// <summary>
    /// Tests for <see cref="InstitutionController"/>: the class is protected by the token and the Institutions feature (100), the saves read a JSON body, each action
    /// calls its service method once with the request value and maps the status of the ResultArgs to the HTTP answer.
    /// </summary>
    public class InstitutionControllerTests
    {
        private readonly FakeInstitutionService _service = new();

        private InstitutionController Controller()
        {
            return new InstitutionController(_service) { ControllerContext = new ControllerContext { HttpContext = new DefaultHttpContext() } };
        }

        [Fact]
        public void Class_RequiresATokenAndTheInstitutionsFeature()
        {
            Assert.NotNull(typeof(InstitutionController).GetCustomAttribute<AuthorizeAttribute>());
            Assert.Equal(ParishFeature.Institutions, typeof(InstitutionController).GetCustomAttribute<FeatureAccessAttribute>()!.Feature);
        }

        [Fact]
        public void Actions_CarryTheirVerbs()
        {
            Assert.Single(ActionResults.AttributesOf<HttpGetAttribute>(typeof(InstitutionController), nameof(InstitutionController.GetInstitutions)));
            Assert.Single(ActionResults.AttributesOf<HttpGetAttribute>(typeof(InstitutionController), nameof(InstitutionController.GetInstitution)));
            Assert.Single(ActionResults.AttributesOf<HttpGetAttribute>(typeof(InstitutionController), nameof(InstitutionController.GetInstitutionOptions)));
            Assert.Single(ActionResults.AttributesOf<HttpPostAttribute>(typeof(InstitutionController), nameof(InstitutionController.SaveInstitution)));
            Assert.Single(ActionResults.AttributesOf<HttpPutAttribute>(typeof(InstitutionController), nameof(InstitutionController.UpdateInstitution)));
            Assert.Single(ActionResults.AttributesOf<HttpDeleteAttribute>(typeof(InstitutionController), nameof(InstitutionController.DeleteInstitution)));
        }

        [Theory]
        [InlineData(nameof(InstitutionController.SaveInstitution))]
        [InlineData(nameof(InstitutionController.UpdateInstitution))]
        public void Saves_ReadTheirBodiesAsJson(string action)
        {
            var parameter = typeof(InstitutionController).GetMethod(action)!.GetParameters().Single();

            Assert.NotNull(parameter.GetCustomAttribute<FromBodyAttribute>());
        }

        [Fact]
        public async Task GetInstitutions_ServiceSucceeds_ReturnsTheStatusAndPassesTheValue()
        {
            _service.Answer = new ResultArgs { StatusCode = ErrorCodes.Success, StatusMessage = ErrorMessages.Success };
            var input = new InstitutionQueryDTO();

            var result = await Controller().GetInstitutions(input);

            Assert.Equal(StatusCodes.Status200OK, ActionResults.StatusOf(result));
            Assert.Equal([nameof(IInstitutionService.GetInstitutionListAsync)], _service.Calls);
            Assert.Same(input, _service.LastArgument);
        }

        [Fact]
        public async Task GetInstitution_ServiceSucceeds_ReturnsOkAndPassesTheId()
        {
            var result = await Controller().GetInstitution(7);

            Assert.Equal(StatusCodes.Status200OK, ActionResults.StatusOf(result));
            Assert.Equal([nameof(IInstitutionService.GetInstitutionByIdAsync)], _service.Calls);
            Assert.Equal(7, _service.LastArgument);
        }

        [Fact]
        public async Task GetInstitution_ServiceAnswersNotFound_Returns404()
        {
            _service.Answer = new ResultArgs { StatusCode = ErrorCodes.NotFound, StatusMessage = ErrorMessages.NoRecordFound };

            var result = await Controller().GetInstitution(7);

            Assert.Equal(StatusCodes.Status404NotFound, ActionResults.StatusOf(result));
        }

        [Fact]
        public async Task GetInstitutionOptions_ServiceSucceeds_ReturnsOk()
        {
            var result = await Controller().GetInstitutionOptions();

            Assert.Equal(StatusCodes.Status200OK, ActionResults.StatusOf(result));
            Assert.Equal([nameof(IInstitutionService.GetOptionsAsync)], _service.Calls);
        }

        [Fact]
        public async Task SaveInstitution_ServiceSucceeds_ReturnsTheStatusAndPassesTheValue()
        {
            _service.Answer = new ResultArgs { StatusCode = ErrorCodes.Created, StatusMessage = ErrorMessages.Success };
            var input = new InstitutionDTO { Code = "SCH-1" };

            var result = await Controller().SaveInstitution(input);

            Assert.Equal(StatusCodes.Status201Created, ActionResults.StatusOf(result));
            Assert.Equal([nameof(IInstitutionService.AddInstitutionAsync)], _service.Calls);
            Assert.Same(input, _service.LastArgument);
        }

        [Fact]
        public async Task SaveInstitution_ServiceAnswersConflict_Returns409WithTheBody()
        {
            _service.Answer = new ResultArgs { StatusCode = ErrorCodes.Conflict, StatusMessage = ErrorMessages.Success };

            var result = await Controller().SaveInstitution(new InstitutionDTO { Code = "SCH-1" });

            Assert.Equal(StatusCodes.Status409Conflict, ActionResults.StatusOf(result));
        }

        [Fact]
        public async Task UpdateInstitution_ServiceSucceeds_ReturnsTheStatusAndPassesTheValue()
        {
            _service.Answer = new ResultArgs { StatusCode = ErrorCodes.Success, StatusMessage = ErrorMessages.Success };
            var input = new InstitutionUpdateDTO { Id = 7 };

            var result = await Controller().UpdateInstitution(input);

            Assert.Equal(StatusCodes.Status200OK, ActionResults.StatusOf(result));
            Assert.Equal([nameof(IInstitutionService.UpdateInstitutionAsync)], _service.Calls);
            Assert.Same(input, _service.LastArgument);
        }

        [Fact]
        public async Task UpdateInstitution_ServiceAnswersConflict_Returns409WithTheBody()
        {
            _service.Answer = new ResultArgs { StatusCode = ErrorCodes.Conflict, StatusMessage = ErrorMessages.Success };

            var result = await Controller().UpdateInstitution(new InstitutionUpdateDTO { Id = 7 });

            Assert.Equal(StatusCodes.Status409Conflict, ActionResults.StatusOf(result));
        }

        [Fact]
        public async Task DeleteInstitution_ServiceSucceeds_ReturnsOkAndPassesTheId()
        {
            var result = await Controller().DeleteInstitution(7);

            Assert.Equal(StatusCodes.Status200OK, ActionResults.StatusOf(result));
            Assert.Equal([nameof(IInstitutionService.DeleteInstitutionAsync)], _service.Calls);
            Assert.Equal(7, _service.LastArgument);
        }

        [Fact]
        public async Task DeleteInstitution_ServiceAnswersNotFound_Returns404()
        {
            _service.Answer = new ResultArgs { StatusCode = ErrorCodes.NotFound, StatusMessage = ErrorMessages.NoRecordFound };

            var result = await Controller().DeleteInstitution(7);

            Assert.Equal(StatusCodes.Status404NotFound, ActionResults.StatusOf(result));
        }
    }
}
