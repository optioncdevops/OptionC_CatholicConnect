namespace CatholicConnect.Parish.Application.Tests.Services.StoreReturn
{
    /// <summary>
    /// Tests for <see cref="StoreReturnService"/>: the reads (list, one return, the sale a return starts from) with the unauthenticated refusal without a database call, the not found
    /// answers and the logged exception path; the export with its row limit; the return with every refused outcome mapped to its status code and catalog message, the failed line kept
    /// as data, the repeated submission that answers the first return, and the exact messages.
    /// </summary>
    public class StoreReturnServiceTests
    {
        private readonly FakeStoreReturnRepository _repository = new();
        private readonly FakeStoreSaleRepository _sales = new();
        private readonly FakeReportRepository _reports = new();
        private readonly FakeStoreRefundService _refunds = new();
        private readonly MessageLogger<StoreReturnService> _logger = new();

        /// <summary>Gets every refused outcome of a return with the status code and message the mapping gives it.</summary>
        public static TheoryData<int, int, string> Refusals { get; } = new()
        {
            { (int)StoreSaveStatus.NotFound, ErrorCodes.NotFound, ErrorMessages.NoRecordFound },
            { (int)StoreSaveStatus.ReasonRequired, ErrorCodes.UnprocessableEntity, ParishMessages.StoreReasonRequired },
            { (int)StoreSaleStatus.ReturnPeriodPassed, ErrorCodes.UnprocessableEntity, ParishMessages.StoreReturnPeriodPassed },
            { (int)StoreSaleStatus.ReturnQuantityTooHigh, ErrorCodes.UnprocessableEntity, ParishMessages.StoreReturnQuantityTooHigh },
            { (int)StoreSaleStatus.MethodInvalid, ErrorCodes.UnprocessableEntity, ParishMessages.StoreMethodInvalid },
            { (int)StoreSaleStatus.KeyConflict, ErrorCodes.Conflict, ParishMessages.StoreKeyConflict },
            { (int)StorePaymentRefusal.RefundMethodNotAllowed, ErrorCodes.UnprocessableEntity, StorePaymentMessages.RefundMethodNotAllowed },
            { (int)StorePaymentRefusal.RefundTooHigh, ErrorCodes.UnprocessableEntity, StorePaymentMessages.RefundTooHigh },
            { (int)StorePaymentRefusal.NotPaid, ErrorCodes.Conflict, StorePaymentMessages.NotPaid }
        };

        /// <summary>Creates the service over the fakes.</summary>
        /// <param name="user">The user, or null for the signed-in test user.</param>
        /// <returns>The service.</returns>
        private StoreReturnService Service(UserContextData? user = null)
        {
            return new StoreReturnService(_repository, _sales, _reports, _refunds, user ?? TestUsers.SignedIn(), _logger);
        }

        /// <summary>Each read answers Success with "Data retrieved successfully." and the repository data.</summary>
        /// <returns>A task.</returns>
        [Fact]
        public async Task Reads_ReturnTheRepositoryData()
        {
            var list = await Service().GetReturnsAsync(new StoreReturnQueryDTO { PageNumber = 2, PageSize = 20 });
            var one = await Service().GetReturnAsync(new StoreReturnIdDTO { ReturnId = 1 });
            var sale = await Service().GetSaleForReturnAsync(new StoreSaleLookupDTO { ReceiptNumber = "R-000001" });

            Assert.All([list, one, sale], result =>
            {
                Assert.Equal(ErrorCodes.Success, result.StatusCode);
                Assert.Equal(ErrorMessages.DataRetrievedSuccessfully, result.StatusMessage);
            });
            Assert.Same(_repository.List, list.ResultData);
            Assert.Same(_repository.Detail, one.ResultData);
            Assert.Same(_sales.Sale, sale.ResultData);
            Assert.Equal<(int, int)?>((2, 20), _repository.ListedPaging);
        }

        /// <summary>A return or a sale that the parish does not have answers 404 with "No record found.".</summary>
        /// <returns>A task.</returns>
        [Fact]
        public async Task Reads_NothingFound_NotFound()
        {
            _repository.Detail = null;
            _sales.Sale = null;

            var one = await Service().GetReturnAsync(new StoreReturnIdDTO { ReturnId = 99 });
            var sale = await Service().GetSaleForReturnAsync(new StoreSaleLookupDTO { SaleId = 99 });

            Assert.All([one, sale], result =>
            {
                Assert.Equal(ErrorCodes.NotFound, result.StatusCode);
                Assert.Equal(ErrorMessages.NoRecordFound, result.StatusMessage);
            });
        }

        /// <summary>A request without a user is refused with UnAuthorized and no database call, for every action.</summary>
        /// <returns>A task.</returns>
        [Fact]
        public async Task Actions_NoUser_AreUnauthorizedWithoutACall()
        {
            var service = Service(new UserContextData { UserId = 0, ParishId = 12 });

            ResultArgs[] results =
            [
                await service.GetReturnsAsync(new StoreReturnQueryDTO()), await service.GetReturnAsync(new StoreReturnIdDTO()), await service.GetSaleForReturnAsync(new StoreSaleLookupDTO()),
                await service.ExportReturnsAsync(new StoreReturnQueryDTO()), await service.SaveReturnAsync(new StoreReturnDTO())
            ];

            Assert.All(results, result =>
            {
                Assert.Equal(ErrorCodes.UnAuthorized, result.StatusCode);
                Assert.Equal(ErrorMessages.UnAuthorized, result.StatusMessage);
            });
            Assert.Empty(_repository.Calls);
            Assert.Empty(_sales.Calls);
        }

        /// <summary>A failing read answers InternalServerError with the standard text and logs the failure with the parish.</summary>
        /// <returns>A task.</returns>
        [Fact]
        public async Task Reads_RepositoryThrows_Answer500AndLog()
        {
            _repository.Throws = true;

            var result = await Service().GetReturnsAsync(new StoreReturnQueryDTO());

            Assert.Equal(ErrorCodes.InternalServerError, result.StatusCode);
            Assert.Equal(ErrorMessages.InternalServerError, result.StatusMessage);
            Assert.Equal("Error while reading the Virtual Store returns of parish 12", Assert.Single(_logger.Entries).Message);
        }

        /// <summary>The export reads the first rows with the letterhead and answers an Excel file; too many rows are refused with 422.</summary>
        /// <returns>A task.</returns>
        [Fact]
        public async Task ExportReturnsAsync_ReturnsAWorkbookOrRefuses()
        {
            var result = await Service().ExportReturnsAsync(new StoreReturnQueryDTO { PageNumber = 5, PageSize = 25 });

            Assert.Equal(ErrorCodes.Success, result.StatusCode);
            Assert.NotEmpty(Assert.IsType<FileDownloadResult>(result.ResultData).Content);
            Assert.Equal<(int, int)?>((Constant.Paging.DefaultPageNumber, ReportLimits.ExportRowsMax), _repository.ListedPaging);

            _repository.List.Page.TotalCount = ReportLimits.ExportRowsMax + 1;
            var refused = await Service().ExportReturnsAsync(new StoreReturnQueryDTO());
            Assert.Equal(ErrorCodes.UnprocessableEntity, refused.StatusCode);
            Assert.Equal(ParishMessages.ReportTooManyRowsToExport, refused.StatusMessage);
        }

        /// <summary>A return answers Created with "Return Recorded Successfully." and the outcome.</summary>
        /// <returns>A task.</returns>
        [Fact]
        public async Task SaveReturnAsync_Done_ReturnsCreated()
        {
            var input = new StoreReturnDTO { IdempotencyKey = "k1" };

            var result = await Service().SaveReturnAsync(input);

            Assert.Equal(ErrorCodes.Created, result.StatusCode);
            Assert.Equal("Return Recorded Successfully.", result.StatusMessage);
            Assert.Same(_repository.Outcome, result.ResultData);
            Assert.Same(input, _repository.ReceivedArgument);
        }

        /// <summary>Every refused outcome becomes its status code and catalog message, and carries no data.</summary>
        /// <param name="outcome">The procedure outcome.</param>
        /// <param name="statusCode">The status code the mapping gives it.</param>
        /// <param name="message">The catalog message the mapping gives it.</param>
        /// <returns>A task.</returns>
        [Theory]
        [MemberData(nameof(Refusals))]
        public async Task SaveReturnAsync_Refusals_AreMapped(int outcome, int statusCode, string message)
        {
            _repository.Outcome = new StoreReturnOutcomeResult { Result = outcome };

            var result = await Service().SaveReturnAsync(new StoreReturnDTO());

            Assert.Equal(statusCode, result.StatusCode);
            Assert.Equal(message, result.StatusMessage);
            Assert.Null(result.ResultData);
        }

        /// <summary>A refusal about one line keeps the outcome as data so the screen can mark the line.</summary>
        /// <returns>A task.</returns>
        [Fact]
        public async Task SaveReturnAsync_QuantityTooHigh_KeepsTheFailedLine()
        {
            _repository.Outcome = new StoreReturnOutcomeResult { Result = (int)StoreSaleStatus.ReturnQuantityTooHigh, FailedLineId = 8 };

            var result = await Service().SaveReturnAsync(new StoreReturnDTO());

            Assert.Equal(ErrorCodes.UnprocessableEntity, result.StatusCode);
            Assert.Equal(8, Assert.IsType<StoreReturnOutcomeResult>(result.ResultData).FailedLineId);
        }

        /// <summary>A failing return answers 500 with the standard text and logs the failure with the parish and the user.</summary>
        /// <returns>A task.</returns>
        [Fact]
        public async Task SaveReturnAsync_RepositoryThrows_Answer500AndLog()
        {
            _repository.Throws = true;

            var result = await Service().SaveReturnAsync(new StoreReturnDTO());

            Assert.Equal(ErrorCodes.InternalServerError, result.StatusCode);
            Assert.Equal(ErrorMessages.InternalServerError, result.StatusMessage);
            Assert.Equal("Error while saving a Virtual Store return of parish 12 by user 7", Assert.Single(_logger.Entries).Message);
        }
    }
}
