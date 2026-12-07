namespace CatholicConnect.Parish.Application.Tests.Services.StoreSalesReport
{
    /// <summary>
    /// Tests for <see cref="StoreSalesReportService"/>: the three reports answer the repository data with the query passed on as given, a request without a user is refused without
    /// a database call, a failing report answers 500 and is logged; the three exports answer an Excel file with the letterhead, refuse too many rows with 422 (the payment summary has
    /// four rows and no limit), and answer not found when the parish is gone.
    /// </summary>
    public class StoreSalesReportServiceTests
    {
        private readonly FakeStoreSalesReportRepository _repository = new();
        private readonly FakeReportRepository _reports = new();
        private readonly MessageLogger<StoreSalesReportService> _logger = new();

        /// <summary>Creates the service over the fakes.</summary>
        /// <param name="user">The user, or null for the signed-in test user.</param>
        /// <returns>The service.</returns>
        private StoreSalesReportService Service(UserContextData? user = null)
        {
            return new StoreSalesReportService(_repository, _reports, user ?? TestUsers.SignedIn(), _logger);
        }

        /// <summary>Each report answers Success with "Data retrieved successfully." and the repository data, and the query is passed on as given.</summary>
        /// <returns>A task.</returns>
        [Fact]
        public async Task Reports_ReturnTheRepositoryData()
        {
            var daily = new StoreDailySalesQueryDTO { PageNumber = 3, PageSize = 25 };
            var items = new StoreItemSalesQueryDTO { PageNumber = 2, PageSize = 20, CategoryId = 3 };
            var period = new StoreSalesPeriodQueryDTO { DateFrom = new DateTime(2026, 11, 1) };

            var dailyResult = await Service().GetDailySalesAsync(daily);
            Assert.Same(daily, _repository.ReceivedArgument);
            Assert.Equal<(int, int)?>((3, 25), _repository.ListedPaging);
            var itemResult = await Service().GetItemSalesAsync(items);
            Assert.Same(items, _repository.ReceivedArgument);
            var paymentResult = await Service().GetPaymentSummaryAsync(period);
            Assert.Same(period, _repository.ReceivedArgument);

            Assert.All([dailyResult, itemResult, paymentResult], result =>
            {
                Assert.Equal(ErrorCodes.Success, result.StatusCode);
                Assert.Equal(ErrorMessages.DataRetrievedSuccessfully, result.StatusMessage);
            });
            Assert.Same(_repository.Daily, dailyResult.ResultData);
            Assert.Same(_repository.Items, itemResult.ResultData);
            Assert.Same(_repository.Payments, paymentResult.ResultData);
        }

        /// <summary>A request without a user is refused with UnAuthorized and no database call, for every action.</summary>
        /// <returns>A task.</returns>
        [Fact]
        public async Task Actions_NoUser_AreUnauthorizedWithoutACall()
        {
            var service = Service(new UserContextData { UserId = 0, ParishId = 12 });

            ResultArgs[] results =
            [
                await service.GetDailySalesAsync(new StoreDailySalesQueryDTO()), await service.GetItemSalesAsync(new StoreItemSalesQueryDTO()), await service.GetPaymentSummaryAsync(new StoreSalesPeriodQueryDTO()),
                await service.ExportDailySalesAsync(new StoreDailySalesQueryDTO()), await service.ExportItemSalesAsync(new StoreItemSalesQueryDTO()), await service.ExportPaymentSummaryAsync(new StoreSalesPeriodQueryDTO())
            ];

            Assert.All(results, result =>
            {
                Assert.Equal(ErrorCodes.UnAuthorized, result.StatusCode);
                Assert.Equal(ErrorMessages.UnAuthorized, result.StatusMessage);
            });
            Assert.Empty(_repository.Calls);
        }

        /// <summary>A failing report answers InternalServerError with the standard text and logs the failure with the parish.</summary>
        /// <returns>A task.</returns>
        [Fact]
        public async Task Reports_RepositoryThrows_Answer500AndLog()
        {
            _repository.Throws = true;

            var result = await Service().GetDailySalesAsync(new StoreDailySalesQueryDTO());

            Assert.Equal(ErrorCodes.InternalServerError, result.StatusCode);
            Assert.Equal(ErrorMessages.InternalServerError, result.StatusMessage);
            Assert.Equal("Error while reading or exporting the Virtual Store sales of parish 12", Assert.Single(_logger.Entries).Message);
        }

        /// <summary>Each export reads the first rows with the letterhead and answers an Excel file, ignoring the paging of the request.</summary>
        /// <returns>A task.</returns>
        [Fact]
        public async Task Exports_ReturnWorkbooks()
        {
            var daily = await Service().ExportDailySalesAsync(new StoreDailySalesQueryDTO { PageNumber = 4, PageSize = 25 });
            Assert.Equal<(int, int)?>((Constant.Paging.DefaultPageNumber, ReportLimits.ExportRowsMax), _repository.ListedPaging);
            var items = await Service().ExportItemSalesAsync(new StoreItemSalesQueryDTO { PageNumber = 4, PageSize = 25, Search = "ro" });
            Assert.Equal<(int, int)?>((Constant.Paging.DefaultPageNumber, ReportLimits.ExportRowsMax), _repository.ListedPaging);
            var payments = await Service().ExportPaymentSummaryAsync(new StoreSalesPeriodQueryDTO());

            Assert.All([daily, items, payments], result =>
            {
                Assert.Equal(ErrorCodes.Success, result.StatusCode);
                var file = Assert.IsType<FileDownloadResult>(result.ResultData);
                Assert.NotEmpty(file.Content);
                Assert.Equal(ExcelWorkbookHelper.ContentType, file.ContentType);
            });
            Assert.Equal(3, _reports.Calls);
        }

        /// <summary>An export with more rows than the limit is refused with 422 and no letterhead is read.</summary>
        /// <returns>A task.</returns>
        [Fact]
        public async Task Exports_TooManyRows_Return422()
        {
            _repository.Daily.Page.TotalCount = ReportLimits.ExportRowsMax + 1;
            _repository.Items.Page.TotalCount = ReportLimits.ExportRowsMax + 1;

            var daily = await Service().ExportDailySalesAsync(new StoreDailySalesQueryDTO());
            var items = await Service().ExportItemSalesAsync(new StoreItemSalesQueryDTO());

            Assert.All([daily, items], result =>
            {
                Assert.Equal(ErrorCodes.UnprocessableEntity, result.StatusCode);
                Assert.Equal(ParishMessages.ReportTooManyRowsToExport, result.StatusMessage);
            });
            Assert.Equal(0, _reports.Calls);
        }

        /// <summary>An export of a parish that is gone answers not found, for each export.</summary>
        /// <returns>A task.</returns>
        [Fact]
        public async Task Exports_ParishGone_NotFound()
        {
            _reports.Header = null;

            var daily = await Service().ExportDailySalesAsync(new StoreDailySalesQueryDTO());
            var items = await Service().ExportItemSalesAsync(new StoreItemSalesQueryDTO());
            var payments = await Service().ExportPaymentSummaryAsync(new StoreSalesPeriodQueryDTO());

            Assert.All([daily, items, payments], result =>
            {
                Assert.Equal(ErrorCodes.NotFound, result.StatusCode);
                Assert.Equal(ErrorMessages.NoRecordFound, result.StatusMessage);
            });
        }
    }
}
