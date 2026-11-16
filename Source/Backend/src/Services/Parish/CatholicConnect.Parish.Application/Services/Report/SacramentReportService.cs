namespace CatholicConnect.Parish.Application.Services.Report
{
    /// <summary>
    /// Business-logic implementation of ISacramentReportService for the Parish microservice.
    /// Service Responsibility:
    /// - Owns the ResultArgs response of the sacramental reports and logs failures; the parish is the token's.
    /// - Print answers every matching row (at most ReportLimits.PrintRowsMax) with the letterhead, the title and the filter lines; Export writes every matching row
    ///   (at most ReportLimits.ExportRowsMax) as an .xlsx with ExcelListWriter (decision P74); more rows are refused with 422 and the API's message.
    /// </summary>
    public class SacramentReportService(ISacramentReportRepository repository, IReportRepository reportRepository, IFileHandlerService fileHandler, UserContextData userContext, ILogger<SacramentReportService> logger): ISacramentReportService
    {
        #region GET Methods

        /// <summary>
        /// Returns one page of the baptism report.
        /// </summary>
        /// <remarks>
        /// Purpose: The Baptism Report grid (feature 79).
        /// Request Flow: SacramentReportController.GetBaptismReport() -> SacramentReportService.GetBaptismReportAsync() -> ISacramentReportRepository.GetBaptismReportAsync().
        /// Validation Details: ReportRangeQueryDTOValidator ran before the action (both days, the last not before the first, the paging); the request must carry a user.
        /// Business Logic: Passes the query on as given.
        /// Repository Interaction: Calls ISacramentReportRepository.GetBaptismReportAsync().
        /// Response Details: Success with "Data Retrieved Successfully." and the page; UnAuthorized; InternalServerError (logged).
        /// </remarks>
        /// <param name="query">The range, the paging, the search and the sort.</param>
        /// <returns>ResultArgs containing the page.</returns>
        public async Task<ResultArgs> GetBaptismReportAsync(ReportRangeQueryDTO query)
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
                    result.ResultData = await repository.GetBaptismReportAsync(query);
                    result.StatusCode = ErrorCodes.Success;
                    result.StatusMessage = ErrorMessages.DataRetrievedSuccessfully;
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, ParishLogMessages.SacramentReportFailed, ReportTexts.BaptismReportTitle, userContext.ParishId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        /// <summary>
        /// Returns the baptism report ready to print.
        /// </summary>
        /// <remarks>
        /// Purpose: The print page of the Baptism Report.
        /// Request Flow: SacramentReportController.PrintBaptismReport() -> SacramentReportService.PrintBaptismReportAsync() -> ISacramentReportRepository.GetBaptismReportAsync(), IReportRepository.GetHeaderAsync().
        /// Validation Details: ReportRangeQueryDTOValidator ran before the action; the request must carry a user.
        /// Business Logic: Reads the first ReportLimits.PrintRowsMax rows (the paging of the request is ignored); more matching rows are refused; the letterhead and
        /// the logo are added (a missing logo file is logged and the page is printed without it).
        /// Repository Interaction: Calls ISacramentReportRepository.GetBaptismReportAsync() and IReportRepository.GetHeaderAsync().
        /// Response Details: Success with a ReportPrintResult; UnAuthorized; UnprocessableEntity (too many rows); NotFound (the parish is gone); InternalServerError (logged).
        /// </remarks>
        /// <param name="query">The range, the search and the sort.</param>
        /// <returns>ResultArgs containing the print data.</returns>
        public async Task<ResultArgs> PrintBaptismReportAsync(ReportRangeQueryDTO query)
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
                    var page = await repository.GetBaptismReportAsync(query);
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

                        result.ResultData = new ReportPrintResult<BaptismReportResult>
                        {
                            Header = header,
                            Title = ReportTexts.BaptismReportTitle,
                            FilterLines = [.. new[] { ReportTexts.RangeLine(ReportTexts.BaptismDateHeader, query.FromDate, query.ToDate), ReportTexts.SearchLine(query.Search) }.OfType<string>()],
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
                AppLogger.LogError(logger, ex, ParishLogMessages.SacramentReportFailed, ReportTexts.BaptismReportTitle, userContext.ParishId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        /// <summary>
        /// Returns the baptism report as an Excel workbook.
        /// </summary>
        /// <remarks>
        /// Purpose: The Export To Excel button of the Baptism Report.
        /// Request Flow: SacramentReportController.ExportBaptismReport() -> SacramentReportService.ExportBaptismReportAsync() -> ISacramentReportRepository.GetBaptismReportAsync(), IReportRepository.GetHeaderAsync().
        /// Validation Details: ReportRangeQueryDTOValidator ran before the action; the request must carry a user.
        /// Business Logic: Reads the first ReportLimits.ExportRowsMax rows (the paging of the request is ignored); more matching rows are refused; the sheet holds the
        /// letterhead, the title, the filters, the typed rows (the register book number, page and entry in their own columns) and the "Printed On ... By ..." line.
        /// Repository Interaction: Calls ISacramentReportRepository.GetBaptismReportAsync() and IReportRepository.GetHeaderAsync().
        /// Response Details: Success with a FileDownloadResult (.xlsx); UnAuthorized; UnprocessableEntity (too many rows); NotFound (the parish is gone); InternalServerError (logged).
        /// </remarks>
        /// <param name="query">The range, the search and the sort.</param>
        /// <returns>ResultArgs containing the file.</returns>
        public async Task<ResultArgs> ExportBaptismReportAsync(ReportRangeQueryDTO query)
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
                    var page = await repository.GetBaptismReportAsync(query);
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
                            SheetName = ReportTexts.BaptismReportTitle,
                            TitleLines = ReportTexts.TitleLines(header, ReportTexts.BaptismReportTitle, [ReportTexts.RangeLine(ReportTexts.BaptismDateHeader, query.FromDate, query.ToDate), ReportTexts.SearchLine(query.Search)]),
                            Columns =
                            [
                                new ExcelListColumn { Header = ReportTexts.BaptismIdHeader },
                                new ExcelListColumn { Header = ReportTexts.NameHeader },
                                new ExcelListColumn { Header = ReportTexts.FamilyNameHeader },
                                new ExcelListColumn { Header = ReportTexts.BaptismNameHeader },
                                new ExcelListColumn { Header = ReportTexts.FatherNameHeader },
                                new ExcelListColumn { Header = ReportTexts.MotherNameHeader },
                                new ExcelListColumn { Header = ReportTexts.GodfatherNameHeader },
                                new ExcelListColumn { Header = ReportTexts.GodmotherNameHeader },
                                new ExcelListColumn { Header = ReportTexts.DateOfBirthHeader, Kind = ExcelListValueKind.Date },
                                new ExcelListColumn { Header = ReportTexts.BaptismDateHeader, Kind = ExcelListValueKind.Date },
                                new ExcelListColumn { Header = ReportTexts.PlaceHeader },
                                new ExcelListColumn { Header = ReportTexts.MinisterHeader },
                                new ExcelListColumn { Header = ReportTexts.BookNumberHeader },
                                new ExcelListColumn { Header = ReportTexts.BookPageHeader },
                                new ExcelListColumn { Header = ReportTexts.EntryNumberHeader }
                            ],
                            Rows = [.. page.Items.Select(row => (IReadOnlyList<object?>)[row.Code, row.PersonName, row.FamilyName, row.BaptismName, row.FatherName, row.MotherName, row.GodfatherName, row.GodmotherName, row.DateOfBirth, row.BaptismDate, row.Place, row.MinisterName, row.BookNumber, row.BookPage, row.EntryNumber])],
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
                AppLogger.LogError(logger, ex, ParishLogMessages.SacramentReportFailed, ReportTexts.BaptismReportTitle, userContext.ParishId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        /// <summary>
        /// Returns one page of the holy eucharist report.
        /// </summary>
        /// <remarks>
        /// Purpose: The Holy Eucharist Report grid (feature 80).
        /// Request Flow: SacramentReportController.GetEucharistReport() -> SacramentReportService.GetEucharistReportAsync() -> ISacramentReportRepository.GetEucharistReportAsync().
        /// Validation Details: ReportRangeQueryDTOValidator ran before the action (both days, the last not before the first, the paging); the request must carry a user.
        /// Business Logic: Passes the query on as given.
        /// Repository Interaction: Calls ISacramentReportRepository.GetEucharistReportAsync().
        /// Response Details: Success with "Data Retrieved Successfully." and the page; UnAuthorized; InternalServerError (logged).
        /// </remarks>
        /// <param name="query">The range, the paging, the search and the sort.</param>
        /// <returns>ResultArgs containing the page.</returns>
        public async Task<ResultArgs> GetEucharistReportAsync(ReportRangeQueryDTO query)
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
                    result.ResultData = await repository.GetEucharistReportAsync(query);
                    result.StatusCode = ErrorCodes.Success;
                    result.StatusMessage = ErrorMessages.DataRetrievedSuccessfully;
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, ParishLogMessages.SacramentReportFailed, ReportTexts.EucharistReportTitle, userContext.ParishId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        /// <summary>
        /// Returns the holy eucharist report ready to print.
        /// </summary>
        /// <remarks>
        /// Purpose: The print page of the Holy Eucharist Report.
        /// Request Flow: SacramentReportController.PrintEucharistReport() -> SacramentReportService.PrintEucharistReportAsync() -> ISacramentReportRepository.GetEucharistReportAsync(), IReportRepository.GetHeaderAsync().
        /// Validation Details: ReportRangeQueryDTOValidator ran before the action; the request must carry a user.
        /// Business Logic: Reads the first ReportLimits.PrintRowsMax rows (the paging of the request is ignored); more matching rows are refused; the letterhead and
        /// the logo are added (a missing logo file is logged and the page is printed without it).
        /// Repository Interaction: Calls ISacramentReportRepository.GetEucharistReportAsync() and IReportRepository.GetHeaderAsync().
        /// Response Details: Success with a ReportPrintResult; UnAuthorized; UnprocessableEntity (too many rows); NotFound (the parish is gone); InternalServerError (logged).
        /// </remarks>
        /// <param name="query">The range, the search and the sort.</param>
        /// <returns>ResultArgs containing the print data.</returns>
        public async Task<ResultArgs> PrintEucharistReportAsync(ReportRangeQueryDTO query)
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
                    var page = await repository.GetEucharistReportAsync(query);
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

                        result.ResultData = new ReportPrintResult<EucharistReportResult>
                        {
                            Header = header,
                            Title = ReportTexts.EucharistReportTitle,
                            FilterLines = [.. new[] { ReportTexts.RangeLine(ReportTexts.EucharistDateHeader, query.FromDate, query.ToDate), ReportTexts.SearchLine(query.Search) }.OfType<string>()],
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
                AppLogger.LogError(logger, ex, ParishLogMessages.SacramentReportFailed, ReportTexts.EucharistReportTitle, userContext.ParishId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        /// <summary>
        /// Returns the holy eucharist report as an Excel workbook.
        /// </summary>
        /// <remarks>
        /// Purpose: The Export To Excel button of the Holy Eucharist Report.
        /// Request Flow: SacramentReportController.ExportEucharistReport() -> SacramentReportService.ExportEucharistReportAsync() -> ISacramentReportRepository.GetEucharistReportAsync(), IReportRepository.GetHeaderAsync().
        /// Validation Details: ReportRangeQueryDTOValidator ran before the action; the request must carry a user.
        /// Business Logic: Reads the first ReportLimits.ExportRowsMax rows (the paging of the request is ignored); more matching rows are refused; the sheet holds the
        /// letterhead, the title, the filters, the typed rows (the register book number, page and entry in their own columns) and the "Printed On ... By ..." line.
        /// Repository Interaction: Calls ISacramentReportRepository.GetEucharistReportAsync() and IReportRepository.GetHeaderAsync().
        /// Response Details: Success with a FileDownloadResult (.xlsx); UnAuthorized; UnprocessableEntity (too many rows); NotFound (the parish is gone); InternalServerError (logged).
        /// </remarks>
        /// <param name="query">The range, the search and the sort.</param>
        /// <returns>ResultArgs containing the file.</returns>
        public async Task<ResultArgs> ExportEucharistReportAsync(ReportRangeQueryDTO query)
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
                    var page = await repository.GetEucharistReportAsync(query);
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
                            SheetName = ReportTexts.EucharistReportTitle,
                            TitleLines = ReportTexts.TitleLines(header, ReportTexts.EucharistReportTitle, [ReportTexts.RangeLine(ReportTexts.EucharistDateHeader, query.FromDate, query.ToDate), ReportTexts.SearchLine(query.Search)]),
                            Columns =
                            [
                                new ExcelListColumn { Header = ReportTexts.EucharistIdHeader },
                                new ExcelListColumn { Header = ReportTexts.NameHeader },
                                new ExcelListColumn { Header = ReportTexts.FamilyNameHeader },
                                new ExcelListColumn { Header = ReportTexts.FatherNameHeader },
                                new ExcelListColumn { Header = ReportTexts.MotherNameHeader },
                                new ExcelListColumn { Header = ReportTexts.EucharistDateHeader, Kind = ExcelListValueKind.Date },
                                new ExcelListColumn { Header = ReportTexts.ReconciliationDateHeader, Kind = ExcelListValueKind.Date },
                                new ExcelListColumn { Header = ReportTexts.PlaceHeader },
                                new ExcelListColumn { Header = ReportTexts.MinisterHeader },
                                new ExcelListColumn { Header = ReportTexts.BookNumberHeader },
                                new ExcelListColumn { Header = ReportTexts.BookPageHeader },
                                new ExcelListColumn { Header = ReportTexts.EntryNumberHeader }
                            ],
                            Rows = [.. page.Items.Select(row => (IReadOnlyList<object?>)[row.Code, row.PersonName, row.FamilyName, row.FatherName, row.MotherName, row.EucharistDate, row.ReconciliationDate, row.Place, row.MinisterName, row.BookNumber, row.BookPage, row.EntryNumber])],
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
                AppLogger.LogError(logger, ex, ParishLogMessages.SacramentReportFailed, ReportTexts.EucharistReportTitle, userContext.ParishId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        /// <summary>
        /// Returns one page of the confirmation report.
        /// </summary>
        /// <remarks>
        /// Purpose: The Confirmation Report grid (feature 81).
        /// Request Flow: SacramentReportController.GetConfirmationReport() -> SacramentReportService.GetConfirmationReportAsync() -> ISacramentReportRepository.GetConfirmationReportAsync().
        /// Validation Details: ReportRangeQueryDTOValidator ran before the action (both days, the last not before the first, the paging); the request must carry a user.
        /// Business Logic: Passes the query on as given.
        /// Repository Interaction: Calls ISacramentReportRepository.GetConfirmationReportAsync().
        /// Response Details: Success with "Data Retrieved Successfully." and the page; UnAuthorized; InternalServerError (logged).
        /// </remarks>
        /// <param name="query">The range, the paging, the search and the sort.</param>
        /// <returns>ResultArgs containing the page.</returns>
        public async Task<ResultArgs> GetConfirmationReportAsync(ReportRangeQueryDTO query)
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
                    result.ResultData = await repository.GetConfirmationReportAsync(query);
                    result.StatusCode = ErrorCodes.Success;
                    result.StatusMessage = ErrorMessages.DataRetrievedSuccessfully;
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, ParishLogMessages.SacramentReportFailed, ReportTexts.ConfirmationReportTitle, userContext.ParishId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        /// <summary>
        /// Returns the confirmation report ready to print.
        /// </summary>
        /// <remarks>
        /// Purpose: The print page of the Confirmation Report.
        /// Request Flow: SacramentReportController.PrintConfirmationReport() -> SacramentReportService.PrintConfirmationReportAsync() -> ISacramentReportRepository.GetConfirmationReportAsync(), IReportRepository.GetHeaderAsync().
        /// Validation Details: ReportRangeQueryDTOValidator ran before the action; the request must carry a user.
        /// Business Logic: Reads the first ReportLimits.PrintRowsMax rows (the paging of the request is ignored); more matching rows are refused; the letterhead and
        /// the logo are added (a missing logo file is logged and the page is printed without it).
        /// Repository Interaction: Calls ISacramentReportRepository.GetConfirmationReportAsync() and IReportRepository.GetHeaderAsync().
        /// Response Details: Success with a ReportPrintResult; UnAuthorized; UnprocessableEntity (too many rows); NotFound (the parish is gone); InternalServerError (logged).
        /// </remarks>
        /// <param name="query">The range, the search and the sort.</param>
        /// <returns>ResultArgs containing the print data.</returns>
        public async Task<ResultArgs> PrintConfirmationReportAsync(ReportRangeQueryDTO query)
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
                    var page = await repository.GetConfirmationReportAsync(query);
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

                        result.ResultData = new ReportPrintResult<ConfirmationReportResult>
                        {
                            Header = header,
                            Title = ReportTexts.ConfirmationReportTitle,
                            FilterLines = [.. new[] { ReportTexts.RangeLine(ReportTexts.ConfirmationDateHeader, query.FromDate, query.ToDate), ReportTexts.SearchLine(query.Search) }.OfType<string>()],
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
                AppLogger.LogError(logger, ex, ParishLogMessages.SacramentReportFailed, ReportTexts.ConfirmationReportTitle, userContext.ParishId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        /// <summary>
        /// Returns the confirmation report as an Excel workbook.
        /// </summary>
        /// <remarks>
        /// Purpose: The Export To Excel button of the Confirmation Report.
        /// Request Flow: SacramentReportController.ExportConfirmationReport() -> SacramentReportService.ExportConfirmationReportAsync() -> ISacramentReportRepository.GetConfirmationReportAsync(), IReportRepository.GetHeaderAsync().
        /// Validation Details: ReportRangeQueryDTOValidator ran before the action; the request must carry a user.
        /// Business Logic: Reads the first ReportLimits.ExportRowsMax rows (the paging of the request is ignored); more matching rows are refused; the sheet holds the
        /// letterhead, the title, the filters, the typed rows (the register book number, page and entry in their own columns) and the "Printed On ... By ..." line.
        /// Repository Interaction: Calls ISacramentReportRepository.GetConfirmationReportAsync() and IReportRepository.GetHeaderAsync().
        /// Response Details: Success with a FileDownloadResult (.xlsx); UnAuthorized; UnprocessableEntity (too many rows); NotFound (the parish is gone); InternalServerError (logged).
        /// </remarks>
        /// <param name="query">The range, the search and the sort.</param>
        /// <returns>ResultArgs containing the file.</returns>
        public async Task<ResultArgs> ExportConfirmationReportAsync(ReportRangeQueryDTO query)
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
                    var page = await repository.GetConfirmationReportAsync(query);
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
                            SheetName = ReportTexts.ConfirmationReportTitle,
                            TitleLines = ReportTexts.TitleLines(header, ReportTexts.ConfirmationReportTitle, [ReportTexts.RangeLine(ReportTexts.ConfirmationDateHeader, query.FromDate, query.ToDate), ReportTexts.SearchLine(query.Search)]),
                            Columns =
                            [
                                new ExcelListColumn { Header = ReportTexts.ConfirmationIdHeader },
                                new ExcelListColumn { Header = ReportTexts.NameHeader },
                                new ExcelListColumn { Header = ReportTexts.FamilyNameHeader },
                                new ExcelListColumn { Header = ReportTexts.ConfirmationNameHeader },
                                new ExcelListColumn { Header = ReportTexts.FatherNameHeader },
                                new ExcelListColumn { Header = ReportTexts.MotherNameHeader },
                                new ExcelListColumn { Header = ReportTexts.SponsorNameHeader },
                                new ExcelListColumn { Header = ReportTexts.ConfirmationDateHeader, Kind = ExcelListValueKind.Date },
                                new ExcelListColumn { Header = ReportTexts.PlaceHeader },
                                new ExcelListColumn { Header = ReportTexts.MinisterHeader },
                                new ExcelListColumn { Header = ReportTexts.BookNumberHeader },
                                new ExcelListColumn { Header = ReportTexts.BookPageHeader },
                                new ExcelListColumn { Header = ReportTexts.EntryNumberHeader }
                            ],
                            Rows = [.. page.Items.Select(row => (IReadOnlyList<object?>)[row.Code, row.PersonName, row.FamilyName, row.ConfirmationName, row.FatherName, row.MotherName, row.SponsorName, row.ConfirmationDate, row.Place, row.MinisterName, row.BookNumber, row.BookPage, row.EntryNumber])],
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
                AppLogger.LogError(logger, ex, ParishLogMessages.SacramentReportFailed, ReportTexts.ConfirmationReportTitle, userContext.ParishId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        /// <summary>
        /// Returns one page of the matrimony report.
        /// </summary>
        /// <remarks>
        /// Purpose: The Matrimony Report grid (feature 82).
        /// Request Flow: SacramentReportController.GetMatrimonyReport() -> SacramentReportService.GetMatrimonyReportAsync() -> ISacramentReportRepository.GetMatrimonyReportAsync().
        /// Validation Details: ReportRangeQueryDTOValidator ran before the action (both days, the last not before the first, the paging); the request must carry a user.
        /// Business Logic: Passes the query on as given.
        /// Repository Interaction: Calls ISacramentReportRepository.GetMatrimonyReportAsync().
        /// Response Details: Success with "Data Retrieved Successfully." and the page; UnAuthorized; InternalServerError (logged).
        /// </remarks>
        /// <param name="query">The range, the paging, the search and the sort.</param>
        /// <returns>ResultArgs containing the page.</returns>
        public async Task<ResultArgs> GetMatrimonyReportAsync(ReportRangeQueryDTO query)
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
                    result.ResultData = await repository.GetMatrimonyReportAsync(query);
                    result.StatusCode = ErrorCodes.Success;
                    result.StatusMessage = ErrorMessages.DataRetrievedSuccessfully;
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, ParishLogMessages.SacramentReportFailed, ReportTexts.MatrimonyReportTitle, userContext.ParishId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        /// <summary>
        /// Returns the matrimony report ready to print.
        /// </summary>
        /// <remarks>
        /// Purpose: The print page of the Matrimony Report.
        /// Request Flow: SacramentReportController.PrintMatrimonyReport() -> SacramentReportService.PrintMatrimonyReportAsync() -> ISacramentReportRepository.GetMatrimonyReportAsync(), IReportRepository.GetHeaderAsync().
        /// Validation Details: ReportRangeQueryDTOValidator ran before the action; the request must carry a user.
        /// Business Logic: Reads the first ReportLimits.PrintRowsMax rows (the paging of the request is ignored); more matching rows are refused; the letterhead and
        /// the logo are added (a missing logo file is logged and the page is printed without it).
        /// Repository Interaction: Calls ISacramentReportRepository.GetMatrimonyReportAsync() and IReportRepository.GetHeaderAsync().
        /// Response Details: Success with a ReportPrintResult; UnAuthorized; UnprocessableEntity (too many rows); NotFound (the parish is gone); InternalServerError (logged).
        /// </remarks>
        /// <param name="query">The range, the search and the sort.</param>
        /// <returns>ResultArgs containing the print data.</returns>
        public async Task<ResultArgs> PrintMatrimonyReportAsync(ReportRangeQueryDTO query)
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
                    var page = await repository.GetMatrimonyReportAsync(query);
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

                        result.ResultData = new ReportPrintResult<MatrimonyReportResult>
                        {
                            Header = header,
                            Title = ReportTexts.MatrimonyReportTitle,
                            FilterLines = [.. new[] { ReportTexts.RangeLine(ReportTexts.MarriageDateHeader, query.FromDate, query.ToDate), ReportTexts.SearchLine(query.Search) }.OfType<string>()],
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
                AppLogger.LogError(logger, ex, ParishLogMessages.SacramentReportFailed, ReportTexts.MatrimonyReportTitle, userContext.ParishId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        /// <summary>
        /// Returns the matrimony report as an Excel workbook.
        /// </summary>
        /// <remarks>
        /// Purpose: The Export To Excel button of the Matrimony Report.
        /// Request Flow: SacramentReportController.ExportMatrimonyReport() -> SacramentReportService.ExportMatrimonyReportAsync() -> ISacramentReportRepository.GetMatrimonyReportAsync(), IReportRepository.GetHeaderAsync().
        /// Validation Details: ReportRangeQueryDTOValidator ran before the action; the request must carry a user.
        /// Business Logic: Reads the first ReportLimits.ExportRowsMax rows (the paging of the request is ignored); more matching rows are refused; the sheet holds the
        /// letterhead, the title, the filters, the typed rows (the register book number, page and entry in their own columns) and the "Printed On ... By ..." line.
        /// Repository Interaction: Calls ISacramentReportRepository.GetMatrimonyReportAsync() and IReportRepository.GetHeaderAsync().
        /// Response Details: Success with a FileDownloadResult (.xlsx); UnAuthorized; UnprocessableEntity (too many rows); NotFound (the parish is gone); InternalServerError (logged).
        /// </remarks>
        /// <param name="query">The range, the search and the sort.</param>
        /// <returns>ResultArgs containing the file.</returns>
        public async Task<ResultArgs> ExportMatrimonyReportAsync(ReportRangeQueryDTO query)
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
                    var page = await repository.GetMatrimonyReportAsync(query);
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
                            SheetName = ReportTexts.MatrimonyReportTitle,
                            TitleLines = ReportTexts.TitleLines(header, ReportTexts.MatrimonyReportTitle, [ReportTexts.RangeLine(ReportTexts.MarriageDateHeader, query.FromDate, query.ToDate), ReportTexts.SearchLine(query.Search)]),
                            Columns =
                            [
                                new ExcelListColumn { Header = ReportTexts.MatrimonyIdHeader },
                                new ExcelListColumn { Header = ReportTexts.GroomNameHeader },
                                new ExcelListColumn { Header = ReportTexts.GroomFatherNameHeader },
                                new ExcelListColumn { Header = ReportTexts.GroomMotherNameHeader },
                                new ExcelListColumn { Header = ReportTexts.BrideNameHeader },
                                new ExcelListColumn { Header = ReportTexts.BrideFatherNameHeader },
                                new ExcelListColumn { Header = ReportTexts.BrideMotherNameHeader },
                                new ExcelListColumn { Header = ReportTexts.MarriageDateHeader, Kind = ExcelListValueKind.Date },
                                new ExcelListColumn { Header = ReportTexts.FirstWitnessHeader },
                                new ExcelListColumn { Header = ReportTexts.SecondWitnessHeader },
                                new ExcelListColumn { Header = ReportTexts.PlaceHeader },
                                new ExcelListColumn { Header = ReportTexts.MinisterHeader },
                                new ExcelListColumn { Header = ReportTexts.BookNumberHeader },
                                new ExcelListColumn { Header = ReportTexts.BookPageHeader },
                                new ExcelListColumn { Header = ReportTexts.EntryNumberHeader }
                            ],
                            Rows = [.. page.Items.Select(row => (IReadOnlyList<object?>)[row.Code, row.GroomName, row.GroomFatherName, row.GroomMotherName, row.BrideName, row.BrideFatherName, row.BrideMotherName, row.MarriageDate, row.FirstWitnessName, row.SecondWitnessName, row.Place, row.MinisterName, row.BookNumber, row.BookPage, row.EntryNumber])],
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
                AppLogger.LogError(logger, ex, ParishLogMessages.SacramentReportFailed, ReportTexts.MatrimonyReportTitle, userContext.ParishId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        /// <summary>
        /// Returns one page of the bereavement and funeral report.
        /// </summary>
        /// <remarks>
        /// Purpose: The Bereavement And Funeral Report grid (feature 83).
        /// Request Flow: SacramentReportController.GetFuneralReport() -> SacramentReportService.GetFuneralReportAsync() -> ISacramentReportRepository.GetFuneralReportAsync().
        /// Validation Details: ReportRangeQueryDTOValidator ran before the action (both days, the last not before the first, the paging); the request must carry a user.
        /// Business Logic: Passes the query on as given.
        /// Repository Interaction: Calls ISacramentReportRepository.GetFuneralReportAsync().
        /// Response Details: Success with "Data Retrieved Successfully." and the page; UnAuthorized; InternalServerError (logged).
        /// </remarks>
        /// <param name="query">The range, the paging, the search and the sort.</param>
        /// <returns>ResultArgs containing the page.</returns>
        public async Task<ResultArgs> GetFuneralReportAsync(ReportRangeQueryDTO query)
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
                    result.ResultData = await repository.GetFuneralReportAsync(query);
                    result.StatusCode = ErrorCodes.Success;
                    result.StatusMessage = ErrorMessages.DataRetrievedSuccessfully;
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, ParishLogMessages.SacramentReportFailed, ReportTexts.FuneralReportTitle, userContext.ParishId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        /// <summary>
        /// Returns the bereavement and funeral report ready to print.
        /// </summary>
        /// <remarks>
        /// Purpose: The print page of the Bereavement And Funeral Report.
        /// Request Flow: SacramentReportController.PrintFuneralReport() -> SacramentReportService.PrintFuneralReportAsync() -> ISacramentReportRepository.GetFuneralReportAsync(), IReportRepository.GetHeaderAsync().
        /// Validation Details: ReportRangeQueryDTOValidator ran before the action; the request must carry a user.
        /// Business Logic: Reads the first ReportLimits.PrintRowsMax rows (the paging of the request is ignored); more matching rows are refused; the letterhead and
        /// the logo are added (a missing logo file is logged and the page is printed without it).
        /// Repository Interaction: Calls ISacramentReportRepository.GetFuneralReportAsync() and IReportRepository.GetHeaderAsync().
        /// Response Details: Success with a ReportPrintResult; UnAuthorized; UnprocessableEntity (too many rows); NotFound (the parish is gone); InternalServerError (logged).
        /// </remarks>
        /// <param name="query">The range, the search and the sort.</param>
        /// <returns>ResultArgs containing the print data.</returns>
        public async Task<ResultArgs> PrintFuneralReportAsync(ReportRangeQueryDTO query)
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
                    var page = await repository.GetFuneralReportAsync(query);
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

                        result.ResultData = new ReportPrintResult<FuneralReportResult>
                        {
                            Header = header,
                            Title = ReportTexts.FuneralReportTitle,
                            FilterLines = [.. new[] { ReportTexts.RangeLine(ReportTexts.DateOfDeathHeader, query.FromDate, query.ToDate), ReportTexts.SearchLine(query.Search) }.OfType<string>()],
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
                AppLogger.LogError(logger, ex, ParishLogMessages.SacramentReportFailed, ReportTexts.FuneralReportTitle, userContext.ParishId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        /// <summary>
        /// Returns the bereavement and funeral report as an Excel workbook.
        /// </summary>
        /// <remarks>
        /// Purpose: The Export To Excel button of the Bereavement And Funeral Report.
        /// Request Flow: SacramentReportController.ExportFuneralReport() -> SacramentReportService.ExportFuneralReportAsync() -> ISacramentReportRepository.GetFuneralReportAsync(), IReportRepository.GetHeaderAsync().
        /// Validation Details: ReportRangeQueryDTOValidator ran before the action; the request must carry a user.
        /// Business Logic: Reads the first ReportLimits.ExportRowsMax rows (the paging of the request is ignored); more matching rows are refused; the sheet holds the
        /// letterhead, the title, the filters, the typed rows (the register book number, page and entry in their own columns) and the "Printed On ... By ..." line.
        /// Repository Interaction: Calls ISacramentReportRepository.GetFuneralReportAsync() and IReportRepository.GetHeaderAsync().
        /// Response Details: Success with a FileDownloadResult (.xlsx); UnAuthorized; UnprocessableEntity (too many rows); NotFound (the parish is gone); InternalServerError (logged).
        /// </remarks>
        /// <param name="query">The range, the search and the sort.</param>
        /// <returns>ResultArgs containing the file.</returns>
        public async Task<ResultArgs> ExportFuneralReportAsync(ReportRangeQueryDTO query)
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
                    var page = await repository.GetFuneralReportAsync(query);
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
                            SheetName = ReportTexts.FuneralReportTitle,
                            TitleLines = ReportTexts.TitleLines(header, ReportTexts.FuneralReportTitle, [ReportTexts.RangeLine(ReportTexts.DateOfDeathHeader, query.FromDate, query.ToDate), ReportTexts.SearchLine(query.Search)]),
                            Columns =
                            [
                                new ExcelListColumn { Header = ReportTexts.FuneralIdHeader },
                                new ExcelListColumn { Header = ReportTexts.NameHeader },
                                new ExcelListColumn { Header = ReportTexts.FamilyNameHeader },
                                new ExcelListColumn { Header = ReportTexts.DateOfDeathHeader, Kind = ExcelListValueKind.Date },
                                new ExcelListColumn { Header = ReportTexts.PlaceOfDeathHeader },
                                new ExcelListColumn { Header = ReportTexts.CauseOfDeathHeader },
                                new ExcelListColumn { Header = ReportTexts.SpouseNameHeader },
                                new ExcelListColumn { Header = ReportTexts.BurialDateHeader, Kind = ExcelListValueKind.Date },
                                new ExcelListColumn { Header = ReportTexts.BurialPlaceHeader },
                                new ExcelListColumn { Header = ReportTexts.FuneralPlaceHeader },
                                new ExcelListColumn { Header = ReportTexts.MinisterHeader },
                                new ExcelListColumn { Header = ReportTexts.BookNumberHeader },
                                new ExcelListColumn { Header = ReportTexts.BookPageHeader },
                                new ExcelListColumn { Header = ReportTexts.EntryNumberHeader }
                            ],
                            Rows = [.. page.Items.Select(row => (IReadOnlyList<object?>)[row.Code, row.PersonName, row.FamilyName, row.DateOfDeath, row.PlaceOfDeath, row.CauseOfDeath, row.SpouseName, row.BurialDate, row.BurialPlace, row.Place, row.MinisterName, row.BookNumber, row.BookPage, row.EntryNumber])],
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
                AppLogger.LogError(logger, ex, ParishLogMessages.SacramentReportFailed, ReportTexts.FuneralReportTitle, userContext.ParishId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }
        #endregion GET Methods
    }
}
