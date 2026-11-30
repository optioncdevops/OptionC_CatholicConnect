namespace CatholicConnect.Parish.Application.Tests.Services.StoreOrder
{
    /// <summary>
    /// Tests for <see cref="StoreOrderService"/>: the reads (queue, order, cards) with the unauthenticated refusal without a database call, the not found order and the logged
    /// exception path; the export with its row limit, the letterhead and the filter lines; the status change, the completion, the cancellation and the extension with every refused
    /// outcome mapped to its status code and catalog message; the notifications to the member (confirmed, ready, cancelled, expired) that never change the answer when they fail; and
    /// the expiry job that never throws.
    /// </summary>
    public class StoreOrderServiceTests
    {
        private readonly FakeStoreOrderRepository _repository = new();
        private readonly FakeReportRepository _reports = new();
        private readonly FakeStoreRefundService _refunds = new();
        private readonly MessageLogger<StoreOrderService> _logger = new();

        /// <summary>Gets users that are not signed in (no user, or a non-positive one).</summary>
        public static TheoryData<int> NoUsers { get; } = [0, -1];

        /// <summary>Gets every refused outcome of the order procedure with the status code and message the mapping gives it.</summary>
        public static TheoryData<int, int, string> Refusals { get; } = new()
        {
            { (int)StoreSaveStatus.NotFound, ErrorCodes.NotFound, ErrorMessages.NoRecordFound },
            { (int)StoreSaveStatus.QuantityInvalid, ErrorCodes.UnprocessableEntity, ParishMessages.StoreQuantityOutOfRange },
            { (int)StoreSaveStatus.ReasonRequired, ErrorCodes.UnprocessableEntity, ParishMessages.StoreReasonRequired },
            { (int)StoreSaleStatus.PaymentInsufficient, ErrorCodes.UnprocessableEntity, ParishMessages.StorePaymentInsufficient },
            { (int)StoreSaleStatus.MethodInvalid, ErrorCodes.UnprocessableEntity, ParishMessages.StoreMethodInvalid },
            { (int)StoreSaleStatus.KeyConflict, ErrorCodes.Conflict, ParishMessages.StoreKeyConflict },
            { (int)StoreSaleStatus.ReferenceInvalid, ErrorCodes.UnprocessableEntity, ParishMessages.StoreReferenceLooksLikeCard },
            { (int)StoreOrderRefusal.OrderStockShort, ErrorCodes.UnprocessableEntity, ParishMessages.StoreOrderStockShort },
            { (int)StoreOrderRefusal.StatusMoveInvalid, ErrorCodes.Conflict, ParishMessages.StoreOrderStatusMoveInvalid },
            { (int)StoreOrderRefusal.OrderClosed, ErrorCodes.Conflict, ParishMessages.StoreOrderClosed }
        };

        /// <summary>Creates the service over the fakes.</summary>
        /// <param name="user">The user, or null for the signed-in test user.</param>
        /// <returns>The service.</returns>
        private StoreOrderService Service(UserContextData? user = null)
        {
            return new StoreOrderService(_repository, _reports, _refunds, user ?? TestUsers.SignedIn(), _logger);
        }

        #region Reads

        /// <summary>Each read answers Success with "Data Retrieved Successfully." and the repository data.</summary>
        /// <returns>A task.</returns>
        [Fact]
        public async Task Reads_ReturnTheRepositoryData()
        {
            var orders = await Service().GetOrdersAsync(new StoreOrderQueryDTO());
            var order = await Service().GetOrderAsync(new StoreOrderIdDTO { OrderId = 7 });
            var summary = await Service().GetOrderSummaryAsync();

            Assert.All([orders, order, summary], result =>
            {
                Assert.Equal(ErrorCodes.Success, result.StatusCode);
                Assert.Equal(ErrorMessages.DataRetrievedSuccessfully, result.StatusMessage);
            });
            Assert.Same(_repository.OrderPage, orders.ResultData);
            Assert.Same(_repository.Order, order.ResultData);
            Assert.Same(_repository.Summary, summary.ResultData);
        }

        /// <summary>The query is passed to the repository as it arrived: the service does not clamp, truncate or whitelist it.</summary>
        /// <returns>A task.</returns>
        [Fact]
        public async Task GetOrdersAsync_PassesTheQueryOn()
        {
            var query = new StoreOrderQueryDTO { PageNumber = 3, PageSize = 25, Search = "O-0", SortBy = "expires", OrderStatus = StoreLimits.OrderStatusReady, ExpiringHours = 24 };

            await Service().GetOrdersAsync(query);

            Assert.Same(query, _repository.ReceivedArgument);
            Assert.Equal<(int, int)?>((3, 25), _repository.ListedPaging);
        }

        /// <summary>An order that the parish does not have answers 404 with "No Record Found." and no data.</summary>
        /// <returns>A task.</returns>
        [Fact]
        public async Task GetOrderAsync_NoOrder_NotFound()
        {
            _repository.Order = null;

            var result = await Service().GetOrderAsync(new StoreOrderIdDTO { OrderId = 99 });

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
                await service.GetOrdersAsync(new StoreOrderQueryDTO()), await service.GetOrderAsync(new StoreOrderIdDTO()), await service.GetOrderSummaryAsync(),
                await service.ExportOrdersAsync(new StoreOrderQueryDTO()), await service.ChangeOrderStatusAsync(new StoreOrderStatusDTO()), await service.CompleteOrderAsync(new StoreOrderCompleteDTO()),
                await service.CancelOrderAsync(new StoreOrderCancelDTO()), await service.ExtendOrderAsync(new StoreOrderExtendDTO())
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

            var result = await Service().GetOrdersAsync(new StoreOrderQueryDTO());

            Assert.Equal(ErrorCodes.InternalServerError, result.StatusCode);
            Assert.Equal(ErrorMessages.InternalServerError, result.StatusMessage);
            Assert.Equal("Error while reading the Virtual Store orders of parish 12", Assert.Single(_logger.Entries).Message);
            Assert.DoesNotContain("database", result.StatusMessage, StringComparison.OrdinalIgnoreCase);
        }

        #endregion Reads

        #region Export

        /// <summary>The export reads the first rows with the letterhead and answers an Excel file, ignoring the paging of the request.</summary>
        /// <returns>A task.</returns>
        [Fact]
        public async Task ExportOrdersAsync_ReturnsAWorkbook()
        {
            var query = new StoreOrderQueryDTO { PageNumber = 4, PageSize = 25, Search = "O-0", OrderStatus = StoreLimits.OrderStatusNew, DateFrom = new DateTime(2026, 11, 1) };

            var result = await Service().ExportOrdersAsync(query);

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
        public async Task ExportOrdersAsync_TooManyRows_Returns422()
        {
            _repository.OrderPage.TotalCount = ReportLimits.ExportRowsMax + 1;

            var result = await Service().ExportOrdersAsync(new StoreOrderQueryDTO());

            Assert.Equal(ErrorCodes.UnprocessableEntity, result.StatusCode);
            Assert.Equal(ParishMessages.ReportTooManyRowsToExport, result.StatusMessage);
            Assert.Equal(0, _reports.Calls);
        }

        /// <summary>An export of a parish that is gone answers not found, and a failing export answers 500 and is logged.</summary>
        /// <returns>A task.</returns>
        [Fact]
        public async Task ExportOrdersAsync_ParishGoneOrFailure_AnswersTheError()
        {
            _reports.Header = null;
            var gone = await Service().ExportOrdersAsync(new StoreOrderQueryDTO());
            Assert.Equal(ErrorCodes.NotFound, gone.StatusCode);
            Assert.Equal(ErrorMessages.NoRecordFound, gone.StatusMessage);

            _repository.Throws = true;
            var failed = await Service().ExportOrdersAsync(new StoreOrderQueryDTO());
            Assert.Equal(ErrorCodes.InternalServerError, failed.StatusCode);
            Assert.Equal("Error while reading the Virtual Store orders of parish 12", Assert.Single(_logger.Entries).Message);
        }

        #endregion Export

        #region Status

        /// <summary>A status change answers Success with "Order Status Updated Successfully." and the outcome.</summary>
        /// <returns>A task.</returns>
        [Fact]
        public async Task ChangeOrderStatusAsync_Done_ReturnsSuccess()
        {
            var input = new StoreOrderStatusDTO { OrderId = 7, ToStatus = StoreLimits.OrderStatusPacked, Note = "Boxed" };

            var result = await Service().ChangeOrderStatusAsync(input);

            Assert.Equal(ErrorCodes.Success, result.StatusCode);
            Assert.Equal("Order Status Updated Successfully.", result.StatusMessage);
            Assert.Same(_repository.StatusOutcome, result.ResultData);
            Assert.Equal([nameof(FakeStoreOrderRepository.ChangeStatusAsync)], _repository.Calls);
            Assert.Empty(_repository.Notifications);
        }

        /// <summary>Confirming and making an order ready tell the member, with the order number, from the user who made the change.</summary>
        /// <returns>A task.</returns>
        [Fact]
        public async Task ChangeOrderStatusAsync_ConfirmedAndReady_NotifyTheMember()
        {
            _repository.StatusOutcome = new StoreOrderChangeOutcomeResult { Result = (int)StoreSaveStatus.Done, OrderId = 7, OrderNumber = "O-000007", MemberUserId = 31 };
            await Service().ChangeOrderStatusAsync(new StoreOrderStatusDTO { OrderId = 7, ToStatus = StoreLimits.OrderStatusConfirmed });
            await Service().ChangeOrderStatusAsync(new StoreOrderStatusDTO { OrderId = 7, ToStatus = StoreLimits.OrderStatusReady });

            Assert.Equal(2, _repository.Notifications.Count);
            var confirmed = _repository.Notifications[0];
            Assert.Equal(12, confirmed.ParishId);
            Assert.Equal(31, confirmed.ToUserId);
            Assert.Equal(7, confirmed.FromUserId);
            Assert.Equal("Order Confirmed", confirmed.Title);
            Assert.Equal("Your Order O-000007 Has Been Confirmed By The Parish Store.", confirmed.Content);
            Assert.Equal(StoreLimits.OrderNotificationLink, confirmed.LinkPath);
            Assert.Equal("Order Ready For Pickup", _repository.Notifications[1].Title);
            Assert.Equal("Your Order O-000007 Is Ready For Pickup At The Parish Store.", _repository.Notifications[1].Content);
        }

        /// <summary>A member with no sign-in is not notified, and a failure to write the notification is logged and never changes the answer.</summary>
        /// <returns>A task.</returns>
        [Fact]
        public async Task ChangeOrderStatusAsync_NoSignInOrNotifyFailure_StillSucceeds()
        {
            _repository.StatusOutcome = new StoreOrderChangeOutcomeResult { Result = (int)StoreSaveStatus.Done, OrderNumber = "O-000007", MemberUserId = null };
            var noSignIn = await Service().ChangeOrderStatusAsync(new StoreOrderStatusDTO { OrderId = 7, ToStatus = StoreLimits.OrderStatusConfirmed });
            Assert.Equal(ErrorCodes.Success, noSignIn.StatusCode);
            Assert.DoesNotContain(nameof(FakeStoreOrderRepository.NotifyAsync), _repository.Calls);

            _repository.StatusOutcome = new StoreOrderChangeOutcomeResult { Result = (int)StoreSaveStatus.Done, OrderNumber = "O-000007", MemberUserId = 31 };
            _repository.NotifyThrows = true;
            var failed = await Service().ChangeOrderStatusAsync(new StoreOrderStatusDTO { OrderId = 7, ToStatus = StoreLimits.OrderStatusReady });

            Assert.Equal(ErrorCodes.Success, failed.StatusCode);
            Assert.Equal("Order Status Updated Successfully.", failed.StatusMessage);
            var entry = Assert.Single(_logger.Entries);
            Assert.Equal(LogLevel.Warning, entry.Level);
            Assert.Equal("The Virtual Store could not write 1 order notifications", entry.Message);
        }

        /// <summary>Every refused outcome of a status change becomes its status code and catalog message, carries no data and tells nobody.</summary>
        /// <param name="outcome">The procedure outcome.</param>
        /// <param name="statusCode">The status code the mapping gives it.</param>
        /// <param name="message">The catalog message the mapping gives it.</param>
        /// <returns>A task.</returns>
        [Theory]
        [MemberData(nameof(Refusals))]
        public async Task ChangeOrderStatusAsync_Refusals_AreMapped(int outcome, int statusCode, string message)
        {
            _repository.StatusOutcome = new StoreOrderChangeOutcomeResult { Result = outcome, MemberUserId = 31 };

            var result = await Service().ChangeOrderStatusAsync(new StoreOrderStatusDTO { OrderId = 7, ToStatus = StoreLimits.OrderStatusConfirmed });

            Assert.Equal(statusCode, result.StatusCode);
            Assert.Equal(message, result.StatusMessage);
            Assert.Null(result.ResultData);
            Assert.Empty(_repository.Notifications);
        }

        #endregion Status

        #region Complete

        /// <summary>The completion answers Created with "Order Completed Successfully." and the receipt.</summary>
        /// <returns>A task.</returns>
        [Fact]
        public async Task CompleteOrderAsync_Done_ReturnsCreated()
        {
            var input = new StoreOrderCompleteDTO { OrderId = 7, IdempotencyKey = "k1" };

            var result = await Service().CompleteOrderAsync(input);

            Assert.Equal(ErrorCodes.Created, result.StatusCode);
            Assert.Equal("Order Completed Successfully.", result.StatusMessage);
            Assert.Same(_repository.CompleteOutcome, result.ResultData);
            Assert.Same(input, _repository.ReceivedArgument);
        }

        /// <summary>A repeated submission answers the first receipt as Created with the same receipt number.</summary>
        /// <returns>A task.</returns>
        [Fact]
        public async Task CompleteOrderAsync_Replayed_AnswersTheFirstReceipt()
        {
            _repository.CompleteOutcome = new StoreOrderCompleteOutcomeResult { Result = (int)StoreSaveStatus.Done, SaleId = 9, ReceiptNumber = "R-000009", Replayed = true };

            var result = await Service().CompleteOrderAsync(new StoreOrderCompleteDTO { IdempotencyKey = "k1" });

            Assert.Equal(ErrorCodes.Created, result.StatusCode);
            Assert.Equal("R-000009", Assert.IsType<StoreOrderCompleteOutcomeResult>(result.ResultData).ReceiptNumber);
            Assert.True(Assert.IsType<StoreOrderCompleteOutcomeResult>(result.ResultData).Replayed);
        }

        /// <summary>Every refused outcome of the completion becomes its status code and catalog message, and carries no data.</summary>
        /// <param name="outcome">The procedure outcome.</param>
        /// <param name="statusCode">The status code the mapping gives it.</param>
        /// <param name="message">The catalog message the mapping gives it.</param>
        /// <returns>A task.</returns>
        [Theory]
        [MemberData(nameof(Refusals))]
        public async Task CompleteOrderAsync_Refusals_AreMapped(int outcome, int statusCode, string message)
        {
            _repository.CompleteOutcome = new StoreOrderCompleteOutcomeResult { Result = outcome };

            var result = await Service().CompleteOrderAsync(new StoreOrderCompleteDTO());

            Assert.Equal(statusCode, result.StatusCode);
            Assert.Equal(message, result.StatusMessage);
            Assert.Null(result.ResultData);
        }

        /// <summary>A refusal about one item keeps the outcome as data so the screen can mark the item.</summary>
        /// <returns>A task.</returns>
        [Fact]
        public async Task CompleteOrderAsync_StockShort_KeepsTheFailedItem()
        {
            _repository.CompleteOutcome = new StoreOrderCompleteOutcomeResult { Result = (int)StoreOrderRefusal.OrderStockShort, FailedItemId = 5 };

            var result = await Service().CompleteOrderAsync(new StoreOrderCompleteDTO());

            Assert.Equal(ErrorCodes.UnprocessableEntity, result.StatusCode);
            Assert.Equal("There Is Not Enough Available Stock For One Of The Items.", result.StatusMessage);
            Assert.Equal(5, Assert.IsType<StoreOrderCompleteOutcomeResult>(result.ResultData).FailedItemId);
        }

        #endregion Complete

        #region Cancel and extend

        /// <summary>The cancellation answers Success with "Order Cancelled Successfully." and tells the member the order number and the reason.</summary>
        /// <returns>A task.</returns>
        [Fact]
        public async Task CancelOrderAsync_Done_NotifiesTheMember()
        {
            var input = new StoreOrderCancelDTO { OrderId = 7, Reason = "Out Of Stock" };

            var result = await Service().CancelOrderAsync(input);

            Assert.Equal(ErrorCodes.Success, result.StatusCode);
            Assert.Equal("Order Cancelled Successfully.", result.StatusMessage);
            Assert.Same(_repository.CancelOutcome, result.ResultData);
            var notification = Assert.Single(_repository.Notifications);
            Assert.Equal(31, notification.ToUserId);
            Assert.Equal("Order Cancelled", notification.Title);
            Assert.Equal("Your Order O-000007 Was Cancelled By The Parish Store. Reason: Out Of Stock", notification.Content);
        }

        /// <summary>A refused cancellation is mapped, carries no data and tells nobody; a failing notification never changes a done cancellation.</summary>
        /// <returns>A task.</returns>
        [Fact]
        public async Task CancelOrderAsync_RefusedOrNotifyFailure()
        {
            _repository.CancelOutcome = new StoreOrderChangeOutcomeResult { Result = (int)StoreOrderRefusal.OrderClosed, MemberUserId = 31 };
            var refused = await Service().CancelOrderAsync(new StoreOrderCancelDTO { OrderId = 7, Reason = "x" });
            Assert.Equal(ErrorCodes.Conflict, refused.StatusCode);
            Assert.Equal("The Order Is Already Cancelled Or Has Expired.", refused.StatusMessage);
            Assert.Null(refused.ResultData);
            Assert.Empty(_repository.Notifications);

            _repository.CancelOutcome = new StoreOrderChangeOutcomeResult { Result = (int)StoreSaveStatus.Done, OrderNumber = "O-000007", MemberUserId = 31 };
            _repository.NotifyThrows = true;
            var done = await Service().CancelOrderAsync(new StoreOrderCancelDTO { OrderId = 7, Reason = "x" });
            Assert.Equal(ErrorCodes.Success, done.StatusCode);
            Assert.Equal("Order Cancelled Successfully.", done.StatusMessage);
        }

        /// <summary>The extension answers Success with "Hold Extended Successfully." and the new end of the hold, and refuses a closed order.</summary>
        /// <returns>A task.</returns>
        [Fact]
        public async Task ExtendOrderAsync_DoneAndRefused()
        {
            var input = new StoreOrderExtendDTO { OrderId = 7, Hours = 24 };

            var done = await Service().ExtendOrderAsync(input);
            Assert.Equal(ErrorCodes.Success, done.StatusCode);
            Assert.Equal("Hold Extended Successfully.", done.StatusMessage);
            Assert.Same(_repository.ExtendOutcome, done.ResultData);
            Assert.Same(input, _repository.ReceivedArgument);

            _repository.ExtendOutcome = new StoreOrderExtendOutcomeResult { Result = (int)StoreOrderRefusal.OrderClosed };
            var refused = await Service().ExtendOrderAsync(input);
            Assert.Equal(ErrorCodes.Conflict, refused.StatusCode);
            Assert.Equal("The Order Is Already Cancelled Or Has Expired.", refused.StatusMessage);
            Assert.Null(refused.ResultData);
        }

        /// <summary>A failing change answers 500 with the standard text and logs the failure with the parish and the user, without the exception text.</summary>
        /// <returns>A task.</returns>
        [Fact]
        public async Task Changes_RepositoryThrows_Answer500AndLog()
        {
            _repository.Throws = true;

            var result = await Service().CompleteOrderAsync(new StoreOrderCompleteDTO());

            Assert.Equal(ErrorCodes.InternalServerError, result.StatusCode);
            Assert.Equal(ErrorMessages.InternalServerError, result.StatusMessage);
            Assert.Equal("Error while changing a Virtual Store order of parish 12 by user 7", Assert.Single(_logger.Entries).Message);
        }

        #endregion Cancel and extend

        #region Expiry job

        /// <summary>The expiry job passes the batch on, answers the orders closed, logs how many and tells each member who has a sign-in.</summary>
        /// <returns>A task.</returns>
        [Fact]
        public async Task ExpireOrdersAsync_ClosesTheOrdersAndTellsTheMembers()
        {
            var result = await Service(TestUsers.Anonymous()).ExpireOrdersAsync(200);

            Assert.Equal(ErrorCodes.Success, result.StatusCode);
            Assert.Equal(ErrorMessages.UpdatedSuccessfully, result.StatusMessage);
            Assert.Same(_repository.Expired, result.ResultData);
            Assert.Equal(200, _repository.ReceivedArgument);
            var notification = Assert.Single(_repository.Notifications);
            Assert.Equal(12, notification.ParishId);
            Assert.Equal(31, notification.ToUserId);
            Assert.Null(notification.FromUserId);
            Assert.Equal("Order Expired", notification.Title);
            Assert.Equal("Your Order O-000007 Expired Because It Was Not Collected In Time.", notification.Content);
            var entry = Assert.Single(_logger.Entries);
            Assert.Equal(LogLevel.Information, entry.Level);
            Assert.Equal("The Virtual Store expiry job closed 2 orders whose hold had ended", entry.Message);
        }

        /// <summary>A round that closes nothing writes no notification and no log.</summary>
        /// <returns>A task.</returns>
        [Fact]
        public async Task ExpireOrdersAsync_NothingDue_DoesNothingMore()
        {
            _repository.Expired = new StoreOrderExpireResult();

            var result = await Service(TestUsers.Anonymous()).ExpireOrdersAsync(200);

            Assert.Equal(ErrorCodes.Success, result.StatusCode);
            Assert.DoesNotContain(nameof(FakeStoreOrderRepository.NotifyAsync), _repository.Calls);
            Assert.Empty(_logger.Entries);
        }

        /// <summary>The job never throws: a failing procedure answers 500 and is logged, a failing notification is only logged, and the orders are still answered.</summary>
        /// <returns>A task.</returns>
        [Fact]
        public async Task ExpireOrdersAsync_FailuresAreLoggedAndNeverThrown()
        {
            _repository.NotifyThrows = true;
            var notifyFailed = await Service(TestUsers.Anonymous()).ExpireOrdersAsync(200);
            Assert.Equal(ErrorCodes.Success, notifyFailed.StatusCode);
            Assert.Same(_repository.Expired, notifyFailed.ResultData);
            Assert.Contains(_logger.Entries, entry => entry.Level == LogLevel.Warning && entry.Message == "The Virtual Store could not write 2 order notifications");

            _repository.NotifyThrows = false;
            _repository.Throws = true;
            var failed = await Service(TestUsers.Anonymous()).ExpireOrdersAsync(200);
            Assert.Equal(ErrorCodes.InternalServerError, failed.StatusCode);
            Assert.Equal(ErrorMessages.InternalServerError, failed.StatusMessage);
            Assert.Contains(_logger.Entries, entry => entry.Level == LogLevel.Error && entry.Message == "The Virtual Store expiry job failed");
        }

        #endregion Expiry job
    }
}
