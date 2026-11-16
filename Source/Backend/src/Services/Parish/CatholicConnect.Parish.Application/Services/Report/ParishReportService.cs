namespace CatholicConnect.Parish.Application.Services.Report
{
    /// <summary>
    /// Business-logic implementation of IParishReportService for the Parish microservice.
    /// Service Responsibility:
    /// - Owns the ResultArgs response of the family statistics, the ministry members report and the parish ministries report and logs failures; the parish is
    ///   the token's.
    /// - Print and Export follow decision P74 (ReportLimits.PrintRowsMax and ReportLimits.ExportRowsMax rows, 422 above them); the family statistics have at
    ///   most twelve rows.
    /// </summary>
    public class ParishReportService(IParishReportRepository repository, IReportRepository reportRepository, IFileHandlerService fileHandler, UserContextData userContext, ILogger<ParishReportService> logger): IParishReportService
    {
        #region GET Methods

        /// <summary>
        /// Returns the lists of the family statistics filters.
        /// </summary>
        /// <remarks>
        /// Purpose: The Year and Parish Or Mission Parish selects of the Family Statistics (feature 73).
        /// Request Flow: ParishReportController.GetFamilyStatisticsOptions() -> ParishReportService.GetFamilyStatisticsOptionsAsync() -> IParishReportRepository.GetFamilyStatisticsOptionsAsync().
        /// Validation Details: The request must carry a user.
        /// Business Logic: None beyond the repository.
        /// Repository Interaction: Calls IParishReportRepository.GetFamilyStatisticsOptionsAsync().
        /// Response Details: Success with "Data Retrieved Successfully." and the lists; UnAuthorized; InternalServerError (logged).
        /// </remarks>
        /// <returns>ResultArgs containing the years and the churches.</returns>
        public async Task<ResultArgs> GetFamilyStatisticsOptionsAsync()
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
                    result.ResultData = await repository.GetFamilyStatisticsOptionsAsync();
                    result.StatusCode = ErrorCodes.Success;
                    result.StatusMessage = ErrorMessages.DataRetrievedSuccessfully;
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, ParishLogMessages.FamilyStatisticsOptionsFailed, userContext.ParishId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        /// <summary>
        /// Returns the family statistics of a year.
        /// </summary>
        /// <remarks>
        /// Purpose: The Family Statistics grid and chart (feature 73).
        /// Request Flow: ParishReportController.GetFamilyStatistics() -> ParishReportService.GetFamilyStatisticsAsync() -> IParishReportRepository.GetFamilyStatisticsAsync().
        /// Validation Details: FamilyStatisticsQueryDTOValidator ran before the action (the year in range, the church an identifier); the request must carry a user.
        /// Business Logic: A church that is neither the parish nor one of its mission parishes is refused.
        /// Repository Interaction: Calls IParishReportRepository.GetFamilyStatisticsAsync().
        /// Response Details: Success with the statistics; UnAuthorized; UnprocessableEntity (the church is not of the parish); InternalServerError (logged).
        /// </remarks>
        /// <param name="query">The year and the church.</param>
        /// <returns>ResultArgs containing the statistics.</returns>
        public async Task<ResultArgs> GetFamilyStatisticsAsync(FamilyStatisticsQueryDTO query)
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
                    var statistics = await repository.GetFamilyStatisticsAsync(query);
                    if (statistics is null)
                    {
                        result.StatusCode = ErrorCodes.UnprocessableEntity;
                        result.StatusMessage = ParishMessages.FamilyMissionParishInvalid;
                    }
                    else
                    {
                        result.ResultData = statistics;
                        result.StatusCode = ErrorCodes.Success;
                        result.StatusMessage = ErrorMessages.DataRetrievedSuccessfully;
                    }
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, ParishLogMessages.FamilyStatisticsFailed, query.Year, userContext.ParishId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        /// <summary>
        /// Returns the family statistics of a year ready to print.
        /// </summary>
        /// <remarks>
        /// Purpose: The print page of the Family Statistics.
        /// Request Flow: ParishReportController.PrintFamilyStatistics() -> ParishReportService.PrintFamilyStatisticsAsync() -> IParishReportRepository.GetFamilyStatisticsAsync(), IReportRepository.GetHeaderAsync().
        /// Validation Details: FamilyStatisticsQueryDTOValidator ran before the action; the request must carry a user.
        /// Business Logic: The months with the letterhead and the logo (a missing logo file is logged); the filter lines name the year and the church.
        /// Repository Interaction: Calls IParishReportRepository.GetFamilyStatisticsAsync() and IReportRepository.GetHeaderAsync().
        /// Response Details: Success with a ReportPrintResult; UnAuthorized; UnprocessableEntity (the church is not of the parish); NotFound (the parish is gone);
        /// InternalServerError (logged).
        /// </remarks>
        /// <param name="query">The year and the church.</param>
        /// <returns>ResultArgs containing the print data.</returns>
        public async Task<ResultArgs> PrintFamilyStatisticsAsync(FamilyStatisticsQueryDTO query)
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
                    var statistics = await repository.GetFamilyStatisticsAsync(query);
                    var header = statistics is null ? null : await reportRepository.GetHeaderAsync();
                    if (statistics is null)
                    {
                        result.StatusCode = ErrorCodes.UnprocessableEntity;
                        result.StatusMessage = ParishMessages.FamilyMissionParishInvalid;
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

                        result.ResultData = new ReportPrintResult<FamilyStatisticsMonthResult>
                        {
                            Header = header,
                            Title = ReportTexts.FamilyStatisticsTitle,
                            FilterLines = [ReportTexts.YearLine(query.Year), ReportTexts.ChoiceLine(ReportTexts.ChurchLabel, statistics.ChurchName)],
                            Rows = statistics.Months,
                            TotalCount = statistics.Months.Count,
                            PrintedOn = DateTime.UtcNow
                        };
                        result.StatusCode = ErrorCodes.Success;
                        result.StatusMessage = ErrorMessages.DataRetrievedSuccessfully;
                    }
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, ParishLogMessages.FamilyStatisticsFailed, query.Year, userContext.ParishId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        /// <summary>
        /// Returns the family statistics of a year as an Excel workbook.
        /// </summary>
        /// <remarks>
        /// Purpose: The Export To Excel button of the Family Statistics.
        /// Request Flow: ParishReportController.ExportFamilyStatistics() -> ParishReportService.ExportFamilyStatisticsAsync() -> IParishReportRepository.GetFamilyStatisticsAsync(), IReportRepository.GetHeaderAsync().
        /// Validation Details: FamilyStatisticsQueryDTOValidator ran before the action; the request must carry a user.
        /// Business Logic: One row per month (the month name, then the five counts as numbers), under the letterhead and the filter lines.
        /// Repository Interaction: Calls IParishReportRepository.GetFamilyStatisticsAsync() and IReportRepository.GetHeaderAsync().
        /// Response Details: Success with a FileDownloadResult (.xlsx); UnAuthorized; UnprocessableEntity (the church is not of the parish); NotFound (the parish is
        /// gone); InternalServerError (logged).
        /// </remarks>
        /// <param name="query">The year and the church.</param>
        /// <returns>ResultArgs containing the file.</returns>
        public async Task<ResultArgs> ExportFamilyStatisticsAsync(FamilyStatisticsQueryDTO query)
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
                    var statistics = await repository.GetFamilyStatisticsAsync(query);
                    var header = statistics is null ? null : await reportRepository.GetHeaderAsync();
                    if (statistics is null)
                    {
                        result.StatusCode = ErrorCodes.UnprocessableEntity;
                        result.StatusMessage = ParishMessages.FamilyMissionParishInvalid;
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
                            SheetName = ReportTexts.FamilyStatisticsTitle,
                            TitleLines = ReportTexts.TitleLines(header, ReportTexts.FamilyStatisticsTitle, [ReportTexts.YearLine(query.Year), ReportTexts.ChoiceLine(ReportTexts.ChurchLabel, statistics.ChurchName)]),
                            Columns =
                            [
                                new ExcelListColumn { Header = ReportTexts.MonthHeader },
                                new ExcelListColumn { Header = ReportTexts.NewFamiliesHeader, Kind = ExcelListValueKind.Number },
                                new ExcelListColumn { Header = ReportTexts.ActiveFamiliesHeader, Kind = ExcelListValueKind.Number },
                                new ExcelListColumn { Header = ReportTexts.InactiveFamiliesHeader, Kind = ExcelListValueKind.Number },
                                new ExcelListColumn { Header = ReportTexts.DeletedFamiliesHeader, Kind = ExcelListValueKind.Number },
                                new ExcelListColumn { Header = ReportTexts.TransferredFamiliesHeader, Kind = ExcelListValueKind.Number }
                            ],
                            Rows = [.. statistics.Months.Select(row => (IReadOnlyList<object?>)[ConversionHelper.FormatMonthName(row.MonthNumber), row.NewFamilies, row.ActiveFamilies, row.InactiveFamilies, row.DeletedFamilies, row.TransferredFamilies])],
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
                AppLogger.LogError(logger, ex, ParishLogMessages.FamilyStatisticsFailed, query.Year, userContext.ParishId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        /// <summary>
        /// Returns the ministries of a kind for the ministry members report.
        /// </summary>
        /// <remarks>
        /// Purpose: The Ministry select of the ministry members report (feature 95).
        /// Request Flow: ParishReportController.GetMinistryOptions() -> ParishReportService.GetMinistryOptionsAsync() -> IParishReportRepository.GetMinistryOptionsAsync().
        /// Validation Details: The kind is checked by the controller's enum binding and the service (an unknown kind is refused); the request must carry a user.
        /// Business Logic: The live ministries of the kind, by name.
        /// Repository Interaction: Calls IParishReportRepository.GetMinistryOptionsAsync().
        /// Response Details: Success with the ministries; UnAuthorized; BadRequest (unknown kind); InternalServerError (logged).
        /// </remarks>
        /// <param name="kind">The ministry kind.</param>
        /// <returns>ResultArgs containing the ministries.</returns>
        public async Task<ResultArgs> GetMinistryOptionsAsync(MinistryKind kind)
        {
            var result = new ResultArgs();
            try
            {
                if (userContext.UserId <= 0)
                {
                    result.StatusCode = ErrorCodes.UnAuthorized;
                    result.StatusMessage = ErrorMessages.UnAuthorized;
                }
                else if (!Enum.IsDefined(kind))
                {
                    result.StatusCode = ErrorCodes.BadRequest;
                    result.StatusMessage = ParishMessages.ReportMinistryKindInvalid;
                }
                else
                {
                    result.ResultData = await repository.GetMinistryOptionsAsync(kind);
                    result.StatusCode = ErrorCodes.Success;
                    result.StatusMessage = ErrorMessages.DataRetrievedSuccessfully;
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, ParishLogMessages.MinistryReportFailed, ReportTexts.MinistryMembersTitle, userContext.ParishId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        /// <summary>
        /// Returns one page of the ministry members report.
        /// </summary>
        /// <remarks>
        /// Purpose: The ministry members report grid (feature 95, the legacy "Tags", which listed every parish's association members).
        /// Request Flow: ParishReportController.GetMinistryMembers() -> ParishReportService.GetMinistryMembersAsync() -> IParishReportRepository.GetMinistryMembersAsync().
        /// Validation Details: MinistryMemberReportQueryDTOValidator ran before the action (a known kind, the ministry an identifier, the paging); the request must
        /// carry a user.
        /// Business Logic: Passes the query on as given; a ministry of another parish lists nothing.
        /// Repository Interaction: Calls IParishReportRepository.GetMinistryMembersAsync().
        /// Response Details: Success with "Data Retrieved Successfully." and the page; UnAuthorized; InternalServerError (logged).
        /// </remarks>
        /// <param name="query">The kind, the ministry, the paging, the search and the sort.</param>
        /// <returns>ResultArgs containing the page.</returns>
        public async Task<ResultArgs> GetMinistryMembersAsync(MinistryMemberReportQueryDTO query)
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
                    result.ResultData = await repository.GetMinistryMembersAsync(query);
                    result.StatusCode = ErrorCodes.Success;
                    result.StatusMessage = ErrorMessages.DataRetrievedSuccessfully;
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, ParishLogMessages.MinistryReportFailed, ReportTexts.MinistryMembersTitle, userContext.ParishId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        /// <summary>
        /// Returns the ministry members report ready to print.
        /// </summary>
        /// <remarks>
        /// Purpose: The print page of the ministry members report.
        /// Request Flow: ParishReportController.PrintMinistryMembers() -> ParishReportService.PrintMinistryMembersAsync() -> IParishReportRepository.GetMinistryMembersAsync(), GetMinistryOptionsAsync(), IReportRepository.GetHeaderAsync().
        /// Validation Details: MinistryMemberReportQueryDTOValidator ran before the action; the request must carry a user.
        /// Business Logic: Reads the first ReportLimits.PrintRowsMax rows (the paging of the request is ignored); more matching rows are refused; a chosen ministry
        /// that is not a live ministry of the kind in the parish is not found; the filter lines name the kind, the ministry and the search.
        /// Repository Interaction: Calls IParishReportRepository.GetMinistryMembersAsync(), IParishReportRepository.GetMinistryOptionsAsync() (with a ministry) and
        /// IReportRepository.GetHeaderAsync().
        /// Response Details: Success with a ReportPrintResult; UnAuthorized; UnprocessableEntity (too many rows); NotFound (the ministry or the parish); InternalServerError (logged).
        /// </remarks>
        /// <param name="query">The kind, the ministry, the search and the sort.</param>
        /// <returns>ResultArgs containing the print data.</returns>
        public async Task<ResultArgs> PrintMinistryMembersAsync(MinistryMemberReportQueryDTO query)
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
                    var page = await repository.GetMinistryMembersAsync(query);
                    bool tooMany = page.TotalCount > ReportLimits.PrintRowsMax;
                    string? ministryName = tooMany || query.MinistryId is null ? null : (await repository.GetMinistryOptionsAsync(query.Kind)).Find(ministry => ministry.Id == query.MinistryId)?.Name;
                    bool ministryMissing = query.MinistryId is not null && ministryName is null;
                    var header = tooMany || ministryMissing ? null : await reportRepository.GetHeaderAsync();
                    if (tooMany)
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

                        result.ResultData = new ReportPrintResult<MinistryMemberReportResult>
                        {
                            Header = header,
                            Title = ReportTexts.MinistryMembersTitle,
                            FilterLines = [.. new[] { ReportTexts.ChoiceLine(ReportTexts.MinistryTypeLabel, ReportTexts.MinistryKindText(query.Kind)), ReportTexts.ChoiceLine(ReportTexts.MinistryLabel, ministryName), ReportTexts.SearchLine(query.Search) }.OfType<string>()],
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
                AppLogger.LogError(logger, ex, ParishLogMessages.MinistryReportFailed, ReportTexts.MinistryMembersTitle, userContext.ParishId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        /// <summary>
        /// Returns the ministry members report as an Excel workbook.
        /// </summary>
        /// <remarks>
        /// Purpose: The Export To Excel button of the ministry members report.
        /// Request Flow: ParishReportController.ExportMinistryMembers() -> ParishReportService.ExportMinistryMembersAsync() -> IParishReportRepository.GetMinistryMembersAsync(), GetMinistryOptionsAsync(), IReportRepository.GetHeaderAsync().
        /// Validation Details: MinistryMemberReportQueryDTOValidator ran before the action; the request must carry a user.
        /// Business Logic: Reads the first ReportLimits.ExportRowsMax rows; more matching rows are refused; a chosen ministry that is not a live ministry of the
        /// kind in the parish is not found; the columns are the ministry, the person, the person type, the role, the dates of joining and exit and the status.
        /// Repository Interaction: Calls IParishReportRepository.GetMinistryMembersAsync(), IParishReportRepository.GetMinistryOptionsAsync() (with a ministry) and
        /// IReportRepository.GetHeaderAsync().
        /// Response Details: Success with a FileDownloadResult (.xlsx); UnAuthorized; UnprocessableEntity (too many rows); NotFound (the ministry or the parish);
        /// InternalServerError (logged).
        /// </remarks>
        /// <param name="query">The kind, the ministry, the search and the sort.</param>
        /// <returns>ResultArgs containing the file.</returns>
        public async Task<ResultArgs> ExportMinistryMembersAsync(MinistryMemberReportQueryDTO query)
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
                    var page = await repository.GetMinistryMembersAsync(query);
                    bool tooMany = page.TotalCount > ReportLimits.ExportRowsMax;
                    string? ministryName = tooMany || query.MinistryId is null ? null : (await repository.GetMinistryOptionsAsync(query.Kind)).Find(ministry => ministry.Id == query.MinistryId)?.Name;
                    bool ministryMissing = query.MinistryId is not null && ministryName is null;
                    var header = tooMany || ministryMissing ? null : await reportRepository.GetHeaderAsync();
                    if (tooMany)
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
                            SheetName = ReportTexts.MinistryMembersTitle,
                            TitleLines = ReportTexts.TitleLines(header, ReportTexts.MinistryMembersTitle, [ReportTexts.ChoiceLine(ReportTexts.MinistryTypeLabel, ReportTexts.MinistryKindText(query.Kind)), ReportTexts.ChoiceLine(ReportTexts.MinistryLabel, ministryName), ReportTexts.SearchLine(query.Search)]),
                            Columns =
                            [
                                new ExcelListColumn { Header = ReportTexts.MinistryNameHeader },
                                new ExcelListColumn { Header = ReportTexts.NameHeader },
                                new ExcelListColumn { Header = ReportTexts.PersonTypeHeader },
                                new ExcelListColumn { Header = ReportTexts.RoleHeader },
                                new ExcelListColumn { Header = ReportTexts.DateOfJoiningHeader, Kind = ExcelListValueKind.Date },
                                new ExcelListColumn { Header = ReportTexts.DateOfExitHeader, Kind = ExcelListValueKind.Date },
                                new ExcelListColumn { Header = ReportTexts.StatusHeader }
                            ],
                            Rows = [.. page.Items.Select(row => (IReadOnlyList<object?>)[row.MinistryName, row.PersonName, row.PersonTypeName, row.ManagementRoleName, row.DateFrom, row.DateTo, ReportTexts.MinistryMemberStatusText(row.Status)])],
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
                AppLogger.LogError(logger, ex, ParishLogMessages.MinistryReportFailed, ReportTexts.MinistryMembersTitle, userContext.ParishId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        /// <summary>
        /// Returns one page of the parish ministries report.
        /// </summary>
        /// <remarks>
        /// Purpose: The Parish Ministries grid (feature 97).
        /// Request Flow: ParishReportController.GetMinistries() -> ParishReportService.GetMinistriesAsync() -> IParishReportRepository.GetMinistriesAsync().
        /// Validation Details: MinistryReportQueryDTOValidator ran before the action (a known kind when given, the paging); the request must carry a user.
        /// Business Logic: Passes the query on as given.
        /// Repository Interaction: Calls IParishReportRepository.GetMinistriesAsync().
        /// Response Details: Success with "Data Retrieved Successfully." and the page; UnAuthorized; InternalServerError (logged).
        /// </remarks>
        /// <param name="query">The kind, the paging, the search and the sort.</param>
        /// <returns>ResultArgs containing the page.</returns>
        public async Task<ResultArgs> GetMinistriesAsync(MinistryReportQueryDTO query)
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
                    result.ResultData = await repository.GetMinistriesAsync(query);
                    result.StatusCode = ErrorCodes.Success;
                    result.StatusMessage = ErrorMessages.DataRetrievedSuccessfully;
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, ParishLogMessages.MinistryReportFailed, ReportTexts.ParishMinistriesTitle, userContext.ParishId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        /// <summary>
        /// Returns the parish ministries report ready to print.
        /// </summary>
        /// <remarks>
        /// Purpose: The print page of the Parish Ministries report.
        /// Request Flow: ParishReportController.PrintMinistries() -> ParishReportService.PrintMinistriesAsync() -> IParishReportRepository.GetMinistriesAsync(), IReportRepository.GetHeaderAsync().
        /// Validation Details: MinistryReportQueryDTOValidator ran before the action; the request must carry a user.
        /// Business Logic: Reads the first ReportLimits.PrintRowsMax rows (the paging of the request is ignored); more matching rows are refused; the filter lines
        /// name the kind (or all) and the search.
        /// Repository Interaction: Calls IParishReportRepository.GetMinistriesAsync() and IReportRepository.GetHeaderAsync().
        /// Response Details: Success with a ReportPrintResult; UnAuthorized; UnprocessableEntity (too many rows); NotFound (the parish is gone); InternalServerError (logged).
        /// </remarks>
        /// <param name="query">The kind, the search and the sort.</param>
        /// <returns>ResultArgs containing the print data.</returns>
        public async Task<ResultArgs> PrintMinistriesAsync(MinistryReportQueryDTO query)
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
                    var page = await repository.GetMinistriesAsync(query);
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

                        result.ResultData = new ReportPrintResult<MinistryReportResult>
                        {
                            Header = header,
                            Title = ReportTexts.ParishMinistriesTitle,
                            FilterLines = [.. new[] { ReportTexts.ChoiceLine(ReportTexts.MinistryTypeLabel, query.Kind is null ? null : ReportTexts.MinistryKindText(query.Kind.Value)), ReportTexts.SearchLine(query.Search) }.OfType<string>()],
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
                AppLogger.LogError(logger, ex, ParishLogMessages.MinistryReportFailed, ReportTexts.ParishMinistriesTitle, userContext.ParishId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        /// <summary>
        /// Returns the parish ministries report as an Excel workbook.
        /// </summary>
        /// <remarks>
        /// Purpose: The Export To Excel button of the Parish Ministries report.
        /// Request Flow: ParishReportController.ExportMinistries() -> ParishReportService.ExportMinistriesAsync() -> IParishReportRepository.GetMinistriesAsync(), IReportRepository.GetHeaderAsync().
        /// Validation Details: MinistryReportQueryDTOValidator ran before the action; the request must carry a user.
        /// Business Logic: Reads the first ReportLimits.ExportRowsMax rows; more matching rows are refused; the columns are the kind, the name, the heads, the
        /// establishment date, the status and the active member count.
        /// Repository Interaction: Calls IParishReportRepository.GetMinistriesAsync() and IReportRepository.GetHeaderAsync().
        /// Response Details: Success with a FileDownloadResult (.xlsx); UnAuthorized; UnprocessableEntity (too many rows); NotFound (the parish is gone);
        /// InternalServerError (logged).
        /// </remarks>
        /// <param name="query">The kind, the search and the sort.</param>
        /// <returns>ResultArgs containing the file.</returns>
        public async Task<ResultArgs> ExportMinistriesAsync(MinistryReportQueryDTO query)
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
                    var page = await repository.GetMinistriesAsync(query);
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
                            SheetName = ReportTexts.ParishMinistriesTitle,
                            TitleLines = ReportTexts.TitleLines(header, ReportTexts.ParishMinistriesTitle, [ReportTexts.ChoiceLine(ReportTexts.MinistryTypeLabel, query.Kind is null ? null : ReportTexts.MinistryKindText(query.Kind.Value)), ReportTexts.SearchLine(query.Search)]),
                            Columns =
                            [
                                new ExcelListColumn { Header = ReportTexts.MinistryTypeHeader },
                                new ExcelListColumn { Header = ReportTexts.MinistryNameHeader },
                                new ExcelListColumn { Header = ReportTexts.MinistryHeadHeader },
                                new ExcelListColumn { Header = ReportTexts.DateEstablishedHeader, Kind = ExcelListValueKind.Date },
                                new ExcelListColumn { Header = ReportTexts.StatusHeader },
                                new ExcelListColumn { Header = ReportTexts.ActiveMembersHeader, Kind = ExcelListValueKind.Number }
                            ],
                            Rows = [.. page.Items.Select(row => (IReadOnlyList<object?>)[ReportTexts.MinistryKindText(row.Kind), row.Name, row.DirectorNames, row.EstablishedOn, CommonMethods.GetActiveStatus(row.IsActive), row.ActiveMemberCount])],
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
                AppLogger.LogError(logger, ex, ParishLogMessages.MinistryReportFailed, ReportTexts.ParishMinistriesTitle, userContext.ParishId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        #endregion GET Methods
    }
}
