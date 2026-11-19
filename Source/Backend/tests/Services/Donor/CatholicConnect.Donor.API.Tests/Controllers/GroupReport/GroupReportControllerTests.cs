namespace CatholicConnect.Donor.API.Tests.Controllers.GroupReport
{
    /// <summary>
    /// Tests of GroupReportController: a token and only the Admin role on the class (the legacy route took the organisation from the query
    /// string, defect 1), every action a GET, the service call, the status mapping (404 for another organisation's group) and the Excel file.
    /// </summary>
    public class GroupReportControllerTests
    {
        private readonly FakeGroupReportService _service = new();

        /// <summary>Builds the controller with an empty HTTP context.</summary>
        /// <returns>The controller.</returns>
        private GroupReportController Controller()
        {
            return new GroupReportController(_service) { ControllerContext = new ControllerContext { HttpContext = new DefaultHttpContext() } };
        }

        /// <summary>The class needs a token and the Admin role; its three actions are GETs and none is anonymous.</summary>
        [Fact]
        public void Class_IsAdminWithGets()
        {
            var actions = typeof(GroupReportController).GetMethods(BindingFlags.Public | BindingFlags.Instance | BindingFlags.DeclaredOnly);

            Assert.NotNull(typeof(GroupReportController).GetCustomAttribute<AuthorizeAttribute>());
            Assert.Equal([DonorRole.Admin], typeof(GroupReportController).GetCustomAttribute<DonorRoleAccessAttribute>()!.Roles);
            Assert.Equal(3, actions.Length);
            Assert.All(actions, method => Assert.NotNull(method.GetCustomAttribute<HttpGetAttribute>()));
            Assert.All(actions, method => Assert.Null(method.GetCustomAttribute<AllowAnonymousAttribute>()));
        }

        /// <summary>The reads call their service method and answer its status.</summary>
        /// <param name="status">The service status.</param>
        /// <param name="http">The HTTP status.</param>
        [Theory]
        [InlineData(ErrorCodes.Success, StatusCodes.Status200OK)]
        [InlineData(ErrorCodes.NotFound, StatusCodes.Status404NotFound)]
        public async Task Reads_ServiceStatus_BecomesTheHttpStatus(int status, int http)
        {
            _service.Answer = new ResultArgs { StatusCode = status, StatusMessage = ErrorMessages.Success };

            IActionResult[] results = [await Controller().GetGroups(), await Controller().GetList(new GroupReportQueryDTO { GroupId = 3 })];

            Assert.All(results, result => Assert.Equal(http, ActionResults.StatusOf(result)));
            Assert.Equal([nameof(IGroupReportService.GetGroupsAsync), nameof(IGroupReportService.GetListAsync)], _service.Calls);
        }

        /// <summary>Export answers the workbook as a file, and a refusal as its status.</summary>
        [Fact]
        public async Task Export_File_IsReturned()
        {
            _service.Answer = new ResultArgs { StatusCode = ErrorCodes.Success, ResultData = new FileDownloadResult { Content = [0x50, 0x4B], ContentType = ReportLimits.ExportContentType, FileName = ReportLimits.GroupFileName } };
            var file = Assert.IsType<FileContentResult>(await Controller().Export(new GroupReportQueryDTO()));
            _service.Answer = new ResultArgs { StatusCode = ErrorCodes.NotFound, StatusMessage = ErrorMessages.NoRecordFound };

            Assert.Equal(ReportLimits.GroupFileName, file.FileDownloadName);
            Assert.Equal(StatusCodes.Status404NotFound, ActionResults.StatusOf(await Controller().Export(new GroupReportQueryDTO { GroupId = 99 })));
        }
    }
}
