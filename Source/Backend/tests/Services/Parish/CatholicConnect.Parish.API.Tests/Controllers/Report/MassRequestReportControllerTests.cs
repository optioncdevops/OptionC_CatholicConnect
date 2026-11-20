namespace CatholicConnect.Parish.API.Tests.Controllers.Report
{
    /// <summary>
    /// Tests for <see cref="MassRequestReportController"/>: the class is protected by the token and the Mass Request report feature (75), its three actions are
    /// GET reads of the query string, each calls its service method once with the query, the list and the print map the status to the HTTP answer, and the export
    /// answers the workbook on success and the envelope on a refusal.
    /// </summary>
    public class MassRequestReportControllerTests
    {
        private readonly FakeMassRequestService _service = new();

        /// <summary>Creates the controller over the fake service with an HTTP context.</summary>
        /// <returns>The controller.</returns>
        private MassRequestReportController Create()
        {
            return new MassRequestReportController(_service) { ControllerContext = new ControllerContext { HttpContext = new DefaultHttpContext() } };
        }

        /// <summary>The controller requires a token and the Mass Request report feature, and declares only the three GET actions of the query string.</summary>
        [Fact]
        public void Class_RequiresATokenAndTheReportFeature()
        {
            var controller = typeof(MassRequestReportController);
            string[] actions = [nameof(MassRequestReportController.GetMassRequestReport), nameof(MassRequestReportController.PrintMassRequestReport), nameof(MassRequestReportController.ExportMassRequestReport)];

            Assert.NotNull(controller.GetCustomAttribute<AuthorizeAttribute>());
            Assert.Null(controller.GetCustomAttribute<AllowAnonymousAttribute>());
            Assert.Equal(ParishFeature.MassRequestReport, controller.GetCustomAttribute<FeatureAccessAttribute>()!.Feature);
            Assert.Equal(75, (int)ParishFeature.MassRequestReport);
            Assert.Equal(actions.Order(), controller.GetMethods(BindingFlags.Public | BindingFlags.Instance | BindingFlags.DeclaredOnly).Select(method => method.Name).Order());
            Assert.All(actions, action => Assert.Single(ActionResults.AttributesOf<HttpGetAttribute>(controller, action)));
            Assert.All(actions, action => Assert.Empty(ActionResults.AttributesOf<FeatureAccessAttribute>(controller, action)));
            Assert.All(actions, action => Assert.NotNull(controller.GetMethod(action)!.GetParameters().Single().GetCustomAttribute<FromQueryAttribute>()));
        }

        /// <summary>Every action passes the query to its service method, once and in order.</summary>
        /// <returns>A task.</returns>
        [Fact]
        public async Task EveryAction_PassesTheQuery()
        {
            var controller = Create();
            var query = new MassRequestQueryDTO { FromDate = new DateTime(2026, 6, 1), ToDate = new DateTime(2026, 11, 30) };

            await controller.GetMassRequestReport(query);
            Assert.Same(query, _service.LastArgument);
            await controller.PrintMassRequestReport(query);
            Assert.Same(query, _service.LastArgument);
            await controller.ExportMassRequestReport(query);
            Assert.Same(query, _service.LastArgument);

            Assert.Equal([nameof(IMassRequestService.GetReportAsync), nameof(IMassRequestService.PrintReportAsync), nameof(IMassRequestService.ExportReportAsync)], _service.Calls);
        }

        /// <summary>The list and the print map the service status to the HTTP answer and return the envelope unchanged.</summary>
        /// <param name="code">The service status.</param>
        /// <param name="http">The expected HTTP status.</param>
        /// <returns>A task.</returns>
        [Theory]
        [InlineData(ErrorCodes.Success, StatusCodes.Status200OK)]
        [InlineData(ErrorCodes.UnAuthorized, StatusCodes.Status401Unauthorized)]
        [InlineData(ErrorCodes.NotFound, StatusCodes.Status404NotFound)]
        [InlineData(ErrorCodes.UnprocessableEntity, StatusCodes.Status422UnprocessableEntity)]
        [InlineData(ErrorCodes.InternalServerError, StatusCodes.Status500InternalServerError)]
        public async Task ListAndPrint_ServiceStatus_MapsToTheHttpStatus(int code, int http)
        {
            _service.Answer = new ResultArgs { StatusCode = code, StatusMessage = "x" };
            var controller = Create();

            IActionResult[] results = [await controller.GetMassRequestReport(new MassRequestQueryDTO()), await controller.PrintMassRequestReport(new MassRequestQueryDTO())];

            Assert.All(results, result => Assert.Equal(http, ActionResults.StatusOf(result)));
            Assert.All(results, result => Assert.Same(_service.Answer, Assert.IsAssignableFrom<ObjectResult>(result).Value));
        }

        /// <summary>The export answers the workbook itself on success.</summary>
        /// <returns>A task.</returns>
        [Fact]
        public async Task Export_Success_AnswersTheFile()
        {
            _service.Answer = new ResultArgs { StatusCode = ErrorCodes.Success, StatusMessage = "x", ResultData = new FileDownloadResult { Content = [1, 2], ContentType = ExcelWorkbookHelper.ContentType } };

            var result = await Create().ExportMassRequestReport(new MassRequestQueryDTO());

            var file = Assert.IsType<FileContentResult>(result);
            Assert.Equal(ExcelWorkbookHelper.ContentType, file.ContentType);
            Assert.Equal([1, 2], file.FileContents);
        }

        /// <summary>A refused export answers the envelope with its status (422 too many rows).</summary>
        /// <returns>A task.</returns>
        [Fact]
        public async Task Export_TooManyRows_Answers422WithTheEnvelope()
        {
            _service.Answer = new ResultArgs { StatusCode = ErrorCodes.UnprocessableEntity, StatusMessage = "x" };

            var result = await Create().ExportMassRequestReport(new MassRequestQueryDTO());

            Assert.Equal(StatusCodes.Status422UnprocessableEntity, ActionResults.StatusOf(result));
            Assert.Same(_service.Answer, Assert.IsAssignableFrom<ObjectResult>(result).Value);
        }
    }
}
