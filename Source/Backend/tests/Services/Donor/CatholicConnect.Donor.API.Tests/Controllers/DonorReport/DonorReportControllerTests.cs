namespace CatholicConnect.Donor.API.Tests.Controllers.DonorReport
{
    /// <summary>
    /// Tests of DonorReportController: a token and only the Admin role on the class (the legacy routes took the organisation from the query
    /// string, defect 1), every action a GET, the service call, the status mapping and the Excel files.
    /// </summary>
    public class DonorReportControllerTests
    {
        private readonly FakeDonorReportService _service = new();

        /// <summary>Builds the controller with an empty HTTP context.</summary>
        /// <returns>The controller.</returns>
        private DonorReportController Controller()
        {
            return new DonorReportController(_service) { ControllerContext = new ControllerContext { HttpContext = new DefaultHttpContext() } };
        }

        /// <summary>The class needs a token and the Admin role; every action is a GET and none is anonymous.</summary>
        [Fact]
        public void Class_IsAdminWithGets()
        {
            var actions = typeof(DonorReportController).GetMethods(BindingFlags.Public | BindingFlags.Instance | BindingFlags.DeclaredOnly);

            Assert.NotNull(typeof(DonorReportController).GetCustomAttribute<AuthorizeAttribute>());
            Assert.Equal([DonorRole.Admin], typeof(DonorReportController).GetCustomAttribute<DonorRoleAccessAttribute>()!.Roles);
            Assert.Equal(5, actions.Length);
            Assert.All(actions, method => Assert.NotNull(method.GetCustomAttribute<HttpGetAttribute>()));
            Assert.All(actions, method => Assert.Null(method.GetCustomAttribute<AllowAnonymousAttribute>()));
        }

        /// <summary>Every list action calls its service method and answers its status.</summary>
        /// <param name="status">The service status.</param>
        /// <param name="http">The HTTP status.</param>
        [Theory]
        [InlineData(ErrorCodes.Success, StatusCodes.Status200OK)]
        [InlineData(ErrorCodes.InternalServerError, StatusCodes.Status500InternalServerError)]
        public async Task Lists_ServiceStatus_BecomesTheHttpStatus(int status, int http)
        {
            _service.Answer = new ResultArgs { StatusCode = status, StatusMessage = ErrorMessages.Success };

            IActionResult[] results = [await Controller().GetFilters(), await Controller().GetList(new DonorReportQueryDTO()), await Controller().GetTopDonors(new TopDonorQueryDTO())];

            Assert.All(results, result => Assert.Equal(http, ActionResults.StatusOf(result)));
            Assert.Equal([nameof(IDonorReportService.GetFiltersAsync), nameof(IDonorReportService.GetListAsync), nameof(IDonorReportService.GetTopDonorsAsync)], _service.Calls);
        }

        /// <summary>The exports answer the workbook as a file, and a refusal (422) as its status.</summary>
        [Fact]
        public async Task Exports_File_IsReturned()
        {
            _service.Answer = new ResultArgs { StatusCode = ErrorCodes.Success, ResultData = new FileDownloadResult { Content = [0x50, 0x4B], ContentType = ReportLimits.ExportContentType, FileName = ReportLimits.DonorListFileName } };
            var list = Assert.IsType<FileContentResult>(await Controller().Export(new DonorReportQueryDTO()));
            var top = Assert.IsType<FileContentResult>(await Controller().ExportTopDonors(new TopDonorQueryDTO()));
            _service.Answer = new ResultArgs { StatusCode = ErrorCodes.UnprocessableEntity, StatusMessage = DonorMessages.ReportTooManyRows };

            Assert.Equal(ReportLimits.ExportContentType, list.ContentType);
            Assert.Equal(ReportLimits.ExportContentType, top.ContentType);
            Assert.Equal(StatusCodes.Status422UnprocessableEntity, ActionResults.StatusOf(await Controller().Export(new DonorReportQueryDTO())));
            Assert.Equal(StatusCodes.Status422UnprocessableEntity, ActionResults.StatusOf(await Controller().ExportTopDonors(new TopDonorQueryDTO())));
        }
    }
}
