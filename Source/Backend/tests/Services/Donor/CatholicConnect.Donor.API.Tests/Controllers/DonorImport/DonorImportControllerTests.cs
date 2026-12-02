namespace CatholicConnect.Donor.API.Tests.Controllers.DonorImport
{
    /// <summary>
    /// Tests for <see cref="DonorImportController"/>: a token and the Admin role are required, no input carries a user, organisation or role,
    /// each action has its verb, calls its service method once with the bound input and maps the status of the ResultArgs to the HTTP answer
    /// (the template as a file, 400 a wrong header, 422 rows with errors, 404 nothing to revert).
    /// </summary>
    public class DonorImportControllerTests
    {
        private readonly FakeDonorImportService _service = new();

        private DonorImportController Controller()
        {
            return new DonorImportController(_service) { ControllerContext = new ControllerContext { HttpContext = new DefaultHttpContext() } };
        }

        [Fact]
        public void Class_NeedsATokenAndTheAdminRole()
        {
            Assert.NotNull(typeof(DonorImportController).GetCustomAttribute<AuthorizeAttribute>());
            Assert.Equal([DonorRole.Admin], typeof(DonorImportController).GetCustomAttribute<DonorRoleAccessAttribute>()!.Roles);
        }

        [Fact]
        public void Inputs_CarryNoUserOrganizationOrRole()
        {
            Type[] inputs = [typeof(DonorImportFileDTO), typeof(DonorImportCommitDTO), typeof(DonorImportRowDTO), typeof(DonorImportQueryDTO)];

            Assert.DoesNotContain(inputs.SelectMany(type => type.GetProperties()), property => property.Name is "UserId" or "DonorId" or "OrgId" or "OrganizationId" or "CreatedBy" or "RoleId" or "Password");
        }

        [Theory]
        [InlineData(nameof(DonorImportController.GetTemplate), typeof(HttpGetAttribute))]
        [InlineData(nameof(DonorImportController.GetRevertList), typeof(HttpGetAttribute))]
        [InlineData(nameof(DonorImportController.Validate), typeof(HttpPostAttribute))]
        [InlineData(nameof(DonorImportController.Commit), typeof(HttpPostAttribute))]
        [InlineData(nameof(DonorImportController.Revert), typeof(HttpPostAttribute))]
        public void Actions_HaveTheirVerb(string action, Type verb)
        {
            Assert.Contains(ActionResults.AttributesOf<HttpMethodAttribute>(typeof(DonorImportController), action), attribute => attribute.GetType() == verb);
        }

        [Fact]
        public async Task GetTemplate_ServiceAnswersAFile_ReturnsTheWorkbook()
        {
            _service.Answer = new ResultArgs { StatusCode = ErrorCodes.Success, ResultData = new FileDownloadResult { Content = [0x50, 0x4B], ContentType = DonorImportLimits.ContentType, FileName = DonorImportLimits.TemplateFileName } };

            var result = await Controller().GetTemplate();

            var file = Assert.IsType<FileContentResult>(result);
            Assert.Equal(DonorImportLimits.TemplateFileName, file.FileDownloadName);
            Assert.Equal([nameof(IDonorImportService.GetTemplateAsync)], _service.Calls);
        }

        [Theory]
        [InlineData(ErrorCodes.Success, StatusCodes.Status200OK)]
        [InlineData(ErrorCodes.BadRequest, StatusCodes.Status400BadRequest)]
        public async Task Validate_ServiceStatus_BecomesTheHttpStatus(int status, int http)
        {
            _service.Answer = new ResultArgs { StatusCode = status, StatusMessage = DonorMessages.ImportHeadersInvalid };
            var input = new DonorImportFileDTO();

            var result = await Controller().Validate(input);

            Assert.Equal(http, ActionResults.StatusOf(result));
            Assert.Same(input, _service.LastArgument);
        }

        [Theory]
        [InlineData(ErrorCodes.Success, StatusCodes.Status200OK)]
        [InlineData(ErrorCodes.UnprocessableEntity, StatusCodes.Status422UnprocessableEntity)]
        public async Task Commit_ServiceStatus_BecomesTheHttpStatus(int status, int http)
        {
            _service.Answer = new ResultArgs { StatusCode = status, StatusMessage = DonorMessages.ImportHasErrors };
            var input = new DonorImportCommitDTO { Rows = [new DonorImportRowDTO { FirstName = "Jane" }] };

            var result = await Controller().Commit(input);

            Assert.Equal(http, ActionResults.StatusOf(result));
            Assert.Same(input, _service.LastArgument);
        }

        [Fact]
        public async Task GetRevertList_PassesTheQuery()
        {
            var query = new DonorImportQueryDTO { Search = "Doe" };

            var result = await Controller().GetRevertList(query);

            Assert.Equal(StatusCodes.Status200OK, ActionResults.StatusOf(result));
            Assert.Same(query, _service.LastArgument);
        }

        [Theory]
        [InlineData(ErrorCodes.Success, StatusCodes.Status200OK)]
        [InlineData(ErrorCodes.NotFound, StatusCodes.Status404NotFound)]
        public async Task Revert_ServiceStatus_BecomesTheHttpStatus(int status, int http)
        {
            _service.Answer = new ResultArgs { StatusCode = status, StatusMessage = ErrorMessages.Success };

            var result = await Controller().Revert();

            Assert.Equal(http, ActionResults.StatusOf(result));
            Assert.Equal([nameof(IDonorImportService.RevertAsync)], _service.Calls);
        }
    }
}
