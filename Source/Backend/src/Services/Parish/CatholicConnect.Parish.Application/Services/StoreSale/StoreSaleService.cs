namespace CatholicConnect.Parish.Application.Services.StoreSale
{
    /// <summary>
    /// Business-logic implementation of IStoreSaleService for the Parish microservice.
    /// Service Responsibility:
    /// - Owns the ResultArgs responses of the physical sales of the Virtual Store (feature 120): reads the sales history, a sale for its receipt, the summary cards, the sale options
    ///   and the item and member searches, builds the Excel export of the history, saves a sale through the sales procedure, maps the typed procedure outcomes to catalog messages
    ///   and explicit status codes (MapRefusal) and logs failures; the parish, the user and the role are the token's.
    /// </summary>
    public class StoreSaleService(IStoreSaleRepository repository, IReportRepository reportRepository, UserContextData userContext, ILogger<StoreSaleService> logger): IStoreSaleService
    {
        #region GET Methods

        /// <summary>
        /// Returns one page of the sales history.
        /// </summary>
        /// <remarks>
        /// Purpose: The Sales History tab.
        /// Request Flow: StoreSaleController.GetSales() -> StoreSaleService.GetSalesAsync() -> IStoreSaleRepository.GetSalesAsync().
        /// Validation Details: StoreSaleQueryDTOValidator ran before the action; the request must carry a user.
        /// Business Logic: Passes the query on as given.
        /// Repository Interaction: Calls IStoreSaleRepository.GetSalesAsync().
        /// Response Details: Success with "Data Retrieved Successfully." and the page; UnAuthorized; InternalServerError (logged).
        /// </remarks>
        /// <param name="query">The paging, search, sort values and the filters.</param>
        /// <returns>ResultArgs containing the page.</returns>
        public async Task<ResultArgs> GetSalesAsync(StoreSaleQueryDTO query)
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
                    result.ResultData = await repository.GetSalesAsync(query);
                    result.StatusCode = ErrorCodes.Success;
                    result.StatusMessage = ErrorMessages.DataRetrievedSuccessfully;
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, ParishLogMessages.GetStoreSaleFailed, userContext.ParishId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        /// <summary>
        /// Returns one sale with its lines, payments and returns.
        /// </summary>
        /// <remarks>
        /// Purpose: The receipt and its reprint.
        /// Request Flow: StoreSaleController.GetSale() -> StoreSaleService.GetSaleAsync() -> IStoreSaleRepository.GetSaleAsync().
        /// Validation Details: StoreSaleLookupDTOValidator ran before the action; the request must carry a user.
        /// Business Logic: The sale of the signed-in parish only; another parish's sale is not found.
        /// Repository Interaction: Calls IStoreSaleRepository.GetSaleAsync().
        /// Response Details: Success with the sale; UnAuthorized; NotFound; InternalServerError (logged).
        /// </remarks>
        /// <param name="lookup">The identifier or the receipt number.</param>
        /// <returns>ResultArgs containing the sale.</returns>
        public async Task<ResultArgs> GetSaleAsync(StoreSaleLookupDTO lookup)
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
                    var sale = await repository.GetSaleAsync(lookup);
                    (result.StatusCode, result.StatusMessage) = sale is null ? (ErrorCodes.NotFound, ErrorMessages.NoRecordFound) : (ErrorCodes.Success, ErrorMessages.DataRetrievedSuccessfully);
                    result.ResultData = sale;
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, ParishLogMessages.GetStoreSaleFailed, userContext.ParishId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        /// <summary>
        /// Returns the summary cards of a period.
        /// </summary>
        /// <remarks>
        /// Purpose: The cards of the Sales tab.
        /// Request Flow: StoreSaleController.GetSalesSummary() -> StoreSaleService.GetSalesSummaryAsync() -> IStoreSaleRepository.GetSummaryAsync().
        /// Validation Details: StoreSalesPeriodQueryDTOValidator ran before the action; the request must carry a user.
        /// Business Logic: None.
        /// Repository Interaction: Calls IStoreSaleRepository.GetSummaryAsync().
        /// Response Details: Success with the figures; UnAuthorized; InternalServerError (logged).
        /// </remarks>
        /// <param name="query">The period.</param>
        /// <returns>ResultArgs containing the figures.</returns>
        public async Task<ResultArgs> GetSalesSummaryAsync(StoreSalesPeriodQueryDTO query)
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
                    result.ResultData = await repository.GetSummaryAsync(query);
                    result.StatusCode = ErrorCodes.Success;
                    result.StatusMessage = ErrorMessages.DataRetrievedSuccessfully;
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, ParishLogMessages.GetStoreSaleFailed, userContext.ParishId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        /// <summary>
        /// Returns the sale options of the caller.
        /// </summary>
        /// <remarks>
        /// Purpose: The tax rate, currency, discount limit and return period of the New Sale form.
        /// Request Flow: StoreSaleController.GetSaleOptions() -> StoreSaleService.GetSaleOptionsAsync() -> IStoreSaleRepository.GetOptionsAsync().
        /// Validation Details: The request must carry a user.
        /// Business Logic: None; the procedure decides from the role of the caller whether any discount is allowed.
        /// Repository Interaction: Calls IStoreSaleRepository.GetOptionsAsync().
        /// Response Details: Success with the options; UnAuthorized; InternalServerError (logged).
        /// </remarks>
        /// <returns>ResultArgs containing the options.</returns>
        public async Task<ResultArgs> GetSaleOptionsAsync()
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
                    result.ResultData = await repository.GetOptionsAsync();
                    result.StatusCode = ErrorCodes.Success;
                    result.StatusMessage = ErrorMessages.DataRetrievedSuccessfully;
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, ParishLogMessages.GetStoreSaleFailed, userContext.ParishId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        /// <summary>
        /// Returns the items offered by the New Sale form.
        /// </summary>
        /// <remarks>
        /// Purpose: The item search of the New Sale form.
        /// Request Flow: StoreSaleController.SearchSaleItems() -> StoreSaleService.SearchSaleItemsAsync() -> IStoreSaleRepository.GetItemsAsync().
        /// Validation Details: StoreSaleItemQueryDTOValidator ran before the action; the request must carry a user.
        /// Business Logic: None.
        /// Repository Interaction: Calls IStoreSaleRepository.GetItemsAsync().
        /// Response Details: Success with the items; UnAuthorized; InternalServerError (logged).
        /// </remarks>
        /// <param name="query">The search and the category.</param>
        /// <returns>ResultArgs containing the items.</returns>
        public async Task<ResultArgs> SearchSaleItemsAsync(StoreSaleItemQueryDTO query)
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
                AppLogger.LogError(logger, ex, ParishLogMessages.GetStoreSaleFailed, userContext.ParishId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        /// <summary>
        /// Returns the members offered by the New Sale form.
        /// </summary>
        /// <remarks>
        /// Purpose: The member search of the New Sale form.
        /// Request Flow: StoreSaleController.SearchSaleMembers() -> StoreSaleService.SearchSaleMembersAsync() -> IStoreSaleRepository.GetMembersAsync().
        /// Validation Details: StoreSaleMemberQueryDTOValidator ran before the action; the request must carry a user.
        /// Business Logic: None.
        /// Repository Interaction: Calls IStoreSaleRepository.GetMembersAsync().
        /// Response Details: Success with the members; UnAuthorized; InternalServerError (logged).
        /// </remarks>
        /// <param name="query">The search.</param>
        /// <returns>ResultArgs containing the members.</returns>
        public async Task<ResultArgs> SearchSaleMembersAsync(StoreSaleMemberQueryDTO query)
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
                    result.ResultData = await repository.GetMembersAsync(query);
                    result.StatusCode = ErrorCodes.Success;
                    result.StatusMessage = ErrorMessages.DataRetrievedSuccessfully;
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, ParishLogMessages.GetStoreSaleFailed, userContext.ParishId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        /// <summary>
        /// Returns the sales history as an Excel workbook.
        /// </summary>
        /// <remarks>
        /// Purpose: The Export To Excel button of the Sales History tab.
        /// Request Flow: StoreSaleController.ExportSales() -> StoreSaleService.ExportSalesAsync() -> IStoreSaleRepository.GetSalesAsync(), IReportRepository.GetHeaderAsync().
        /// Validation Details: StoreSaleQueryDTOValidator ran before the action; the request must carry a user.
        /// Business Logic: Reads the first ReportLimits.ExportRowsMax rows (the paging of the request is ignored); more matching rows are refused; the sheet holds the letterhead, the title, the filters, the typed rows and the "Printed On ... By ..." line (ExcelListWriter).
        /// Repository Interaction: Calls IStoreSaleRepository.GetSalesAsync() and IReportRepository.GetHeaderAsync().
        /// Response Details: Success with a FileDownloadResult (.xlsx); UnAuthorized; UnprocessableEntity (too many rows); NotFound (the parish is gone); InternalServerError (logged).
        /// </remarks>
        /// <param name="query">The search, sort values and the filters.</param>
        /// <returns>ResultArgs containing the file.</returns>
        public async Task<ResultArgs> ExportSalesAsync(StoreSaleQueryDTO query)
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
                    var page = await repository.GetSalesAsync(query);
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
                            SheetName = ReportTexts.StoreSalesTitle,
                            TitleLines = ReportTexts.TitleLines(header, ReportTexts.StoreSalesTitle,
                            [
                                ReportTexts.ChoiceLine(ReportTexts.PaymentMethodHeader, query.PaymentMethod is null ? null : ReportTexts.PaymentMethodText(query.PaymentMethod.Value)),
                                ReportTexts.ChoiceLine(ReportTexts.SaleStatusFilterHeader, query.SaleStatus is null ? null : ReportTexts.SaleStatusText(query.SaleStatus.Value)),
                                ReportTexts.RangeLine(ReportTexts.SalesDateRangeHeader, query.DateFrom, query.DateTo),
                                ReportTexts.SearchLine(query.Search)
                            ]),
                            Columns =
                            [
                                new ExcelListColumn { Header = ReportTexts.MovementDateHeader, Kind = ExcelListValueKind.Date },
                                new ExcelListColumn { Header = ReportTexts.ReceiptHeader },
                                new ExcelListColumn { Header = ReportTexts.CustomerHeader },
                                new ExcelListColumn { Header = ReportTexts.PaymentMethodHeader },
                                new ExcelListColumn { Header = ReportTexts.SubtotalHeader, Kind = ExcelListValueKind.Number },
                                new ExcelListColumn { Header = ReportTexts.DiscountHeader, Kind = ExcelListValueKind.Number },
                                new ExcelListColumn { Header = ReportTexts.TaxHeader, Kind = ExcelListValueKind.Number },
                                new ExcelListColumn { Header = ReportTexts.TotalHeader, Kind = ExcelListValueKind.Number },
                                new ExcelListColumn { Header = ReportTexts.StatusHeader }
                            ],
                            Rows =
                            [
                                .. page.Items.Select(row => (IReadOnlyList<object?>)[row.SaleDate, row.ReceiptNumber, row.CustomerName, row.PaymentMethods, row.Subtotal, row.DiscountAmount,
                                    row.TaxAmount, row.Total, ReportTexts.SaleStatusText(row.Status)])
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
        /// Saves a sale.
        /// </summary>
        /// <remarks>
        /// Purpose: Complete the New Sale form.
        /// Request Flow: StoreSaleController.SaveSale() -> StoreSaleService.SaveSaleAsync() -> IStoreSaleRepository.SaveSaleAsync().
        /// Validation Details: StoreSaleDTOValidator ran before the action (one to 100 different items, quantities, the discount, one payment for each method, the key); the request must carry a user.
        /// Business Logic: The procedure applies the stock, the discount limit of the role, tax and payment rules in one transaction; maps the outcome to a status code and a catalog message (MapRefusal); a refusal about one item or line keeps the outcome as data so the screen can mark it.
        /// Repository Interaction: Calls IStoreSaleRepository.SaveSaleAsync().
        /// Response Details: Created with "Sale Completed Successfully." and the sale; UnAuthorized; NotFound; Conflict (key reused); UnprocessableEntity (discount, payment, stock or item); InternalServerError (logged).
        /// </remarks>
        /// <param name="input">The customer, discount, lines, payments, notes and key.</param>
        /// <returns>ResultArgs with the outcome.</returns>
        public async Task<ResultArgs> SaveSaleAsync(StoreSaleDTO input)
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
                    var outcome = await repository.SaveSaleAsync(input);
                    (result.StatusCode, result.StatusMessage) = outcome.Result == (int)StoreSaveStatus.Done ? (ErrorCodes.Created, ParishMessages.StoreSaleSaved) : MapRefusal(outcome.Result);
                    result.ResultData = outcome.Result == (int)StoreSaveStatus.Done || outcome.FailedItemId is not null ? outcome : null;
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, ParishLogMessages.SaveStoreSaleFailed, userContext.ParishId, userContext.UserId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        #endregion POST Methods

        #region Helpers

        /// <summary>
        /// Maps a refused outcome of Parish.usp_StoreSale_Manage (the sales and the returns) to its status code and catalog message; the older codes of the Virtual Store go to
        /// StoreItemService.MapRefusal.
        /// </summary>
        /// <param name="result">The procedure outcome.</param>
        /// <returns>The status code and message.</returns>
        public static (int StatusCode, string StatusMessage) MapRefusal(int result)
        {
            return result switch
            {
                (int)StoreSaleStatus.KeyConflict => (ErrorCodes.Conflict, ParishMessages.StoreKeyConflict),
                (int)StoreSaleStatus.DiscountNotAllowed => (ErrorCodes.UnprocessableEntity, ParishMessages.StoreDiscountNotAllowed),
                (int)StoreSaleStatus.PaymentInsufficient => (ErrorCodes.UnprocessableEntity, ParishMessages.StorePaymentInsufficient),
                (int)StoreSaleStatus.SaleStockShort => (ErrorCodes.UnprocessableEntity, ParishMessages.StoreSaleStockShort),
                (int)StoreSaleStatus.ItemNotSellable => (ErrorCodes.UnprocessableEntity, ParishMessages.StoreItemNotSellable),
                (int)StoreSaleStatus.ReturnPeriodPassed => (ErrorCodes.UnprocessableEntity, ParishMessages.StoreReturnPeriodPassed),
                (int)StoreSaleStatus.ReturnQuantityTooHigh => (ErrorCodes.UnprocessableEntity, ParishMessages.StoreReturnQuantityTooHigh),
                (int)StoreSaleStatus.MethodInvalid => (ErrorCodes.UnprocessableEntity, ParishMessages.StoreMethodInvalid),
                (int)StoreSaleStatus.LinesInvalid => (ErrorCodes.UnprocessableEntity, ParishMessages.StoreSaleLinesInvalid),
                (int)StoreSaleStatus.ReferenceInvalid => (ErrorCodes.UnprocessableEntity, ParishMessages.StoreReferenceLooksLikeCard),
                _ => StoreItemService.MapRefusal((StoreSaveStatus)result)
            };
        }

        #endregion Helpers
    }
}
