namespace CatholicConnect.Parish.Application.Services.StoreReturn
{
    /// <summary>
    /// Business-logic implementation of IStoreReturnService for the Parish microservice.
    /// Service Responsibility:
    /// - Owns the ResultArgs responses of the returns and refunds of the Virtual Store (feature 121): reads the returns, one return and the sale a return starts from, builds the
    ///   Excel export of the returns, saves a return through the sales procedure (the user who saves it is the approver), maps the typed procedure outcomes to catalog messages
    ///   and explicit status codes (StoreOrderService.MapRefusal) and logs failures; the parish and the user are the token's.
    /// </summary>
    public class StoreReturnService(IStoreReturnRepository repository, IStoreSaleRepository saleRepository, IReportRepository reportRepository, IStoreRefundService refunds, UserContextData userContext, ILogger<StoreReturnService> logger): IStoreReturnService
    {
        #region GET Methods

        /// <summary>
        /// Returns one page of the returns.
        /// </summary>
        /// <remarks>
        /// Purpose: The Returns tab.
        /// Request Flow: StoreReturnController.GetReturns() -> StoreReturnService.GetReturnsAsync() -> IStoreReturnRepository.GetReturnsAsync().
        /// Validation Details: StoreReturnQueryDTOValidator ran before the action; the request must carry a user.
        /// Business Logic: Passes the query on as given.
        /// Repository Interaction: Calls IStoreReturnRepository.GetReturnsAsync().
        /// Response Details: Success with "Data Retrieved Successfully." and the page with the totals; UnAuthorized; InternalServerError (logged).
        /// </remarks>
        /// <param name="query">The paging, search, sort values and the filters.</param>
        /// <returns>ResultArgs containing the page.</returns>
        public async Task<ResultArgs> GetReturnsAsync(StoreReturnQueryDTO query)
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
                    result.ResultData = await repository.GetReturnsAsync(query);
                    result.StatusCode = ErrorCodes.Success;
                    result.StatusMessage = ErrorMessages.DataRetrievedSuccessfully;
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, ParishLogMessages.GetStoreReturnFailed, userContext.ParishId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        /// <summary>
        /// Returns one return with its lines.
        /// </summary>
        /// <remarks>
        /// Purpose: Show a return.
        /// Request Flow: StoreReturnController.GetReturn() -> StoreReturnService.GetReturnAsync() -> IStoreReturnRepository.GetReturnAsync().
        /// Validation Details: StoreReturnIdDTOValidator ran before the action; the request must carry a user.
        /// Business Logic: The return of the signed-in parish only; another parish's return is not found.
        /// Repository Interaction: Calls IStoreReturnRepository.GetReturnAsync().
        /// Response Details: Success with the return; UnAuthorized; NotFound; InternalServerError (logged).
        /// </remarks>
        /// <param name="input">The return.</param>
        /// <returns>ResultArgs containing the return.</returns>
        public async Task<ResultArgs> GetReturnAsync(StoreReturnIdDTO input)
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
                    var detail = await repository.GetReturnAsync(input);
                    (result.StatusCode, result.StatusMessage) = detail is null ? (ErrorCodes.NotFound, ErrorMessages.NoRecordFound) : (ErrorCodes.Success, ErrorMessages.DataRetrievedSuccessfully);
                    result.ResultData = detail;
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, ParishLogMessages.GetStoreReturnFailed, userContext.ParishId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        /// <summary>
        /// Returns the sale a return starts from.
        /// </summary>
        /// <remarks>
        /// Purpose: The New Return form: find the sale by receipt number and show what can still be returned.
        /// Request Flow: StoreReturnController.GetSaleForReturn() -> StoreReturnService.GetSaleForReturnAsync() -> IStoreSaleRepository.GetSaleAsync().
        /// Validation Details: StoreSaleLookupDTOValidator ran before the action; the request must carry a user.
        /// Business Logic: The sale of the signed-in parish only.
        /// Repository Interaction: Calls IStoreSaleRepository.GetSaleAsync().
        /// Response Details: Success with the sale; UnAuthorized; NotFound; InternalServerError (logged).
        /// </remarks>
        /// <param name="lookup">The identifier or the receipt number.</param>
        /// <returns>ResultArgs containing the sale.</returns>
        public async Task<ResultArgs> GetSaleForReturnAsync(StoreSaleLookupDTO lookup)
        {
            ArgumentNullException.ThrowIfNull(lookup);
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
                    var sale = await saleRepository.GetSaleAsync(lookup);
                    (result.StatusCode, result.StatusMessage) = sale is null ? (ErrorCodes.NotFound, ErrorMessages.NoRecordFound) : (ErrorCodes.Success, ErrorMessages.DataRetrievedSuccessfully);
                    result.ResultData = sale;
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, ParishLogMessages.GetStoreReturnFailed, userContext.ParishId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        /// <summary>
        /// Returns the returns list as an Excel workbook.
        /// </summary>
        /// <remarks>
        /// Purpose: The Export To Excel button of the Returns tab.
        /// Request Flow: StoreReturnController.ExportReturns() -> StoreReturnService.ExportReturnsAsync() -> IStoreReturnRepository.GetReturnsAsync(), IReportRepository.GetHeaderAsync().
        /// Validation Details: StoreReturnQueryDTOValidator ran before the action; the request must carry a user.
        /// Business Logic: Reads the first ReportLimits.ExportRowsMax rows (the paging of the request is ignored); more matching rows are refused; the sheet holds the letterhead, the title, the filters, the typed rows and the "Printed On ... By ..." line (ExcelListWriter).
        /// Repository Interaction: Calls IStoreReturnRepository.GetReturnsAsync() and IReportRepository.GetHeaderAsync().
        /// Response Details: Success with a FileDownloadResult (.xlsx); UnAuthorized; UnprocessableEntity (too many rows); NotFound (the parish is gone); InternalServerError (logged).
        /// </remarks>
        /// <param name="query">The search, sort values and the filters.</param>
        /// <returns>ResultArgs containing the file.</returns>
        public async Task<ResultArgs> ExportReturnsAsync(StoreReturnQueryDTO query)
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
                    var list = await repository.GetReturnsAsync(query);
                    var header = list.Page.TotalCount > ReportLimits.ExportRowsMax ? null : await reportRepository.GetHeaderAsync();
                    if (list.Page.TotalCount > ReportLimits.ExportRowsMax)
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
                            SheetName = ReportTexts.StoreReturnsTitle,
                            TitleLines = ReportTexts.TitleLines(header, ReportTexts.StoreReturnsTitle,
                            [
                                ReportTexts.RangeLine(ReportTexts.SalesDateRangeHeader, query.DateFrom, query.DateTo),
                                ReportTexts.SearchLine(query.Search)
                            ]),
                            Columns =
                            [
                                new ExcelListColumn { Header = ReportTexts.MovementDateHeader, Kind = ExcelListValueKind.Date },
                                new ExcelListColumn { Header = ReportTexts.ReturnNumberHeader },
                                new ExcelListColumn { Header = ReportTexts.ReceiptHeader },
                                new ExcelListColumn { Header = ReportTexts.ReasonHeader },
                                new ExcelListColumn { Header = ReportTexts.RefundMethodHeader },
                                new ExcelListColumn { Header = ReportTexts.RefundHeader, Kind = ExcelListValueKind.Number }
                            ],
                            Rows =
                            [
                                .. list.Page.Items.Select(row => (IReadOnlyList<object?>)[row.ReturnDate, row.ReturnNumber, row.ReceiptNumber, row.Reason, ReportTexts.PaymentMethodText(row.RefundMethod), row.RefundAmount])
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
                AppLogger.LogError(logger, ex, ParishLogMessages.StoreSalesReportFailed, userContext.ParishId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        #endregion GET Methods

        #region POST Methods

        /// <summary>
        /// Saves a return and its refund.
        /// </summary>
        /// <remarks>
        /// Purpose: Complete the New Return form.
        /// Request Flow: StoreReturnController.SaveReturn() -> StoreReturnService.SaveReturnAsync() -> IStoreReturnRepository.SaveReturnAsync().
        /// Validation Details: StoreReturnDTOValidator ran before the action; the request must carry a user.
        /// Business Logic: The procedure applies the return period, the returnable quantities and the restock in one transaction; maps the outcome to a status code and a catalog message (StoreOrderService.MapRefusal); a refusal about one line keeps the outcome as data so the screen can mark it.
        /// Repository Interaction: Calls IStoreReturnRepository.SaveReturnAsync().
        /// Response Details: Created with "Return Recorded Successfully." and the return; UnAuthorized; NotFound; Conflict (key reused); UnprocessableEntity (period, quantity, method or reason); InternalServerError (logged).
        /// </remarks>
        /// <param name="input">The sale, reason, refund method, lines, notes and key.</param>
        /// <returns>ResultArgs with the outcome.</returns>
        public async Task<ResultArgs> SaveReturnAsync(StoreReturnDTO input)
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
                    var outcome = await repository.SaveReturnAsync(input);
                    (result.StatusCode, result.StatusMessage) = outcome.Result == (int)StoreSaveStatus.Done ? (ErrorCodes.Created, ParishMessages.StoreReturnSaved) : StoreOrderService.MapRefusal(outcome.Result);
                    result.ResultData = outcome.Result == (int)StoreSaveStatus.Done || outcome.FailedLineId is not null ? outcome : null;
                    if (outcome.Result == (int)StoreSaveStatus.Done && outcome.ReturnId is not null)
                    {
                        _ = await refunds.SendRefundsAsync(new StorePaymentRefundLookupDTO { ReturnId = outcome.ReturnId });
                    }
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, ParishLogMessages.SaveStoreReturnFailed, userContext.ParishId, userContext.UserId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        #endregion POST Methods
    }
}
