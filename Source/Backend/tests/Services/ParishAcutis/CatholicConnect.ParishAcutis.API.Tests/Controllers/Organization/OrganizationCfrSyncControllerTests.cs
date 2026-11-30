namespace CatholicConnect.ParishAcutis.API.Tests.Controllers.Organization
{
    /// <summary>
    /// Tests for <see cref="OrganizationCfrSyncController"/>: a token and the Organizations right on the class, the verb and catalog name of each action, the body actions
    /// read JSON, and each action calls its EDCommon service method once with the request and returns the service's status.
    /// </summary>
    public class OrganizationCfrSyncControllerTests
    {
        private readonly FakeEventDonorCfrSyncService _service = new();

        private OrganizationCfrSyncController Controller()
        {
            return new OrganizationCfrSyncController(_service) { ControllerContext = new ControllerContext { HttpContext = new DefaultHttpContext() } };
        }

        [Fact]
        public void Class_RequiresATokenAndTheOrganizationsRight()
        {
            var type = typeof(OrganizationCfrSyncController);

            Assert.NotNull(type.GetCustomAttribute<AuthorizeAttribute>());
            Assert.Equal(ParishAcutisFeature.Organizations, type.GetCustomAttribute<FeatureAccessAttribute>()!.Feature);
            Assert.Null(type.GetCustomAttribute<AllowAnonymousAttribute>());
        }

        [Fact]
        public void Actions_HaveTheirVerbsAndCatalogNames()
        {
            var type = typeof(OrganizationCfrSyncController);

            Assert.Single(ActionResults.AttributesOf<HttpGetAttribute>(type, nameof(OrganizationCfrSyncController.GetCfrSyncStatus)));
            Assert.Single(ActionResults.AttributesOf<HttpGetAttribute>(type, nameof(OrganizationCfrSyncController.GetCfrSyncList)));
            Assert.Single(ActionResults.AttributesOf<HttpPostAttribute>(type, nameof(OrganizationCfrSyncController.RunCfrSync)));
            Assert.Single(ActionResults.AttributesOf<HttpPutAttribute>(type, nameof(OrganizationCfrSyncController.UpdateCfrEnabled)));
            foreach (string action in new[] { nameof(OrganizationCfrSyncController.GetCfrSyncStatus), nameof(OrganizationCfrSyncController.GetCfrSyncList), nameof(OrganizationCfrSyncController.RunCfrSync), nameof(OrganizationCfrSyncController.UpdateCfrEnabled) })
            {
                Assert.Equal(action, Assert.Single(ActionResults.AttributesOf<ActionNameAttribute>(type, action)).Name);
            }

            Assert.NotNull(type.GetMethod(nameof(OrganizationCfrSyncController.RunCfrSync))!.GetParameters().Single().GetCustomAttribute<FromBodyAttribute>());
            Assert.NotNull(type.GetMethod(nameof(OrganizationCfrSyncController.UpdateCfrEnabled))!.GetParameters().Single().GetCustomAttribute<FromBodyAttribute>());
        }

        [Fact]
        public async Task GetCfrSyncStatus_Success_Returns200AndPassesTheQuery()
        {
            var query = new EdCfrOrganizationDTO { OrganizationId = 1040 };

            var result = await Controller().GetCfrSyncStatus(query);

            Assert.Equal(StatusCodes.Status200OK, ActionResults.StatusOf(result));
            Assert.Equal([nameof(EdICfrSyncService.GetCfrSyncStatusAsync)], _service.Calls);
            Assert.Same(query, _service.LastArgument);
        }

        [Fact]
        public async Task GetCfrSyncList_Success_Returns200AndPassesTheQuery()
        {
            var query = new EdCfrSyncListQueryDTO { OrganizationId = 1040 };

            var result = await Controller().GetCfrSyncList(query);

            Assert.Equal(StatusCodes.Status200OK, ActionResults.StatusOf(result));
            Assert.Same(query, _service.LastArgument);
        }

        [Fact]
        public async Task RunCfrSync_Refused_Returns422()
        {
            _service.Answer = new ResultArgs { StatusCode = ErrorCodes.UnprocessableEntity, StatusMessage = "Refused." };
            var input = new EdCfrSyncRunDTO { OrganizationId = 1040 };

            var result = await Controller().RunCfrSync(input);

            Assert.Equal(StatusCodes.Status422UnprocessableEntity, ActionResults.StatusOf(result));
            Assert.Equal([nameof(EdICfrSyncService.RunCfrSyncAsync)], _service.Calls);
            Assert.Same(input, _service.LastArgument);
        }

        [Fact]
        public async Task UpdateCfrEnabled_NotFound_Returns404()
        {
            _service.Answer = new ResultArgs { StatusCode = ErrorCodes.NotFound, StatusMessage = ErrorMessages.NoRecordFound };
            var input = new EdCfrEnableDTO { OrganizationId = 1040, IsEnabled = true };

            var result = await Controller().UpdateCfrEnabled(input);

            Assert.Equal(StatusCodes.Status404NotFound, ActionResults.StatusOf(result));
            Assert.Same(input, _service.LastArgument);
        }
    }
}
