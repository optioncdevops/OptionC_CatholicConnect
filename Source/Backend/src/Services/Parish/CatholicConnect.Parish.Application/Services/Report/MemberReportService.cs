namespace CatholicConnect.Parish.Application.Services.Report
{
    /// <summary>
    /// Business-logic implementation of IMemberReportService for the Parish microservice.
    /// Service Responsibility:
    /// - Owns the ResultArgs response of the member reports and logs failures; the parish is the token's.
    /// - Print answers every matching row (at most ReportLimits.PrintRowsMax) with the letterhead, the title and the filter lines; Export writes every matching row
    ///   (at most ReportLimits.ExportRowsMax) as an .xlsx with ExcelListWriter (decision P74); more rows are refused with 422 and the API's message.
    /// </summary>
    public class MemberReportService(IMemberReportRepository repository, IReportRepository reportRepository, IFileHandlerService fileHandler, UserContextData userContext, ILogger<MemberReportService> logger): IMemberReportService
    {
        #region GET Methods

        /// <summary>
        /// Returns one page of the birthday report.
        /// </summary>
        /// <remarks>
        /// Purpose: The Birthday Report grid (feature 72).
        /// Request Flow: MemberReportController.GetBirthdays() -> MemberReportService.GetBirthdaysAsync() -> IMemberReportRepository.GetBirthdaysAsync().
        /// Validation Details: ReportRangeQueryDTOValidator ran before the action (both days, the last not before the first, the paging); the request must carry a user.
        /// Business Logic: Passes the query on as given.
        /// Repository Interaction: Calls IMemberReportRepository.GetBirthdaysAsync().
        /// Response Details: Success with "Data Retrieved Successfully." and the page; UnAuthorized; InternalServerError (logged).
        /// </remarks>
        /// <param name="query">The range, the paging, the search and the sort.</param>
        /// <returns>ResultArgs containing the page.</returns>
        public async Task<ResultArgs> GetBirthdaysAsync(ReportRangeQueryDTO query)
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
                    result.ResultData = await repository.GetBirthdaysAsync(query);
                    result.StatusCode = ErrorCodes.Success;
                    result.StatusMessage = ErrorMessages.DataRetrievedSuccessfully;
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, ParishLogMessages.MemberReportFailed, ReportTexts.BirthdayTitle, userContext.ParishId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        /// <summary>
        /// Returns the birthday report ready to print.
        /// </summary>
        /// <remarks>
        /// Purpose: The print page of the Birthday Report.
        /// Request Flow: MemberReportController.PrintBirthdays() -> MemberReportService.PrintBirthdaysAsync() -> IMemberReportRepository.GetBirthdaysAsync(), IReportRepository.GetHeaderAsync().
        /// Validation Details: ReportRangeQueryDTOValidator ran before the action; the request must carry a user.
        /// Business Logic: Reads the first ReportLimits.PrintRowsMax rows (the paging of the request is ignored); more matching rows are refused; the letterhead and
        /// the logo are added (a missing logo file is logged and the page is printed without it).
        /// Repository Interaction: Calls IMemberReportRepository.GetBirthdaysAsync() and IReportRepository.GetHeaderAsync().
        /// Response Details: Success with a ReportPrintResult; UnAuthorized; UnprocessableEntity (too many rows); NotFound (the parish is gone); InternalServerError (logged).
        /// </remarks>
        /// <param name="query">The range, the search and the sort.</param>
        /// <returns>ResultArgs containing the print data.</returns>
        public async Task<ResultArgs> PrintBirthdaysAsync(ReportRangeQueryDTO query)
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
                    var page = await repository.GetBirthdaysAsync(query);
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

                        result.ResultData = new ReportPrintResult<MemberReportRowResult>
                        {
                            Header = header,
                            Title = ReportTexts.BirthdayTitle,
                            FilterLines = [.. new[] { ReportTexts.RangeLine(ReportTexts.BirthdayLabel, query.FromDate, query.ToDate), ReportTexts.SearchLine(query.Search) }.OfType<string>()],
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
                AppLogger.LogError(logger, ex, ParishLogMessages.MemberReportFailed, ReportTexts.BirthdayTitle, userContext.ParishId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        /// <summary>
        /// Returns the birthday report as an Excel workbook.
        /// </summary>
        /// <remarks>
        /// Purpose: The Export To Excel button of the Birthday Report.
        /// Request Flow: MemberReportController.ExportBirthdays() -> MemberReportService.ExportBirthdaysAsync() -> IMemberReportRepository.GetBirthdaysAsync(), IReportRepository.GetHeaderAsync().
        /// Validation Details: ReportRangeQueryDTOValidator ran before the action; the request must carry a user.
        /// Business Logic: Reads the first ReportLimits.ExportRowsMax rows (the paging of the request is ignored); more matching rows are refused; the sheet holds the
        /// letterhead, the title, the filters, the typed rows and the "Printed On ... By ..." line (ExcelListWriter).
        /// Repository Interaction: Calls IMemberReportRepository.GetBirthdaysAsync() and IReportRepository.GetHeaderAsync().
        /// Response Details: Success with a FileDownloadResult (.xlsx); UnAuthorized; UnprocessableEntity (too many rows); NotFound (the parish is gone); InternalServerError (logged).
        /// </remarks>
        /// <param name="query">The range, the search and the sort.</param>
        /// <returns>ResultArgs containing the file.</returns>
        public async Task<ResultArgs> ExportBirthdaysAsync(ReportRangeQueryDTO query)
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
                    var page = await repository.GetBirthdaysAsync(query);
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
                            SheetName = ReportTexts.BirthdayTitle,
                            TitleLines = ReportTexts.TitleLines(header, ReportTexts.BirthdayTitle, [ReportTexts.RangeLine(ReportTexts.BirthdayLabel, query.FromDate, query.ToDate), ReportTexts.SearchLine(query.Search)]),
                            Columns =
                            [
                                new ExcelListColumn { Header = ReportTexts.IdHeader },
                                new ExcelListColumn { Header = ReportTexts.MemberNameHeader },
                                new ExcelListColumn { Header = ReportTexts.FamilyNameHeader },
                                new ExcelListColumn { Header = ReportTexts.DateOfBirthHeader, Kind = ExcelListValueKind.Date },
                                new ExcelListColumn { Header = ReportTexts.MobileHeader },
                                new ExcelListColumn { Header = ReportTexts.EmailHeader }
                            ],
                            Rows = [.. page.Items.Select(row => (IReadOnlyList<object?>)[row.Code, row.FullName, row.FamilyName, row.DateOfBirth, row.Mobile, row.Email])],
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
                AppLogger.LogError(logger, ex, ParishLogMessages.MemberReportFailed, ReportTexts.BirthdayTitle, userContext.ParishId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        /// <summary>
        /// Returns one page of the registered member report.
        /// </summary>
        /// <remarks>
        /// Purpose: The Member Statistics grid (feature 74).
        /// Request Flow: MemberReportController.GetRegisteredMembers() -> MemberReportService.GetRegisteredMembersAsync() -> IMemberReportRepository.GetRegisteredMembersAsync().
        /// Validation Details: ReportRangeQueryDTOValidator ran before the action; the request must carry a user.
        /// Business Logic: Passes the query on as given.
        /// Repository Interaction: Calls IMemberReportRepository.GetRegisteredMembersAsync().
        /// Response Details: Success with "Data Retrieved Successfully." and the page; UnAuthorized; InternalServerError (logged).
        /// </remarks>
        /// <param name="query">The range, the paging, the search and the sort.</param>
        /// <returns>ResultArgs containing the page.</returns>
        public async Task<ResultArgs> GetRegisteredMembersAsync(ReportRangeQueryDTO query)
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
                    result.ResultData = await repository.GetRegisteredMembersAsync(query);
                    result.StatusCode = ErrorCodes.Success;
                    result.StatusMessage = ErrorMessages.DataRetrievedSuccessfully;
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, ParishLogMessages.MemberReportFailed, ReportTexts.RegisteredMembersTitle, userContext.ParishId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        /// <summary>
        /// Returns the registered member report ready to print.
        /// </summary>
        /// <remarks>
        /// Purpose: The print page of the Member Statistics report.
        /// Request Flow: MemberReportController.PrintRegisteredMembers() -> MemberReportService.PrintRegisteredMembersAsync() -> IMemberReportRepository.GetRegisteredMembersAsync(), IReportRepository.GetHeaderAsync().
        /// Validation Details: ReportRangeQueryDTOValidator ran before the action; the request must carry a user.
        /// Business Logic: As PrintBirthdaysAsync: at most ReportLimits.PrintRowsMax rows with the letterhead.
        /// Repository Interaction: Calls IMemberReportRepository.GetRegisteredMembersAsync() and IReportRepository.GetHeaderAsync().
        /// Response Details: Success with a ReportPrintResult; UnAuthorized; UnprocessableEntity (too many rows); NotFound (the parish is gone); InternalServerError (logged).
        /// </remarks>
        /// <param name="query">The range, the search and the sort.</param>
        /// <returns>ResultArgs containing the print data.</returns>
        public async Task<ResultArgs> PrintRegisteredMembersAsync(ReportRangeQueryDTO query)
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
                    var page = await repository.GetRegisteredMembersAsync(query);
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

                        result.ResultData = new ReportPrintResult<MemberListReportResult>
                        {
                            Header = header,
                            Title = ReportTexts.RegisteredMembersTitle,
                            FilterLines = [.. new[] { ReportTexts.RangeLine(ReportTexts.RegisteredOnHeader, query.FromDate, query.ToDate), ReportTexts.SearchLine(query.Search) }.OfType<string>()],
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
                AppLogger.LogError(logger, ex, ParishLogMessages.MemberReportFailed, ReportTexts.RegisteredMembersTitle, userContext.ParishId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        /// <summary>
        /// Returns the registered member report as an Excel workbook.
        /// </summary>
        /// <remarks>
        /// Purpose: The Export To Excel button of the Member Statistics report.
        /// Request Flow: MemberReportController.ExportRegisteredMembers() -> MemberReportService.ExportRegisteredMembersAsync() -> IMemberReportRepository.GetRegisteredMembersAsync(), IReportRepository.GetHeaderAsync().
        /// Validation Details: ReportRangeQueryDTOValidator ran before the action; the request must carry a user.
        /// Business Logic: As ExportBirthdaysAsync: at most ReportLimits.ExportRowsMax rows written by ExcelListWriter.
        /// Repository Interaction: Calls IMemberReportRepository.GetRegisteredMembersAsync() and IReportRepository.GetHeaderAsync().
        /// Response Details: Success with a FileDownloadResult (.xlsx); UnAuthorized; UnprocessableEntity (too many rows); NotFound (the parish is gone); InternalServerError (logged).
        /// </remarks>
        /// <param name="query">The range, the search and the sort.</param>
        /// <returns>ResultArgs containing the file.</returns>
        public async Task<ResultArgs> ExportRegisteredMembersAsync(ReportRangeQueryDTO query)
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
                    var page = await repository.GetRegisteredMembersAsync(query);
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
                            SheetName = ReportTexts.RegisteredMembersTitle,
                            TitleLines = ReportTexts.TitleLines(header, ReportTexts.RegisteredMembersTitle, [ReportTexts.RangeLine(ReportTexts.RegisteredOnHeader, query.FromDate, query.ToDate), ReportTexts.SearchLine(query.Search)]),
                            Columns =
                            [
                                new ExcelListColumn { Header = ReportTexts.IdHeader },
                                new ExcelListColumn { Header = ReportTexts.MemberNameHeader },
                                new ExcelListColumn { Header = ReportTexts.FamilyNameHeader },
                                new ExcelListColumn { Header = ReportTexts.EmailHeader },
                                new ExcelListColumn { Header = ReportTexts.MobileHeader },
                                new ExcelListColumn { Header = ReportTexts.DateOfBirthHeader, Kind = ExcelListValueKind.Date },
                                new ExcelListColumn { Header = ReportTexts.RegisteredOnHeader, Kind = ExcelListValueKind.DateTime },
                                new ExcelListColumn { Header = ReportTexts.CityHeader },
                                new ExcelListColumn { Header = ReportTexts.StatusHeader }
                            ],
                            Rows = [.. page.Items.Select(row => (IReadOnlyList<object?>)[row.Code, row.FullName, row.FamilyName, row.Email, row.Mobile, row.DateOfBirth, row.RegisteredOn, row.City, CommonMethods.GetActiveStatus(row.IsActive)])],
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
                AppLogger.LogError(logger, ex, ParishLogMessages.MemberReportFailed, ReportTexts.RegisteredMembersTitle, userContext.ParishId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        /// <summary>
        /// Returns one page of the parish member report.
        /// </summary>
        /// <remarks>
        /// Purpose: The Parish Member report grid (feature 96).
        /// Request Flow: MemberReportController.GetParishMembers() -> MemberReportService.GetParishMembersAsync() -> IMemberReportRepository.GetParishMembersAsync().
        /// Validation Details: ParishMemberReportQueryDTOValidator ran before the action; the request must carry a user.
        /// Business Logic: Passes the query on as given (a null filter means all).
        /// Repository Interaction: Calls IMemberReportRepository.GetParishMembersAsync().
        /// Response Details: Success with "Data Retrieved Successfully." and the page; UnAuthorized; InternalServerError (logged).
        /// </remarks>
        /// <param name="query">The filters, the paging, the search and the sort.</param>
        /// <returns>ResultArgs containing the page.</returns>
        public async Task<ResultArgs> GetParishMembersAsync(ParishMemberReportQueryDTO query)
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
                    result.ResultData = await repository.GetParishMembersAsync(query);
                    result.StatusCode = ErrorCodes.Success;
                    result.StatusMessage = ErrorMessages.DataRetrievedSuccessfully;
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, ParishLogMessages.MemberReportFailed, ReportTexts.ParishMembersTitle, userContext.ParishId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        /// <summary>
        /// Returns the parish member report ready to print.
        /// </summary>
        /// <remarks>
        /// Purpose: The print page of the Parish Member report.
        /// Request Flow: MemberReportController.PrintParishMembers() -> MemberReportService.PrintParishMembersAsync() -> IMemberReportRepository.GetParishMembersAsync(), IReportRepository.GetHeaderAsync().
        /// Validation Details: ParishMemberReportQueryDTOValidator ran before the action; the request must carry a user.
        /// Business Logic: As PrintBirthdaysAsync: at most ReportLimits.PrintRowsMax rows with the letterhead; the filter lines name every filter (All when not applied).
        /// Repository Interaction: Calls IMemberReportRepository.GetParishMembersAsync() and IReportRepository.GetHeaderAsync().
        /// Response Details: Success with a ReportPrintResult; UnAuthorized; UnprocessableEntity (too many rows); NotFound (the parish is gone); InternalServerError (logged).
        /// </remarks>
        /// <param name="query">The filters, the search and the sort.</param>
        /// <returns>ResultArgs containing the print data.</returns>
        public async Task<ResultArgs> PrintParishMembersAsync(ParishMemberReportQueryDTO query)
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
                    var page = await repository.GetParishMembersAsync(query);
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

                        result.ResultData = new ReportPrintResult<MemberListReportResult>
                        {
                            Header = header,
                            Title = ReportTexts.ParishMembersTitle,
                            FilterLines =
                            [
                                .. new[]
                                {
                                    ReportTexts.RangeLine(ReportTexts.RegisteredOnHeader, query.FromDate, query.ToDate),
                                    ReportTexts.RangeLine(ReportTexts.DateOfBirthHeader, query.BirthFromDate, query.BirthToDate),
                                    ReportTexts.ChoiceLine(ReportTexts.GenderHeader, ReportTexts.GenderText(query.Gender)),
                                    ReportTexts.ChoiceLine(ReportTexts.MaritalStatusHeader, ReportTexts.MaritalStatusText(query.MaritalStatus)),
                                    ReportTexts.SearchLine(query.Search)
                                }.OfType<string>()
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
                AppLogger.LogError(logger, ex, ParishLogMessages.MemberReportFailed, ReportTexts.ParishMembersTitle, userContext.ParishId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        /// <summary>
        /// Returns the parish member report as an Excel workbook.
        /// </summary>
        /// <remarks>
        /// Purpose: The Export To Excel button of the Parish Member report.
        /// Request Flow: MemberReportController.ExportParishMembers() -> MemberReportService.ExportParishMembersAsync() -> IMemberReportRepository.GetParishMembersAsync(), IReportRepository.GetHeaderAsync().
        /// Validation Details: ParishMemberReportQueryDTOValidator ran before the action; the request must carry a user.
        /// Business Logic: As ExportBirthdaysAsync: at most ReportLimits.ExportRowsMax rows written by ExcelListWriter.
        /// Repository Interaction: Calls IMemberReportRepository.GetParishMembersAsync() and IReportRepository.GetHeaderAsync().
        /// Response Details: Success with a FileDownloadResult (.xlsx); UnAuthorized; UnprocessableEntity (too many rows); NotFound (the parish is gone); InternalServerError (logged).
        /// </remarks>
        /// <param name="query">The filters, the search and the sort.</param>
        /// <returns>ResultArgs containing the file.</returns>
        public async Task<ResultArgs> ExportParishMembersAsync(ParishMemberReportQueryDTO query)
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
                    var page = await repository.GetParishMembersAsync(query);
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
                            SheetName = ReportTexts.ParishMembersTitle,
                            TitleLines = ReportTexts.TitleLines(header, ReportTexts.ParishMembersTitle,
                            [
                                ReportTexts.RangeLine(ReportTexts.RegisteredOnHeader, query.FromDate, query.ToDate),
                                ReportTexts.RangeLine(ReportTexts.DateOfBirthHeader, query.BirthFromDate, query.BirthToDate),
                                ReportTexts.ChoiceLine(ReportTexts.GenderHeader, ReportTexts.GenderText(query.Gender)),
                                ReportTexts.ChoiceLine(ReportTexts.MaritalStatusHeader, ReportTexts.MaritalStatusText(query.MaritalStatus)),
                                ReportTexts.SearchLine(query.Search)
                            ]),
                            Columns =
                            [
                                new ExcelListColumn { Header = ReportTexts.IdHeader },
                                new ExcelListColumn { Header = ReportTexts.MemberNameHeader },
                                new ExcelListColumn { Header = ReportTexts.FamilyNameHeader },
                                new ExcelListColumn { Header = ReportTexts.GenderHeader },
                                new ExcelListColumn { Header = ReportTexts.MaritalStatusHeader },
                                new ExcelListColumn { Header = ReportTexts.EmailHeader },
                                new ExcelListColumn { Header = ReportTexts.MobileHeader },
                                new ExcelListColumn { Header = ReportTexts.DateOfBirthHeader, Kind = ExcelListValueKind.Date },
                                new ExcelListColumn { Header = ReportTexts.RegisteredOnHeader, Kind = ExcelListValueKind.DateTime },
                                new ExcelListColumn { Header = ReportTexts.CityHeader },
                                new ExcelListColumn { Header = ReportTexts.StatusHeader }
                            ],
                            Rows =
                            [
                                .. page.Items.Select(row => (IReadOnlyList<object?>)[row.Code, row.FullName, row.FamilyName, ReportTexts.GenderText(row.Gender), ReportTexts.MaritalStatusText(row.MaritalStatus), row.Email, row.Mobile, row.DateOfBirth, row.RegisteredOn, row.City, CommonMethods.GetActiveStatus(row.IsActive)])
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
                AppLogger.LogError(logger, ex, ParishLogMessages.MemberReportFailed, ReportTexts.ParishMembersTitle, userContext.ParishId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        /// <summary>
        /// Returns one page of the member notes report.
        /// </summary>
        /// <remarks>
        /// Purpose: The Member Notes grid (feature 77).
        /// Request Flow: MemberReportController.GetMemberNotes() -> MemberReportService.GetMemberNotesAsync() -> IMemberReportRepository.GetMemberNotesAsync().
        /// Validation Details: ReportRangeQueryDTOValidator ran before the action; the request must carry a user.
        /// Business Logic: Passes the query on as given.
        /// Repository Interaction: Calls IMemberReportRepository.GetMemberNotesAsync().
        /// Response Details: Success with "Data Retrieved Successfully." and the page; UnAuthorized; InternalServerError (logged).
        /// </remarks>
        /// <param name="query">The range, the paging, the search and the sort.</param>
        /// <returns>ResultArgs containing the page.</returns>
        public async Task<ResultArgs> GetMemberNotesAsync(ReportRangeQueryDTO query)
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
                    result.ResultData = await repository.GetMemberNotesAsync(query);
                    result.StatusCode = ErrorCodes.Success;
                    result.StatusMessage = ErrorMessages.DataRetrievedSuccessfully;
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, ParishLogMessages.MemberReportFailed, ReportTexts.MemberNotesTitle, userContext.ParishId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        /// <summary>
        /// Returns the member notes report ready to print.
        /// </summary>
        /// <remarks>
        /// Purpose: The print page of the Member Notes report.
        /// Request Flow: MemberReportController.PrintMemberNotes() -> MemberReportService.PrintMemberNotesAsync() -> IMemberReportRepository.GetMemberNotesAsync(), IReportRepository.GetHeaderAsync().
        /// Validation Details: ReportRangeQueryDTOValidator ran before the action; the request must carry a user.
        /// Business Logic: As PrintBirthdaysAsync: at most ReportLimits.PrintRowsMax rows with the letterhead.
        /// Repository Interaction: Calls IMemberReportRepository.GetMemberNotesAsync() and IReportRepository.GetHeaderAsync().
        /// Response Details: Success with a ReportPrintResult; UnAuthorized; UnprocessableEntity (too many rows); NotFound (the parish is gone); InternalServerError (logged).
        /// </remarks>
        /// <param name="query">The range, the search and the sort.</param>
        /// <returns>ResultArgs containing the print data.</returns>
        public async Task<ResultArgs> PrintMemberNotesAsync(ReportRangeQueryDTO query)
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
                    var page = await repository.GetMemberNotesAsync(query);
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

                        result.ResultData = new ReportPrintResult<MemberNoteReportResult>
                        {
                            Header = header,
                            Title = ReportTexts.MemberNotesTitle,
                            FilterLines = [.. new[] { ReportTexts.RangeLine(ReportTexts.NoteDateHeader, query.FromDate, query.ToDate), ReportTexts.SearchLine(query.Search) }.OfType<string>()],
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
                AppLogger.LogError(logger, ex, ParishLogMessages.MemberReportFailed, ReportTexts.MemberNotesTitle, userContext.ParishId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        /// <summary>
        /// Returns the member notes report as an Excel workbook.
        /// </summary>
        /// <remarks>
        /// Purpose: The Export To Excel button of the Member Notes report.
        /// Request Flow: MemberReportController.ExportMemberNotes() -> MemberReportService.ExportMemberNotesAsync() -> IMemberReportRepository.GetMemberNotesAsync(), IReportRepository.GetHeaderAsync().
        /// Validation Details: ReportRangeQueryDTOValidator ran before the action; the request must carry a user.
        /// Business Logic: As ExportBirthdaysAsync: at most ReportLimits.ExportRowsMax rows written by ExcelListWriter (the whole note text in its cell).
        /// Repository Interaction: Calls IMemberReportRepository.GetMemberNotesAsync() and IReportRepository.GetHeaderAsync().
        /// Response Details: Success with a FileDownloadResult (.xlsx); UnAuthorized; UnprocessableEntity (too many rows); NotFound (the parish is gone); InternalServerError (logged).
        /// </remarks>
        /// <param name="query">The range, the search and the sort.</param>
        /// <returns>ResultArgs containing the file.</returns>
        public async Task<ResultArgs> ExportMemberNotesAsync(ReportRangeQueryDTO query)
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
                    var page = await repository.GetMemberNotesAsync(query);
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
                            SheetName = ReportTexts.MemberNotesTitle,
                            TitleLines = ReportTexts.TitleLines(header, ReportTexts.MemberNotesTitle, [ReportTexts.RangeLine(ReportTexts.NoteDateHeader, query.FromDate, query.ToDate), ReportTexts.SearchLine(query.Search)]),
                            Columns =
                            [
                                new ExcelListColumn { Header = ReportTexts.IdHeader },
                                new ExcelListColumn { Header = ReportTexts.MemberNameHeader },
                                new ExcelListColumn { Header = ReportTexts.EmailHeader },
                                new ExcelListColumn { Header = ReportTexts.MobileHeader },
                                new ExcelListColumn { Header = ReportTexts.NoteDateHeader, Kind = ExcelListValueKind.Date },
                                new ExcelListColumn { Header = ReportTexts.TitleHeader },
                                new ExcelListColumn { Header = ReportTexts.NotesHeader }
                            ],
                            Rows = [.. page.Items.Select(row => (IReadOnlyList<object?>)[row.Code, row.FullName, row.Email, row.Mobile, row.NoteDate, row.Title, row.Notes])],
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
                AppLogger.LogError(logger, ex, ParishLogMessages.MemberReportFailed, ReportTexts.MemberNotesTitle, userContext.ParishId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        #endregion GET Methods
    }
}
