namespace CatholicConnect.Diocese.API.Tests.Controllers.Institution
{
    /// <summary>
    /// Tests for <see cref="InstitutionParishController"/>: the class is protected by the token and the Institutions feature (73), the actions carry their verbs, and each action calls its service method once with its argument.
    /// </summary>
    public class InstitutionParishControllerTests
    {
        private readonly FakeInstitutionParishService _parishService = new();

        private InstitutionParishController ParishController()
        {
            return new InstitutionParishController(_parishService) { ControllerContext = new ControllerContext { HttpContext = new DefaultHttpContext() } };
        }

        [Fact]
        public void Class_RequiresATokenAndTheInstitutionsFeature()
        {
            var controller = typeof(InstitutionParishController);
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
            var parishType = typeof(InstitutionParishController);
            Assert.Single(ActionResults.AttributesOf<HttpGetAttribute>(parishType, nameof(InstitutionParishController.GetSupportingParishes)));
            Assert.Single(ActionResults.AttributesOf<HttpPostAttribute>(parishType, nameof(InstitutionParishController.SaveSupportingParish)));
            Assert.Single(ActionResults.AttributesOf<HttpPutAttribute>(parishType, nameof(InstitutionParishController.EndSupportingParish)));
            Assert.Single(ActionResults.AttributesOf<HttpDeleteAttribute>(parishType, nameof(InstitutionParishController.DeleteSupportingParish)));
        }

        [Fact]
        public async Task ParishActions_CallTheirServiceMethodsWithTheirArguments()
        {
            var add = new InstitutionParishDTO { InstitutionId = 4, ParishId = 7 };
            var end = new InstitutionParishEndDTO { Id = 9 };

            Assert.Equal(StatusCodes.Status200OK, ActionResults.StatusOf(await ParishController().GetSupportingParishes(4)));
            Assert.Equal(4, _parishService.LastArgument);
            Assert.Equal(StatusCodes.Status200OK, ActionResults.StatusOf(await ParishController().SaveSupportingParish(add)));
            Assert.Same(add, _parishService.LastArgument);
            Assert.Equal(StatusCodes.Status200OK, ActionResults.StatusOf(await ParishController().EndSupportingParish(end)));
            Assert.Same(end, _parishService.LastArgument);
            Assert.Equal(StatusCodes.Status200OK, ActionResults.StatusOf(await ParishController().DeleteSupportingParish(9)));
            Assert.Equal(9, _parishService.LastArgument);
            Assert.Equal([nameof(IInstitutionParishService.GetListAsync), nameof(IInstitutionParishService.AddAsync), nameof(IInstitutionParishService.EndAsync), nameof(IInstitutionParishService.DeleteAsync)], _parishService.Calls);
        }
    }
}
