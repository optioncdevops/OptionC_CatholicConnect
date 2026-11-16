namespace CatholicConnect.Diocese.API.Tests.Controllers.CustomReport
{
    /// <summary>
    /// Tests for <see cref="CustomReportController"/>: token and the Custom Report feature required, each action has its verb, calls its service method once with the bound value and maps the
    /// status of the ResultArgs to the HTTP answer.
    /// </summary>
    public class CustomReportControllerTests
    {
        private readonly FakeCustomReportService _service = new();

        [Fact]
        public void Class_RequiresATokenAndTheCustomReportFeature()
        {
            Assert.NotNull(typeof(CustomReportController).GetCustomAttribute<AuthorizeAttribute>());
            Assert.Equal(DioceseFeature.CustomReport, typeof(CustomReportController).GetCustomAttribute<FeatureAccessAttribute>()!.Feature);
            Assert.Equal(42, (int)DioceseFeature.CustomReport);
        }

        [Theory]
        [InlineData(nameof(CustomReportController.GetCustomReports), typeof(HttpGetAttribute))]
        [InlineData(nameof(CustomReportController.GetCustomReport), typeof(HttpGetAttribute))]
        [InlineData(nameof(CustomReportController.GetCustomReportColumns), typeof(HttpGetAttribute))]
        [InlineData(nameof(CustomReportController.RunCustomReport), typeof(HttpGetAttribute))]
        [InlineData(nameof(CustomReportController.SaveCustomReport), typeof(HttpPostAttribute))]
        [InlineData(nameof(CustomReportController.UpdateCustomReport), typeof(HttpPutAttribute))]
        [InlineData(nameof(CustomReportController.DeleteCustomReport), typeof(HttpDeleteAttribute))]
        public void Action_HasItsVerb(string action, Type verb)
        {
            Assert.Contains(typeof(CustomReportController).GetMethod(action)!.GetCustomAttributes(), attribute => attribute.GetType() == verb);
        }

        [Fact]
        public void Controller_PublicActionsAreExactlyTheSevenCustomReportActions()
        {
            string[] actions = [.. typeof(CustomReportController).GetMethods(BindingFlags.Public | BindingFlags.Instance | BindingFlags.DeclaredOnly).Select(method => method.Name)];

            Assert.Equal([nameof(CustomReportController.DeleteCustomReport), nameof(CustomReportController.GetCustomReport), nameof(CustomReportController.GetCustomReportColumns), nameof(CustomReportController.GetCustomReports), nameof(CustomReportController.RunCustomReport), nameof(CustomReportController.SaveCustomReport), nameof(CustomReportController.UpdateCustomReport)], actions.Order());
        }

        [Fact]
        public async Task GetCustomReports_ServiceSucceeds_ReturnsOkAndPassesTheQuery()
        {
            var query = new CustomReportQueryDTO { PageNumber = 2, Search = "CR" };

            var result = await new CustomReportController(_service).GetCustomReports(query);

            Assert.Equal(StatusCodes.Status200OK, ActionResults.StatusOf(result));
            Assert.Equal([nameof(ICustomReportService.GetCustomReportListAsync)], _service.Calls);
            Assert.Same(query, _service.LastArgument);
        }

        [Fact]
        public async Task GetCustomReport_ServiceAnswersNotFound_Returns404AndPassesTheId()
        {
            _service.Answer = new ResultArgs { StatusCode = ErrorCodes.NotFound, StatusMessage = ErrorMessages.NoRecordFound };

            var result = await new CustomReportController(_service).GetCustomReport(5);

            Assert.Equal(StatusCodes.Status404NotFound, ActionResults.StatusOf(result));
            Assert.Equal([nameof(ICustomReportService.GetCustomReportByIdAsync)], _service.Calls);
            Assert.Equal(5, _service.LastArgument);
        }

        [Fact]
        public async Task GetCustomReportColumns_ServiceSucceeds_ReturnsOkAndPassesTheType()
        {
            var query = new CustomReportColumnsQueryDTO { TypeId = 5 };

            var result = await new CustomReportController(_service).GetCustomReportColumns(query);

            Assert.Equal(StatusCodes.Status200OK, ActionResults.StatusOf(result));
            Assert.Equal([nameof(ICustomReportService.GetCustomReportColumnsAsync)], _service.Calls);
            Assert.Same(query, _service.LastArgument);
        }

        [Fact]
        public async Task RunCustomReport_ServiceSucceeds_ReturnsOkAndPassesTheQuery()
        {
            var query = new CustomReportRunQueryDTO { TypeId = 4, ColumnIds = [402, 404] };

            var result = await new CustomReportController(_service).RunCustomReport(query);

            Assert.Equal(StatusCodes.Status200OK, ActionResults.StatusOf(result));
            Assert.Equal([nameof(ICustomReportService.RunCustomReportAsync)], _service.Calls);
            Assert.Same(query, _service.LastArgument);
        }

        [Theory]
        [InlineData(ErrorCodes.NotFound, StatusCodes.Status404NotFound)]
        [InlineData(ErrorCodes.UnprocessableEntity, StatusCodes.Status422UnprocessableEntity)]
        public async Task RunCustomReport_ServiceRefuses_ReturnsItsStatus(int code, int http)
        {
            _service.Answer = new ResultArgs { StatusCode = code, StatusMessage = "x" };

            var result = await new CustomReportController(_service).RunCustomReport(new CustomReportRunQueryDTO { ReportId = 3 });

            Assert.Equal(http, ActionResults.StatusOf(result));
        }

        [Fact]
        public async Task SaveCustomReport_ServiceAnswersCreated_Returns201()
        {
            _service.Answer = new ResultArgs { StatusCode = ErrorCodes.Created, StatusMessage = ErrorMessages.SavedSuccessfully, ResultData = 9 };
            var input = new CustomReportDTO();

            var result = await new CustomReportController(_service).SaveCustomReport(input);

            Assert.Equal(StatusCodes.Status201Created, ActionResults.StatusOf(result));
            Assert.Equal([nameof(ICustomReportService.AddCustomReportAsync)], _service.Calls);
            Assert.Same(input, _service.LastArgument);
        }

        [Theory]
        [InlineData(ErrorCodes.Conflict, StatusCodes.Status409Conflict)]
        [InlineData(ErrorCodes.UnprocessableEntity, StatusCodes.Status422UnprocessableEntity)]
        public async Task SaveCustomReport_ServiceRefuses_ReturnsItsStatus(int code, int http)
        {
            _service.Answer = new ResultArgs { StatusCode = code, StatusMessage = "x" };

            var result = await new CustomReportController(_service).SaveCustomReport(new CustomReportDTO());

            Assert.Equal(http, ActionResults.StatusOf(result));
        }

        [Fact]
        public async Task UpdateCustomReport_ServiceSucceeds_ReturnsOkAndPassesTheBody()
        {
            var input = new CustomReportUpdateDTO { Id = 5 };

            var result = await new CustomReportController(_service).UpdateCustomReport(input);

            Assert.Equal(StatusCodes.Status200OK, ActionResults.StatusOf(result));
            Assert.Equal([nameof(ICustomReportService.UpdateCustomReportAsync)], _service.Calls);
            Assert.Same(input, _service.LastArgument);
        }

        [Theory]
        [InlineData(ErrorCodes.NotFound, StatusCodes.Status404NotFound)]
        [InlineData(ErrorCodes.Conflict, StatusCodes.Status409Conflict)]
        [InlineData(ErrorCodes.UnprocessableEntity, StatusCodes.Status422UnprocessableEntity)]
        public async Task UpdateCustomReport_ServiceRefuses_ReturnsItsStatus(int code, int http)
        {
            _service.Answer = new ResultArgs { StatusCode = code, StatusMessage = "x" };

            var result = await new CustomReportController(_service).UpdateCustomReport(new CustomReportUpdateDTO { Id = 5 });

            Assert.Equal(http, ActionResults.StatusOf(result));
        }

        [Fact]
        public async Task DeleteCustomReport_ServiceSucceeds_ReturnsOkAndPassesTheId()
        {
            var result = await new CustomReportController(_service).DeleteCustomReport(5);

            Assert.Equal(StatusCodes.Status200OK, ActionResults.StatusOf(result));
            Assert.Equal([nameof(ICustomReportService.DeleteCustomReportAsync)], _service.Calls);
            Assert.Equal(5, _service.LastArgument);
        }

        [Fact]
        public async Task DeleteCustomReport_NotInTheDiocese_Returns404()
        {
            _service.Answer = new ResultArgs { StatusCode = ErrorCodes.NotFound, StatusMessage = ErrorMessages.NoRecordFound };

            var result = await new CustomReportController(_service).DeleteCustomReport(5);

            Assert.Equal(StatusCodes.Status404NotFound, ActionResults.StatusOf(result));
        }
    }
}
