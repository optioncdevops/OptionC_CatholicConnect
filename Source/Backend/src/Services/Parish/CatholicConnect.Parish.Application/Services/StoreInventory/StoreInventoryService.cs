namespace CatholicConnect.Parish.Application.Services.StoreInventory
{
    /// <summary>
    /// Business-logic implementation of IStoreInventoryService for the Parish microservice.
    /// Service Responsibility:
    /// - Owns the ResultArgs responses of the stock ledger of the Virtual Store (feature 119): reads the stock balance, history, movement report, low stock list and item
    ///   options, builds the print and the export of the three lists, posts Stock In, Stock Out, Adjustment, bulk adjustment and Reversal through the stock procedure,
    ///   maps the typed procedure outcomes to catalog messages and explicit status codes (StoreItemService.MapRefusal) and logs failures; the parish and the user are the token's.
    /// </summary>
    public class StoreInventoryService(IStoreInventoryRepository repository, IReportRepository reportRepository, IFileHandlerService fileHandler, UserContextData userContext, ILogger<StoreInventoryService> logger): IStoreInventoryService
    {
        #region GET Methods

        /// <summary>
        /// Returns one page of the stock balance.
        /// </summary>
        /// <remarks>
        /// Purpose: The Stock Balance tab.
        /// Request Flow: StoreInventoryController.GetStockBalance() -> StoreInventoryService.GetStockBalanceAsync() -> IStoreInventoryRepository.GetBalanceAsync().
        /// Validation Details: StoreStockBalanceQueryDTOValidator ran before the action; the request must carry a user.
        /// Business Logic: Passes the query on as given.
        /// Repository Interaction: Calls IStoreInventoryRepository.GetBalanceAsync().
        /// Response Details: Success with "Data Retrieved Successfully." and the page; UnAuthorized; InternalServerError (logged).
        /// </remarks>
        /// <param name="query">The paging, search, sort values and the filters.</param>
        /// <returns>ResultArgs containing the page.</returns>
        public async Task<ResultArgs> GetStockBalanceAsync(StoreStockBalanceQueryDTO query)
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
                    result.ResultData = await repository.GetBalanceAsync(query);
                    result.StatusCode = ErrorCodes.Success;
                    result.StatusMessage = ErrorMessages.DataRetrievedSuccessfully;
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, ParishLogMessages.GetStoreInventoryFailed, userContext.ParishId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        /// <summary>
        /// Returns the three cards of the stock balance.
        /// </summary>
        /// <remarks>
        /// Purpose: The Total Items, Low Stock and Out Of Stock cards.
        /// Request Flow: StoreInventoryController.GetStockSummary() -> StoreInventoryService.GetStockSummaryAsync() -> IStoreInventoryRepository.GetSummaryAsync().
        /// Validation Details: The request must carry a user.
        /// Business Logic: None.
        /// Repository Interaction: Calls IStoreInventoryRepository.GetSummaryAsync().
        /// Response Details: Success with the counts; UnAuthorized; InternalServerError (logged).
        /// </remarks>
        /// <returns>ResultArgs containing the summary.</returns>
        public async Task<ResultArgs> GetStockSummaryAsync()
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
                AppLogger.LogError(logger, ex, ParishLogMessages.GetStoreInventoryFailed, userContext.ParishId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        /// <summary>
        /// Returns one page of the stock history.
        /// </summary>
        /// <remarks>
        /// Purpose: The Stock History tab.
        /// Request Flow: StoreInventoryController.GetStockMovements() -> StoreInventoryService.GetStockMovementsAsync() -> IStoreInventoryRepository.GetMovementsAsync().
        /// Validation Details: StoreStockMovementQueryDTOValidator ran before the action; the request must carry a user.
        /// Business Logic: Passes the query on as given.
        /// Repository Interaction: Calls IStoreInventoryRepository.GetMovementsAsync().
        /// Response Details: Success with the page; UnAuthorized; InternalServerError (logged).
        /// </remarks>
        /// <param name="query">The paging, search, sort values and the filters.</param>
        /// <returns>ResultArgs containing the page.</returns>
        public async Task<ResultArgs> GetStockMovementsAsync(StoreStockMovementQueryDTO query)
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
                    result.ResultData = await repository.GetMovementsAsync(query);
                    result.StatusCode = ErrorCodes.Success;
                    result.StatusMessage = ErrorMessages.DataRetrievedSuccessfully;
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, ParishLogMessages.GetStoreInventoryFailed, userContext.ParishId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        /// <summary>
        /// Returns the movement report of a period.
        /// </summary>
        /// <remarks>
        /// Purpose: The Movement Report tab.
        /// Request Flow: StoreInventoryController.GetMovementReport() -> StoreInventoryService.GetMovementReportAsync() -> IStoreInventoryRepository.GetMovementReportAsync().
        /// Validation Details: StoreMovementReportQueryDTOValidator ran before the action; the request must carry a user.
        /// Business Logic: Passes the query on as given.
        /// Repository Interaction: Calls IStoreInventoryRepository.GetMovementReportAsync().
        /// Response Details: Success with the page and the totals; UnAuthorized; InternalServerError (logged).
        /// </remarks>
        /// <param name="query">The paging, search, sort values, the filters and the period.</param>
        /// <returns>ResultArgs containing the report.</returns>
        public async Task<ResultArgs> GetMovementReportAsync(StoreMovementReportQueryDTO query)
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
                    result.ResultData = await repository.GetMovementReportAsync(query);
                    result.StatusCode = ErrorCodes.Success;
                    result.StatusMessage = ErrorMessages.DataRetrievedSuccessfully;
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, ParishLogMessages.GetStoreInventoryFailed, userContext.ParishId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        /// <summary>
        /// Returns one page of the low stock list.
        /// </summary>
        /// <remarks>
        /// Purpose: The Low Stock tab.
        /// Request Flow: StoreInventoryController.GetLowStock() -> StoreInventoryService.GetLowStockAsync() -> IStoreInventoryRepository.GetLowStockAsync().
        /// Validation Details: StoreLowStockQueryDTOValidator ran before the action; the request must carry a user.
        /// Business Logic: Passes the query on as given.
        /// Repository Interaction: Calls IStoreInventoryRepository.GetLowStockAsync().
        /// Response Details: Success with the page; UnAuthorized; InternalServerError (logged).
        /// </remarks>
        /// <param name="query">The paging, search, sort values and the category filter.</param>
        /// <returns>ResultArgs containing the page.</returns>
        public async Task<ResultArgs> GetLowStockAsync(StoreLowStockQueryDTO query)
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
                    result.ResultData = await repository.GetLowStockAsync(query);
                    result.StatusCode = ErrorCodes.Success;
                    result.StatusMessage = ErrorMessages.DataRetrievedSuccessfully;
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, ParishLogMessages.GetStoreInventoryFailed, userContext.ParishId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        /// <summary>
        /// Returns the item options of the stock forms.
        /// </summary>
        /// <remarks>
        /// Purpose: The Item select of the Stock In, Stock Out and Adjustment forms.
        /// Request Flow: StoreInventoryController.GetStockItemOptions() -> StoreInventoryService.GetStockItemOptionsAsync() -> IStoreInventoryRepository.GetItemOptionsAsync().
        /// Validation Details: StoreStockItemOptionsQueryDTOValidator ran before the action; the request must carry a user.
        /// Business Logic: None.
        /// Repository Interaction: Calls IStoreInventoryRepository.GetItemOptionsAsync().
        /// Response Details: Success with the options; UnAuthorized; InternalServerError (logged).
        /// </remarks>
        /// <param name="query">The search, the category and the item of the open form.</param>
        /// <returns>ResultArgs containing the options.</returns>
        public async Task<ResultArgs> GetStockItemOptionsAsync(StoreStockItemOptionsQueryDTO query)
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
                    result.ResultData = await repository.GetItemOptionsAsync(query);
                    result.StatusCode = ErrorCodes.Success;
                    result.StatusMessage = ErrorMessages.DataRetrievedSuccessfully;
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, ParishLogMessages.GetStoreInventoryFailed, userContext.ParishId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        /// <summary>
        /// Returns the stock balance ready to print.
        /// </summary>
        /// <remarks>
        /// Purpose: The Print button of the Stock Balance tab.
        /// Request Flow: StoreInventoryController.PrintStockBalance() -> StoreInventoryService.PrintStockBalanceAsync() -> IStoreInventoryRepository.GetBalanceAsync(), IReportRepository.GetHeaderAsync().
        /// Validation Details: StoreStockBalanceQueryDTOValidator ran before the action; the request must carry a user.
        /// Business Logic: Reads the first ReportLimits.PrintRowsMax rows (the paging of the request is ignored); more matching rows are refused; the letterhead and the logo are added.
        /// Repository Interaction: Calls IStoreInventoryRepository.GetBalanceAsync() and IReportRepository.GetHeaderAsync().
        /// Response Details: Success with a ReportPrintResult; UnAuthorized; UnprocessableEntity (too many rows); NotFound (the parish is gone); InternalServerError (logged).
        /// </remarks>
        /// <param name="query">The search, sort values and the filters.</param>
        /// <returns>ResultArgs containing the print data.</returns>
        public async Task<ResultArgs> PrintStockBalanceAsync(StoreStockBalanceQueryDTO query)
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
                    query.PageSize = ReportLimits.PrintRowsMax;
                    var page = await repository.GetBalanceAsync(query);
                    var header = page.TotalCount > ReportLimits.PrintRowsMax ? null : await reportRepository.GetHeaderAsync();
                    if (page.TotalCount > ReportLimits.PrintRowsMax)
                    {
                        result.StatusCode = ErrorCodes.UnprocessableEntity;
                        result.StatusMessage = ParishMessages.ReportTooManyRowsToPrint;
                    }
                    else if (header is null)
                    {
                        result.StatusCode = ErrorCodes.NotFound;
                        result.StatusMessage = ErrorMessages.NoRecordFound;
                    }
                    else
                    {
                        if (!await fileHandler.AttachLogoAsync(header))
                        {
                            AppLogger.LogWarning(logger, null, ParishLogMessages.LogoFileMissing, userContext.ParishId);
                        }

                        result.ResultData = new ReportPrintResult<StoreStockBalanceResult>
                        {
                            Header = header,
                            Title = ReportTexts.StoreStockBalanceTitle,
                            FilterLines =
                            [
                                ReportTexts.ChoiceLine(ReportTexts.AvailabilityHeader, query.AvailabilityId is null ? null : ReportTexts.AvailabilityText(query.AvailabilityId.Value)),
                                .. new[] { ReportTexts.SearchLine(query.Search) }.OfType<string>()
                            ],
                            Rows = page.Items,
                            TotalCount = page.TotalCount,
                            PrintedOn = DateTime.UtcNow
                        };
                        result.StatusCode = ErrorCodes.Success;
                        result.StatusMessage = ErrorMessages.DataRetrievedSuccessfully;
                    }
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, ParishLogMessages.StoreInventoryReportFailed, userContext.ParishId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        /// <summary>
        /// Returns the stock balance as an Excel workbook.
        /// </summary>
        /// <remarks>
        /// Purpose: The Export To Excel button of the Stock Balance tab.
        /// Request Flow: StoreInventoryController.ExportStockBalance() -> StoreInventoryService.ExportStockBalanceAsync() -> IStoreInventoryRepository.GetBalanceAsync(), IReportRepository.GetHeaderAsync().
        /// Validation Details: StoreStockBalanceQueryDTOValidator ran before the action; the request must carry a user.
        /// Business Logic: Reads the first ReportLimits.ExportRowsMax rows (the paging of the request is ignored); more matching rows are refused; the sheet holds the letterhead, the title, the filters, the typed rows and the "Printed On ... By ..." line (ExcelListWriter).
        /// Repository Interaction: Calls IStoreInventoryRepository.GetBalanceAsync() and IReportRepository.GetHeaderAsync().
        /// Response Details: Success with a FileDownloadResult (.xlsx); UnAuthorized; UnprocessableEntity (too many rows); NotFound (the parish is gone); InternalServerError (logged).
        /// </remarks>
        /// <param name="query">The search, sort values and the filters.</param>
        /// <returns>ResultArgs containing the file.</returns>
        public async Task<ResultArgs> ExportStockBalanceAsync(StoreStockBalanceQueryDTO query)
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
                    var page = await repository.GetBalanceAsync(query);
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
                            SheetName = ReportTexts.StoreStockBalanceTitle,
                            TitleLines = ReportTexts.TitleLines(header, ReportTexts.StoreStockBalanceTitle,
                            [
                                ReportTexts.ChoiceLine(ReportTexts.AvailabilityHeader, query.AvailabilityId is null ? null : ReportTexts.AvailabilityText(query.AvailabilityId.Value)),
                                ReportTexts.SearchLine(query.Search)
                            ]),
                            Columns =
                            [
                                new ExcelListColumn { Header = ReportTexts.ItemNameHeader },
                                new ExcelListColumn { Header = ReportTexts.ItemCodeHeader },
                                new ExcelListColumn { Header = ReportTexts.CategoryHeader },
                                new ExcelListColumn { Header = ReportTexts.PhysicalStockHeader, Kind = ExcelListValueKind.Number },
                                new ExcelListColumn { Header = ReportTexts.ReservedHeader, Kind = ExcelListValueKind.Number },
                                new ExcelListColumn { Header = ReportTexts.AvailableHeader, Kind = ExcelListValueKind.Number },
                                new ExcelListColumn { Header = ReportTexts.UnitHeader },
                                new ExcelListColumn { Header = ReportTexts.LowStockLevelHeader, Kind = ExcelListValueKind.Number },
                                new ExcelListColumn { Header = ReportTexts.AvailabilityHeader },
                                new ExcelListColumn { Header = ReportTexts.LastUpdatedHeader, Kind = ExcelListValueKind.Date }
                            ],
                            Rows =
                            [
                                .. page.Items.Select(row => (IReadOnlyList<object?>)[row.Name, row.Code, row.CategoryName, row.Quantity, row.Reserved, row.Available, row.UnitName, row.LowStockLevel,
                                    ReportTexts.AvailabilityText(row.AvailabilityId), row.LastUpdated])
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
                AppLogger.LogError(logger, ex, ParishLogMessages.StoreInventoryReportFailed, userContext.ParishId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        /// <summary>
        /// Returns the stock history ready to print.
        /// </summary>
        /// <remarks>
        /// Purpose: The Print button of the Stock History tab.
        /// Request Flow: StoreInventoryController.PrintStockMovements() -> StoreInventoryService.PrintStockMovementsAsync() -> IStoreInventoryRepository.GetMovementsAsync(), IReportRepository.GetHeaderAsync().
        /// Validation Details: StoreStockMovementQueryDTOValidator ran before the action; the request must carry a user.
        /// Business Logic: Reads the first ReportLimits.PrintRowsMax rows (the paging of the request is ignored); more matching rows are refused; the letterhead and the logo are added.
        /// Repository Interaction: Calls IStoreInventoryRepository.GetMovementsAsync() and IReportRepository.GetHeaderAsync().
        /// Response Details: Success with a ReportPrintResult; UnAuthorized; UnprocessableEntity (too many rows); NotFound (the parish is gone); InternalServerError (logged).
        /// </remarks>
        /// <param name="query">The search, sort values and the filters.</param>
        /// <returns>ResultArgs containing the print data.</returns>
        public async Task<ResultArgs> PrintStockMovementsAsync(StoreStockMovementQueryDTO query)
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
                    query.PageSize = ReportLimits.PrintRowsMax;
                    var page = await repository.GetMovementsAsync(query);
                    var header = page.TotalCount > ReportLimits.PrintRowsMax ? null : await reportRepository.GetHeaderAsync();
                    if (page.TotalCount > ReportLimits.PrintRowsMax)
                    {
                        result.StatusCode = ErrorCodes.UnprocessableEntity;
                        result.StatusMessage = ParishMessages.ReportTooManyRowsToPrint;
                    }
                    else if (header is null)
                    {
                        result.StatusCode = ErrorCodes.NotFound;
                        result.StatusMessage = ErrorMessages.NoRecordFound;
                    }
                    else
                    {
                        if (!await fileHandler.AttachLogoAsync(header))
                        {
                            AppLogger.LogWarning(logger, null, ParishLogMessages.LogoFileMissing, userContext.ParishId);
                        }

                        result.ResultData = new ReportPrintResult<StoreStockMovementResult>
                        {
                            Header = header,
                            Title = ReportTexts.StoreStockMovementsTitle,
                            FilterLines =
                            [
                                ReportTexts.ChoiceLine(ReportTexts.MovementTypeFilterHeader, query.MovementType is null ? null : ReportTexts.MovementTypeText(query.MovementType.Value)),
                                .. new[] { ReportTexts.RangeLine(ReportTexts.MovementDateRangeHeader, query.DateFrom, query.DateTo), ReportTexts.SearchLine(query.Search) }.OfType<string>()
                            ],
                            Rows = page.Items,
                            TotalCount = page.TotalCount,
                            PrintedOn = DateTime.UtcNow
                        };
                        result.StatusCode = ErrorCodes.Success;
                        result.StatusMessage = ErrorMessages.DataRetrievedSuccessfully;
                    }
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, ParishLogMessages.StoreInventoryReportFailed, userContext.ParishId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        /// <summary>
        /// Returns the stock history as an Excel workbook.
        /// </summary>
        /// <remarks>
        /// Purpose: The Export To Excel button of the Stock History tab.
        /// Request Flow: StoreInventoryController.ExportStockMovements() -> StoreInventoryService.ExportStockMovementsAsync() -> IStoreInventoryRepository.GetMovementsAsync(), IReportRepository.GetHeaderAsync().
        /// Validation Details: StoreStockMovementQueryDTOValidator ran before the action; the request must carry a user.
        /// Business Logic: Reads the first ReportLimits.ExportRowsMax rows (the paging of the request is ignored); more matching rows are refused; the sheet holds the letterhead, the title, the filters, the typed rows and the "Printed On ... By ..." line (ExcelListWriter).
        /// Repository Interaction: Calls IStoreInventoryRepository.GetMovementsAsync() and IReportRepository.GetHeaderAsync().
        /// Response Details: Success with a FileDownloadResult (.xlsx); UnAuthorized; UnprocessableEntity (too many rows); NotFound (the parish is gone); InternalServerError (logged).
        /// </remarks>
        /// <param name="query">The search, sort values and the filters.</param>
        /// <returns>ResultArgs containing the file.</returns>
        public async Task<ResultArgs> ExportStockMovementsAsync(StoreStockMovementQueryDTO query)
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
                    var page = await repository.GetMovementsAsync(query);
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
                            SheetName = ReportTexts.StoreStockMovementsTitle,
                            TitleLines = ReportTexts.TitleLines(header, ReportTexts.StoreStockMovementsTitle,
                            [
                                ReportTexts.ChoiceLine(ReportTexts.MovementTypeFilterHeader, query.MovementType is null ? null : ReportTexts.MovementTypeText(query.MovementType.Value)),
                                ReportTexts.RangeLine(ReportTexts.MovementDateRangeHeader, query.DateFrom, query.DateTo),
                                ReportTexts.SearchLine(query.Search)
                            ]),
                            Columns =
                            [
                                new ExcelListColumn { Header = ReportTexts.MovementDateHeader, Kind = ExcelListValueKind.Date },
                                new ExcelListColumn { Header = ReportTexts.ItemNameHeader },
                                new ExcelListColumn { Header = ReportTexts.ItemCodeHeader },
                                new ExcelListColumn { Header = ReportTexts.CategoryHeader },
                                new ExcelListColumn { Header = ReportTexts.MovementTypeHeader },
                                new ExcelListColumn { Header = ReportTexts.QuantityChangeHeader, Kind = ExcelListValueKind.Number },
                                new ExcelListColumn { Header = ReportTexts.QuantityBeforeHeader, Kind = ExcelListValueKind.Number },
                                new ExcelListColumn { Header = ReportTexts.QuantityAfterHeader, Kind = ExcelListValueKind.Number },
                                new ExcelListColumn { Header = ReportTexts.ReferenceHeader },
                                new ExcelListColumn { Header = ReportTexts.ReasonHeader },
                                new ExcelListColumn { Header = ReportTexts.RecordedByHeader }
                            ],
                            Rows =
                            [
                                .. page.Items.Select(row => (IReadOnlyList<object?>)[row.MovementDate, row.ItemName, row.ItemCode, row.CategoryName, ReportTexts.MovementTypeText(row.MovementType),
                                    row.QuantityChange, row.QuantityBefore, row.QuantityAfter, row.Reference, row.Reason, row.RecordedBy])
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
                AppLogger.LogError(logger, ex, ParishLogMessages.StoreInventoryReportFailed, userContext.ParishId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        /// <summary>
        /// Returns the low stock list ready to print.
        /// </summary>
        /// <remarks>
        /// Purpose: The Print button of the Low Stock tab.
        /// Request Flow: StoreInventoryController.PrintLowStock() -> StoreInventoryService.PrintLowStockAsync() -> IStoreInventoryRepository.GetLowStockAsync(), IReportRepository.GetHeaderAsync().
        /// Validation Details: StoreLowStockQueryDTOValidator ran before the action; the request must carry a user.
        /// Business Logic: Reads the first ReportLimits.PrintRowsMax rows (the paging of the request is ignored); more matching rows are refused; the letterhead and the logo are added.
        /// Repository Interaction: Calls IStoreInventoryRepository.GetLowStockAsync() and IReportRepository.GetHeaderAsync().
        /// Response Details: Success with a ReportPrintResult; UnAuthorized; UnprocessableEntity (too many rows); NotFound (the parish is gone); InternalServerError (logged).
        /// </remarks>
        /// <param name="query">The search, sort values and the category filter.</param>
        /// <returns>ResultArgs containing the print data.</returns>
        public async Task<ResultArgs> PrintLowStockAsync(StoreLowStockQueryDTO query)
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
                    query.PageSize = ReportLimits.PrintRowsMax;
                    var page = await repository.GetLowStockAsync(query);
                    var header = page.TotalCount > ReportLimits.PrintRowsMax ? null : await reportRepository.GetHeaderAsync();
                    if (page.TotalCount > ReportLimits.PrintRowsMax)
                    {
                        result.StatusCode = ErrorCodes.UnprocessableEntity;
                        result.StatusMessage = ParishMessages.ReportTooManyRowsToPrint;
                    }
                    else if (header is null)
                    {
                        result.StatusCode = ErrorCodes.NotFound;
                        result.StatusMessage = ErrorMessages.NoRecordFound;
                    }
                    else
                    {
                        if (!await fileHandler.AttachLogoAsync(header))
                        {
                            AppLogger.LogWarning(logger, null, ParishLogMessages.LogoFileMissing, userContext.ParishId);
                        }

                        result.ResultData = new ReportPrintResult<StoreStockBalanceResult>
                        {
                            Header = header,
                            Title = ReportTexts.StoreLowStockTitle,
                            FilterLines = [.. new[] { ReportTexts.SearchLine(query.Search) }.OfType<string>()],
                            Rows = page.Items,
                            TotalCount = page.TotalCount,
                            PrintedOn = DateTime.UtcNow
                        };
                        result.StatusCode = ErrorCodes.Success;
                        result.StatusMessage = ErrorMessages.DataRetrievedSuccessfully;
                    }
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, ParishLogMessages.StoreInventoryReportFailed, userContext.ParishId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        /// <summary>
        /// Returns the low stock list as an Excel workbook.
        /// </summary>
        /// <remarks>
        /// Purpose: The Export To Excel button of the Low Stock tab.
        /// Request Flow: StoreInventoryController.ExportLowStock() -> StoreInventoryService.ExportLowStockAsync() -> IStoreInventoryRepository.GetLowStockAsync(), IReportRepository.GetHeaderAsync().
        /// Validation Details: StoreLowStockQueryDTOValidator ran before the action; the request must carry a user.
        /// Business Logic: Reads the first ReportLimits.ExportRowsMax rows (the paging of the request is ignored); more matching rows are refused; the sheet holds the letterhead, the title, the filters, the typed rows and the "Printed On ... By ..." line (ExcelListWriter).
        /// Repository Interaction: Calls IStoreInventoryRepository.GetLowStockAsync() and IReportRepository.GetHeaderAsync().
        /// Response Details: Success with a FileDownloadResult (.xlsx); UnAuthorized; UnprocessableEntity (too many rows); NotFound (the parish is gone); InternalServerError (logged).
        /// </remarks>
        /// <param name="query">The search, sort values and the category filter.</param>
        /// <returns>ResultArgs containing the file.</returns>
        public async Task<ResultArgs> ExportLowStockAsync(StoreLowStockQueryDTO query)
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
                    var page = await repository.GetLowStockAsync(query);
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
                            SheetName = ReportTexts.StoreLowStockTitle,
                            TitleLines = ReportTexts.TitleLines(header, ReportTexts.StoreLowStockTitle, [ReportTexts.SearchLine(query.Search)]),
                            Columns =
                            [
                                new ExcelListColumn { Header = ReportTexts.ItemNameHeader },
                                new ExcelListColumn { Header = ReportTexts.ItemCodeHeader },
                                new ExcelListColumn { Header = ReportTexts.CategoryHeader },
                                new ExcelListColumn { Header = ReportTexts.PhysicalStockHeader, Kind = ExcelListValueKind.Number },
                                new ExcelListColumn { Header = ReportTexts.ReservedHeader, Kind = ExcelListValueKind.Number },
                                new ExcelListColumn { Header = ReportTexts.AvailableHeader, Kind = ExcelListValueKind.Number },
                                new ExcelListColumn { Header = ReportTexts.UnitHeader },
                                new ExcelListColumn { Header = ReportTexts.LowStockLevelHeader, Kind = ExcelListValueKind.Number },
                                new ExcelListColumn { Header = ReportTexts.AvailabilityHeader },
                                new ExcelListColumn { Header = ReportTexts.LastUpdatedHeader, Kind = ExcelListValueKind.Date }
                            ],
                            Rows =
                            [
                                .. page.Items.Select(row => (IReadOnlyList<object?>)[row.Name, row.Code, row.CategoryName, row.Quantity, row.Reserved, row.Available, row.UnitName, row.LowStockLevel,
                                    ReportTexts.AvailabilityText(row.AvailabilityId), row.LastUpdated])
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
                AppLogger.LogError(logger, ex, ParishLogMessages.StoreInventoryReportFailed, userContext.ParishId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        #endregion GET Methods

        #region POST Methods

        /// <summary>
        /// Posts a Stock In.
        /// </summary>
        /// <remarks>
        /// Purpose: Save the Stock In form.
        /// Request Flow: StoreInventoryController.SaveStockIn() -> StoreInventoryService.SaveStockInAsync() -> IStoreInventoryRepository.StockInAsync().
        /// Validation Details: StoreStockInDTOValidator ran before the action; the request must carry a user.
        /// Business Logic: The procedure checks the item, the quantity, the source and the day; maps the outcome (StoreItemService.MapRefusal).
        /// Repository Interaction: Calls IStoreInventoryRepository.StockInAsync().
        /// Response Details: Created with "Stock Added Successfully." and the movement; UnAuthorized; NotFound; Conflict (the item is archived); UnprocessableEntity; InternalServerError (logged).
        /// </remarks>
        /// <param name="input">The item, quantity, source, day, reference, notes and key.</param>
        /// <returns>ResultArgs with the outcome.</returns>
        public async Task<ResultArgs> SaveStockInAsync(StoreStockInDTO input)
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
                    var outcome = await repository.StockInAsync(input);
                    var status = (StoreSaveStatus)outcome.Result;
                    (result.StatusCode, result.StatusMessage) = status == StoreSaveStatus.Done ? (ErrorCodes.Created, ParishMessages.StoreStockAdded) : StoreItemService.MapRefusal(status);
                    result.ResultData = status == StoreSaveStatus.Done ? outcome : null;
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, ParishLogMessages.SaveStoreInventoryFailed, userContext.ParishId, userContext.UserId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        /// <summary>
        /// Posts a Stock Out.
        /// </summary>
        /// <remarks>
        /// Purpose: Save the Stock Out form.
        /// Request Flow: StoreInventoryController.SaveStockOut() -> StoreInventoryService.SaveStockOutAsync() -> IStoreInventoryRepository.StockOutAsync().
        /// Validation Details: StoreStockOutDTOValidator ran before the action; the request must carry a user.
        /// Business Logic: The procedure refuses a quantity above the physical stock; maps the outcome (StoreItemService.MapRefusal).
        /// Repository Interaction: Calls IStoreInventoryRepository.StockOutAsync().
        /// Response Details: Created with "Stock Removed Successfully." and the movement; UnAuthorized; NotFound; Conflict (the item is archived); UnprocessableEntity; InternalServerError (logged).
        /// </remarks>
        /// <param name="input">The item, quantity, reason code, day, reference, notes and key.</param>
        /// <returns>ResultArgs with the outcome.</returns>
        public async Task<ResultArgs> SaveStockOutAsync(StoreStockOutDTO input)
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
                    var outcome = await repository.StockOutAsync(input);
                    var status = (StoreSaveStatus)outcome.Result;
                    (result.StatusCode, result.StatusMessage) = status == StoreSaveStatus.Done ? (ErrorCodes.Created, ParishMessages.StoreStockRemoved) : StoreItemService.MapRefusal(status);
                    result.ResultData = status == StoreSaveStatus.Done ? outcome : null;
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, ParishLogMessages.SaveStoreInventoryFailed, userContext.ParishId, userContext.UserId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        /// <summary>
        /// Posts an Adjustment.
        /// </summary>
        /// <remarks>
        /// Purpose: Save the Adjustment form (a counted quantity).
        /// Request Flow: StoreInventoryController.SaveAdjustment() -> StoreInventoryService.SaveAdjustmentAsync() -> IStoreInventoryRepository.AdjustAsync().
        /// Validation Details: StoreAdjustmentDTOValidator ran before the action; the request must carry a user.
        /// Business Logic: The procedure records the difference and requires a reason; a counted quantity equal to the current one posts nothing; maps the outcome (StoreItemService.MapRefusal).
        /// Repository Interaction: Calls IStoreInventoryRepository.AdjustAsync().
        /// Response Details: Created with "Stock Adjusted Successfully." (Success with "The Quantity Is Already Correct." when nothing changed); UnAuthorized; NotFound; Conflict; UnprocessableEntity; InternalServerError (logged).
        /// </remarks>
        /// <param name="input">The item, counted quantity, reason, day, reference, notes and key.</param>
        /// <returns>ResultArgs with the outcome.</returns>
        public async Task<ResultArgs> SaveAdjustmentAsync(StoreAdjustmentDTO input)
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
                    var outcome = await repository.AdjustAsync(input);
                    var status = (StoreSaveStatus)outcome.Result;
                    if (status == StoreSaveStatus.Done)
                    {
                        (result.StatusCode, result.StatusMessage) = outcome.MovementId is null ? (ErrorCodes.Success, ParishMessages.StoreStockNotChanged) : (ErrorCodes.Created, ParishMessages.StoreStockAdjusted);
                        result.ResultData = outcome;
                    }
                    else
                    {
                        (result.StatusCode, result.StatusMessage) = StoreItemService.MapRefusal(status);
                    }
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, ParishLogMessages.SaveStoreInventoryFailed, userContext.ParishId, userContext.UserId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        /// <summary>
        /// Posts the Stock In of many items in one transaction.
        /// </summary>
        /// <remarks>
        /// Purpose: Save the Stock In grid.
        /// Request Flow: StoreInventoryController.SaveBulkStockIn() -> StoreInventoryService.SaveBulkStockInAsync() -> IStoreInventoryRepository.StockInBulkAsync().
        /// Validation Details: StoreBulkStockInDTOValidator ran before the action (one to 200 different items, each quantity 1 to 99,999, a source of 1 or 2); the request must carry a user.
        /// Business Logic: One Stock In movement for each item in one transaction, all or none; answers how many items were stocked in: "{n} Items Stocked In Successfully."; maps a refusal (StoreItemService.MapRefusal).
        /// Repository Interaction: Calls IStoreInventoryRepository.StockInBulkAsync().
        /// Response Details: Created with the message; UnAuthorized; Conflict (an item is archived); UnprocessableEntity (a quantity, the source or the day is not valid); InternalServerError (logged).
        /// </remarks>
        /// <param name="input">The rows, source, day, reference, notes and key.</param>
        /// <returns>ResultArgs with the outcome.</returns>
        public async Task<ResultArgs> SaveBulkStockInAsync(StoreBulkStockInDTO input)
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
                    var outcome = await repository.StockInBulkAsync(input);
                    if (outcome.Result > 0)
                    {
                        result.StatusCode = ErrorCodes.Created;
                        result.StatusMessage = string.Format(CultureInfo.InvariantCulture, ParishMessages.StoreStockBulkStockedIn, outcome.Result);
                        result.ResultData = outcome;
                    }
                    else
                    {
                        (result.StatusCode, result.StatusMessage) = outcome.Result == 0 ? (ErrorCodes.UnprocessableEntity, ParishMessages.StoreStockNotAdjusted) : StoreItemService.MapRefusal((StoreSaveStatus)outcome.Result);
                    }
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, ParishLogMessages.SaveStoreInventoryFailed, userContext.ParishId, userContext.UserId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        /// <summary>
        /// Posts the adjustments of many items in one transaction.
        /// </summary>
        /// <remarks>
        /// Purpose: Save the bulk adjustment grid.
        /// Request Flow: StoreInventoryController.SaveBulkAdjustment() -> StoreInventoryService.SaveBulkAdjustmentAsync() -> IStoreInventoryRepository.AdjustBulkAsync().
        /// Validation Details: StoreBulkAdjustmentDTOValidator ran before the action (one to 200 different items, each count 0 to 99,999, a reason for every row or for the batch); the request must carry a user.
        /// Business Logic: One Adjustment movement for each changed item; answers how many changed: "{n} Items Adjusted Successfully."; none changed is refused.
        /// Repository Interaction: Calls IStoreInventoryRepository.AdjustBulkAsync().
        /// Response Details: Success with the message; UnAuthorized; UnprocessableEntity (nothing changed, a reason is missing or a count is out of range); InternalServerError (logged).
        /// </remarks>
        /// <param name="input">The rows, the reason of the batch, the day and the key.</param>
        /// <returns>ResultArgs with the outcome.</returns>
        public async Task<ResultArgs> SaveBulkAdjustmentAsync(StoreBulkAdjustmentDTO input)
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
                    var outcome = await repository.AdjustBulkAsync(input);
                    if (outcome.Result > 0)
                    {
                        result.StatusCode = ErrorCodes.Success;
                        result.StatusMessage = string.Format(CultureInfo.InvariantCulture, ParishMessages.StoreStockBulkAdjusted, outcome.Result);
                        result.ResultData = outcome;
                    }
                    else
                    {
                        (result.StatusCode, result.StatusMessage) = outcome.Result == 0 ? (ErrorCodes.UnprocessableEntity, ParishMessages.StoreStockNotAdjusted) : StoreItemService.MapRefusal((StoreSaveStatus)outcome.Result);
                    }
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, ParishLogMessages.SaveStoreInventoryFailed, userContext.ParishId, userContext.UserId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        /// <summary>
        /// Reverses a movement.
        /// </summary>
        /// <remarks>
        /// Purpose: The Reverse action of the stock history.
        /// Request Flow: StoreInventoryController.ReverseMovement() -> StoreInventoryService.ReverseMovementAsync() -> IStoreInventoryRepository.ReverseAsync().
        /// Validation Details: StoreReversalDTOValidator ran before the action; the request must carry a user.
        /// Business Logic: A movement that is a reversal or was already reversed is refused; a reversal that would leave less than 0 is refused; maps the outcome (StoreItemService.MapRefusal).
        /// Repository Interaction: Calls IStoreInventoryRepository.ReverseAsync().
        /// Response Details: Created with "Movement Reversed Successfully." and the movement; UnAuthorized; NotFound; Conflict; UnprocessableEntity; InternalServerError (logged).
        /// </remarks>
        /// <param name="input">The movement, reason and key.</param>
        /// <returns>ResultArgs with the outcome.</returns>
        public async Task<ResultArgs> ReverseMovementAsync(StoreReversalDTO input)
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
                    var outcome = await repository.ReverseAsync(input);
                    var status = (StoreSaveStatus)outcome.Result;
                    (result.StatusCode, result.StatusMessage) = status == StoreSaveStatus.Done ? (ErrorCodes.Created, ParishMessages.StoreMovementReversed) : StoreItemService.MapRefusal(status);
                    result.ResultData = status == StoreSaveStatus.Done ? outcome : null;
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, ParishLogMessages.SaveStoreInventoryFailed, userContext.ParishId, userContext.UserId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        #endregion POST Methods
    }
}
