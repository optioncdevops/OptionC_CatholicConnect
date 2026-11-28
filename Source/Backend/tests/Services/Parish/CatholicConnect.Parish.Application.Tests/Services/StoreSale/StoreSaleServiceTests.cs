namespace CatholicConnect.Parish.Application.Tests.Services.StoreSale
{
    /// <summary>
    /// Tests for <see cref="StoreSaleService"/>: the reads (history, receipt, cards, options, item and member searches) with the unauthenticated refusal without a database call, the
    /// not found sale and the logged exception path; the export with its row limit, the letterhead and the filter lines; the sale with every refused outcome mapped to its status code
    /// and catalog message, the item that failed kept as data, the repeated submission that answers the first sale, and the exact messages.
    /// </summary>
    public class StoreSaleServiceTests
    {
        private readonly FakeStoreSaleRepository _repository = new();
        private readonly FakeReportRepository _reports = new();
        private readonly MessageLogger<StoreSaleService> _logger = new();

        /// <summary>Gets users that are not signed in (no user, or a non-positive one).</summary>
        public static TheoryData<int> NoUsers { get; } = [0, -1];

        /// <summary>Gets every refused outcome of the sales procedure with the status code and message the mapping gives it.</summary>
        public static TheoryData<int, int, string> Refusals { get; } = new()
        {
            { (int)StoreSaveStatus.NotFound, ErrorCodes.NotFound, ErrorMessages.NoRecordFound },
            { (int)StoreSaveStatus.QuantityInvalid, ErrorCodes.UnprocessableEntity, ParishMessages.StoreQuantityOutOfRange },
            { (int)StoreSaleStatus.DiscountNotAllowed, ErrorCodes.UnprocessableEntity, ParishMessages.StoreDiscountNotAllowed },
            { (int)StoreSaleStatus.PaymentInsufficient, ErrorCodes.UnprocessableEntity, ParishMessages.StorePaymentInsufficient },
            { (int)StoreSaleStatus.SaleStockShort, ErrorCodes.UnprocessableEntity, ParishMessages.StoreSaleStockShort },
            { (int)StoreSaleStatus.ItemNotSellable, ErrorCodes.UnprocessableEntity, ParishMessages.StoreItemNotSellable },
            { (int)StoreSaleStatus.ReturnPeriodPassed, ErrorCodes.UnprocessableEntity, ParishMessages.StoreReturnPeriodPassed },
            { (int)StoreSaleStatus.ReturnQuantityTooHigh, ErrorCodes.UnprocessableEntity, ParishMessages.StoreReturnQuantityTooHigh },
            { (int)StoreSaleStatus.MethodInvalid, ErrorCodes.UnprocessableEntity, ParishMessages.StoreMethodInvalid },
            { (int)StoreSaleStatus.LinesInvalid, ErrorCodes.UnprocessableEntity, ParishMessages.StoreSaleLinesInvalid },
            { (int)StoreSaleStatus.ReferenceInvalid, ErrorCodes.UnprocessableEntity, ParishMessages.StoreReferenceLooksLikeCard },
            { (int)StoreSaleStatus.KeyConflict, ErrorCodes.Conflict, ParishMessages.StoreKeyConflict },
            { (int)StoreSaveStatus.ReasonRequired, ErrorCodes.UnprocessableEntity, ParishMessages.StoreReasonRequired }
        };

        /// <summary>Creates the service over the fakes.</summary>
        /// <param name="user">The user, or null for the signed-in test user.</param>
        /// <returns>The service.</returns>
        private StoreSaleService Service(UserContextData? user = null)
        {
            return new StoreSaleService(_repository, _reports, user ?? TestUsers.SignedIn(), _logger);
        }

        #region Reads

        /// <summary>Each read answers Success with "Data Retrieved Successfully." and the repository data.</summary>
        /// <returns>A task.</returns>
        [Fact]
        public async Task Reads_ReturnTheRepositoryData()
        {
            var sales = await Service().GetSalesAsync(new StoreSaleQueryDTO());
            var sale = await Service().GetSaleAsync(new StoreSaleLookupDTO { SaleId = 1 });
            var summary = await Service().GetSalesSummaryAsync(new StoreSalesPeriodQueryDTO());
            var options = await Service().GetSaleOptionsAsync();
            var items = await Service().SearchSaleItemsAsync(new StoreSaleItemQueryDTO());
            var members = await Service().SearchSaleMembersAsync(new StoreSaleMemberQueryDTO());

            Assert.All([sales, sale, summary, options, items, members], result =>
            {
                Assert.Equal(ErrorCodes.Success, result.StatusCode);
                Assert.Equal(ErrorMessages.DataRetrievedSuccessfully, result.StatusMessage);
            });
            Assert.Same(_repository.SalePage, sales.ResultData);
            Assert.Same(_repository.Sale, sale.ResultData);
            Assert.Same(_repository.Summary, summary.ResultData);
            Assert.Same(_repository.Options, options.ResultData);
            Assert.Same(_repository.Items, items.ResultData);
            Assert.Same(_repository.Members, members.ResultData);
        }

        /// <summary>The query is passed to the repository as it arrived: the service does not clamp, truncate or whitelist it.</summary>
        /// <returns>A task.</returns>
        [Fact]
        public async Task Reads_PassTheQueryOn()
        {
            var query = new StoreSaleQueryDTO { PageNumber = 3, PageSize = 25, Search = "R-0", SortBy = "total", PaymentMethod = StoreLimits.PaymentMethodCard };

            await Service().GetSalesAsync(query);

            Assert.Same(query, _repository.ReceivedArgument);
            Assert.Equal<(int, int)?>((3, 25), _repository.ListedPaging);
        }

        /// <summary>A sale that the parish does not have answers 404 with "No Record Found.".</summary>
        /// <returns>A task.</returns>
        [Fact]
        public async Task GetSaleAsync_NoSale_NotFound()
        {
            _repository.Sale = null;

            var result = await Service().GetSaleAsync(new StoreSaleLookupDTO { ReceiptNumber = "R-999999" });

            Assert.Equal(ErrorCodes.NotFound, result.StatusCode);
            Assert.Equal(ErrorMessages.NoRecordFound, result.StatusMessage);
            Assert.Null(result.ResultData);
        }

        /// <summary>A request without a user is refused with UnAuthorized and no database call, for every action.</summary>
        /// <param name="userId">The non-positive user.</param>
        /// <returns>A task.</returns>
        [Theory]
        [MemberData(nameof(NoUsers))]
        public async Task Actions_NoUser_AreUnauthorizedWithoutACall(int userId)
        {
            var user = new UserContextData { UserId = userId, ParishId = 12 };
            var service = Service(user);

            ResultArgs[] results =
            [
                await service.GetSalesAsync(new StoreSaleQueryDTO()), await service.GetSaleAsync(new StoreSaleLookupDTO()), await service.GetSalesSummaryAsync(new StoreSalesPeriodQueryDTO()),
                await service.GetSaleOptionsAsync(), await service.SearchSaleItemsAsync(new StoreSaleItemQueryDTO()), await service.SearchSaleMembersAsync(new StoreSaleMemberQueryDTO()),
                await service.ExportSalesAsync(new StoreSaleQueryDTO()), await service.SaveSaleAsync(new StoreSaleDTO())
            ];

            Assert.All(results, result =>
            {
                Assert.Equal(ErrorCodes.UnAuthorized, result.StatusCode);
                Assert.Equal(ErrorMessages.UnAuthorized, result.StatusMessage);
            });
            Assert.Empty(_repository.Calls);
        }

        /// <summary>A failing read answers InternalServerError with the standard text and logs the failure with the parish.</summary>
        /// <returns>A task.</returns>
        [Fact]
        public async Task Reads_RepositoryThrows_Answer500AndLog()
        {
            _repository.Throws = true;

            var result = await Service().GetSalesAsync(new StoreSaleQueryDTO());

            Assert.Equal(ErrorCodes.InternalServerError, result.StatusCode);
            Assert.Equal(ErrorMessages.InternalServerError, result.StatusMessage);
            Assert.Equal("Error while reading the Virtual Store sales of parish 12", Assert.Single(_logger.Entries).Message);
            Assert.DoesNotContain("database", result.StatusMessage, StringComparison.OrdinalIgnoreCase);
        }

        #endregion Reads

        #region Export

        /// <summary>The export reads the first rows with the letterhead and answers an Excel file, ignoring the paging of the request.</summary>
        /// <returns>A task.</returns>
        [Fact]
        public async Task ExportSalesAsync_ReturnsAWorkbook()
        {
            var query = new StoreSaleQueryDTO { PageNumber = 4, PageSize = 25, Search = "R-0", PaymentMethod = StoreLimits.PaymentMethodCash, SaleStatus = StoreLimits.SaleStatusCompleted };

            var result = await Service().ExportSalesAsync(query);

            Assert.Equal(ErrorCodes.Success, result.StatusCode);
            var file = Assert.IsType<FileDownloadResult>(result.ResultData);
            Assert.NotEmpty(file.Content);
            Assert.Equal(ExcelWorkbookHelper.ContentType, file.ContentType);
            Assert.Equal<(int, int)?>((Constant.Paging.DefaultPageNumber, ReportLimits.ExportRowsMax), _repository.ListedPaging);
            Assert.Equal(1, _reports.Calls);
        }

        /// <summary>An export with more rows than the limit is refused with 422 and no letterhead is read.</summary>
        /// <returns>A task.</returns>
        [Fact]
        public async Task ExportSalesAsync_TooManyRows_Returns422()
        {
            _repository.SalePage.TotalCount = ReportLimits.ExportRowsMax + 1;

            var result = await Service().ExportSalesAsync(new StoreSaleQueryDTO());

            Assert.Equal(ErrorCodes.UnprocessableEntity, result.StatusCode);
            Assert.Equal(ParishMessages.ReportTooManyRowsToExport, result.StatusMessage);
            Assert.Equal(0, _reports.Calls);
        }

        /// <summary>An export of a parish that is gone answers not found, and a failing export answers 500 and is logged.</summary>
        /// <returns>A task.</returns>
        [Fact]
        public async Task ExportSalesAsync_ParishGoneOrFailure_AnswersTheError()
        {
            _reports.Header = null;
            var gone = await Service().ExportSalesAsync(new StoreSaleQueryDTO());
            Assert.Equal(ErrorCodes.NotFound, gone.StatusCode);
            Assert.Equal(ErrorMessages.NoRecordFound, gone.StatusMessage);

            _repository.Throws = true;
            var failed = await Service().ExportSalesAsync(new StoreSaleQueryDTO());
            Assert.Equal(ErrorCodes.InternalServerError, failed.StatusCode);
            Assert.Equal("Error while reading or exporting the Virtual Store sales of parish 12", Assert.Single(_logger.Entries).Message);
        }

        #endregion Export

        #region Sale

        /// <summary>A sale answers Created with "Sale Completed Successfully." and the outcome.</summary>
        /// <returns>A task.</returns>
        [Fact]
        public async Task SaveSaleAsync_Done_ReturnsCreated()
        {
            var input = new StoreSaleDTO { IdempotencyKey = "k1" };

            var result = await Service().SaveSaleAsync(input);

            Assert.Equal(ErrorCodes.Created, result.StatusCode);
            Assert.Equal("Sale Completed Successfully.", result.StatusMessage);
            Assert.Same(_repository.Outcome, result.ResultData);
            Assert.Same(input, _repository.ReceivedArgument);
        }

        /// <summary>A repeated submission answers the first sale as Created with the same receipt number.</summary>
        /// <returns>A task.</returns>
        [Fact]
        public async Task SaveSaleAsync_Replayed_AnswersTheFirstSale()
        {
            _repository.Outcome = new StoreSaleOutcomeResult { Result = (int)StoreSaveStatus.Done, SaleId = 1, ReceiptNumber = "R-000001", Replayed = true };

            var result = await Service().SaveSaleAsync(new StoreSaleDTO { IdempotencyKey = "k1" });

            Assert.Equal(ErrorCodes.Created, result.StatusCode);
            Assert.Equal("R-000001", Assert.IsType<StoreSaleOutcomeResult>(result.ResultData).ReceiptNumber);
            Assert.True(Assert.IsType<StoreSaleOutcomeResult>(result.ResultData).Replayed);
        }

        /// <summary>Every refused outcome becomes its status code and catalog message, and carries no data.</summary>
        /// <param name="outcome">The procedure outcome.</param>
        /// <param name="statusCode">The status code the mapping gives it.</param>
        /// <param name="message">The catalog message the mapping gives it.</param>
        /// <returns>A task.</returns>
        [Theory]
        [MemberData(nameof(Refusals))]
        public async Task SaveSaleAsync_Refusals_AreMapped(int outcome, int statusCode, string message)
        {
            _repository.Outcome = new StoreSaleOutcomeResult { Result = outcome };

            var result = await Service().SaveSaleAsync(new StoreSaleDTO());

            Assert.Equal(statusCode, result.StatusCode);
            Assert.Equal(message, result.StatusMessage);
            Assert.Null(result.ResultData);
        }

        /// <summary>A refusal about one item keeps the outcome as data so the screen can mark the item.</summary>
        /// <returns>A task.</returns>
        [Fact]
        public async Task SaveSaleAsync_StockShort_KeepsTheFailedItem()
        {
            _repository.Outcome = new StoreSaleOutcomeResult { Result = (int)StoreSaleStatus.SaleStockShort, FailedItemId = 5 };

            var result = await Service().SaveSaleAsync(new StoreSaleDTO());

            Assert.Equal(ErrorCodes.UnprocessableEntity, result.StatusCode);
            Assert.Equal("There Is Not Enough Stock For One Of The Items.", result.StatusMessage);
            Assert.Equal(5, Assert.IsType<StoreSaleOutcomeResult>(result.ResultData).FailedItemId);
        }

        /// <summary>A failing sale answers 500 with the standard text and logs the failure with the parish and the user, without the exception text.</summary>
        /// <returns>A task.</returns>
        [Fact]
        public async Task SaveSaleAsync_RepositoryThrows_Answer500AndLog()
        {
            _repository.Throws = true;

            var result = await Service().SaveSaleAsync(new StoreSaleDTO());

            Assert.Equal(ErrorCodes.InternalServerError, result.StatusCode);
            Assert.Equal(ErrorMessages.InternalServerError, result.StatusMessage);
            Assert.Equal("Error while saving a Virtual Store sale of parish 12 by user 7", Assert.Single(_logger.Entries).Message);
        }

        #endregion Sale
    }
}
