namespace CatholicConnect.Donor.API.Tests.Controllers.Organization
{
    /// <summary>
    /// Tests for <see cref="OrganizationController"/>: a token and the SuperAdmin role are required, each action has its verb, calls its service
    /// method once with the bound input and maps the status of the ResultArgs to the HTTP answer; the logo download answers a file.
    /// </summary>
    public class OrganizationControllerTests
    {
        private readonly FakeServices _service = new();

        private OrganizationController Controller()
        {
            return new OrganizationController(_service) { ControllerContext = new ControllerContext { HttpContext = new DefaultHttpContext() } };
        }

        [Fact]
        public void Class_NeedsATokenAndTheSuperAdminRole()
        {
            Assert.NotNull(typeof(OrganizationController).GetCustomAttribute<AuthorizeAttribute>());
            Assert.Equal([DonorRole.SuperAdmin], typeof(OrganizationController).GetCustomAttribute<DonorRoleAccessAttribute>()!.Roles);
        }

        [Theory]
        [InlineData(nameof(OrganizationController.GetList), typeof(HttpGetAttribute))]
        [InlineData(nameof(OrganizationController.GetById), typeof(HttpGetAttribute))]
        [InlineData(nameof(OrganizationController.GetLogo), typeof(HttpGetAttribute))]
        [InlineData(nameof(OrganizationController.GetAccessRights), typeof(HttpGetAttribute))]
        [InlineData(nameof(OrganizationController.Create), typeof(HttpPostAttribute))]
        [InlineData(nameof(OrganizationController.UploadLogo), typeof(HttpPostAttribute))]
        [InlineData(nameof(OrganizationController.Update), typeof(HttpPutAttribute))]
        [InlineData(nameof(OrganizationController.SaveAccessRights), typeof(HttpPutAttribute))]
        public void Actions_HaveTheirVerb(string action, Type verb)
        {
            Assert.Contains(ActionResults.AttributesOf<HttpMethodAttribute>(typeof(OrganizationController), action), attribute => attribute.GetType() == verb);
        }

        [Fact]
        public async Task GetList_ServiceSucceeds_ReturnsOkAndPassesTheQuery()
        {
            var query = new OrganizationQueryDTO { Search = "St" };

            var result = await Controller().GetList(query);

            Assert.Equal(StatusCodes.Status200OK, ActionResults.StatusOf(result));
            Assert.Equal([nameof(IOrganizationService.GetListAsync)], _service.Calls);
            Assert.Same(query, _service.LastArgument);
        }

        [Theory]
        [InlineData(ErrorCodes.Success, StatusCodes.Status200OK)]
        [InlineData(ErrorCodes.NotFound, StatusCodes.Status404NotFound)]
        public async Task GetById_ServiceStatus_BecomesTheHttpStatus(int status, int http)
        {
            _service.Answer = new ResultArgs { StatusCode = status, StatusMessage = ErrorMessages.Success };

            var result = await Controller().GetById(1104);

            Assert.Equal(http, ActionResults.StatusOf(result));
            Assert.Equal(1104, _service.LastArgument);
        }

        [Fact]
        public async Task GetLogo_File_ReturnsTheFile()
        {
            _service.Answer = new ResultArgs { StatusCode = ErrorCodes.Success, ResultData = new FileDownloadResult { Content = [1], ContentType = "image/png" } };

            var result = await Controller().GetLogo(1104);

            Assert.Equal("image/png", Assert.IsType<FileContentResult>(result).ContentType);
            Assert.Equal([nameof(IOrganizationService.GetLogoAsync)], _service.Calls);
        }

        [Fact]
        public async Task GetLogo_NotFound_Returns404()
        {
            _service.Answer = new ResultArgs { StatusCode = ErrorCodes.NotFound, StatusMessage = ErrorMessages.NoRecordFound };

            var result = await Controller().GetLogo(1104);

            Assert.Equal(StatusCodes.Status404NotFound, ActionResults.StatusOf(result));
        }

