namespace CatholicConnect.Parish.Application.Services.Report
{
    /// <summary>
    /// Business-logic implementation of IDirectoryReportService for the Parish microservice.
    /// Service Responsibility:
    /// - Owns the ResultArgs response of the member directory and logs failures; the parish is the token's.
    /// - Print and Export follow decision P74 (ReportLimits.PrintRowsMax and ReportLimits.ExportRowsMax rows, 422 above them); the columns of the export follow the
    ///   directory type.
    /// </summary>
    public class DirectoryReportService(IDirectoryReportRepository repository, IReportRepository reportRepository, IFileHandlerService fileHandler, UserContextData userContext, ILogger<DirectoryReportService> logger): IDirectoryReportService
    {
        #region GET Methods

        /// <summary>
        /// Returns one page of a directory type.
        /// </summary>
        /// <remarks>
        /// Purpose: The Member Directory grid (feature 76).
        /// Request Flow: DirectoryReportController.GetDirectory() -> DirectoryReportService.GetDirectoryAsync() -> IDirectoryReportRepository.GetDirectoryAsync().
        /// Validation Details: DirectoryQueryDTOValidator ran before the action (a known type, the paging); the request must carry a user.
        /// Business Logic: Passes the query on as given.
        /// Repository Interaction: Calls IDirectoryReportRepository.GetDirectoryAsync().
        /// Response Details: Success with "Data Retrieved Successfully." and the page; UnAuthorized; InternalServerError (logged).
        /// </remarks>
        /// <param name="query">The type, the paging, the search and the sort.</param>
        /// <returns>ResultArgs containing the page.</returns>
        public async Task<ResultArgs> GetDirectoryAsync(DirectoryQueryDTO query)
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
                    result.ResultData = await repository.GetDirectoryAsync(query);
                    result.StatusCode = ErrorCodes.Success;
                    result.StatusMessage = ErrorMessages.DataRetrievedSuccessfully;
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, ParishLogMessages.DirectoryReportFailed, query.Type, userContext.ParishId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        /// <summary>
        /// Returns a directory type ready to print.
        /// </summary>
        /// <remarks>
        /// Purpose: The print page of the Member Directory.
        /// Request Flow: DirectoryReportController.PrintDirectory() -> DirectoryReportService.PrintDirectoryAsync() -> IDirectoryReportRepository.GetDirectoryAsync(), IReportRepository.GetHeaderAsync().
        /// Validation Details: DirectoryQueryDTOValidator ran before the action; the request must carry a user.
        /// Business Logic: Reads the first ReportLimits.PrintRowsMax rows (the paging of the request is ignored); more matching rows are refused; the letterhead and
        /// the logo are added (a missing logo file is logged); the title is the name of the type.
        /// Repository Interaction: Calls IDirectoryReportRepository.GetDirectoryAsync() and IReportRepository.GetHeaderAsync().
        /// Response Details: Success with a ReportPrintResult; UnAuthorized; UnprocessableEntity (too many rows); NotFound (the parish is gone); InternalServerError (logged).
        /// </remarks>
        /// <param name="query">The type, the search and the sort.</param>
        /// <returns>ResultArgs containing the print data.</returns>
        public async Task<ResultArgs> PrintDirectoryAsync(DirectoryQueryDTO query)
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
                    var page = await repository.GetDirectoryAsync(query);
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

