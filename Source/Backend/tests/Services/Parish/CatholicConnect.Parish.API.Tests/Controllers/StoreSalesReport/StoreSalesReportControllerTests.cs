namespace CatholicConnect.Parish.API.Tests.Controllers.StoreSalesReport
{
    /// <summary>
    /// Tests for <see cref="StoreSalesReportController"/>: the class is protected by the token and the Store Financial Reports feature (122, Admin and Pastor by default), no action
    /// overrides it or is anonymous, all six actions are GETs that take the query string, no request carries a parish or a user, each action calls its service method once with
    /// the request values and maps the status of the ResultArgs to the HTTP answer with the envelope unchanged, and the exports answer the file itself.
    /// </summary>
    public class StoreSalesReportControllerTests
    {
        private static readonly string[] _actions =
        [
            nameof(StoreSalesReportController.GetDailySales), nameof(StoreSalesReportController.GetItemSales), nameof(StoreSalesReportController.GetPaymentSummary),
            nameof(StoreSalesReportController.ExportDailySales), nameof(StoreSalesReportController.ExportItemSales), nameof(StoreSalesReportController.ExportPaymentSummary)
        ];

        private readonly FakeStoreSalesReportService _service = new();

        /// <summary>Gets every action of the controller.</summary>
        public static TheoryData<string> Actions { get; } = [.. _actions];

        /// <summary>Creates the controller over the fake service with an HTTP context.</summary>
        /// <returns>The controller.</returns>
        private StoreSalesReportController Create()
        {
            return new StoreSalesReportController(_service) { ControllerContext = new ControllerContext { HttpContext = new DefaultHttpContext() } };
        }

        /// <summary>The controller requires a token and the Store Financial Reports feature.</summary>
        [Fact]
        public void Class_RequiresATokenAndTheFinancialReportsFeature()
        {
            var controller = typeof(StoreSalesReportController);
            var access = controller.GetCustomAttribute<FeatureAccessAttribute>()!;

            Assert.NotNull(controller.GetCustomAttribute<AuthorizeAttribute>());
            Assert.Null(controller.GetCustomAttribute<AllowAnonymousAttribute>());
            Assert.Equal(ParishFeature.StoreFinancialReports, access.Feature);
            Assert.Equal(122, (int)access.Feature);
        }

        /// <summary>No action carries its own feature or is anonymous, each is a GET with its action name and binds the query string.</summary>
        /// <param name="action">The action name.</param>
        [Theory]
        [MemberData(nameof(Actions))]
        public void Actions_AreGetsWithTheirNamesAndTheQuery(string action)
        {
            Assert.Empty(ActionResults.AttributesOf<FeatureAccessAttribute>(typeof(StoreSalesReportController), action));
            Assert.Empty(ActionResults.AttributesOf<AllowAnonymousAttribute>(typeof(StoreSalesReportController), action));
            Assert.Single(ActionResults.AttributesOf<HttpGetAttribute>(typeof(StoreSalesReportController), action));
            Assert.Equal(action, Assert.Single(ActionResults.AttributesOf<ActionNameAttribute>(typeof(StoreSalesReportController), action)).Name);
            Assert.NotNull(typeof(StoreSalesReportController).GetMethod(action)!.GetParameters().Single().GetCustomAttribute<FromQueryAttribute>());
        }

        /// <summary>The controller declares exactly the six actions and no request carries a parish or a user.</summary>
        [Fact]
        public void Class_DeclaresOnlyTheSixActionsAndRequestsCarryNoParishOrUser()
        {
            string[] actions = [.. typeof(StoreSalesReportController).GetMethods(BindingFlags.Public | BindingFlags.Instance | BindingFlags.DeclaredOnly).Select(method => method.Name)];
            string[] names = [.. new[] { typeof(StoreDailySalesQueryDTO), typeof(StoreItemSalesQueryDTO), typeof(StoreSalesPeriodQueryDTO) }.SelectMany(type => type.GetProperties()).Select(property => property.Name)];

            Assert.Equal(_actions.Order(), actions.Order());
            Assert.DoesNotContain("ParishId", names);
            Assert.DoesNotContain("UserId", names);
        }

        /// <summary>Every action passes the request values to its service method, once and in order.</summary>
        /// <returns>A task.</returns>
        [Fact]
        public async Task EveryAction_PassesTheValues()
        {
            var controller = Create();
            var daily = new StoreDailySalesQueryDTO { DateFrom = new DateTime(2026, 11, 1), DateTo = new DateTime(2026, 11, 30) };
            var items = new StoreItemSalesQueryDTO { CategoryId = 3, Search = "ro" };
            var period = new StoreSalesPeriodQueryDTO { DateFrom = new DateTime(2026, 11, 1) };

            await controller.GetDailySales(daily);
            Assert.Same(daily, _service.LastArgument);
            await controller.GetItemSales(items);
            Assert.Same(items, _service.LastArgument);
            await controller.GetPaymentSummary(period);
            Assert.Same(period, _service.LastArgument);
            await controller.ExportDailySales(daily);
            Assert.Same(daily, _service.LastArgument);
            await controller.ExportItemSales(items);
            Assert.Same(items, _service.LastArgument);
            await controller.ExportPaymentSummary(period);
            Assert.Same(period, _service.LastArgument);

            Assert.Equal(
                [
                    nameof(FakeStoreSalesReportService.GetDailySalesAsync), nameof(FakeStoreSalesReportService.GetItemSalesAsync), nameof(FakeStoreSalesReportService.GetPaymentSummaryAsync),
                    nameof(FakeStoreSalesReportService.ExportDailySalesAsync), nameof(FakeStoreSalesReportService.ExportItemSalesAsync), nameof(FakeStoreSalesReportService.ExportPaymentSummaryAsync)
                ],
                _service.Calls);
        }

        /// <summary>The status of the ResultArgs becomes the HTTP status and the envelope is returned unchanged.</summary>
        /// <param name="statusCode">The status of the service answer.</param>
        /// <returns>A task.</returns>
        [Theory]
        [InlineData(ErrorCodes.Success)]
        [InlineData(ErrorCodes.Forbidden)]
        [InlineData(ErrorCodes.InternalServerError)]
        public async Task Reads_MapTheStatusAndKeepTheEnvelope(int statusCode)
        {
            _service.Answer = new ResultArgs { StatusCode = statusCode, StatusMessage = "Any Message." };
            var controller = Create();

            var result = await controller.GetDailySales(new StoreDailySalesQueryDTO());

            Assert.Equal(statusCode, ActionResults.StatusOf(result));
            Assert.Same(_service.Answer, Assert.IsAssignableFrom<ObjectResult>(result).Value);
        }

        /// <summary>The exports answer the file itself, and the envelope when the service refuses.</summary>
        /// <returns>A task.</returns>
        [Fact]
        public async Task Exports_AnswerTheFileOrTheEnvelope()
        {
            _service.Answer = new ResultArgs { StatusCode = ErrorCodes.Success, StatusMessage = ErrorMessages.DataRetrievedSuccessfully, ResultData = new FileDownloadResult { Content = [1, 2, 3], ContentType = "application/test" } };
            var controller = Create();

            Assert.IsType<FileContentResult>(await controller.ExportDailySales(new StoreDailySalesQueryDTO()));
            Assert.IsType<FileContentResult>(await controller.ExportItemSales(new StoreItemSalesQueryDTO()));
            Assert.IsType<FileContentResult>(await controller.ExportPaymentSummary(new StoreSalesPeriodQueryDTO()));

            _service.Answer = new ResultArgs { StatusCode = ErrorCodes.UnprocessableEntity, StatusMessage = ParishMessages.ReportTooManyRowsToExport };
            var refused = await controller.ExportItemSales(new StoreItemSalesQueryDTO());
            Assert.Equal(StatusCodes.Status422UnprocessableEntity, ActionResults.StatusOf(refused));
            Assert.IsType<ResultArgs>(Assert.IsAssignableFrom<ObjectResult>(refused).Value);
        }
    }
}