        [Fact]
        public async Task GetAccessRights_ServiceSucceeds_ReturnsOk()
        {
            var result = await Controller().GetAccessRights(new OrganizationQueryDTO());

            Assert.Equal(StatusCodes.Status200OK, ActionResults.StatusOf(result));
            Assert.Equal([nameof(IOrganizationService.GetAccessRightsAsync)], _service.Calls);
        }

        [Theory]
        [InlineData(ErrorCodes.Created, StatusCodes.Status201Created)]
        [InlineData(ErrorCodes.Conflict, StatusCodes.Status409Conflict)]
        [InlineData(ErrorCodes.UnprocessableEntity, StatusCodes.Status422UnprocessableEntity)]
        public async Task Create_ServiceStatus_BecomesTheHttpStatus(int status, int http)
        {
            _service.Answer = new ResultArgs { StatusCode = status, StatusMessage = ErrorMessages.Success };
            var input = new OrganizationCreateDTO { OrganizationName = "Org" };

            var result = await Controller().Create(input);

            Assert.Equal(http, ActionResults.StatusOf(result));
            Assert.Equal([nameof(IOrganizationService.CreateAsync)], _service.Calls);
            Assert.Same(input, _service.LastArgument);
        }

        [Theory]
        [InlineData(ErrorCodes.Success, StatusCodes.Status200OK)]
        [InlineData(ErrorCodes.NotFound, StatusCodes.Status404NotFound)]
        [InlineData(ErrorCodes.UnprocessableEntity, StatusCodes.Status422UnprocessableEntity)]
        public async Task Update_ServiceStatus_BecomesTheHttpStatus(int status, int http)
        {
            _service.Answer = new ResultArgs { StatusCode = status, StatusMessage = ErrorMessages.Success };
            var input = new OrganizationUpdateDTO { OrganizationId = 1104 };

            var result = await Controller().Update(input);

            Assert.Equal(http, ActionResults.StatusOf(result));
            Assert.Same(input, _service.LastArgument);
        }

        [Fact]
        public async Task UploadLogo_ServiceSucceeds_ReturnsOkAndPassesTheForm()
        {
            var input = new OrganizationLogoDTO { OrganizationId = 1104 };

            var result = await Controller().UploadLogo(input);

            Assert.Equal(StatusCodes.Status200OK, ActionResults.StatusOf(result));
            Assert.Equal([nameof(IOrganizationService.UploadLogoAsync)], _service.Calls);
            Assert.Same(input, _service.LastArgument);
        }

        [Fact]
        public async Task SaveAccessRights_ServiceSucceeds_ReturnsOkAndPassesTheRows()
        {
            var input = new OrganizationAccessDTO { Items = [new OrganizationAccessItemDTO { OrganizationId = 1104 }] };

            var result = await Controller().SaveAccessRights(input);

            Assert.Equal(StatusCodes.Status200OK, ActionResults.StatusOf(result));
            Assert.Same(input, _service.LastArgument);
        }

        [Fact]
        public async Task SaveAccessRights_EventAccess_ReachesTheService()
        {
            var input = new OrganizationAccessDTO { Items = [new OrganizationAccessItemDTO { OrganizationId = 1104, IsDmsAccess = true, IsEventAccess = true }] };

            await Controller().SaveAccessRights(input);

            Assert.Equal([nameof(IOrganizationService.SaveAccessRightsAsync)], _service.Calls);
            Assert.True(Assert.Single(Assert.IsType<OrganizationAccessDTO>(_service.LastArgument).Items).IsEventAccess);
        }

        [Fact]
        public async Task Update_EventAccess_ReachesTheService()
        {
            var input = new OrganizationUpdateDTO { OrganizationId = 1104, IsEventAccess = true };

            await Controller().Update(input);

            Assert.Equal([nameof(IOrganizationService.UpdateAsync)], _service.Calls);
            Assert.True(Assert.IsType<OrganizationUpdateDTO>(_service.LastArgument).IsEventAccess);
        }
    }
}
