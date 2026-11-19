namespace CatholicConnect.Donor.API.Tests.Controllers.DonationReport
{
    /// <summary>
    /// Tests of DonationReportController: a token and only the Admin role on the class (the legacy routes took the organisation from the query
    /// string, defects 1 and 4), every action a GET, the service call, the status mapping (404 for another organisation's id) and the files.
    /// </summary>
    public class DonationReportControllerTests
    {
        private readonly FakeDonationReportService _service = new();

        /// <summary>Builds the controller with an empty HTTP context.</summary>
        /// <returns>The controller.</returns>
        private DonationReportController Controller()
        {
            return new DonationReportController(_service) { ControllerContext = new ControllerContext { HttpContext = new DefaultHttpContext() } };
        }

        /// <summary>The class needs a token and the Admin role; its eight actions are GETs and none is anonymous.</summary>
        [Fact]
        public void Class_IsAdminWithGets()
        {
            var actions = typeof(DonationReportController).GetMethods(BindingFlags.Public | BindingFlags.Instance | BindingFlags.DeclaredOnly);

            Assert.NotNull(typeof(DonationReportController).GetCustomAttribute<AuthorizeAttribute>());
            Assert.Equal([DonorRole.Admin], typeof(DonationReportController).GetCustomAttribute<DonorRoleAccessAttribute>()!.Roles);
            Assert.Equal(8, actions.Length);
            Assert.All(actions, method => Assert.NotNull(method.GetCustomAttribute<HttpGetAttribute>()));
            Assert.All(actions, method => Assert.Null(method.GetCustomAttribute<AllowAnonymousAttribute>()));
        }

        /// <summary>Every list action calls its service method and answers its status.</summary>
        /// <param name="status">The service status.</param>
        /// <param name="http">The HTTP status.</param>
        [Theory]
        [InlineData(ErrorCodes.Success, StatusCodes.Status200OK)]
        [InlineData(ErrorCodes.NotFound, StatusCodes.Status404NotFound)]
        [InlineData(ErrorCodes.InternalServerError, StatusCodes.Status500InternalServerError)]
        public async Task Lists_ServiceStatus_BecomesTheHttpStatus(int status, int http)
        {
            _service.Answer = new ResultArgs { StatusCode = status, StatusMessage = ErrorMessages.Success };

            IActionResult[] results = [await Controller().GetEventBased(new EventBasedReportQueryDTO()), await Controller().GetOrganizationBased(new OrganizationBasedReportQueryDTO()), await Controller().GetFamily(new FamilyReportQueryDTO { GroupId = 3 }), await Controller().GetIndividual(new IndividualReportQueryDTO { DonorId = 7 })];

            Assert.All(results, result => Assert.Equal(http, ActionResults.StatusOf(result)));
            Assert.Equal([nameof(IDonationReportService.GetEventBasedAsync), nameof(IDonationReportService.GetOrganizationBasedAsync), nameof(IDonationReportService.GetFamilyAsync), nameof(IDonationReportService.GetIndividualAsync)], _service.Calls);
        }

        /// <summary>The exports answer the workbook as a file, and a refusal as its status.</summary>
        [Fact]
        public async Task Exports_File_IsReturned()
        {
            _service.Answer = new ResultArgs { StatusCode = ErrorCodes.Success, ResultData = new FileDownloadResult { Content = [0x50, 0x4B], ContentType = ReportLimits.ExportContentType, FileName = ReportLimits.EventBasedFileName } };
            IActionResult[] files = [await Controller().ExportEventBased(new EventBasedReportQueryDTO()), await Controller().ExportOrganizationBased(new OrganizationBasedReportQueryDTO()), await Controller().ExportFamily(new FamilyReportQueryDTO { GroupId = 3 }), await Controller().ExportIndividual(new IndividualReportQueryDTO { DonorId = 7 })];
            _service.Answer = new ResultArgs { StatusCode = ErrorCodes.NotFound, StatusMessage = ErrorMessages.NoRecordFound };

            Assert.All(files, file => Assert.Equal(ReportLimits.ExportContentType, Assert.IsType<FileContentResult>(file).ContentType));
            Assert.Equal(StatusCodes.Status404NotFound, ActionResults.StatusOf(await Controller().ExportFamily(new FamilyReportQueryDTO { GroupId = 99 })));
            Assert.Equal([nameof(IDonationReportService.ExportEventBasedAsync), nameof(IDonationReportService.ExportOrganizationBasedAsync), nameof(IDonationReportService.ExportFamilyAsync), nameof(IDonationReportService.ExportIndividualAsync), nameof(IDonationReportService.ExportFamilyAsync)], _service.Calls);
        }
    }
}
