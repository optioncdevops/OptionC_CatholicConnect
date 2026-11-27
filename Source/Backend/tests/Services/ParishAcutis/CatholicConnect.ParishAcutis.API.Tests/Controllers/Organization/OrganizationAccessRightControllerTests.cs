namespace CatholicConnect.ParishAcutis.API.Tests.Controllers.Organization
{
    /// <summary>
    /// Tests for <see cref="OrganizationAccessRightController"/>: the class is protected by the token and the Organization Rights right (feature 15), each action has
    /// its verb and catalog name, the save takes a JSON body, and each action calls its service method once with the bound argument.
    /// </summary>
    public class OrganizationAccessRightControllerTests
    {
        private readonly FakeOrganizationService _service = new();

        private OrganizationAccessRightController Controller()
        {
            return new OrganizationAccessRightController(_service) { ControllerContext = new ControllerContext { HttpContext = new DefaultHttpContext() } };
        }

        [Fact]
        public void Class_RequiresATokenAndTheOrganizationRightsFeature_WithItsVerbsAndNames()
        {
            var type = typeof(OrganizationAccessRightController);

            Assert.NotNull(type.GetCustomAttribute<AuthorizeAttribute>());
            Assert.Equal(ParishAcutisFeature.OrganizationAccessRights, type.GetCustomAttribute<FeatureAccessAttribute>()!.Feature);
            Assert.Single(ActionResults.AttributesOf<HttpGetAttribute>(type, nameof(OrganizationAccessRightController.GetOrganizationAccessRights)));
            Assert.Single(ActionResults.AttributesOf<HttpPutAttribute>(type, nameof(OrganizationAccessRightController.SaveOrganizationAccessRights)));
            foreach (string action in new[] { nameof(OrganizationAccessRightController.GetOrganizationAccessRights), nameof(OrganizationAccessRightController.SaveOrganizationAccessRights) })
            {
                Assert.Equal(action, Assert.Single(ActionResults.AttributesOf<ActionNameAttribute>(type, action)).Name);
            }
        }

        [Fact]
        public async Task GetOrganizationAccessRights_ServiceSucceeds_ReturnsOkAndPassesTheQuery()
        {
            var controller = Controller();
            var query = new OrganizationQueryDTO { Search = "Yes" };

            var result = await controller.GetOrganizationAccessRights(query);

            Assert.Equal(StatusCodes.Status200OK, ActionResults.StatusOf(result));
            Assert.Equal([nameof(IOrganizationService.GetAccessRightListAsync)], _service.Calls);
            Assert.Same(query, _service.LastArgument);
        }

        [Fact]
        public async Task SaveOrganizationAccessRights_ServiceSucceeds_ReturnsOkAndPassesTheInput()
        {
            var controller = Controller();
            var input = new OrganizationAccessDTO { Items = [new OrganizationAccessItemDTO { OrganizationId = 1005 }] };

            var result = await controller.SaveOrganizationAccessRights(input);

            Assert.Equal(StatusCodes.Status200OK, ActionResults.StatusOf(result));
            Assert.Equal([nameof(IOrganizationService.SaveAccessRightsAsync)], _service.Calls);
            Assert.Same(input, _service.LastArgument);
        }

        [Fact]
        public void SaveOrganizationAccessRights_TakesAJsonBody()
        {
            Assert.NotNull(typeof(OrganizationAccessRightController).GetMethod(nameof(OrganizationAccessRightController.SaveOrganizationAccessRights))!.GetParameters().Single().GetCustomAttribute<FromBodyAttribute>());
        }
    }
}
