namespace CatholicConnect.JobPortal.Application.Services.Report
{
    /// <summary>
    /// The three poster reports (phase JP9, PHASE.md B3 to B6, D9-9 to D9-14).
    /// Service Responsibility:
    /// - Owns the ResultArgs of the report pages and the exports and maps every ReportStatus code of usp_Report_Manage to a catalog message (-1 404 "Job not
    ///   found.", -2 403, -3 422, -4 422 "Too many rows to export. Narrow the filters."). The procedure re-reads the unit from the token's account.
    /// - Builds the workbook of an export with ExcelListWriter (Parish phase 13, D11 exception): the unit name, the title and the filters in words, Title Case
    ///   headers, typed dates (UTC, "(UTC)" in the header) and numbers, text as inline strings (a value starting with "=" is never a formula), the footer. A
    ///   minor is never named in a file ("An applicant", Under 18 Yes, no e-mail) and a withdrawn application has no e-mail (D9-10).
    /// - Logs each export at Information with the account id, the report kind and the row count only (D9-14); never a name, an e-mail or a filter value.
    /// </summary>
    public class ReportService(IReportRepository repository, UserContextData userContext, ILogger<ReportService> logger): IReportService
    {
        #region GET Methods

        /// <summary>
        /// Returns one page of the Job Report.
        /// </summary>
        /// <remarks>
        /// Purpose: The Job Report tab of Reports (B3).
        /// Request Flow: ReportController.GetJobReport() -> ReportService.GetJobReportAsync() -> IReportRepository.GetJobReportAsync(query, false).
        /// Validation Details: JobReportQueryDTOValidator ran before the action (state 1 to 4, posted dates in order, search up to 100 characters, page size 1 to 50,
        /// sort "1" to "4").
        /// Response Details: Success with "Data retrieved successfully." and the page; Forbidden; UnprocessableEntity "Some filters are not valid. Check them and
        /// try again."; InternalServerError (logged).
        /// </remarks>
        /// <param name="query">The search, the filters, the sort and the paging.</param>
        /// <returns>ResultArgs with a PagedResult of JobReportRowResult, or the refusal.</returns>
        public async Task<ResultArgs> GetJobReportAsync(JobReportQueryDTO query)
        {
            ArgumentNullException.ThrowIfNull(query);
            var result = new ResultArgs();
            try
            {
                var read = await repository.GetJobReportAsync(query, false);
                (result.StatusCode, result.StatusMessage) = (ReportStatus)read.Result switch
                {
                    ReportStatus.Done when read.Data is not null => (ErrorCodes.Success, ErrorMessages.DataRetrievedSuccessfully),
                    ReportStatus.JobNotFound => (ErrorCodes.NotFound, JobPortalMessages.JobNotFound),
                    ReportStatus.NotAllowed => (ErrorCodes.Forbidden, JobPortalMessages.PosterOnly),
                    ReportStatus.Invalid => (ErrorCodes.UnprocessableEntity, ReportMessages.ReportFilterInvalid),
                    ReportStatus.Done or ReportStatus.TooManyRows => (ErrorCodes.InternalServerError, ErrorMessages.InternalServerError),
                    _ => (ErrorCodes.InternalServerError, ErrorMessages.InternalServerError)
                };
                result.ResultData = result.StatusCode == ErrorCodes.Success && read.Data is not null
                    ? new PagedResult<JobReportRowResult> { Items = read.Data, TotalCount = read.TotalCount, PageNumber = query.PageNumber, PageSize = query.PageSize }
                    : null;
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, ReportLogMessages.ReportFailed, (int)ReportKind.Job, userContext.UserId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        /// <summary>
        /// Returns the Job Report of the same filter as an Excel workbook.
        /// </summary>
        /// <remarks>
        /// Purpose: Export To Excel on the Job Report tab (B3, D9-11, D9-12).
        /// Request Flow: ReportController.ExportJobReport() -> ReportService.ExportJobReportAsync() -> IReportRepository.GetJobReportAsync(query, true),
        /// IReportRepository.GetUnitNameAsync().
        /// Validation Details: JobReportQueryDTOValidator ran before the action; the page is ignored.
        /// Business Logic: Every matching row in the report's sort order, at most ReportLimits.ExportMaxRows (the procedure counts first and reads no row above
        /// it); the workbook JobReport.xlsx holds no personal data, so the title search is written as typed (a job title is not personal, review decision S1).
        /// Response Details: Success with a FileDownloadResult; UnprocessableEntity "Too many rows to export. Narrow the filters." or the filter text; Forbidden;
        /// InternalServerError (logged).
        /// </remarks>
        /// <param name="query">The search, the filters and the sort (the page is ignored).</param>
        /// <returns>ResultArgs with a FileDownloadResult, or the refusal.</returns>
        public async Task<ResultArgs> ExportJobReportAsync(JobReportQueryDTO query)
        {
            ArgumentNullException.ThrowIfNull(query);
            var result = new ResultArgs();
            try
            {
                var read = await repository.GetJobReportAsync(query, true);
                (result.StatusCode, result.StatusMessage) = (ReportStatus)read.Result switch
                {
                    ReportStatus.Done when read.Data is not null => (ErrorCodes.Success, ErrorMessages.DataRetrievedSuccessfully),
                    ReportStatus.JobNotFound => (ErrorCodes.NotFound, JobPortalMessages.JobNotFound),
                    ReportStatus.NotAllowed => (ErrorCodes.Forbidden, JobPortalMessages.PosterOnly),
                    ReportStatus.Invalid => (ErrorCodes.UnprocessableEntity, ReportMessages.ReportFilterInvalid),
                    ReportStatus.TooManyRows => (ErrorCodes.UnprocessableEntity, ReportMessages.ReportTooManyRows),
                    ReportStatus.Done => (ErrorCodes.InternalServerError, ErrorMessages.InternalServerError),
                    _ => (ErrorCodes.InternalServerError, ErrorMessages.InternalServerError)
                };
                string? unitName = result.StatusCode == ErrorCodes.Success ? await repository.GetUnitNameAsync() : null;
                if (result.StatusCode == ErrorCodes.Success && unitName is null)
                {
                    (result.StatusCode, result.StatusMessage) = (ErrorCodes.Forbidden, JobPortalMessages.PosterOnly);
                }

                if (result.StatusCode == ErrorCodes.Success && read.Data is not null)
                {
                    List<string> filters = [];
                    if (!string.IsNullOrWhiteSpace(query.Search))
                    {
                        filters.Add(string.Format(CultureInfo.InvariantCulture, ReportTexts.FilterPart, ReportTexts.Search, ConversionHelper.TrimSqlWhitespace(query.Search)));
                    }

                    if (query.State.HasValue)
                    {
                        filters.Add(string.Format(CultureInfo.InvariantCulture, ReportTexts.FilterPart, ReportTexts.State, ReportTexts.StateWords.GetValueOrDefault(query.State.Value, string.Empty)));
                    }

                    if (query.PostedFrom.HasValue)
                    {
                        filters.Add(string.Format(CultureInfo.InvariantCulture, ReportTexts.FilterPart, ReportTexts.PostedFrom, ConversionHelper.FormatDate(query.PostedFrom)));
                    }

                    if (query.PostedTo.HasValue)
                    {
                        filters.Add(string.Format(CultureInfo.InvariantCulture, ReportTexts.FilterPart, ReportTexts.PostedTo, ConversionHelper.FormatDate(query.PostedTo)));
                    }

                    var person = userContext.UserDetails.FirstOrDefault();
                    var definition = new ExcelListDefinition
                    {
                        SheetName = ReportTexts.SheetName,
                        TitleLines = [unitName, ReportTexts.JobReportTitle, filters.Count == 0 ? ReportTexts.NoFilters : string.Format(CultureInfo.InvariantCulture, ReportTexts.FiltersLine, string.Join(ReportTexts.FilterSeparator, filters))],
                        Columns =
                        [
                            new ExcelListColumn { Header = ReportTexts.JobTitle },
                            new ExcelListColumn { Header = ReportTexts.HiringFor },
                            new ExcelListColumn { Header = ReportTexts.State },
                            new ExcelListColumn { Header = ReportTexts.PublishedOn, Kind = ExcelListValueKind.Date },
                            new ExcelListColumn { Header = ReportTexts.ClosingDate, Kind = ExcelListValueKind.Date },
                            new ExcelListColumn { Header = ReportTexts.Openings, Kind = ExcelListValueKind.Number },
                            new ExcelListColumn { Header = ReportTexts.Applied, Kind = ExcelListValueKind.Number },
                            new ExcelListColumn { Header = ReportTexts.Shortlisted, Kind = ExcelListValueKind.Number },
                            new ExcelListColumn { Header = ReportTexts.Selected, Kind = ExcelListValueKind.Number },
                            new ExcelListColumn { Header = ReportTexts.NotSelected, Kind = ExcelListValueKind.Number },
                            new ExcelListColumn { Header = ReportTexts.Withdrawn, Kind = ExcelListValueKind.Number },
                            new ExcelListColumn { Header = ReportTexts.TotalApplications, Kind = ExcelListValueKind.Number },
                            new ExcelListColumn { Header = ReportTexts.NotViewed, Kind = ExcelListValueKind.Number },
                            new ExcelListColumn { Header = ReportTexts.Interviews, Kind = ExcelListValueKind.Number },
                            new ExcelListColumn { Header = ReportTexts.Invitations, Kind = ExcelListValueKind.Number },
                            new ExcelListColumn { Header = ReportTexts.WebsiteClicks, Kind = ExcelListValueKind.Number },
                            new ExcelListColumn { Header = ReportTexts.WebsiteApplied, Kind = ExcelListValueKind.Number }
                        ],
                        Rows = [.. read.Data.Select(row => (IReadOnlyList<object?>)[row.Title, row.HiringName, ReportTexts.StateWords.GetValueOrDefault(row.State, string.Empty), row.PublishAt, row.ClosingDate,
                            row.Openings, row.Applied, row.Shortlisted, row.Selected, row.NotSelected, row.Withdrawn, row.Total, row.NotViewed, row.InterviewCount, row.InvitationCount, row.WebsiteClicks, row.WebsiteApplied])],
                        FooterLine = string.Format(CultureInfo.InvariantCulture, ReportTexts.Footer, ConversionHelper.FormatDateTime(DateTime.UtcNow), string.Join(' ', new[] { person?.FirstName, person?.LastName }.Where(part => !string.IsNullOrWhiteSpace(part))))
                    };
                    result.ResultData = new FileDownloadResult { Content = ExcelListWriter.Build(definition), ContentType = ExcelWorkbookHelper.ContentType, FileName = ReportTexts.JobReportFileName };
                    AppLogger.LogInformation(logger, null, ReportLogMessages.ReportExported, userContext.UserId, (int)ReportKind.Job, read.Data.Count);
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, ReportLogMessages.ReportFailed, (int)ReportKind.Job, userContext.UserId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
                result.ResultData = null;
            }

            return result;
        }

        /// <summary>
        /// Returns one page of the Applicant Report.
        /// </summary>
        /// <remarks>
        /// Purpose: The Applicant Report tab of Reports (B4).
        /// Request Flow: ReportController.GetApplicantReport() -> ReportService.GetApplicantReportAsync() -> IReportRepository.GetApplicantReportAsync(query, false).
        /// Validation Details: ApplicantReportQueryDTOValidator ran before the action (job id above 0, status 1 to 5, applied dates in order, search up to 100
        /// characters, page size 1 to 50, sort "1" to "4").
        /// Business Logic: The page names the applicants with the Under 18 tag, as Applicants does; it has no e-mail.
        /// Response Details: Success with "Data retrieved successfully." and the page; NotFound "Job not found."; Forbidden; UnprocessableEntity; InternalServerError
        /// (logged).
        /// </remarks>
        /// <param name="query">The job, the filters, the search, the sort and the paging.</param>
        /// <returns>ResultArgs with a PagedResult of ApplicantReportRowResult, or the refusal.</returns>
        public async Task<ResultArgs> GetApplicantReportAsync(ApplicantReportQueryDTO query)
        {
            ArgumentNullException.ThrowIfNull(query);
            var result = new ResultArgs();
            try
            {
                var read = await repository.GetApplicantReportAsync(query, false);
                (result.StatusCode, result.StatusMessage) = (ReportStatus)read.Result switch
                {
                    ReportStatus.Done when read.Data is not null => (ErrorCodes.Success, ErrorMessages.DataRetrievedSuccessfully),
                    ReportStatus.JobNotFound => (ErrorCodes.NotFound, JobPortalMessages.JobNotFound),
                    ReportStatus.NotAllowed => (ErrorCodes.Forbidden, JobPortalMessages.PosterOnly),
                    ReportStatus.Invalid => (ErrorCodes.UnprocessableEntity, ReportMessages.ReportFilterInvalid),
                    ReportStatus.Done or ReportStatus.TooManyRows => (ErrorCodes.InternalServerError, ErrorMessages.InternalServerError),
                    _ => (ErrorCodes.InternalServerError, ErrorMessages.InternalServerError)
                };
                result.ResultData = result.StatusCode == ErrorCodes.Success && read.Data is not null
                    ? new PagedResult<ApplicantReportRowResult> { Items = [.. read.Data.Select(row => (ApplicantReportRowResult)row)], TotalCount = read.TotalCount, PageNumber = query.PageNumber, PageSize = query.PageSize }
                    : null;
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, ReportLogMessages.ReportFailed, (int)ReportKind.Applicant, userContext.UserId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        /// <summary>
        /// Returns the Applicant Report of the same filter as an Excel workbook.
        /// </summary>
        /// <remarks>
        /// Purpose: Export To Excel on the Applicant Report tab (B4, D9-10 to D9-12).
        /// Request Flow: ReportController.ExportApplicantReport() -> ReportService.ExportApplicantReportAsync() -> IReportRepository.GetApplicantReportAsync(query,
        /// true), IReportRepository.GetUnitNameAsync().
        /// Validation Details: ApplicantReportQueryDTOValidator ran before the action; the page is ignored.
        /// Business Logic: A minor's row (the live rule) reads "An applicant", Under 18 Yes and no e-mail, and stays so the counts match the screen; the e-mail is
        /// written only for an adult whose application is not withdrawn, from what the person sent (D9-10.5); never a note, message, cover letter, answer, file
        /// name or birth date. A name search is written as "Search By Name: Yes", never the searched text (part of a person's name, review fix S1); in a
        /// name-sorted export the procedure places the minors after the adults (script 794), so the order does not reveal a hidden name.
        /// Response Details: Success with a FileDownloadResult (ApplicantReport.xlsx); NotFound; UnprocessableEntity (too many rows or a filter); Forbidden;
        /// InternalServerError (logged).
        /// </remarks>
        /// <param name="query">The job, the filters, the search and the sort (the page is ignored).</param>
        /// <returns>ResultArgs with a FileDownloadResult, or the refusal.</returns>
        public async Task<ResultArgs> ExportApplicantReportAsync(ApplicantReportQueryDTO query)
        {
            ArgumentNullException.ThrowIfNull(query);
            var result = new ResultArgs();
            try
            {
                var read = await repository.GetApplicantReportAsync(query, true);
                (result.StatusCode, result.StatusMessage) = (ReportStatus)read.Result switch
                {
                    ReportStatus.Done when read.Data is not null => (ErrorCodes.Success, ErrorMessages.DataRetrievedSuccessfully),
                    ReportStatus.JobNotFound => (ErrorCodes.NotFound, JobPortalMessages.JobNotFound),
                    ReportStatus.NotAllowed => (ErrorCodes.Forbidden, JobPortalMessages.PosterOnly),
                    ReportStatus.Invalid => (ErrorCodes.UnprocessableEntity, ReportMessages.ReportFilterInvalid),
                    ReportStatus.TooManyRows => (ErrorCodes.UnprocessableEntity, ReportMessages.ReportTooManyRows),
                    ReportStatus.Done => (ErrorCodes.InternalServerError, ErrorMessages.InternalServerError),
                    _ => (ErrorCodes.InternalServerError, ErrorMessages.InternalServerError)
                };
                string? unitName = result.StatusCode == ErrorCodes.Success ? await repository.GetUnitNameAsync() : null;
                if (result.StatusCode == ErrorCodes.Success && unitName is null)
                {
                    (result.StatusCode, result.StatusMessage) = (ErrorCodes.Forbidden, JobPortalMessages.PosterOnly);
                }

                if (result.StatusCode == ErrorCodes.Success && read.Data is not null)
                {
                    List<string> filters = [];
                    if (query.JobId.HasValue)
                    {
                        filters.Add(string.Format(CultureInfo.InvariantCulture, ReportTexts.FilterPart, ReportTexts.Job, read.Data.FirstOrDefault()?.JobTitle ?? ConversionHelper.ToText(query.JobId.Value)));
                    }

                    if (query.Status.HasValue)
                    {
                        filters.Add(string.Format(CultureInfo.InvariantCulture, ReportTexts.FilterPart, ReportTexts.Status, ReportTexts.ApplicationStatusWords.GetValueOrDefault(query.Status.Value, string.Empty)));
                    }

                    if (query.AppliedFrom.HasValue)
                    {
                        filters.Add(string.Format(CultureInfo.InvariantCulture, ReportTexts.FilterPart, ReportTexts.AppliedFrom, ConversionHelper.FormatDate(query.AppliedFrom)));
                    }

                    if (query.AppliedTo.HasValue)
                    {
                        filters.Add(string.Format(CultureInfo.InvariantCulture, ReportTexts.FilterPart, ReportTexts.AppliedTo, ConversionHelper.FormatDate(query.AppliedTo)));
                    }

                    if (query.NotQualified.HasValue)
                    {
                        filters.Add(string.Format(CultureInfo.InvariantCulture, ReportTexts.FilterPart, ReportTexts.NotQualified, query.NotQualified.Value ? ReportTexts.Yes : ReportTexts.No));
                    }

                    if (!string.IsNullOrWhiteSpace(query.Search))
                    {
                        filters.Add(ReportTexts.SearchByNameUsed);
                    }

                    var person = userContext.UserDetails.FirstOrDefault();
                    var definition = new ExcelListDefinition
                    {
                        SheetName = ReportTexts.SheetName,
                        TitleLines = [unitName, ReportTexts.ApplicantReportTitle, filters.Count == 0 ? ReportTexts.NoFilters : string.Format(CultureInfo.InvariantCulture, ReportTexts.FiltersLine, string.Join(ReportTexts.FilterSeparator, filters))],
                        Columns =
                        [
                            new ExcelListColumn { Header = ReportTexts.Applicant },
                            new ExcelListColumn { Header = ReportTexts.UnderAge },
                            new ExcelListColumn { Header = ReportTexts.Email },
                            new ExcelListColumn { Header = ReportTexts.JobTitle },
                            new ExcelListColumn { Header = ReportTexts.HiringFor },
                            new ExcelListColumn { Header = ReportTexts.AppliedOn, Kind = ExcelListValueKind.DateTime },
                            new ExcelListColumn { Header = ReportTexts.Status },
                            new ExcelListColumn { Header = ReportTexts.StatusChanged, Kind = ExcelListValueKind.DateTime },
                            new ExcelListColumn { Header = ReportTexts.ViewedOn, Kind = ExcelListValueKind.DateTime },
                            new ExcelListColumn { Header = ReportTexts.NotQualified },
                            new ExcelListColumn { Header = ReportTexts.Interviews, Kind = ExcelListValueKind.Number },
                            new ExcelListColumn { Header = ReportTexts.NextInterview, Kind = ExcelListValueKind.DateTime },
                            new ExcelListColumn { Header = ReportTexts.Invited }
                        ],
                        Rows = [.. read.Data.Select(row => (IReadOnlyList<object?>)[row.IsUnderAge || row.ApplicantName is null ? JobPortalMessages.NoticeApplicantFallback : row.ApplicantName,
                            row.IsUnderAge ? ReportTexts.Yes : ReportTexts.No, row.IsUnderAge || row.Status == (int)ApplicationStatus.Withdrawn ? null : row.Email, row.JobTitle, row.HiringName, row.AppliedAt,
                            ReportTexts.ApplicationStatusWords.GetValueOrDefault(row.Status, string.Empty), row.StatusChangedAt, row.FirstViewedAt, row.IsNotQualified ? ReportTexts.Yes : ReportTexts.No,
                            row.InterviewCount, row.Status == (int)ApplicationStatus.Withdrawn ? null : row.NextInterviewAt, row.FromInvitation ? ReportTexts.Yes : ReportTexts.No])],
                        FooterLine = string.Format(CultureInfo.InvariantCulture, ReportTexts.Footer, ConversionHelper.FormatDateTime(DateTime.UtcNow), string.Join(' ', new[] { person?.FirstName, person?.LastName }.Where(part => !string.IsNullOrWhiteSpace(part))))
                    };
                    result.ResultData = new FileDownloadResult { Content = ExcelListWriter.Build(definition), ContentType = ExcelWorkbookHelper.ContentType, FileName = ReportTexts.ApplicantReportFileName };
                    AppLogger.LogInformation(logger, null, ReportLogMessages.ReportExported, userContext.UserId, (int)ReportKind.Applicant, read.Data.Count);
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, ReportLogMessages.ReportFailed, (int)ReportKind.Applicant, userContext.UserId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
                result.ResultData = null;
            }

            return result;
        }

        /// <summary>
        /// Returns one page of the Interview Report.
        /// </summary>
        /// <remarks>
        /// Purpose: The Interview Report tab of Reports (B5).
        /// Request Flow: ReportController.GetInterviewReport() -> ReportService.GetInterviewReportAsync() -> IReportRepository.GetInterviewReportAsync(query, false).
        /// Validation Details: InterviewReportQueryDTOValidator ran before the action (start dates required, in order, at most 366 days apart; job id above 0;
        /// status 1 to 4; mode 1 to 3; page size 1 to 50; sort "1" to "3").
        /// Response Details: Success with "Data retrieved successfully." and the page; NotFound "Job not found."; Forbidden; UnprocessableEntity; InternalServerError
        /// (logged).
        /// </remarks>
        /// <param name="query">The start dates, the filters, the sort and the paging.</param>
        /// <returns>ResultArgs with a PagedResult of InterviewReportRowResult, or the refusal.</returns>
        public async Task<ResultArgs> GetInterviewReportAsync(InterviewReportQueryDTO query)
        {
            ArgumentNullException.ThrowIfNull(query);
            var result = new ResultArgs();
            try
            {
                var read = await repository.GetInterviewReportAsync(query, false);
                (result.StatusCode, result.StatusMessage) = (ReportStatus)read.Result switch
                {
                    ReportStatus.Done when read.Data is not null => (ErrorCodes.Success, ErrorMessages.DataRetrievedSuccessfully),
                    ReportStatus.JobNotFound => (ErrorCodes.NotFound, JobPortalMessages.JobNotFound),
                    ReportStatus.NotAllowed => (ErrorCodes.Forbidden, JobPortalMessages.PosterOnly),
                    ReportStatus.Invalid => (ErrorCodes.UnprocessableEntity, ReportMessages.ReportFilterInvalid),
                    ReportStatus.Done or ReportStatus.TooManyRows => (ErrorCodes.InternalServerError, ErrorMessages.InternalServerError),
                    _ => (ErrorCodes.InternalServerError, ErrorMessages.InternalServerError)
                };
                result.ResultData = result.StatusCode == ErrorCodes.Success && read.Data is not null
                    ? new PagedResult<InterviewReportRowResult> { Items = read.Data, TotalCount = read.TotalCount, PageNumber = query.PageNumber, PageSize = query.PageSize }
                    : null;
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, ReportLogMessages.ReportFailed, (int)ReportKind.Interview, userContext.UserId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        /// <summary>
        /// Returns the Interview Report of the same filter as an Excel workbook.
        /// </summary>
        /// <remarks>
        /// Purpose: Export To Excel on the Interview Report tab (B5, D9-12, D9-13).
        /// Request Flow: ReportController.ExportInterviewReport() -> ReportService.ExportInterviewReportAsync() -> IReportRepository.GetInterviewReportAsync(query,
        /// true), IReportRepository.GetUnitNameAsync().
        /// Validation Details: InterviewReportQueryDTOValidator ran before the action; the page is ignored.
        /// Business Logic: Starts are written in UTC with the interview's time zone in its own column; a minor reads "An applicant" (and, sorted by name, comes
        /// after the adults: script 794); never the place, the meeting link or a note. The report has no search, so no searched text reaches the file.
        /// Response Details: Success with a FileDownloadResult (InterviewReport.xlsx); NotFound; UnprocessableEntity (too many rows or a filter); Forbidden;
        /// InternalServerError (logged).
        /// </remarks>
        /// <param name="query">The start dates, the filters and the sort (the page is ignored).</param>
        /// <returns>ResultArgs with a FileDownloadResult, or the refusal.</returns>
        public async Task<ResultArgs> ExportInterviewReportAsync(InterviewReportQueryDTO query)
        {
            ArgumentNullException.ThrowIfNull(query);
            var result = new ResultArgs();
            try
            {
                var read = await repository.GetInterviewReportAsync(query, true);
                (result.StatusCode, result.StatusMessage) = (ReportStatus)read.Result switch
                {
                    ReportStatus.Done when read.Data is not null => (ErrorCodes.Success, ErrorMessages.DataRetrievedSuccessfully),
                    ReportStatus.JobNotFound => (ErrorCodes.NotFound, JobPortalMessages.JobNotFound),
                    ReportStatus.NotAllowed => (ErrorCodes.Forbidden, JobPortalMessages.PosterOnly),
                    ReportStatus.Invalid => (ErrorCodes.UnprocessableEntity, ReportMessages.ReportFilterInvalid),
                    ReportStatus.TooManyRows => (ErrorCodes.UnprocessableEntity, ReportMessages.ReportTooManyRows),
                    ReportStatus.Done => (ErrorCodes.InternalServerError, ErrorMessages.InternalServerError),
                    _ => (ErrorCodes.InternalServerError, ErrorMessages.InternalServerError)
                };
                string? unitName = result.StatusCode == ErrorCodes.Success ? await repository.GetUnitNameAsync() : null;
                if (result.StatusCode == ErrorCodes.Success && unitName is null)
                {
                    (result.StatusCode, result.StatusMessage) = (ErrorCodes.Forbidden, JobPortalMessages.PosterOnly);
                }

                if (result.StatusCode == ErrorCodes.Success && read.Data is not null)
                {
                    List<string> filters =
                    [
                        string.Format(CultureInfo.InvariantCulture, ReportTexts.FilterPart, ReportTexts.StartsFrom, ConversionHelper.FormatDate(query.StartsFrom)),
                        string.Format(CultureInfo.InvariantCulture, ReportTexts.FilterPart, ReportTexts.StartsTo, ConversionHelper.FormatDate(query.StartsTo))
                    ];
                    if (query.JobId.HasValue)
                    {
                        filters.Add(string.Format(CultureInfo.InvariantCulture, ReportTexts.FilterPart, ReportTexts.Job, read.Data.FirstOrDefault()?.JobTitle ?? ConversionHelper.ToText(query.JobId.Value)));
                    }

                    if (query.Status.HasValue)
                    {
                        filters.Add(string.Format(CultureInfo.InvariantCulture, ReportTexts.FilterPart, ReportTexts.Status, ReportTexts.InterviewStatusWords.GetValueOrDefault(query.Status.Value, string.Empty)));
                    }

                    if (query.Mode.HasValue)
                    {
                        filters.Add(string.Format(CultureInfo.InvariantCulture, ReportTexts.FilterPart, ReportTexts.Mode, ReportTexts.ModeWords.GetValueOrDefault(query.Mode.Value, string.Empty)));
                    }

                    var person = userContext.UserDetails.FirstOrDefault();
                    var definition = new ExcelListDefinition
                    {
                        SheetName = ReportTexts.SheetName,
                        TitleLines = [unitName, ReportTexts.InterviewReportTitle, string.Format(CultureInfo.InvariantCulture, ReportTexts.FiltersLine, string.Join(ReportTexts.FilterSeparator, filters))],
                        Columns =
                        [
                            new ExcelListColumn { Header = ReportTexts.Starts, Kind = ExcelListValueKind.DateTime },
                            new ExcelListColumn { Header = ReportTexts.TimeZone },
                            new ExcelListColumn { Header = ReportTexts.Length, Kind = ExcelListValueKind.Number },
                            new ExcelListColumn { Header = ReportTexts.Mode },
                            new ExcelListColumn { Header = ReportTexts.Status },
                            new ExcelListColumn { Header = ReportTexts.Applicant },
                            new ExcelListColumn { Header = ReportTexts.UnderAge },
                            new ExcelListColumn { Header = ReportTexts.JobTitle },
                            new ExcelListColumn { Header = ReportTexts.ProposedBy },
                            new ExcelListColumn { Header = ReportTexts.ProposedOn, Kind = ExcelListValueKind.DateTime },
                            new ExcelListColumn { Header = ReportTexts.AnsweredOn, Kind = ExcelListValueKind.DateTime }
                        ],
                        Rows = [.. read.Data.Select(row => (IReadOnlyList<object?>)[row.StartsAt, row.TimeZoneId, row.DurationMinutes, ReportTexts.ModeWords.GetValueOrDefault(row.Mode, string.Empty),
                            ReportTexts.InterviewStatusWords.GetValueOrDefault(row.Status, string.Empty), row.IsUnderAge || row.ApplicantName is null ? JobPortalMessages.NoticeApplicantFallback : row.ApplicantName,
                            row.IsUnderAge ? ReportTexts.Yes : ReportTexts.No, row.JobTitle, row.ProposedByName, row.ProposedAt, row.AnsweredAt])],
                        FooterLine = string.Format(CultureInfo.InvariantCulture, ReportTexts.Footer, ConversionHelper.FormatDateTime(DateTime.UtcNow), string.Join(' ', new[] { person?.FirstName, person?.LastName }.Where(part => !string.IsNullOrWhiteSpace(part))))
                    };
                    result.ResultData = new FileDownloadResult { Content = ExcelListWriter.Build(definition), ContentType = ExcelWorkbookHelper.ContentType, FileName = ReportTexts.InterviewReportFileName };
                    AppLogger.LogInformation(logger, null, ReportLogMessages.ReportExported, userContext.UserId, (int)ReportKind.Interview, read.Data.Count);
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, ReportLogMessages.ReportFailed, (int)ReportKind.Interview, userContext.UserId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
                result.ResultData = null;
            }

            return result;
        }

        #endregion GET Methods
    }
}
