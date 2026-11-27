namespace CatholicConnect.Donor.API.Tests.Controllers.CfrSync
{
    /// <summary>
    /// Tests for <see cref="CfrSyncController"/>: the class needs a token and the SuperAdmin role, each action has its verb, calls its service method once
    /// with the bound argument and maps the status of the ResultArgs to the HTTP answer; the organisation travels in the request.
    /// </summary>
    public class CfrSyncControllerTests
    {
        private readonly FakeCfrSyncService _service = new();

        private CfrSyncController Controller()
        {
            return new CfrSyncController(_service) { ControllerContext = new ControllerContext { HttpContext = new DefaultHttpContext() } };
        }

        [Fact]
        public void Class_RequiresATokenAndTheSuperAdminRole()
        {
            Assert.NotNull(typeof(CfrSyncController).GetCustomAttribute<AuthorizeAttribute>());
            Assert.Null(typeof(CfrSyncController).GetCustomAttribute<AllowAnonymousAttribute>());
            Assert.Equal([DonorRole.SuperAdmin], typeof(CfrSyncController).GetCustomAttribute<DonorRoleAccessAttribute>()!.Roles);
        }

        [Fact]
        public void Actions_HaveTheExpectedVerbs()
        {
            Assert.Single(ActionResults.AttributesOf<HttpGetAttribute>(typeof(CfrSyncController), nameof(CfrSyncController.GetCfrSyncStatus)));
            Assert.Single(ActionResults.AttributesOf<HttpGetAttribute>(typeof(CfrSyncController), nameof(CfrSyncController.GetCfrSyncList)));
            Assert.Single(ActionResults.AttributesOf<HttpPostAttribute>(typeof(CfrSyncController), nameof(CfrSyncController.RunCfrSync)));
            Assert.Single(ActionResults.AttributesOf<HttpPutAttribute>(typeof(CfrSyncController), nameof(CfrSyncController.UpdateCfrEnabled)));
        }

        [Fact]
        public void Dto_CarriesTheOrganisationAndTheSwitchOnly()
        {
            string[] names = [.. typeof(CfrEnableDTO).GetProperties().Select(property => property.Name).Order()];

            Assert.Equal([nameof(CfrEnableDTO.IsEnabled), nameof(CfrEnableDTO.OrganizationId)], names);
        }

        [Fact]
        public async Task GetCfrSyncStatus_ServiceSucceeds_ReturnsOkAndPassesTheQuery()
        {
            var query = new CfrOrganizationDTO { OrganizationId = 12 };

            var result = await Controller().GetCfrSyncStatus(query);

            Assert.Equal(StatusCodes.Status200OK, ActionResults.StatusOf(result));
            Assert.Equal([nameof(ICfrSyncService.GetCfrSyncStatusAsync)], _service.Calls);
            Assert.Same(query, _service.LastArgument);
        }

        [Fact]
        public async Task GetCfrSyncList_ServiceSucceeds_ReturnsOkAndPassesTheQuery()
        {
            var query = new CfrSyncListQueryDTO { OrganizationId = 12 };

            var result = await Controller().GetCfrSyncList(query);

            Assert.Equal(StatusCodes.Status200OK, ActionResults.StatusOf(result));
            Assert.Equal([nameof(ICfrSyncService.GetCfrSyncListAsync)], _service.Calls);
            Assert.Same(query, _service.LastArgument);
        }

        [Fact]
        public async Task GetCfrSyncList_ServiceFails_Returns500()
        {
            _service.Answer = new ResultArgs { StatusCode = ErrorCodes.InternalServerError, StatusMessage = ErrorMessages.InternalServerError };

            var result = await Controller().GetCfrSyncList(new CfrSyncListQueryDTO { OrganizationId = 12 });

            Assert.Equal(StatusCodes.Status500InternalServerError, ActionResults.StatusOf(result));
        }

        [Fact]
        public async Task GetCfrSyncStatus_ServiceAnswersNotFound_Returns404()
        {
            _service.Answer = new ResultArgs { StatusCode = ErrorCodes.NotFound, StatusMessage = ErrorMessages.NoRecordFound };

            var result = await Controller().GetCfrSyncStatus(new CfrOrganizationDTO { OrganizationId = 12 });

            Assert.Equal(StatusCodes.Status404NotFound, ActionResults.StatusOf(result));
        }

        [Fact]
        public async Task RunCfrSync_ServiceSucceeds_ReturnsOkAndPassesTheBody()
        {
            var input = new CfrSyncRunDTO { OrganizationId = 12 };

            var result = await Controller().RunCfrSync(input);

            Assert.Equal(StatusCodes.Status200OK, ActionResults.StatusOf(result));
            Assert.Equal([nameof(ICfrSyncService.RunCfrSyncAsync)], _service.Calls);
            Assert.Same(input, _service.LastArgument);
        }

        [Fact]
        public async Task RunCfrSync_ServiceAnswersPreconditionFailed_Returns412()
        {
            _service.Answer = new ResultArgs { StatusCode = ErrorCodes.PreconditionFailed, StatusMessage = EDCommonMessages.CfrSyncNotConfigured };

            var result = await Controller().RunCfrSync(new CfrSyncRunDTO { OrganizationId = 12 });

            Assert.Equal(StatusCodes.Status412PreconditionFailed, ActionResults.StatusOf(result));
        }

        [Fact]
        public async Task UpdateCfrEnabled_ServiceSucceeds_ReturnsOkAndPassesTheBody()
        {
            var input = new CfrEnableDTO { OrganizationId = 12, IsEnabled = true };

            var result = await Controller().UpdateCfrEnabled(input);

            Assert.Equal(StatusCodes.Status200OK, ActionResults.StatusOf(result));
            Assert.Equal([nameof(ICfrSyncService.UpdateCfrEnabledAsync)], _service.Calls);
            Assert.Same(input, _service.LastArgument);
        }

        [Fact]
        public async Task UpdateCfrEnabled_ServiceAnswersUnprocessable_Returns422()
        {
            _service.Answer = new ResultArgs { StatusCode = ErrorCodes.UnprocessableEntity, StatusMessage = EDCommonMessages.CfrSyncAdminRequired };

            var result = await Controller().UpdateCfrEnabled(new CfrEnableDTO { OrganizationId = 12 });

            Assert.Equal(StatusCodes.Status422UnprocessableEntity, ActionResults.StatusOf(result));
        }
    }
}
