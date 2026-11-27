namespace CatholicConnect.Donor.API.Tests.Controllers.FailedDonationReport
{
    /// <summary>
    /// Tests of FailedDonationReportController: a token and only the Admin role on the class (the donor's own page stays on GivingController),
    /// both actions GETs, the service call, the status mapping and the Excel file.
    /// </summary>
    public class FailedDonationReportControllerTests
    {
        private readonly FakeFailedDonationReportService _service = new();

        /// <summary>Builds the controller with an empty HTTP context.</summary>
        /// <returns>The controller.</returns>
        private FailedDonationReportController Controller()
        {
            return new FailedDonationReportController(_service) { ControllerContext = new ControllerContext { HttpContext = new DefaultHttpContext() } };
        }

        /// <summary>The class needs a token and the Admin role; both actions are GETs and none is anonymous.</summary>
        [Fact]
        public void Class_IsAdminWithGets()
        {
            var actions = typeof(FailedDonationReportController).GetMethods(BindingFlags.Public | BindingFlags.Instance | BindingFlags.DeclaredOnly);

            Assert.NotNull(typeof(FailedDonationReportController).GetCustomAttribute<AuthorizeAttribute>());
            Assert.Equal([DonorRole.Admin], typeof(FailedDonationReportController).GetCustomAttribute<DonorRoleAccessAttribute>()!.Roles);
            Assert.Equal(2, actions.Length);
            Assert.All(actions, method => Assert.NotNull(method.GetCustomAttribute<HttpGetAttribute>()));
            Assert.All(actions, method => Assert.Null(method.GetCustomAttribute<AllowAnonymousAttribute>()));
        }

        /// <summary>GetList calls the service and answers its status; Export answers the file or the refusal.</summary>
        [Fact]
        public async Task Actions_CallTheServiceAndMapTheStatus()
        {
            _service.Answer = new ResultArgs { StatusCode = ErrorCodes.InternalServerError, StatusMessage = ErrorMessages.InternalServerError };
            Assert.Equal(StatusCodes.Status500InternalServerError, ActionResults.StatusOf(await Controller().GetList(new FailedDonationReportQueryDTO())));
            _service.Answer = new ResultArgs { StatusCode = ErrorCodes.Success, ResultData = new FileDownloadResult { Content = [0x50, 0x4B], ContentType = ReportLimits.ExportContentType, FileName = ReportLimits.FailedFileName } };
            var file = Assert.IsType<FileContentResult>(await Controller().Export(new FailedDonationReportQueryDTO { ListKind = ReportLimits.ListCheque }));
            _service.Answer = new ResultArgs { StatusCode = ErrorCodes.UnprocessableEntity, StatusMessage = DonorMessages.ReportTooManyRows };

            Assert.Equal(ReportLimits.FailedFileName, file.FileDownloadName);
            Assert.Equal(StatusCodes.Status422UnprocessableEntity, ActionResults.StatusOf(await Controller().Export(new FailedDonationReportQueryDTO())));
            Assert.Equal([nameof(IFailedDonationReportService.GetListAsync), nameof(IFailedDonationReportService.ExportAsync), nameof(IFailedDonationReportService.ExportAsync)], _service.Calls);
        }
    }
}
