namespace CatholicConnect.Congregation.API.Tests.Controllers.Institution
{
    /// <summary>
    /// Tests for <see cref="InstitutionParishController"/> of the Congregation portal (Institutions phase IN1): the class is protected by the token and the Institutions
    /// feature (8) for a Provincial only, the actions carry their verbs and bodies, and each action calls its service method once with its argument and maps the status.
    /// </summary>
    public class InstitutionParishControllerTests
    {
        private readonly FakeInstitutionParishService _parishService = new();

        private InstitutionParishController ParishController()
        {
            return new InstitutionParishController(_parishService) { ControllerContext = new ControllerContext { HttpContext = new DefaultHttpContext() } };
        }

        [Fact]
        public void Class_RequiresATokenAndTheInstitutionsFeatureForAProvincial()
        {
            var controller = typeof(InstitutionParishController);
            var access = controller.GetCustomAttribute<FeatureAccessAttribute>()!;

            Assert.NotNull(controller.GetCustomAttribute<AuthorizeAttribute>());
            Assert.Equal(CongregationFeature.Institutions, access.Feature);
            Assert.True(access.ProvincialOnly);
            foreach (var method in controller.GetMethods(BindingFlags.Public | BindingFlags.Instance | BindingFlags.DeclaredOnly))
            {
                Assert.Null(method.GetCustomAttribute<FeatureAccessAttribute>());
                Assert.Null(method.GetCustomAttribute<AllowAnonymousAttribute>());
                Assert.Equal(method.Name, method.GetCustomAttribute<ActionNameAttribute>()!.Name);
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
            Assert.NotNull(parishType.GetMethod(nameof(InstitutionParishController.SaveSupportingParish))!.GetParameters().Single().GetCustomAttribute<FromBodyAttribute>());
            Assert.NotNull(parishType.GetMethod(nameof(InstitutionParishController.EndSupportingParish))!.GetParameters().Single().GetCustomAttribute<FromBodyAttribute>());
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

        [Fact]
        public async Task SaveSupportingParish_ServiceForbidden_Returns403()
        {
            _parishService.Answer = new ResultArgs { StatusCode = ErrorCodes.Forbidden, StatusMessage = DPCommonMessages.InstitutionNotOwned };

            var result = await ParishController().SaveSupportingParish(new InstitutionParishDTO { InstitutionId = 4, ParishId = 7 });

            Assert.Equal(StatusCodes.Status403Forbidden, ActionResults.StatusOf(result));
        }
    }
}
