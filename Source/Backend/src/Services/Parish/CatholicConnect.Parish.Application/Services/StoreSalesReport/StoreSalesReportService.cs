namespace CatholicConnect.Parish.Application.Services.StoreSalesReport
{
    /// <summary>
    /// Business-logic implementation of IStoreSalesReportService for the Parish microservice.
    /// Service Responsibility:
    /// - Owns the ResultArgs responses of the financial reports of the Virtual Store (feature 122): reads the daily sales, the item sales and the payment summary of a period and
    ///   builds their Excel exports (with the letterhead, the filters and a totals row), and logs failures; the parish and the user are the token's.
    /// </summary>
    public class StoreSalesReportService(IStoreSalesReportRepository repository, IReportRepository reportRepository, UserContextData userContext, ILogger<StoreSalesReportService> logger): IStoreSalesReportService
    {
        #region GET Methods

        /// <summary>
        /// Returns the daily sales report.
        /// </summary>
        /// <remarks>
        /// Purpose: The Daily Sales report.
        /// Request Flow: StoreSalesReportController.GetDailySales() -> StoreSalesReportService.GetDailySalesAsync() -> IStoreSalesReportRepository.GetDailyAsync().
        /// Validation Details: StoreDailySalesQueryDTOValidator ran before the action; the request must carry a user.
        /// Business Logic: Passes the query on as given.
        /// Repository Interaction: Calls IStoreSalesReportRepository.GetDailyAsync().
        /// Response Details: Success with the page and the totals; UnAuthorized; InternalServerError (logged).
        /// </remarks>
        /// <param name="query">The paging, sort values and the period.</param>
        /// <returns>ResultArgs containing the report.</returns>
        public async Task<ResultArgs> GetDailySalesAsync(StoreDailySalesQueryDTO query)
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
                    result.ResultData = await repository.GetDailyAsync(query);
                    result.StatusCode = ErrorCodes.Success;
                    result.StatusMessage = ErrorMessages.DataRetrievedSuccessfully;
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

        /// <summary>
        /// Returns the item sales report.
        /// </summary>
        /// <remarks>
        /// Purpose: The Item Sales report.
        /// Request Flow: StoreSalesReportController.GetItemSales() -> StoreSalesReportService.GetItemSalesAsync() -> IStoreSalesReportRepository.GetItemsAsync().
        /// Validation Details: StoreItemSalesQueryDTOValidator ran before the action; the request must carry a user.
        /// Business Logic: Passes the query on as given.
        /// Repository Interaction: Calls IStoreSalesReportRepository.GetItemsAsync().
        /// Response Details: Success with the page and the totals; UnAuthorized; InternalServerError (logged).
        /// </remarks>
        /// <param name="query">The paging, search, sort values, the period and the category.</param>
        /// <returns>ResultArgs containing the report.</returns>
        public async Task<ResultArgs> GetItemSalesAsync(StoreItemSalesQueryDTO query)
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
                    result.ResultData = await repository.GetItemsAsync(query);
                    result.StatusCode = ErrorCodes.Success;
                    result.StatusMessage = ErrorMessages.DataRetrievedSuccessfully;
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

        /// <summary>
        /// Returns the payment summary.
        /// </summary>
        /// <remarks>
        /// Purpose: The Payment Summary report.
        /// Request Flow: StoreSalesReportController.GetPaymentSummary() -> StoreSalesReportService.GetPaymentSummaryAsync() -> IStoreSalesReportRepository.GetPaymentsAsync().
        /// Validation Details: StoreSalesPeriodQueryDTOValidator ran before the action; the request must carry a user.
        /// Business Logic: None.
        /// Repository Interaction: Calls IStoreSalesReportRepository.GetPaymentsAsync().
        /// Response Details: Success with the rows and the totals; UnAuthorized; InternalServerError (logged).
        /// </remarks>
        /// <param name="query">The period.</param>
        /// <returns>ResultArgs containing the summary.</returns>
        public async Task<ResultArgs> GetPaymentSummaryAsync(StoreSalesPeriodQueryDTO query)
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
                    result.ResultData = await repository.GetPaymentsAsync(query);
                    result.StatusCode = ErrorCodes.Success;
                    result.StatusMessage = ErrorMessages.DataRetrievedSuccessfully;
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

        /// <summary>
        /// Returns the daily sales report as an Excel workbook.
        /// </summary>
        /// <remarks>
        /// Purpose: The Export To Excel button of the Daily Sales report.
        /// Request Flow: StoreSalesReportController.ExportDailySales() -> StoreSalesReportService.ExportDailySalesAsync() -> IStoreSalesReportRepository.GetDailyAsync(), IReportRepository.GetHeaderAsync().
        /// Validation Details: StoreDailySalesQueryDTOValidator ran before the action; the request must carry a user.
        /// Business Logic: Reads the first ReportLimits.ExportRowsMax days (the paging of the request is ignored); more are refused; a totals row closes the sheet.
        /// Repository Interaction: Calls IStoreSalesReportRepository.GetDailyAsync() and IReportRepository.GetHeaderAsync().
        /// Response Details: Success with a FileDownloadResult (.xlsx); UnAuthorized; UnprocessableEntity (too many rows); NotFound (the parish is gone); InternalServerError (logged).
        /// </remarks>
        /// <param name="query">The sort values and the period.</param>
        /// <returns>ResultArgs containing the file.</returns>
        public async Task<ResultArgs> ExportDailySalesAsync(StoreDailySalesQueryDTO query)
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
                    var report = await repository.GetDailyAsync(query);
                    var header = report.Page.TotalCount > ReportLimits.ExportRowsMax ? null : await reportRepository.GetHeaderAsync();
                    if (report.Page.TotalCount > ReportLimits.ExportRowsMax)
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
                            SheetName = ReportTexts.StoreDailySalesTitle,
                            TitleLines = ReportTexts.TitleLines(header, ReportTexts.StoreDailySalesTitle, [ReportTexts.RangeLine(ReportTexts.SalesDateRangeHeader, query.DateFrom, query.DateTo)]),
                            Columns =
                            [
                                new ExcelListColumn { Header = ReportTexts.MovementDateHeader, Kind = ExcelListValueKind.Date },
                                new ExcelListColumn { Header = ReportTexts.SalesCountHeader, Kind = ExcelListValueKind.Number },
                                new ExcelListColumn { Header = ReportTexts.SubtotalHeader, Kind = ExcelListValueKind.Number },
                                new ExcelListColumn { Header = ReportTexts.DiscountHeader, Kind = ExcelListValueKind.Number },
                                new ExcelListColumn { Header = ReportTexts.TaxHeader, Kind = ExcelListValueKind.Number },
                                new ExcelListColumn { Header = ReportTexts.TotalHeader, Kind = ExcelListValueKind.Number },
                                new ExcelListColumn { Header = ReportTexts.ReturnsHeader, Kind = ExcelListValueKind.Number },
                                new ExcelListColumn { Header = ReportTexts.NetSalesHeader, Kind = ExcelListValueKind.Number }
                            ],
                            Rows =
                            [
                                .. report.Page.Items.Select(row => (IReadOnlyList<object?>)[row.ReportDate, row.SalesCount, row.Subtotal, row.Discount, row.Tax, row.Total, row.ReturnsAmount, row.NetSales]),
                                [null, report.Totals.SalesCount, report.Totals.Subtotal, report.Totals.Discount, report.Totals.Tax, report.Totals.Total, report.Totals.ReturnsAmount, report.Totals.NetSales]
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

        /// <summary>
        /// Returns the item sales report as an Excel workbook.
        /// </summary>
        /// <remarks>
        /// Purpose: The Export To Excel button of the Item Sales report.
        /// Request Flow: StoreSalesReportController.ExportItemSales() -> StoreSalesReportService.ExportItemSalesAsync() -> IStoreSalesReportRepository.GetItemsAsync(), IReportRepository.GetHeaderAsync().
        /// Validation Details: StoreItemSalesQueryDTOValidator ran before the action; the request must carry a user.
        /// Business Logic: Reads the first ReportLimits.ExportRowsMax items (the paging of the request is ignored); more are refused; a totals row closes the sheet.
        /// Repository Interaction: Calls IStoreSalesReportRepository.GetItemsAsync() and IReportRepository.GetHeaderAsync().
        /// Response Details: Success with a FileDownloadResult (.xlsx); UnAuthorized; UnprocessableEntity (too many rows); NotFound (the parish is gone); InternalServerError (logged).
        /// </remarks>
        /// <param name="query">The search, sort values, the period and the category.</param>
        /// <returns>ResultArgs containing the file.</returns>
        public async Task<ResultArgs> ExportItemSalesAsync(StoreItemSalesQueryDTO query)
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
                    var report = await repository.GetItemsAsync(query);
                    var header = report.Page.TotalCount > ReportLimits.ExportRowsMax ? null : await reportRepository.GetHeaderAsync();
                    if (report.Page.TotalCount > ReportLimits.ExportRowsMax)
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
                            SheetName = ReportTexts.StoreItemSalesTitle,
                            TitleLines = ReportTexts.TitleLines(header, ReportTexts.StoreItemSalesTitle,
                            [
                                ReportTexts.RangeLine(ReportTexts.SalesDateRangeHeader, query.DateFrom, query.DateTo),
                                ReportTexts.SearchLine(query.Search)
                            ]),
                            Columns =
                            [
                                new ExcelListColumn { Header = ReportTexts.ItemNameHeader },
                                new ExcelListColumn { Header = ReportTexts.ItemCodeHeader },
                                new ExcelListColumn { Header = ReportTexts.CategoryHeader },
                                new ExcelListColumn { Header = ReportTexts.QuantitySoldHeader, Kind = ExcelListValueKind.Number },
                                new ExcelListColumn { Header = ReportTexts.QuantityReturnedHeader, Kind = ExcelListValueKind.Number },
                                new ExcelListColumn { Header = ReportTexts.NetQuantityHeader, Kind = ExcelListValueKind.Number },
                                new ExcelListColumn { Header = ReportTexts.GrossAmountHeader, Kind = ExcelListValueKind.Number },
                                new ExcelListColumn { Header = ReportTexts.RefundedAmountHeader, Kind = ExcelListValueKind.Number },
                                new ExcelListColumn { Header = ReportTexts.NetAmountHeader, Kind = ExcelListValueKind.Number }
                            ],
                            Rows =
                            [
                                .. report.Page.Items.Select(row => (IReadOnlyList<object?>)[row.ItemName, row.ItemCode, row.CategoryName, row.QuantitySold, row.QuantityReturned, row.NetQuantity, row.GrossAmount, row.RefundedAmount, row.NetAmount]),
                                [null, null, null, report.Totals.QuantitySold, report.Totals.QuantityReturned, report.Totals.QuantitySold - report.Totals.QuantityReturned, report.Totals.GrossAmount, report.Totals.RefundedAmount, report.Totals.NetAmount]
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

        /// <summary>
        /// Returns the payment summary as an Excel workbook.
        /// </summary>
        /// <remarks>
        /// Purpose: The Export To Excel button of the Payment Summary report.
        /// Request Flow: StoreSalesReportController.ExportPaymentSummary() -> StoreSalesReportService.ExportPaymentSummaryAsync() -> IStoreSalesReportRepository.GetPaymentsAsync(), IReportRepository.GetHeaderAsync().
        /// Validation Details: StoreSalesPeriodQueryDTOValidator ran before the action; the request must carry a user.
        /// Business Logic: One row for each payment method and a totals row.
        /// Repository Interaction: Calls IStoreSalesReportRepository.GetPaymentsAsync() and IReportRepository.GetHeaderAsync().
        /// Response Details: Success with a FileDownloadResult (.xlsx); UnAuthorized; NotFound (the parish is gone); InternalServerError (logged).
        /// </remarks>
        /// <param name="query">The period.</param>
        /// <returns>ResultArgs containing the file.</returns>
        public async Task<ResultArgs> ExportPaymentSummaryAsync(StoreSalesPeriodQueryDTO query)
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
                    var summary = await repository.GetPaymentsAsync(query);
                    var header = await reportRepository.GetHeaderAsync();
                    if (header is null)
                    {
                        result.StatusCode = ErrorCodes.NotFound;
                        result.StatusMessage = ErrorMessages.NoRecordFound;
                    }
                    else
                    {
                        var definition = new ExcelListDefinition
                        {
                            SheetName = ReportTexts.StorePaymentSummaryTitle,
                            TitleLines = ReportTexts.TitleLines(header, ReportTexts.StorePaymentSummaryTitle, [ReportTexts.RangeLine(ReportTexts.SalesDateRangeHeader, query.DateFrom, query.DateTo)]),
                            Columns =
                            [
                                new ExcelListColumn { Header = ReportTexts.PaymentMethodHeader },
                                new ExcelListColumn { Header = ReportTexts.PaymentsCountHeader, Kind = ExcelListValueKind.Number },
                                new ExcelListColumn { Header = ReportTexts.ReceivedHeader, Kind = ExcelListValueKind.Number },
                                new ExcelListColumn { Header = ReportTexts.RefundsHeader, Kind = ExcelListValueKind.Number },
                                new ExcelListColumn { Header = ReportTexts.NetHeader, Kind = ExcelListValueKind.Number }
                            ],
                            Rows =
                            [
                                .. summary.Rows.Select(row => (IReadOnlyList<object?>)[row.MethodName, row.PaymentsCount, row.Received, row.Refunds, row.Net]),
                                [null, summary.Totals.PaymentsCount, summary.Totals.Received, summary.Totals.Refunds, summary.Totals.Net]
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
    }
}
