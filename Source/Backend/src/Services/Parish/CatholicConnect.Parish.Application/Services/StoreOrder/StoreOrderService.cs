namespace CatholicConnect.Parish.Application.Services.StoreOrder
{
    /// <summary>
    /// Business-logic implementation of IStoreOrderService for the Parish microservice.
    /// Service Responsibility:
    /// - Owns the ResultArgs responses of the order queue of the Virtual Store (feature 123): reads the orders and one order, builds the Excel export, moves an order through its
    ///   steps, completes it at pickup, cancels it, extends its hold and runs the expiry job; maps the typed procedure outcomes to catalog messages and explicit status codes
    ///   (MapRefusal) and logs failures; the parish and the user are the token's.
    /// </summary>
    public class StoreOrderService(IStoreOrderRepository repository, IReportRepository reportRepository, IStoreRefundService refunds, UserContextData userContext, ILogger<StoreOrderService> logger): IStoreOrderService
    {
        #region GET Methods

        /// <summary>
        /// Returns one page of the order queue.
        /// </summary>
        /// <remarks>
        /// Purpose: The Orders tab.
        /// Request Flow: StoreOrderController.GetOrders() -> StoreOrderService.GetOrdersAsync() -> IStoreOrderRepository.GetOrdersAsync().
        /// Validation Details: StoreOrderQueryDTOValidator ran before the action; the request must carry a user.
        /// Business Logic: Passes the query on as given.
        /// Repository Interaction: Calls IStoreOrderRepository.GetOrdersAsync().
        /// Response Details: Success with "Data Retrieved Successfully." and the page; UnAuthorized; InternalServerError (logged).
        /// </remarks>
        /// <param name="query">The paging, search, sort values and the filters.</param>
        /// <returns>ResultArgs containing the page.</returns>
        public async Task<ResultArgs> GetOrdersAsync(StoreOrderQueryDTO query)
        {
            ArgumentNullException.ThrowIfNull(query);
            var result = new ResultArgs();
            try
            {
                if (userContext.UserId <= 0)
                {
                    result.StatusCode = ErrorCodes.UnAuthorized;
                    result.StatusMessage = ErrorMessages.UnAuthorized;
                }
                else
                {
                    result.ResultData = await repository.GetOrdersAsync(query);
                    result.StatusCode = ErrorCodes.Success;
                    result.StatusMessage = ErrorMessages.DataRetrievedSuccessfully;
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, ParishLogMessages.GetStoreOrderFailed, userContext.ParishId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        /// <summary>
        /// Returns one order with its member, lines, status history and reservations.
        /// </summary>
        /// <remarks>
        /// Purpose: The order details of the Orders tab.
        /// Request Flow: StoreOrderController.GetOrder() -> StoreOrderService.GetOrderAsync() -> IStoreOrderRepository.GetOrderAsync().
        /// Validation Details: StoreOrderIdDTOValidator ran before the action; the request must carry a user.
        /// Business Logic: The order of the signed-in parish only; another parish's order is not found.
        /// Repository Interaction: Calls IStoreOrderRepository.GetOrderAsync().
        /// Response Details: Success with the order; UnAuthorized; NotFound; InternalServerError (logged).
        /// </remarks>
        /// <param name="input">The order identifier.</param>
        /// <returns>ResultArgs containing the order.</returns>
        public async Task<ResultArgs> GetOrderAsync(StoreOrderIdDTO input)
        {
            ArgumentNullException.ThrowIfNull(input);
            var result = new ResultArgs();
            try
            {
                if (userContext.UserId <= 0)
                {
                    result.StatusCode = ErrorCodes.UnAuthorized;
                    result.StatusMessage = ErrorMessages.UnAuthorized;
                }
                else
                {
                    var order = await repository.GetOrderAsync(input);
                    (result.StatusCode, result.StatusMessage) = order is null ? (ErrorCodes.NotFound, ErrorMessages.NoRecordFound) : (ErrorCodes.Success, ErrorMessages.DataRetrievedSuccessfully);
                    result.ResultData = order;
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, ParishLogMessages.GetStoreOrderFailed, userContext.ParishId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        /// <summary>
        /// Returns the cards of the order queue.
        /// </summary>
        /// <remarks>
        /// Purpose: The cards of the Orders tab.
        /// Request Flow: StoreOrderController.GetOrderSummary() -> StoreOrderService.GetOrderSummaryAsync() -> IStoreOrderRepository.GetSummaryAsync().
        /// Validation Details: The request must carry a user.
        /// Business Logic: None.
        /// Repository Interaction: Calls IStoreOrderRepository.GetSummaryAsync().
        /// Response Details: Success with the counts; UnAuthorized; InternalServerError (logged).
        /// </remarks>
        /// <returns>ResultArgs containing the counts.</returns>
        public async Task<ResultArgs> GetOrderSummaryAsync()
        {
            var result = new ResultArgs();
            try
            {
                if (userContext.UserId <= 0)
                {
                    result.StatusCode = ErrorCodes.UnAuthorized;
                    result.StatusMessage = ErrorMessages.UnAuthorized;
                }
                else
                {
                    result.ResultData = await repository.GetSummaryAsync();
                    result.StatusCode = ErrorCodes.Success;
                    result.StatusMessage = ErrorMessages.DataRetrievedSuccessfully;
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, ParishLogMessages.GetStoreOrderFailed, userContext.ParishId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        /// <summary>
        /// Returns the order queue as an Excel workbook.
        /// </summary>
        /// <remarks>
        /// Purpose: The Export To Excel button of the Orders tab.
        /// Request Flow: StoreOrderController.ExportOrders() -> StoreOrderService.ExportOrdersAsync() -> IStoreOrderRepository.GetOrdersAsync(), IReportRepository.GetHeaderAsync().
        /// Validation Details: StoreOrderQueryDTOValidator ran before the action; the request must carry a user.
        /// Business Logic: Reads the first ReportLimits.ExportRowsMax rows (the paging of the request is ignored); more matching rows are refused; the sheet holds the letterhead, the title, the filters, the typed rows and the "Printed On ... By ..." line (ExcelListWriter).
        /// Repository Interaction: Calls IStoreOrderRepository.GetOrdersAsync() and IReportRepository.GetHeaderAsync().
        /// Response Details: Success with a FileDownloadResult (.xlsx); UnAuthorized; UnprocessableEntity (too many rows); NotFound (the parish is gone); InternalServerError (logged).
        /// </remarks>
        /// <param name="query">The search, sort values and the filters.</param>
        /// <returns>ResultArgs containing the file.</returns>
        public async Task<ResultArgs> ExportOrdersAsync(StoreOrderQueryDTO query)
        {
            ArgumentNullException.ThrowIfNull(query);
            var result = new ResultArgs();
            try
            {
                if (userContext.UserId <= 0)
                {
                    result.StatusCode = ErrorCodes.UnAuthorized;
                    result.StatusMessage = ErrorMessages.UnAuthorized;
                }
                else
                {
                    query.PageNumber = Constant.Paging.DefaultPageNumber;
                    query.PageSize = ReportLimits.ExportRowsMax;
                    var page = await repository.GetOrdersAsync(query);
                    var header = page.TotalCount > ReportLimits.ExportRowsMax ? null : await reportRepository.GetHeaderAsync();
                    if (page.TotalCount > ReportLimits.ExportRowsMax)
                    {
                        result.StatusCode = ErrorCodes.UnprocessableEntity;
                        result.StatusMessage = ParishMessages.ReportTooManyRowsToExport;
                    }
                    else if (header is null)
                    {
                        result.StatusCode = ErrorCodes.NotFound;
                        result.StatusMessage = ErrorMessages.NoRecordFound;
                    }
                    else
                    {
                        var definition = new ExcelListDefinition
                        {
                            SheetName = ReportTexts.StoreOrdersTitle,
                            TitleLines = ReportTexts.TitleLines(header, ReportTexts.StoreOrdersTitle,
                            [
                                ReportTexts.ChoiceLine(ReportTexts.OrderStatusHeader, query.OrderStatus is null ? null : ReportTexts.OrderStatusText(query.OrderStatus.Value)),
                                ReportTexts.RangeLine(ReportTexts.SalesDateRangeHeader, query.DateFrom, query.DateTo),
                                ReportTexts.SearchLine(query.Search)
                            ]),
                            Columns =
                            [
                                new ExcelListColumn { Header = ReportTexts.OrderNumberHeader },
                                new ExcelListColumn { Header = ReportTexts.OrderMemberHeader },
                                new ExcelListColumn { Header = ReportTexts.OrderStatusHeader },
                                new ExcelListColumn { Header = ReportTexts.OrderUnitsHeader, Kind = ExcelListValueKind.Number },
                                new ExcelListColumn { Header = ReportTexts.TotalHeader, Kind = ExcelListValueKind.Number },
                                new ExcelListColumn { Header = ReportTexts.OrderPlacedHeader, Kind = ExcelListValueKind.Date },
                                new ExcelListColumn { Header = ReportTexts.OrderHoldEndsHeader, Kind = ExcelListValueKind.Date }
                            ],
                            Rows =
                            [
                                .. page.Items.Select(row => (IReadOnlyList<object?>)[row.OrderNumber, row.MemberName, row.StatusName, row.UnitCount, row.Total, row.CreatedAt, row.ExpiresAt])
                            ],
                            FooterLine = ReportTexts.FooterLine(DateTime.UtcNow, header.PrintedBy)
                        };
                        result.ResultData = new FileDownloadResult { Content = ExcelListWriter.Build(definition), ContentType = ExcelWorkbookHelper.ContentType };
                        result.StatusCode = ErrorCodes.Success;
                        result.StatusMessage = ErrorMessages.DataRetrievedSuccessfully;
                    }
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, ParishLogMessages.GetStoreOrderFailed, userContext.ParishId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        #endregion GET Methods

        #region POST Methods

        /// <summary>
        /// Moves an order to Confirmed, Packed or Ready For Pickup.
        /// </summary>
        /// <remarks>
        /// Purpose: The Confirm, Mark Packed and Mark Ready buttons of the order.
        /// Request Flow: StoreOrderController.ChangeOrderStatus() -> StoreOrderService.ChangeOrderStatusAsync() -> IStoreOrderRepository.ChangeStatusAsync().
        /// Validation Details: StoreOrderStatusDTOValidator ran before the action; the request must carry a user.
        /// Business Logic: The procedure moves the order forward only and answers a refusal when the order is closed or the move goes backwards; maps the outcome to a catalog message; when the order is Confirmed or Ready For Pickup the member gets a notification (a failure to write it is logged and never changes the answer).
        /// Repository Interaction: Calls IStoreOrderRepository.ChangeStatusAsync().
        /// Response Details: Success with "Order Status Updated Successfully."; UnAuthorized; NotFound; Conflict (the move is not valid or the order is closed); UnprocessableEntity (a value out of range); InternalServerError (logged).
        /// </remarks>
        /// <param name="input">The order, the new status and the note.</param>
        /// <returns>ResultArgs with the outcome.</returns>
        public async Task<ResultArgs> ChangeOrderStatusAsync(StoreOrderStatusDTO input)
        {
            ArgumentNullException.ThrowIfNull(input);
            var result = new ResultArgs();
            try
            {
                if (userContext.UserId <= 0)
                {
                    result.StatusCode = ErrorCodes.UnAuthorized;
                    result.StatusMessage = ErrorMessages.UnAuthorized;
                }
                else
                {
                    var outcome = await repository.ChangeStatusAsync(input);
                    (result.StatusCode, result.StatusMessage) = outcome.Result == (int)StoreSaveStatus.Done ? (ErrorCodes.Success, ParishMessages.StoreOrderStatusChanged) : MapRefusal(outcome.Result);
                    result.ResultData = outcome.Result == (int)StoreSaveStatus.Done ? outcome : null;
                    if (outcome.Result == (int)StoreSaveStatus.Done && outcome.MemberUserId is not null && input.ToStatus is StoreLimits.OrderStatusConfirmed or StoreLimits.OrderStatusReady)
                    {
                        bool confirmed = input.ToStatus == StoreLimits.OrderStatusConfirmed;
                        try
                        {
                            _ = await repository.NotifyAsync(
                            [
                                new StoreOrderNotificationDTO
                                {
                                    ParishId = userContext.ParishId,
                                    ToUserId = outcome.MemberUserId.Value,
                                    FromUserId = userContext.UserId,
                                    Title = confirmed ? ParishNotificationContents.StoreOrderConfirmedTitle : ParishNotificationContents.StoreOrderReadyTitle,
                                    Content = string.Format(CultureInfo.InvariantCulture, confirmed ? ParishNotificationContents.StoreOrderConfirmedText : ParishNotificationContents.StoreOrderReadyText, outcome.OrderNumber),
                                    LinkPath = StoreLimits.OrderNotificationLink
                                }
                            ]);
                        }
                        catch (Exception ex)
                        {
                            AppLogger.LogWarning(logger, ex, ParishLogMessages.StoreOrderNotifyFailed, 1);
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, ParishLogMessages.SaveStoreOrderFailed, userContext.ParishId, userContext.UserId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        /// <summary>
        /// Completes an order at pickup.
        /// </summary>
        /// <remarks>
        /// Purpose: The Complete Order form of the order.
        /// Request Flow: StoreOrderController.CompleteOrder() -> StoreOrderService.CompleteOrderAsync() -> IStoreOrderRepository.CompleteAsync().
        /// Validation Details: StoreOrderCompleteDTOValidator ran before the action; the request must carry a user.
        /// Business Logic: The procedure checks the payments, creates the sale with the saved prices, posts the Sale movements and closes the order in one transaction; a refusal about one item keeps the outcome as data so the screen can mark it.
        /// Repository Interaction: Calls IStoreOrderRepository.CompleteAsync().
        /// Response Details: Created with "Order Completed Successfully." and the receipt; UnAuthorized; NotFound; Conflict (key reused, status or order closed); UnprocessableEntity (payment or stock); InternalServerError (logged).
        /// </remarks>
        /// <param name="input">The order, the payments, the note and the key.</param>
        /// <returns>ResultArgs with the outcome.</returns>
        public async Task<ResultArgs> CompleteOrderAsync(StoreOrderCompleteDTO input)
        {
            ArgumentNullException.ThrowIfNull(input);
            var result = new ResultArgs();
            try
            {
                if (userContext.UserId <= 0)
                {
                    result.StatusCode = ErrorCodes.UnAuthorized;
                    result.StatusMessage = ErrorMessages.UnAuthorized;
                }
                else
                {
                    var outcome = await repository.CompleteAsync(input);
                    (result.StatusCode, result.StatusMessage) = outcome.Result == (int)StoreSaveStatus.Done ? (ErrorCodes.Created, ParishMessages.StoreOrderCompleted) : MapRefusal(outcome.Result);
                    result.ResultData = outcome.Result == (int)StoreSaveStatus.Done || outcome.FailedItemId is not null ? outcome : null;
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, ParishLogMessages.SaveStoreOrderFailed, userContext.ParishId, userContext.UserId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        /// <summary>
        /// Cancels an order of the queue.
        /// </summary>
        /// <remarks>
        /// Purpose: The Cancel Order button of the order.
        /// Request Flow: StoreOrderController.CancelOrder() -> StoreOrderService.CancelOrderAsync() -> IStoreOrderRepository.CancelAsync().
        /// Validation Details: StoreOrderCancelDTOValidator ran before the action; the request must carry a user.
        /// Business Logic: The procedure cancels any order before Completed and releases its reservations; the member gets a notification with the reason (a failure to write it is logged and never changes the answer).
        /// Repository Interaction: Calls IStoreOrderRepository.CancelAsync().
        /// Response Details: Success with "Order Cancelled Successfully."; UnAuthorized; NotFound; Conflict (the order is already closed); InternalServerError (logged).
        /// </remarks>
        /// <param name="input">The order and the reason.</param>
        /// <returns>ResultArgs with the outcome.</returns>
        public async Task<ResultArgs> CancelOrderAsync(StoreOrderCancelDTO input)
        {
            ArgumentNullException.ThrowIfNull(input);
            var result = new ResultArgs();
            try
            {
                if (userContext.UserId <= 0)
                {
                    result.StatusCode = ErrorCodes.UnAuthorized;
                    result.StatusMessage = ErrorMessages.UnAuthorized;
                }
                else
                {
                    var outcome = await repository.CancelAsync(input);
                    (result.StatusCode, result.StatusMessage) = outcome.Result == (int)StoreSaveStatus.Done ? (ErrorCodes.Success, ParishMessages.StoreOrderCancelled) : MapRefusal(outcome.Result);
                    result.ResultData = outcome.Result == (int)StoreSaveStatus.Done ? outcome : null;
                    if (outcome.Result == (int)StoreSaveStatus.Done)
                    {
                        _ = await refunds.SendRefundsAsync(new StorePaymentRefundLookupDTO { OrderId = input.OrderId });
                    }

                    if (outcome.Result == (int)StoreSaveStatus.Done && outcome.MemberUserId is not null)
                    {
                        try
                        {
                            _ = await repository.NotifyAsync(
                            [
                                new StoreOrderNotificationDTO
                                {
                                    ParishId = userContext.ParishId,
                                    ToUserId = outcome.MemberUserId.Value,
                                    FromUserId = userContext.UserId,
                                    Title = ParishNotificationContents.StoreOrderCancelledTitle,
                                    Content = string.Format(CultureInfo.InvariantCulture, ParishNotificationContents.StoreOrderCancelledText, outcome.OrderNumber, input.Reason),
                                    LinkPath = StoreLimits.OrderNotificationLink
                                }
                            ]);
                        }
                        catch (Exception ex)
                        {
                            AppLogger.LogWarning(logger, ex, ParishLogMessages.StoreOrderNotifyFailed, 1);
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, ParishLogMessages.SaveStoreOrderFailed, userContext.ParishId, userContext.UserId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        /// <summary>
        /// Extends the hold of an open order.
        /// </summary>
        /// <remarks>
        /// Purpose: The Extend Hold button of the order.
        /// Request Flow: StoreOrderController.ExtendOrder() -> StoreOrderService.ExtendOrderAsync() -> IStoreOrderRepository.ExtendAsync().
        /// Validation Details: StoreOrderExtendDTOValidator ran before the action; the request must carry a user.
        /// Business Logic: The procedure adds the hours to the end of the hold of an open order.
        /// Repository Interaction: Calls IStoreOrderRepository.ExtendAsync().
        /// Response Details: Success with "Hold Extended Successfully." and the new end of the hold; UnAuthorized; NotFound; Conflict (the order is closed); InternalServerError (logged).
        /// </remarks>
        /// <param name="input">The order and the hours.</param>
        /// <returns>ResultArgs with the outcome.</returns>
        public async Task<ResultArgs> ExtendOrderAsync(StoreOrderExtendDTO input)
        {
            ArgumentNullException.ThrowIfNull(input);
            var result = new ResultArgs();
            try
            {
                if (userContext.UserId <= 0)
                {
                    result.StatusCode = ErrorCodes.UnAuthorized;
                    result.StatusMessage = ErrorMessages.UnAuthorized;
                }
                else
                {
                    var outcome = await repository.ExtendAsync(input);
                    (result.StatusCode, result.StatusMessage) = outcome.Result == (int)StoreSaveStatus.Done ? (ErrorCodes.Success, ParishMessages.StoreOrderExtended) : MapRefusal(outcome.Result);
                    result.ResultData = outcome.Result == (int)StoreSaveStatus.Done ? outcome : null;
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, ParishLogMessages.SaveStoreOrderFailed, userContext.ParishId, userContext.UserId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        /// <summary>
        /// Closes the open orders whose hold has ended (the expiry job).
        /// </summary>
        /// <remarks>
        /// Purpose: Release the stock of the orders nobody collected.
        /// Request Flow: StoreReservationExpiryWorker -> StoreOrderService.ExpireOrdersAsync() -> IStoreOrderRepository.ExpireAsync().
        /// Validation Details: None; the job is not a request and carries no user.
        /// Business Logic: Asks the procedure to expire at most the batch of orders of every parish, logs how many were closed and tells each member whose order expired (a failure to write the notifications is logged and never stops the job).
        /// Repository Interaction: Calls IStoreOrderRepository.ExpireAsync().
        /// Response Details: Success with a StoreOrderExpireResult; InternalServerError (logged); the job never throws.
        /// </remarks>
        /// <param name="batch">The most orders to close in this call.</param>
        /// <returns>ResultArgs containing the orders expired.</returns>
        public async Task<ResultArgs> ExpireOrdersAsync(int batch)
        {
            var result = new ResultArgs();
            try
            {
                var expired = await repository.ExpireAsync(batch);
                result.ResultData = expired;
                result.StatusCode = ErrorCodes.Success;
                result.StatusMessage = ErrorMessages.UpdatedSuccessfully;
                if (expired.Expired > 0)
                {
                    AppLogger.LogInformation(logger, null, ParishLogMessages.StoreOrdersExpired, expired.Expired);
                    try
                    {
                        _ = await repository.NotifyAsync(
                        [
                            .. expired.Orders.Where(order => order.MemberUserId is not null).Select(order => new StoreOrderNotificationDTO
                            {
                                ParishId = order.ParishId,
                                ToUserId = order.MemberUserId!.Value,
                                Title = ParishNotificationContents.StoreOrderExpiredTitle,
                                Content = string.Format(CultureInfo.InvariantCulture, ParishNotificationContents.StoreOrderExpiredText, order.OrderNumber),
                                LinkPath = StoreLimits.OrderNotificationLink
                            })
                        ]);
                    }
                    catch (Exception ex)
                    {
                        AppLogger.LogWarning(logger, ex, ParishLogMessages.StoreOrderNotifyFailed, expired.Expired);
                    }
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, ParishLogMessages.StoreOrderExpiryFailed);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        #endregion POST Methods

        #region Helpers

        /// <summary>
        /// Maps a refused outcome of Parish.usp_StoreShop_Manage or usp_StoreOrder_Manage to its status code and catalog message; the codes of the sales and of the older Virtual Store
        /// procedures go to StoreSaleService.MapRefusal.
        /// </summary>
        /// <param name="result">The procedure outcome.</param>
        /// <returns>The status code and message.</returns>
        public static (int StatusCode, string StatusMessage) MapRefusal(int result)
        {
            return result switch
            {
                (int)StoreOrderRefusal.OrderClosed => (ErrorCodes.Conflict, ParishMessages.StoreOrderClosed),
                (int)StoreOrderRefusal.StatusMoveInvalid => (ErrorCodes.Conflict, ParishMessages.StoreOrderStatusMoveInvalid),
                (int)StoreOrderRefusal.TooManyOpenOrders => (ErrorCodes.UnprocessableEntity, ParishMessages.StoreTooManyOpenOrders),
                (int)StoreOrderRefusal.ItemNotOrderable => (ErrorCodes.UnprocessableEntity, ParishMessages.StoreItemNotOrderable),
                (int)StoreOrderRefusal.OrderStockShort => (ErrorCodes.UnprocessableEntity, ParishMessages.StoreOrderStockShort),
                (int)StoreOrderRefusal.CartInvalid => (ErrorCodes.UnprocessableEntity, ParishMessages.StoreCartInvalid),
                (int)StoreOrderRefusal.NoMemberProfile => (ErrorCodes.UnprocessableEntity, ParishMessages.StoreNoMemberProfile),
                (int)StoreOrderRefusal.OrderingDisabled => (ErrorCodes.UnprocessableEntity, ParishMessages.StoreOrderingDisabled),
                (int)StoreOrderRefusal.DeliveryDisabled => (ErrorCodes.UnprocessableEntity, ParishMessages.StoreDeliveryDisabled),
                (int)StoreOrderRefusal.NoZoneForZip => (ErrorCodes.UnprocessableEntity, ParishMessages.StoreDeliveryNoZone),
                (int)StoreOrderRefusal.DeliveryOrderPickupStep => (ErrorCodes.Conflict, ParishMessages.StoreDeliveryOrderPickupStep),
                (int)StoreOrderRefusal.NotADeliveryOrder => (ErrorCodes.Conflict, ParishMessages.StoreNotADeliveryOrder),
                (int)StoreOrderRefusal.ZonePrefixConflict => (ErrorCodes.Conflict, ParishMessages.StoreZonePrefixConflict),
                (int)StoreOrderRefusal.ZoneInUse => (ErrorCodes.Conflict, ParishMessages.StoreZoneInUse),
                (int)StoreOrderRefusal.CashOnDeliveryNotAllowed => (ErrorCodes.UnprocessableEntity, ParishMessages.StoreCashOnDeliveryNotAllowed),
                (int)StoreOrderRefusal.ZoneNameExists => (ErrorCodes.Conflict, ParishMessages.StoreZoneNameExists),
                (int)StorePaymentRefusal.NotEnabled => (ErrorCodes.UnprocessableEntity, StorePaymentMessages.NotEnabled),
                (int)StorePaymentRefusal.NotPaid => (ErrorCodes.Conflict, StorePaymentMessages.NotPaid),
                (int)StorePaymentRefusal.NotAwaitingPayment => (ErrorCodes.Conflict, StorePaymentMessages.NotAwaitingPayment),
                (int)StorePaymentRefusal.AmountMismatch => (ErrorCodes.UnprocessableEntity, StorePaymentMessages.AmountMismatch),
                (int)StorePaymentRefusal.RefundTooHigh => (ErrorCodes.UnprocessableEntity, StorePaymentMessages.RefundTooHigh),
                (int)StorePaymentRefusal.RefundMethodNotAllowed => (ErrorCodes.UnprocessableEntity, StorePaymentMessages.RefundMethodNotAllowed),
                (int)StorePaymentRefusal.ProviderUnavailable => (StatusCodes.Status503ServiceUnavailable, StorePaymentMessages.ProviderUnavailable),
                _ => StoreSaleService.MapRefusal(result)
            };
        }

        #endregion Helpers
    }
}
