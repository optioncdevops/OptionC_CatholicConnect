namespace CatholicConnect.Parish.Application.Tests.Services.StoreInventory
{
    /// <summary>
    /// Tests for <see cref="StoreInventoryService"/>: the reads (balance, cards, history, report, low stock, options) with the unauthenticated refusal without a database call
    /// and the logged exception path; the print and the export of the three lists with their row limits, the letterhead and the filter lines; the postings Stock In, Stock Out,
    /// Adjustment, bulk adjustment and Reversal with every refused outcome mapped to its status code and catalog message, an adjustment that changed nothing, the repeated
    /// submission that answers the first movement, and the exact messages.
    /// </summary>
    public class StoreInventoryServiceTests
    {
        private readonly FakeStoreInventoryRepository _repository = new();
        private readonly FakeReportRepository _reports = new();
        private readonly FakeFileHandlerService _files = new();
        private readonly MessageLogger<StoreInventoryService> _logger = new();

        /// <summary>Gets users that are not signed in (no user, or a non-positive one).</summary>
        public static TheoryData<int> NoUsers { get; } = [0, -1];

        /// <summary>Gets every refused outcome of the stock procedure with the status code and message the mapping gives it.</summary>
        public static TheoryData<StoreSaveStatus, int, string> Refusals { get; } = new()
        {
            { StoreSaveStatus.NotFound, ErrorCodes.NotFound, ErrorMessages.NoRecordFound },
            { StoreSaveStatus.StatusInvalid, ErrorCodes.Conflict, ParishMessages.StoreItemStatusInvalid },
            { StoreSaveStatus.NotReversible, ErrorCodes.Conflict, ParishMessages.StoreMovementNotReversible },
            { StoreSaveStatus.InsufficientStock, ErrorCodes.UnprocessableEntity, ParishMessages.StoreQuantityExceedsStock },
            { StoreSaveStatus.ReasonRequired, ErrorCodes.UnprocessableEntity, ParishMessages.StoreReasonRequired },
            { StoreSaveStatus.ReasonCodeInvalid, ErrorCodes.UnprocessableEntity, ParishMessages.StoreSourceReasonInvalid },
            { StoreSaveStatus.DateInvalid, ErrorCodes.UnprocessableEntity, ParishMessages.StoreMovementDateInvalid },
            { StoreSaveStatus.QuantityInvalid, ErrorCodes.UnprocessableEntity, ParishMessages.StoreQuantityOutOfRange }
        };

        /// <summary>Creates the service over the fakes.</summary>
        /// <param name="user">The user, or null for the signed-in test user.</param>
        /// <returns>The service.</returns>
        private StoreInventoryService Service(UserContextData? user = null)
        {
            return new StoreInventoryService(_repository, _reports, _files, user ?? TestUsers.SignedIn(), _logger);
        }

        #region Reads

        /// <summary>Each read answers Success with "Data retrieved successfully." and the repository data.</summary>
        /// <returns>A task.</returns>
        [Fact]
        public async Task Reads_ReturnTheRepositoryData()
        {
            var balance = await Service().GetStockBalanceAsync(new StoreStockBalanceQueryDTO());
            var summary = await Service().GetStockSummaryAsync();
            var movements = await Service().GetStockMovementsAsync(new StoreStockMovementQueryDTO());
            var report = await Service().GetMovementReportAsync(new StoreMovementReportQueryDTO());
            var low = await Service().GetLowStockAsync(new StoreLowStockQueryDTO());
            var options = await Service().GetStockItemOptionsAsync(new StoreStockItemOptionsQueryDTO());

            Assert.All([balance, summary, movements, report, low, options], result =>
            {
                Assert.Equal(ErrorCodes.Success, result.StatusCode);
                Assert.Equal(ErrorMessages.DataRetrievedSuccessfully, result.StatusMessage);
            });
            Assert.Same(_repository.BalancePage, balance.ResultData);
            Assert.Same(_repository.Summary, summary.ResultData);
            Assert.Same(_repository.MovementPage, movements.ResultData);
            Assert.Same(_repository.Report, report.ResultData);
            Assert.Same(_repository.BalancePage, low.ResultData);
            Assert.Same(_repository.Options, options.ResultData);
        }

        /// <summary>The query is passed to the repository as it arrived: the service does not clamp, truncate or whitelist it.</summary>
        /// <returns>A task.</returns>
        [Fact]
        public async Task Reads_PassTheQueryOn()
        {
            var query = new StoreStockMovementQueryDTO { PageNumber = 3, PageSize = 25, Search = "ro", ItemId = 5, MovementType = StoreLimits.MovementStockOut };

            await Service().GetStockMovementsAsync(query);

            Assert.Same(query, _repository.ReceivedArgument);
            Assert.Equal<(int, int)?>((3, 25), _repository.ListedPaging);
        }

        /// <summary>A request without a user is refused with UnAuthorized and no database call, for every read.</summary>
        /// <param name="userId">The non-positive user.</param>
        /// <returns>A task.</returns>
        [Theory]
        [MemberData(nameof(NoUsers))]
        public async Task Reads_NoUser_AreUnauthorizedWithoutACall(int userId)
        {
            var user = new UserContextData { UserId = userId, ParishId = 12 };
            var service = Service(user);

            ResultArgs[] results =
            [
                await service.GetStockBalanceAsync(new StoreStockBalanceQueryDTO()), await service.GetStockSummaryAsync(), await service.GetStockMovementsAsync(new StoreStockMovementQueryDTO()),
                await service.GetMovementReportAsync(new StoreMovementReportQueryDTO()), await service.GetLowStockAsync(new StoreLowStockQueryDTO()),
                await service.GetStockItemOptionsAsync(new StoreStockItemOptionsQueryDTO()), await service.PrintStockBalanceAsync(new StoreStockBalanceQueryDTO()),
                await service.ExportStockBalanceAsync(new StoreStockBalanceQueryDTO()), await service.PrintStockMovementsAsync(new StoreStockMovementQueryDTO()),
                await service.ExportStockMovementsAsync(new StoreStockMovementQueryDTO()), await service.PrintLowStockAsync(new StoreLowStockQueryDTO()),
                await service.ExportLowStockAsync(new StoreLowStockQueryDTO()), await service.SaveStockInAsync(new StoreStockInDTO()), await service.SaveStockOutAsync(new StoreStockOutDTO()),
                await service.SaveAdjustmentAsync(new StoreAdjustmentDTO()), await service.SaveBulkStockInAsync(new StoreBulkStockInDTO()), await service.SaveBulkAdjustmentAsync(new StoreBulkAdjustmentDTO()), await service.ReverseMovementAsync(new StoreReversalDTO())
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

            var result = await Service().GetStockBalanceAsync(new StoreStockBalanceQueryDTO());

            Assert.Equal(ErrorCodes.InternalServerError, result.StatusCode);
            Assert.Equal(ErrorMessages.InternalServerError, result.StatusMessage);
            Assert.Equal("Error while reading the Virtual Store stock of parish 12", Assert.Single(_logger.Entries).Message);
            Assert.DoesNotContain("database", result.StatusMessage, StringComparison.OrdinalIgnoreCase);
        }

        #endregion Reads

        #region Print and export

        /// <summary>The balance print reads the first rows with the letterhead and the filter lines, ignoring the paging of the request.</summary>
        /// <returns>A task.</returns>
        [Fact]
        public async Task PrintStockBalanceAsync_ReturnsTheRowsWithTheLetterhead()
        {
            var query = new StoreStockBalanceQueryDTO { PageNumber = 4, PageSize = 25, Search = "Ro", AvailabilityId = StoreLimits.AvailabilityLowStock };

            var result = await Service().PrintStockBalanceAsync(query);

            Assert.Equal(ErrorCodes.Success, result.StatusCode);
            var print = Assert.IsType<ReportPrintResult<StoreStockBalanceResult>>(result.ResultData);
            Assert.Equal("Virtual Store Stock Balance", print.Title);
            Assert.Equal("Saint Mary", print.Header.ParishName);
            Assert.Equal(["Availability: Low Stock", "Search: Ro"], print.FilterLines);
            Assert.Same(_repository.BalancePage.Items, print.Rows);
            Assert.Equal<(int, int)?>((Constant.Paging.DefaultPageNumber, ReportLimits.PrintRowsMax), _repository.ListedPaging);
        }

        /// <summary>The history print names the movement type and the day range among its filters.</summary>
        /// <returns>A task.</returns>
        [Fact]
        public async Task PrintStockMovementsAsync_NamesTheFilters()
        {
            var query = new StoreStockMovementQueryDTO { MovementType = StoreLimits.MovementAdjustment, DateFrom = new DateTime(2026, 11, 1), DateTo = new DateTime(2026, 11, 30), Search = "ro" };

            var result = await Service().PrintStockMovementsAsync(query);

            var print = Assert.IsType<ReportPrintResult<StoreStockMovementResult>>(result.ResultData);
            Assert.Equal("Virtual Store Stock History", print.Title);
            Assert.Equal("Movement Type: Adjustment", print.FilterLines[0]);
            Assert.Contains("Search: ro", print.FilterLines);
            Assert.Equal(3, print.FilterLines.Count);
        }

        /// <summary>The low stock print has its own title and the search line.</summary>
        /// <returns>A task.</returns>
        [Fact]
        public async Task PrintLowStockAsync_HasItsTitle()
        {
            var result = await Service().PrintLowStockAsync(new StoreLowStockQueryDTO { Search = "cr" });

            var print = Assert.IsType<ReportPrintResult<StoreStockBalanceResult>>(result.ResultData);
            Assert.Equal("Virtual Store Low Stock", print.Title);
            Assert.Equal(["Search: cr"], print.FilterLines);
        }

        /// <summary>A print with more rows than the limit is refused with 422 and no letterhead is read, for each list.</summary>
        /// <returns>A task.</returns>
        [Fact]
        public async Task Prints_TooManyRows_Return422()
        {
            _repository.BalancePage.TotalCount = ReportLimits.PrintRowsMax + 1;
            _repository.MovementPage.TotalCount = ReportLimits.PrintRowsMax + 1;

            var balance = await Service().PrintStockBalanceAsync(new StoreStockBalanceQueryDTO());
            var movements = await Service().PrintStockMovementsAsync(new StoreStockMovementQueryDTO());
            var low = await Service().PrintLowStockAsync(new StoreLowStockQueryDTO());

            Assert.All([balance, movements, low], result =>
            {
                Assert.Equal(ErrorCodes.UnprocessableEntity, result.StatusCode);
                Assert.Equal(ParishMessages.ReportTooManyRowsToPrint, result.StatusMessage);
            });
            Assert.Equal(0, _reports.Calls);
        }

        /// <summary>A print or an export of a parish that is gone answers not found.</summary>
        /// <returns>A task.</returns>
        [Fact]
        public async Task PrintAndExport_ParishGone_NotFound()
        {
            _reports.Header = null;

            ResultArgs[] results =
            [
                await Service().PrintStockBalanceAsync(new StoreStockBalanceQueryDTO()), await Service().ExportStockBalanceAsync(new StoreStockBalanceQueryDTO()),
                await Service().PrintStockMovementsAsync(new StoreStockMovementQueryDTO()), await Service().ExportStockMovementsAsync(new StoreStockMovementQueryDTO()),
                await Service().PrintLowStockAsync(new StoreLowStockQueryDTO()), await Service().ExportLowStockAsync(new StoreLowStockQueryDTO())
            ];

            Assert.All(results, result => Assert.Equal(ErrorCodes.NotFound, result.StatusCode));
        }

        /// <summary>Each export writes a workbook and reads the first export rows, ignoring the paging of the request.</summary>
        /// <returns>A task.</returns>
        [Fact]
        public async Task Exports_ReturnAnExcelFile()
        {
            ResultArgs[] results =
            [
                await Service().ExportStockBalanceAsync(new StoreStockBalanceQueryDTO { PageNumber = 3, PageSize = 10 }),
                await Service().ExportStockMovementsAsync(new StoreStockMovementQueryDTO { PageNumber = 3, PageSize = 10, MovementType = StoreLimits.MovementStockIn }),
                await Service().ExportLowStockAsync(new StoreLowStockQueryDTO { PageNumber = 3, PageSize = 10 })
            ];

            Assert.All(results, result =>
            {
                Assert.Equal(ErrorCodes.Success, result.StatusCode);
                var file = Assert.IsType<FileDownloadResult>(result.ResultData);
                Assert.Equal(ExcelWorkbookHelper.ContentType, file.ContentType);
                Assert.NotEmpty(file.Content);
            });
            Assert.Equal<(int, int)?>((Constant.Paging.DefaultPageNumber, ReportLimits.ExportRowsMax), _repository.ListedPaging);
        }

        /// <summary>An export with more rows than the limit is refused with 422.</summary>
        /// <returns>A task.</returns>
        [Fact]
        public async Task Exports_TooManyRows_Return422()
        {
            _repository.BalancePage.TotalCount = ReportLimits.ExportRowsMax + 1;
            _repository.MovementPage.TotalCount = ReportLimits.ExportRowsMax + 1;

            ResultArgs[] results =
            [
                await Service().ExportStockBalanceAsync(new StoreStockBalanceQueryDTO()), await Service().ExportStockMovementsAsync(new StoreStockMovementQueryDTO()),
                await Service().ExportLowStockAsync(new StoreLowStockQueryDTO())
            ];

            Assert.All(results, result =>
            {
                Assert.Equal(ErrorCodes.UnprocessableEntity, result.StatusCode);
                Assert.Equal(ParishMessages.ReportTooManyRowsToExport, result.StatusMessage);
            });
        }

        /// <summary>A failing print or export answers InternalServerError and logs the report failure.</summary>
        /// <returns>A task.</returns>
        [Fact]
        public async Task PrintAndExport_RepositoryThrows_Answer500AndLog()
        {
            _repository.Throws = true;

            var print = await Service().PrintStockBalanceAsync(new StoreStockBalanceQueryDTO());
            var export = await Service().ExportStockMovementsAsync(new StoreStockMovementQueryDTO());

            Assert.All([print, export], result => Assert.Equal(ErrorCodes.InternalServerError, result.StatusCode));
            Assert.All(_logger.Entries, entry => Assert.Equal("Error while printing or exporting the Virtual Store stock of parish 12", entry.Message));
            Assert.Equal(2, _logger.Entries.Count);
        }

        #endregion Print and export

        #region Postings

        /// <summary>A Stock In answers Created with "Stock Added Successfully." and the outcome, and passes the form on.</summary>
        /// <returns>A task.</returns>
        [Fact]
        public async Task SaveStockInAsync_Done_AnswersCreated()
        {
            var form = new StoreStockInDTO { ItemId = 5, Quantity = 10, SourceType = StoreLimits.SourcePurchase, IdempotencyKey = "k1" };

            var result = await Service().SaveStockInAsync(form);

            Assert.Equal(ErrorCodes.Created, result.StatusCode);
            Assert.Equal("Stock Added Successfully.", result.StatusMessage);
            Assert.Same(_repository.Outcome, result.ResultData);
            Assert.Same(form, _repository.ReceivedArgument);
            Assert.Equal([nameof(FakeStoreInventoryRepository.StockInAsync)], _repository.Calls);
        }

        /// <summary>A Stock Out answers Created with "Stock Removed Successfully.".</summary>
        /// <returns>A task.</returns>
        [Fact]
        public async Task SaveStockOutAsync_Done_AnswersCreated()
        {
            var result = await Service().SaveStockOutAsync(new StoreStockOutDTO { ItemId = 5, Quantity = 2, ReasonCode = StoreLimits.ReasonDamage });

            Assert.Equal(ErrorCodes.Created, result.StatusCode);
            Assert.Equal("Stock Removed Successfully.", result.StatusMessage);
            Assert.Same(_repository.Outcome, result.ResultData);
        }

        /// <summary>An adjustment that posted a movement answers Created with "Stock Adjusted Successfully.".</summary>
        /// <returns>A task.</returns>
        [Fact]
        public async Task SaveAdjustmentAsync_Posted_AnswersCreated()
        {
            var result = await Service().SaveAdjustmentAsync(new StoreAdjustmentDTO { ItemId = 5, CountedQuantity = 20, Reason = "Annual count" });

            Assert.Equal(ErrorCodes.Created, result.StatusCode);
            Assert.Equal("Stock Adjusted Successfully.", result.StatusMessage);
        }

        /// <summary>An adjustment to the quantity the item already has posts nothing and answers Success with its own message.</summary>
        /// <returns>A task.</returns>
        [Fact]
        public async Task SaveAdjustmentAsync_NothingPosted_AnswersSuccessWithTheNotChangedMessage()
        {
            _repository.Outcome = new StoreStockPostResult { Result = (int)StoreSaveStatus.Done, MovementId = null, QuantityBefore = 20, QuantityAfter = 20 };

            var result = await Service().SaveAdjustmentAsync(new StoreAdjustmentDTO { ItemId = 5, CountedQuantity = 20, Reason = "Count" });

            Assert.Equal(ErrorCodes.Success, result.StatusCode);
            Assert.Equal("The Quantity Is Already Correct.", result.StatusMessage);
            Assert.Same(_repository.Outcome, result.ResultData);
        }

        /// <summary>A reversal answers Created with "Movement Reversed Successfully.".</summary>
        /// <returns>A task.</returns>
        [Fact]
        public async Task ReverseMovementAsync_Done_AnswersCreated()
        {
            var result = await Service().ReverseMovementAsync(new StoreReversalDTO { MovementId = 9, Reason = "Mistake" });

            Assert.Equal(ErrorCodes.Created, result.StatusCode);
            Assert.Equal("Movement Reversed Successfully.", result.StatusMessage);
        }

        /// <summary>A repeated submission answers the first movement as Created again, and the outcome says it was replayed.</summary>
        /// <returns>A task.</returns>
        [Fact]
        public async Task SaveStockInAsync_Replayed_AnswersTheFirstOutcome()
        {
            _repository.Outcome = new StoreStockPostResult { Result = (int)StoreSaveStatus.Done, MovementId = 11, QuantityBefore = 20, QuantityAfter = 30, Replayed = true };

            var result = await Service().SaveStockInAsync(new StoreStockInDTO { ItemId = 5, Quantity = 10, SourceType = 1, IdempotencyKey = "k1" });

            Assert.Equal(ErrorCodes.Created, result.StatusCode);
            Assert.True(Assert.IsType<StoreStockPostResult>(result.ResultData).Replayed);
        }

        /// <summary>Every refused outcome of a single posting maps to its status code and catalog message, with no data returned.</summary>
        /// <param name="status">The procedure outcome.</param>
        /// <param name="statusCode">The status code expected.</param>
        /// <param name="message">The message expected.</param>
        /// <returns>A task.</returns>
        [Theory]
        [MemberData(nameof(Refusals))]
        public async Task SinglePostings_RefusedOutcome_MapsToItsMessage(StoreSaveStatus status, int statusCode, string message)
        {
            _repository.Outcome = new StoreStockPostResult { Result = (int)status };

            ResultArgs[] results =
            [
                await Service().SaveStockInAsync(new StoreStockInDTO()), await Service().SaveStockOutAsync(new StoreStockOutDTO()), await Service().SaveAdjustmentAsync(new StoreAdjustmentDTO()),
                await Service().ReverseMovementAsync(new StoreReversalDTO())
            ];

            Assert.All(results, result =>
            {
                Assert.Equal(statusCode, result.StatusCode);
                Assert.Equal(message, result.StatusMessage);
                Assert.Null(result.ResultData);
            });
        }

        /// <summary>A Stock In grid that stocked items in answers Created with the count in the message.</summary>
        /// <returns>A task.</returns>
        [Fact]
        public async Task SaveBulkStockInAsync_Posted_AnswersTheCount()
        {
            _repository.Outcome = new StoreStockPostResult { Result = 3 };

            var result = await Service().SaveBulkStockInAsync(new StoreBulkStockInDTO { SourceType = StoreLimits.SourcePurchase, Rows = [new StoreStockInRowDTO { ItemId = 5, Quantity = 2 }] });

            Assert.Equal(ErrorCodes.Created, result.StatusCode);
            Assert.Equal("3 Items Stocked In Successfully.", result.StatusMessage);
            Assert.Contains(nameof(FakeStoreInventoryRepository.StockInBulkAsync), _repository.Calls);
        }

        /// <summary>A Stock In grid that the procedure refuses maps the refusal (an archived item is a conflict, a quantity out of range is 422).</summary>
        /// <param name="status">The procedure outcome.</param>
        /// <param name="statusCode">The status code expected.</param>
        /// <returns>A task.</returns>
        [Theory]
        [InlineData(StoreSaveStatus.StatusInvalid, ErrorCodes.Conflict)]
        [InlineData(StoreSaveStatus.QuantityInvalid, ErrorCodes.UnprocessableEntity)]
        [InlineData(StoreSaveStatus.DateInvalid, ErrorCodes.UnprocessableEntity)]
        public async Task SaveBulkStockInAsync_Refused_MapsTheRefusal(StoreSaveStatus status, int statusCode)
        {
            _repository.Outcome = new StoreStockPostResult { Result = (int)status };

            var result = await Service().SaveBulkStockInAsync(new StoreBulkStockInDTO());

            Assert.Equal(statusCode, result.StatusCode);
            Assert.Null(result.ResultData);
        }

        /// <summary>A bulk adjustment that changed items answers Success with the count in the message.</summary>
        /// <returns>A task.</returns>
        [Fact]
        public async Task SaveBulkAdjustmentAsync_Changed_AnswersTheCount()
        {
            _repository.Outcome = new StoreStockPostResult { Result = 12 };

            var result = await Service().SaveBulkAdjustmentAsync(new StoreBulkAdjustmentDTO { Reason = "Count", Rows = [new StoreAdjustmentRowDTO { ItemId = 5, CountedQuantity = 2 }] });

            Assert.Equal(ErrorCodes.Success, result.StatusCode);
            Assert.Equal("12 Items Adjusted Successfully.", result.StatusMessage);
        }

        /// <summary>A bulk adjustment that changed nothing is refused with 422 and the not-adjusted message.</summary>
        /// <returns>A task.</returns>
        [Fact]
        public async Task SaveBulkAdjustmentAsync_NothingChanged_Returns422()
        {
            _repository.Outcome = new StoreStockPostResult { Result = 0 };

            var result = await Service().SaveBulkAdjustmentAsync(new StoreBulkAdjustmentDTO());

            Assert.Equal(ErrorCodes.UnprocessableEntity, result.StatusCode);
            Assert.Equal("No Item Needed An Adjustment.", result.StatusMessage);
        }

        /// <summary>A bulk adjustment with a missing reason, a count out of range or a date out of range maps to its message.</summary>
        /// <param name="status">The procedure outcome.</param>
        /// <param name="statusCode">The status code expected.</param>
        /// <param name="message">The message expected.</param>
        /// <returns>A task.</returns>
        [Theory]
        [InlineData(StoreSaveStatus.ReasonRequired, ErrorCodes.UnprocessableEntity, ParishMessages.StoreReasonRequired)]
        [InlineData(StoreSaveStatus.QuantityInvalid, ErrorCodes.UnprocessableEntity, ParishMessages.StoreQuantityOutOfRange)]
        [InlineData(StoreSaveStatus.DateInvalid, ErrorCodes.UnprocessableEntity, ParishMessages.StoreMovementDateInvalid)]
        public async Task SaveBulkAdjustmentAsync_RefusedOutcome_MapsToItsMessage(StoreSaveStatus status, int statusCode, string message)
        {
            _repository.Outcome = new StoreStockPostResult { Result = (int)status };

            var result = await Service().SaveBulkAdjustmentAsync(new StoreBulkAdjustmentDTO());

            Assert.Equal(statusCode, result.StatusCode);
            Assert.Equal(message, result.StatusMessage);
        }

        /// <summary>A failing posting answers InternalServerError with the standard text and logs the parish and the user.</summary>
        /// <returns>A task.</returns>
        [Fact]
        public async Task Postings_RepositoryThrows_Answer500AndLog()
        {
            _repository.Throws = true;

            ResultArgs[] results =
            [
                await Service().SaveStockInAsync(new StoreStockInDTO()), await Service().SaveStockOutAsync(new StoreStockOutDTO()), await Service().SaveAdjustmentAsync(new StoreAdjustmentDTO()),
                await Service().SaveBulkAdjustmentAsync(new StoreBulkAdjustmentDTO()), await Service().ReverseMovementAsync(new StoreReversalDTO())
            ];

            Assert.All(results, result =>
            {
                Assert.Equal(ErrorCodes.InternalServerError, result.StatusCode);
                Assert.Equal(ErrorMessages.InternalServerError, result.StatusMessage);
            });
            Assert.All(_logger.Entries, entry => Assert.Equal("Error while posting a Virtual Store stock movement of parish 12 by user 7", entry.Message));
            Assert.Equal(5, _logger.Entries.Count);
        }

        #endregion Postings
    }
}
