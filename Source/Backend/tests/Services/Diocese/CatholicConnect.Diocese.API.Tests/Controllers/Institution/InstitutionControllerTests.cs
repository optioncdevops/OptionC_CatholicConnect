namespace CatholicConnect.Diocese.API.Tests.Controllers.Institution
{
    /// <summary>
    /// Tests for <see cref="InstitutionController"/>: the class is protected by the token and the Institutions feature (73), the actions carry their verbs and body sources,
    /// and each action calls its service method once with its argument and maps the status of the ResultArgs.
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
            var controller = typeof(InstitutionController);
            Assert.NotNull(controller.GetCustomAttribute<AuthorizeAttribute>());
            Assert.Equal(DioceseFeature.Institutions, controller.GetCustomAttribute<FeatureAccessAttribute>()!.Feature);
            foreach (var method in controller.GetMethods(BindingFlags.Public | BindingFlags.Instance | BindingFlags.DeclaredOnly))
            {
                Assert.Null(method.GetCustomAttribute<FeatureAccessAttribute>());
            }
        }

        [Fact]
        public void Actions_CarryTheirVerbsAndBodies()
        {
            var type = typeof(InstitutionController);
            Assert.Single(ActionResults.AttributesOf<HttpGetAttribute>(type, nameof(InstitutionController.GetInstitutions)));
            Assert.Single(ActionResults.AttributesOf<HttpGetAttribute>(type, nameof(InstitutionController.GetInstitution)));
            Assert.Single(ActionResults.AttributesOf<HttpGetAttribute>(type, nameof(InstitutionController.GetInstitutionOptions)));
            Assert.Single(ActionResults.AttributesOf<HttpGetAttribute>(type, nameof(InstitutionController.GetSimilarInstitutions)));
            Assert.Single(ActionResults.AttributesOf<HttpGetAttribute>(type, nameof(InstitutionController.GetInstitutionAdministrators)));
            Assert.Single(ActionResults.AttributesOf<HttpPostAttribute>(type, nameof(InstitutionController.SaveInstitution)));
            Assert.Single(ActionResults.AttributesOf<HttpPutAttribute>(type, nameof(InstitutionController.UpdateInstitution)));
            Assert.Single(ActionResults.AttributesOf<HttpPutAttribute>(type, nameof(InstitutionController.CloseInstitution)));
            Assert.Single(ActionResults.AttributesOf<HttpPutAttribute>(type, nameof(InstitutionController.ReopenInstitution)));
            Assert.Single(ActionResults.AttributesOf<HttpDeleteAttribute>(type, nameof(InstitutionController.DeleteInstitution)));
            Assert.NotNull(type.GetMethod(nameof(InstitutionController.SaveInstitution))!.GetParameters().Single().GetCustomAttribute<FromBodyAttribute>());
            Assert.NotNull(type.GetMethod(nameof(InstitutionController.UpdateInstitution))!.GetParameters().Single().GetCustomAttribute<FromBodyAttribute>());
            Assert.NotNull(type.GetMethod(nameof(InstitutionController.CloseInstitution))!.GetParameters().Single().GetCustomAttribute<FromBodyAttribute>());
        }

        [Fact]
        public async Task InstitutionActions_CallTheirServiceMethodsWithTheirArguments()
        {
            var query = new InstitutionQueryDTO { Search = "St" };
            var similar = new InstitutionSimilarQueryDTO { Name = "St Mary" };
            var add = new InstitutionDTO { Name = "St Mary School", InstitutionTypeId = 1, SponsorKind = 1 };
            var update = new InstitutionUpdateDTO { Id = 4, Name = "St Mary School", InstitutionTypeId = 1, SponsorKind = 1 };
            var close = new InstitutionCloseDTO { Id = 4, ClosedOn = new DateTime(2026, 1, 31, 0, 0, 0, DateTimeKind.Utc) };

            Assert.Equal(StatusCodes.Status200OK, ActionResults.StatusOf(await Controller().GetInstitutions(query)));
            Assert.Same(query, _service.LastArgument);
            Assert.Equal(StatusCodes.Status200OK, ActionResults.StatusOf(await Controller().GetInstitution(4)));
            Assert.Equal(4, _service.LastArgument);
            Assert.Equal(StatusCodes.Status200OK, ActionResults.StatusOf(await Controller().GetInstitutionOptions()));
            Assert.Equal(StatusCodes.Status200OK, ActionResults.StatusOf(await Controller().GetSimilarInstitutions(similar)));
            Assert.Same(similar, _service.LastArgument);
            Assert.Equal(StatusCodes.Status200OK, ActionResults.StatusOf(await Controller().GetInstitutionAdministrators(4)));
            Assert.Equal(StatusCodes.Status200OK, ActionResults.StatusOf(await Controller().SaveInstitution(add)));
            Assert.Same(add, _service.LastArgument);
            Assert.Equal(StatusCodes.Status200OK, ActionResults.StatusOf(await Controller().UpdateInstitution(update)));
            Assert.Same(update, _service.LastArgument);
            Assert.Equal(StatusCodes.Status200OK, ActionResults.StatusOf(await Controller().CloseInstitution(close)));
            Assert.Same(close, _service.LastArgument);
            Assert.Equal(StatusCodes.Status200OK, ActionResults.StatusOf(await Controller().ReopenInstitution(4)));
            Assert.Equal(StatusCodes.Status200OK, ActionResults.StatusOf(await Controller().DeleteInstitution(4)));
            Assert.Equal(4, _service.LastArgument);
            Assert.Equal([nameof(IInstitutionService.GetListAsync), nameof(IInstitutionService.GetByIdAsync), nameof(IInstitutionService.GetOptionsAsync), nameof(IInstitutionService.GetSimilarAsync), nameof(IInstitutionService.GetAdministratorsAsync), nameof(IInstitutionService.AddAsync), nameof(IInstitutionService.UpdateAsync), nameof(IInstitutionService.CloseAsync), nameof(IInstitutionService.ReopenAsync), nameof(IInstitutionService.DeleteAsync)], _service.Calls);
        }

        [Fact]
        public async Task SaveInstitution_ServiceConflict_Returns409()
        {
            _service.Answer = new ResultArgs { StatusCode = ErrorCodes.Conflict, StatusMessage = DPCommonMessages.InstitutionNameExists };

            var result = await Controller().SaveInstitution(new InstitutionDTO());

            Assert.Equal(StatusCodes.Status409Conflict, ActionResults.StatusOf(result));
        }

        [Fact]
        public async Task UpdateInstitution_ServiceForbidden_Returns403()
        {
            _service.Answer = new ResultArgs { StatusCode = ErrorCodes.Forbidden, StatusMessage = DPCommonMessages.InstitutionNotOwned };

            var result = await Controller().UpdateInstitution(new InstitutionUpdateDTO { Id = 4 });

            Assert.Equal(StatusCodes.Status403Forbidden, ActionResults.StatusOf(result));
        }

    }
}