                        result.ResultData = new ReportPrintResult<DirectoryEntryResult>
                        {
                            Header = header,
                            Title = ReportTexts.DirectoryTitle(query.Type),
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
                AppLogger.LogError(logger, ex, ParishLogMessages.DirectoryReportFailed, query.Type, userContext.ParishId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        /// <summary>
        /// Returns a directory type as an Excel workbook.
        /// </summary>
        /// <remarks>
        /// Purpose: The Export To Excel button of the Member Directory.
        /// Request Flow: DirectoryReportController.ExportDirectory() -> DirectoryReportService.ExportDirectoryAsync() -> IDirectoryReportRepository.GetDirectoryAsync(), IReportRepository.GetHeaderAsync().
        /// Validation Details: DirectoryQueryDTOValidator ran before the action; the request must carry a user.
        /// Business Logic: Reads the first ReportLimits.ExportRowsMax rows; more matching rows are refused; the columns follow the type (members: id, name, family,
        /// gender, marital status, contact, date of birth, status; religious people: name, designation, contact, date of birth; clergy: name, role, contact;
        /// families: id, name, head, member count, home phone, e-mail, registered date, status).
        /// Repository Interaction: Calls IDirectoryReportRepository.GetDirectoryAsync() and IReportRepository.GetHeaderAsync().
        /// Response Details: Success with a FileDownloadResult (.xlsx); UnAuthorized; UnprocessableEntity (too many rows); NotFound (the parish is gone); InternalServerError (logged).
        /// </remarks>
        /// <param name="query">The type, the search and the sort.</param>
        /// <returns>ResultArgs containing the file.</returns>
        public async Task<ResultArgs> ExportDirectoryAsync(DirectoryQueryDTO query)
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
                    var page = await repository.GetDirectoryAsync(query);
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
                        string title = ReportTexts.DirectoryTitle(query.Type);
                        IReadOnlyList<ExcelListColumn> columns = query.Type switch
                        {
                            DirectoryType.ReligiousMen or DirectoryType.ReligiousWomen =>
                            [
                                new ExcelListColumn { Header = ReportTexts.NameHeader },
                                new ExcelListColumn { Header = ReportTexts.PositionHeader },
                                new ExcelListColumn { Header = ReportTexts.MobileHeader },
                                new ExcelListColumn { Header = ReportTexts.EmailHeader },
                                new ExcelListColumn { Header = ReportTexts.DateOfBirthHeader, Kind = ExcelListValueKind.Date }
                            ],
                            DirectoryType.Clergy =>
                            [
                                new ExcelListColumn { Header = ReportTexts.NameHeader },
                                new ExcelListColumn { Header = ReportTexts.PositionHeader },
                                new ExcelListColumn { Header = ReportTexts.MobileHeader },
                                new ExcelListColumn { Header = ReportTexts.EmailHeader }
                            ],
                            DirectoryType.Families =>
                            [
                                new ExcelListColumn { Header = ReportTexts.IdHeader },
                                new ExcelListColumn { Header = ReportTexts.FamilyNameHeader },
                                new ExcelListColumn { Header = ReportTexts.HeadOfFamilyHeader },
                                new ExcelListColumn { Header = ReportTexts.TotalMembersHeader, Kind = ExcelListValueKind.Number },
                                new ExcelListColumn { Header = ReportTexts.HomePhoneHeader },
                                new ExcelListColumn { Header = ReportTexts.EmailHeader },
                                new ExcelListColumn { Header = ReportTexts.RegisteredOnHeader, Kind = ExcelListValueKind.Date },
                                new ExcelListColumn { Header = ReportTexts.StatusHeader }
                            ],
                            DirectoryType.ActiveMembers or DirectoryType.InactiveMembers =>
                            [
                                new ExcelListColumn { Header = ReportTexts.IdHeader },
                                new ExcelListColumn { Header = ReportTexts.MemberNameHeader },
                                new ExcelListColumn { Header = ReportTexts.FamilyNameHeader },
                                new ExcelListColumn { Header = ReportTexts.GenderHeader },
                                new ExcelListColumn { Header = ReportTexts.MaritalStatusHeader },
                                new ExcelListColumn { Header = ReportTexts.MobileHeader },
                                new ExcelListColumn { Header = ReportTexts.EmailHeader },
                                new ExcelListColumn { Header = ReportTexts.DateOfBirthHeader, Kind = ExcelListValueKind.Date },
                                new ExcelListColumn { Header = ReportTexts.StatusHeader }
                            ],
                            _ => throw new ArgumentOutOfRangeException(nameof(query), query.Type, null)
                        };
                        var definition = new ExcelListDefinition
                        {
                            SheetName = title,
                            TitleLines = ReportTexts.TitleLines(header, title, [ReportTexts.SearchLine(query.Search)]),
                            Columns = columns,
                            Rows =
                            [
                                .. page.Items.Select(row => query.Type switch
                                {
                                    DirectoryType.ReligiousMen or DirectoryType.ReligiousWomen => (IReadOnlyList<object?>)[row.Name, row.Position, row.Mobile, row.Email, row.DateOfBirth],
                                    DirectoryType.Clergy => [row.Name, row.Position, row.Mobile, row.Email],
                                    DirectoryType.Families => [row.Code, row.Name, row.HeadName, row.MemberCount, row.Mobile, row.Email, row.RegisteredOn, CommonMethods.GetActiveStatus(row.IsActive)],
                                    DirectoryType.ActiveMembers or DirectoryType.InactiveMembers => [row.Code, row.Name, row.FamilyName, ReportTexts.GenderText(row.Gender), ReportTexts.MaritalStatusText(row.MaritalStatus), row.Mobile, row.Email, row.DateOfBirth, CommonMethods.GetActiveStatus(row.IsActive)],
                                    _ => throw new ArgumentOutOfRangeException(nameof(query), query.Type, null)
                                })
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
                AppLogger.LogError(logger, ex, ParishLogMessages.DirectoryReportFailed, query.Type, userContext.ParishId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        /// <summary>
        /// Returns a family of the parish with its members.
        /// </summary>
        /// <remarks>
        /// Purpose: The family drill-down of the Member Directory (the legacy page listed any parish's family by id).
        /// Request Flow: DirectoryReportController.GetDirectoryFamily() -> DirectoryReportService.GetFamilyAsync() -> IDirectoryReportRepository.GetFamilyAsync().
        /// Validation Details: The request must carry a user.
        /// Business Logic: A family of another parish or a deleted one is not found.
        /// Repository Interaction: Calls IDirectoryReportRepository.GetFamilyAsync().
        /// Response Details: Success with the family and its members; UnAuthorized; NotFound; InternalServerError (logged).
        /// </remarks>
        /// <param name="familyId">The family identifier.</param>
        /// <returns>ResultArgs containing the family.</returns>
        public async Task<ResultArgs> GetFamilyAsync(int familyId)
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
                    var family = await repository.GetFamilyAsync(familyId);
                    if (family is null)
                    {
                        result.StatusCode = ErrorCodes.NotFound;
                        result.StatusMessage = ErrorMessages.NoRecordFound;
                    }
                    else
                    {
                        result.ResultData = family;
                        result.StatusCode = ErrorCodes.Success;
                        result.StatusMessage = ErrorMessages.DataRetrievedSuccessfully;
                    }
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, ParishLogMessages.DirectoryFamilyFailed, familyId, userContext.ParishId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        #endregion GET Methods
    }
}
