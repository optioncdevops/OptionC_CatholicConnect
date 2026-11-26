namespace CatholicConnect.Parish.Application.Services.Report
{
    /// <summary>
    /// Business-logic implementation of ICustomReportService for the Parish microservice.
    /// Service Responsibility:
    /// - Owns the ResultArgs response of the custom reports and logs failures; the parish and the caller are the token's (the legacy took the parish from the
    ///   browser).
    /// - The column names of a run come only from the catalogue (Parish.usp_CustomReport_Run, decision P73); this service passes ids.
    /// - Print answers every row (at most ReportLimits.PrintRowsMax) with the letterhead; Export writes every row (at most ReportLimits.ExportRowsMax) as an .xlsx
    ///   with ExcelListWriter, each column typed by its value kind (decision P74).
    /// </summary>
    public class CustomReportService(ICustomReportRepository repository, IReportRepository reportRepository, IFileHandlerService fileHandler, UserContextData userContext, ILogger<CustomReportService> logger): ICustomReportService
    {
        #region GET Methods

        /// <summary>
        /// Returns the catalogue columns of a report type.
        /// </summary>
        /// <remarks>
        /// Purpose: The column picker of the builder.
        /// Request Flow: CustomReportController.GetCustomReportColumns() -> CustomReportService.GetColumnsAsync() -> ICustomReportRepository.GetColumnsAsync().
        /// Validation Details: The model binder refused an unknown type; an undefined value is refused here too; the request must carry a user.
        /// Business Logic: The columns of the type by category and order.
        /// Repository Interaction: Calls ICustomReportRepository.GetColumnsAsync().
        /// Response Details: Success with the columns; BadRequest (unknown type); UnAuthorized; InternalServerError (logged).
        /// </remarks>
        /// <param name="reportType">The report type.</param>
        /// <returns>ResultArgs containing the columns.</returns>
        public async Task<ResultArgs> GetColumnsAsync(CustomReportType reportType)
        {
            var result = new ResultArgs();
            try
            {
                if (userContext.UserId <= 0)
                {
                    result.StatusCode = ErrorCodes.UnAuthorized;
                    result.StatusMessage = ErrorMessages.UnAuthorized;
                }
                else if (!Enum.IsDefined(reportType))
                {
                    result.StatusCode = ErrorCodes.BadRequest;
                    result.StatusMessage = ParishMessages.CustomReportTypeInvalid;
                }
                else
                {
                    result.ResultData = await repository.GetColumnsAsync(reportType);
                    result.StatusCode = ErrorCodes.Success;
                    result.StatusMessage = ErrorMessages.DataRetrievedSuccessfully;
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, ParishLogMessages.CustomReportFailed, 0, userContext.ParishId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        /// <summary>
        /// Returns one page of the parish's custom reports.
        /// </summary>
        /// <remarks>
        /// Purpose: The Custom Reports list.
        /// Request Flow: CustomReportController.GetCustomReports() -> CustomReportService.GetReportsAsync() -> ICustomReportRepository.GetReportsAsync().
        /// Validation Details: CustomReportListQueryDTOValidator ran before the action; the request must carry a user.
        /// Business Logic: Passes the query on as given.
        /// Repository Interaction: Calls ICustomReportRepository.GetReportsAsync().
        /// Response Details: Success with the page; UnAuthorized; InternalServerError (logged).
        /// </remarks>
        /// <param name="query">The paging, the search and the sort.</param>
        /// <returns>ResultArgs containing the page.</returns>
        public async Task<ResultArgs> GetReportsAsync(CustomReportListQueryDTO query)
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
                    result.ResultData = await repository.GetReportsAsync(query);
                    result.StatusCode = ErrorCodes.Success;
                    result.StatusMessage = ErrorMessages.DataRetrievedSuccessfully;
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, ParishLogMessages.CustomReportFailed, 0, userContext.ParishId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        /// <summary>
        /// Returns one custom report with its columns.
        /// </summary>
        /// <remarks>
        /// Purpose: Fill the builder of an existing report and title the viewer.
        /// Request Flow: CustomReportController.GetCustomReport() -> CustomReportService.GetReportAsync() -> ICustomReportRepository.GetReportAsync().
        /// Validation Details: The request must carry a user.
        /// Business Logic: A report of another parish or a deleted one is not found.
        /// Repository Interaction: Calls ICustomReportRepository.GetReportAsync().
        /// Response Details: Success with the report; UnAuthorized; NotFound; InternalServerError (logged).
        /// </remarks>
        /// <param name="id">The report identifier.</param>
        /// <returns>ResultArgs containing the report.</returns>
        public async Task<ResultArgs> GetReportAsync(int id)
        {
            var result = new ResultArgs();
            try
            {
                if (userContext.UserId <= 0)
                {
                    result.StatusCode = ErrorCodes.UnAuthorized;
                    result.StatusMessage = ErrorMessages.UnAuthorized;
                }
                else if (id <= 0)
                {
                    result.StatusCode = ErrorCodes.BadRequest;
                    result.StatusMessage = ParishMessages.CustomReportInvalid;
                }
                else
                {
                    var report = await repository.GetReportAsync(id);
                    result.ResultData = report;
                    (result.StatusCode, result.StatusMessage) = report is null ? (ErrorCodes.NotFound, ErrorMessages.NoRecordFound) : (ErrorCodes.Success, ErrorMessages.DataRetrievedSuccessfully);
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, ParishLogMessages.CustomReportFailed, id, userContext.ParishId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        /// <summary>
        /// Returns one page of a report that is not saved yet.
        /// </summary>
        /// <remarks>
        /// Purpose: The Refresh Data button of the builder (preview before the save).
        /// Request Flow: CustomReportController.PreviewCustomReport() -> CustomReportService.PreviewReportAsync() -> ICustomReportRepository.RunAsync().
        /// Validation Details: CustomReportPreviewQueryDTOValidator ran before the action (a known type, one to CustomReportLimits.ColumnsMax distinct columns, the
        /// paging); the request must carry a user.
        /// Business Logic: Runs the chosen columns (a column that is not of the type is left out by the procedure).
        /// Repository Interaction: Calls ICustomReportRepository.RunAsync().
        /// Response Details: Success with a CustomReportDataResult; UnAuthorized; InternalServerError (logged).
        /// </remarks>
        /// <param name="query">The type, the columns and the page.</param>
        /// <returns>ResultArgs containing the page.</returns>
        public async Task<ResultArgs> PreviewReportAsync(CustomReportPreviewQueryDTO query)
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
                    var data = await repository.RunAsync(query.ReportType, query.ColumnIds, query.PageNumber, query.PageSize);
                    if (data.Columns.Count != query.ColumnIds.Distinct().Count())
                    {
                        // The procedure leaves out a column that is not a catalogue column of the type; a saved report refuses it (-2), so does the preview.
                        result.StatusCode = ErrorCodes.UnprocessableEntity;
                        result.StatusMessage = ParishMessages.CustomReportColumnsInvalid;
                    }
                    else
                    {
                        result.ResultData = data;
                        result.StatusCode = ErrorCodes.Success;
                        result.StatusMessage = ErrorMessages.DataRetrievedSuccessfully;
                    }
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, ParishLogMessages.CustomReportFailed, 0, userContext.ParishId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        /// <summary>
        /// Returns one page of a saved report.
        /// </summary>
        /// <remarks>
        /// Purpose: The custom report viewer.
        /// Request Flow: CustomReportController.RunCustomReport() -> CustomReportService.RunReportAsync() -> ICustomReportRepository.GetReportAsync(), RunAsync().
        /// Validation Details: CustomReportRunQueryDTOValidator ran before the action; the request must carry a user.
        /// Business Logic: Reads the report (of the parish) and runs its columns.
        /// Repository Interaction: Calls ICustomReportRepository.GetReportAsync() and RunAsync().
        /// Response Details: Success with a CustomReportDataResult; UnAuthorized; NotFound; InternalServerError (logged).
        /// </remarks>
        /// <param name="query">The report and the page.</param>
        /// <returns>ResultArgs containing the page.</returns>
        public async Task<ResultArgs> RunReportAsync(CustomReportRunQueryDTO query)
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
                    var report = await repository.GetReportAsync(query.Id);
                    if (report is null)
                    {
                        result.StatusCode = ErrorCodes.NotFound;
                        result.StatusMessage = ErrorMessages.NoRecordFound;
                    }
                    else
                    {
                        result.ResultData = await repository.RunAsync(report.ReportType, [.. report.Columns.Select(column => column.Id)], query.PageNumber, query.PageSize);
                        result.StatusCode = ErrorCodes.Success;
                        result.StatusMessage = ErrorMessages.DataRetrievedSuccessfully;
                    }
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, ParishLogMessages.CustomReportFailed, query.Id, userContext.ParishId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        /// <summary>
        /// Returns a saved report ready to print.
        /// </summary>
        /// <remarks>
        /// Purpose: The print page of a custom report.
        /// Request Flow: CustomReportController.PrintCustomReport() -> CustomReportService.PrintReportAsync() -> ICustomReportRepository, IReportRepository.GetHeaderAsync().
        /// Validation Details: The request must carry a user.
        /// Business Logic: Reads the first ReportLimits.PrintRowsMax rows; more rows are refused; the letterhead and the logo are added (a missing logo file is
        /// logged); the title is the report name, the lines under it the type and the description.
        /// Repository Interaction: Calls ICustomReportRepository.GetReportAsync(), RunAsync() and IReportRepository.GetHeaderAsync().
        /// Response Details: Success with a CustomReportPrintResult; UnAuthorized; NotFound (the report or the parish); UnprocessableEntity (too many rows);
        /// InternalServerError (logged).
        /// </remarks>
        /// <param name="id">The report identifier.</param>
        /// <returns>ResultArgs containing the print data.</returns>
        public async Task<ResultArgs> PrintReportAsync(int id)
        {
            var result = new ResultArgs();
            try
            {
                if (userContext.UserId <= 0)
                {
                    result.StatusCode = ErrorCodes.UnAuthorized;
                    result.StatusMessage = ErrorMessages.UnAuthorized;
                }
                else if (id <= 0)
                {
                    result.StatusCode = ErrorCodes.BadRequest;
                    result.StatusMessage = ParishMessages.CustomReportInvalid;
                }
                else
                {
                    var report = await repository.GetReportAsync(id);
                    var data = report is null ? null : await repository.RunAsync(report.ReportType, [.. report.Columns.Select(column => column.Id)], Constant.Paging.DefaultPageNumber, ReportLimits.PrintRowsMax);
                    var header = report is null || data is null || data.TotalCount > ReportLimits.PrintRowsMax ? null : await reportRepository.GetHeaderAsync();
                    if (report is null || data is null)
                    {
                        result.StatusCode = ErrorCodes.NotFound;
                        result.StatusMessage = ErrorMessages.NoRecordFound;
                    }
                    else if (data.TotalCount > ReportLimits.PrintRowsMax)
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

                        result.ResultData = new CustomReportPrintResult
                        {
                            Header = header,
                            Title = report.Name,
                            FilterLines = [.. ReportTexts.CustomReportLines(report.ReportType, report.Description)],
                            Columns = data.Columns,
                            Rows = data.Rows,
                            TotalCount = data.TotalCount,
                            PrintedOn = DateTime.UtcNow
                        };
                        result.StatusCode = ErrorCodes.Success;
                        result.StatusMessage = ErrorMessages.DataRetrievedSuccessfully;
                    }
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, ParishLogMessages.CustomReportFailed, id, userContext.ParishId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        /// <summary>
        /// Returns a saved report as an Excel workbook.
        /// </summary>
        /// <remarks>
        /// Purpose: The Export To Excel button of the viewer.
        /// Request Flow: CustomReportController.ExportCustomReport() -> CustomReportService.ExportReportAsync() -> ICustomReportRepository, IReportRepository.GetHeaderAsync().
        /// Validation Details: The request must carry a user.
        /// Business Logic: Reads the first ReportLimits.ExportRowsMax rows; more rows are refused; the sheet holds the letterhead, the report name, the type and
        /// description lines, the columns typed by their value kind (text, date, number) and the "Printed On ... By ..." line.
        /// Repository Interaction: Calls ICustomReportRepository.GetReportAsync(), RunAsync() and IReportRepository.GetHeaderAsync().
        /// Response Details: Success with a FileDownloadResult (.xlsx); UnAuthorized; NotFound (the report or the parish); UnprocessableEntity (too many rows);
        /// InternalServerError (logged).
        /// </remarks>
        /// <param name="id">The report identifier.</param>
        /// <returns>ResultArgs containing the file.</returns>
        public async Task<ResultArgs> ExportReportAsync(int id)
        {
            var result = new ResultArgs();
            try
            {
                if (userContext.UserId <= 0)
                {
                    result.StatusCode = ErrorCodes.UnAuthorized;
                    result.StatusMessage = ErrorMessages.UnAuthorized;
                }
                else if (id <= 0)
                {
                    result.StatusCode = ErrorCodes.BadRequest;
                    result.StatusMessage = ParishMessages.CustomReportInvalid;
                }
                else
                {
                    var report = await repository.GetReportAsync(id);
                    var data = report is null ? null : await repository.RunAsync(report.ReportType, [.. report.Columns.Select(column => column.Id)], Constant.Paging.DefaultPageNumber, ReportLimits.ExportRowsMax);
                    var header = report is null || data is null || data.TotalCount > ReportLimits.ExportRowsMax ? null : await reportRepository.GetHeaderAsync();
                    if (report is null || data is null)
                    {
                        result.StatusCode = ErrorCodes.NotFound;
                        result.StatusMessage = ErrorMessages.NoRecordFound;
                    }
                    else if (data.TotalCount > ReportLimits.ExportRowsMax)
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
                            SheetName = report.Name,
                            TitleLines = ReportTexts.TitleLines(header, report.Name, ReportTexts.CustomReportLines(report.ReportType, report.Description)),
                            Columns = [.. data.Columns.Select(column => new ExcelListColumn { Header = column.Label, Kind = ReportTexts.CustomReportValueKind(column.ValueKind) })],
                            Rows = [.. data.Rows.Select(row => (IReadOnlyList<object?>)row.Values)],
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
                AppLogger.LogError(logger, ex, ParishLogMessages.CustomReportFailed, id, userContext.ParishId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        #endregion GET Methods

        #region POST Methods

        /// <summary>
        /// Saves a new custom report.
        /// </summary>
        /// <remarks>
        /// Purpose: The Save button of the builder of a new report.
        /// Request Flow: CustomReportController.SaveCustomReport() -> CustomReportService.SaveReportAsync() -> ICustomReportRepository.AddReportAsync().
        /// Validation Details: CustomReportDTOValidator ran before the action; the request must carry a user.
        /// Business Logic: The procedure checks the columns against the catalogue of the type and the name among the parish's live reports, and gives the code.
        /// Repository Interaction: Calls ICustomReportRepository.AddReportAsync().
        /// Response Details: Created with "Saved Successfully." and the new identifier; UnAuthorized; NotFound (the parish is gone); Conflict (the name is used);
        /// UnprocessableEntity (a column is not of the type); InternalServerError (logged).
        /// </remarks>
        /// <param name="input">The form.</param>
        /// <returns>ResultArgs containing the new identifier.</returns>
        public async Task<ResultArgs> SaveReportAsync(CustomReportDTO input)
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
                    var saved = await repository.AddReportAsync(input);
                    (result.StatusCode, result.StatusMessage) = saved.Result > 0 ? (ErrorCodes.Created, ErrorMessages.SavedSuccessfully) : MapRefusal((CustomReportSaveStatus)saved.Result);
                    result.ResultData = saved.Result > 0 ? saved.Result : null;
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, ParishLogMessages.CustomReportFailed, 0, userContext.ParishId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        #endregion POST Methods

        #region PUT Methods

        /// <summary>
        /// Updates a custom report.
        /// </summary>
        /// <remarks>
        /// Purpose: The Save button of the builder of an existing report.
        /// Request Flow: CustomReportController.UpdateCustomReport() -> CustomReportService.UpdateReportAsync() -> ICustomReportRepository.UpdateReportAsync().
        /// Validation Details: CustomReportUpdateDTOValidator ran before the action; the request must carry a user.
        /// Business Logic: The type stays; the name, the description and the columns are replaced.
        /// Repository Interaction: Calls ICustomReportRepository.UpdateReportAsync().
        /// Response Details: Success with "Updated Successfully."; UnAuthorized; NotFound; Conflict; UnprocessableEntity; InternalServerError (logged).
        /// </remarks>
        /// <param name="input">The form with the identifier.</param>
        /// <returns>ResultArgs with the outcome.</returns>
        public async Task<ResultArgs> UpdateReportAsync(CustomReportUpdateDTO input)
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
                    var status = (CustomReportSaveStatus)(await repository.UpdateReportAsync(input)).Result;
                    (result.StatusCode, result.StatusMessage) = status == CustomReportSaveStatus.Done ? (ErrorCodes.Success, ErrorMessages.UpdatedSuccessfully) : MapRefusal(status);
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, ParishLogMessages.CustomReportFailed, input.Id, userContext.ParishId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        #endregion PUT Methods

        #region DELETE Methods

        /// <summary>
        /// Deletes a custom report.
        /// </summary>
        /// <remarks>
        /// Purpose: The delete action of the list.
        /// Request Flow: CustomReportController.DeleteCustomReport() -> CustomReportService.DeleteReportAsync() -> ICustomReportRepository.DeleteReportAsync().
        /// Validation Details: The request must carry a user.
        /// Business Logic: Soft delete; the code is never given again.
        /// Repository Interaction: Calls ICustomReportRepository.DeleteReportAsync().
        /// Response Details: Success with "Deleted Successfully."; UnAuthorized; NotFound; InternalServerError (logged).
        /// </remarks>
        /// <param name="id">The report identifier.</param>
        /// <returns>ResultArgs with the outcome.</returns>
        public async Task<ResultArgs> DeleteReportAsync(int id)
        {
            var result = new ResultArgs();
            try
            {
                if (userContext.UserId <= 0)
                {
                    result.StatusCode = ErrorCodes.UnAuthorized;
                    result.StatusMessage = ErrorMessages.UnAuthorized;
                }
                else if (id <= 0)
                {
                    result.StatusCode = ErrorCodes.BadRequest;
                    result.StatusMessage = ParishMessages.CustomReportInvalid;
                }
                else
                {
                    var status = (CustomReportSaveStatus)(await repository.DeleteReportAsync(id)).Result;
                    (result.StatusCode, result.StatusMessage) = status == CustomReportSaveStatus.Done ? (ErrorCodes.Success, ErrorMessages.DeleteSuccess) : MapRefusal(status);
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, ParishLogMessages.CustomReportFailed, id, userContext.ParishId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        #endregion DELETE Methods

        #region Helpers

        /// <summary>
        /// Maps a refusal of Parish.usp_CustomReport_Manage to its status and message.
        /// </summary>
        /// <param name="status">The refusal.</param>
        /// <returns>The status code and the message.</returns>
        public static (int StatusCode, string StatusMessage) MapRefusal(CustomReportSaveStatus status)
        {
            return status switch
            {
                CustomReportSaveStatus.NotFound => (ErrorCodes.NotFound, ErrorMessages.NoRecordFound),
                CustomReportSaveStatus.NameUsed => (ErrorCodes.Conflict, ParishMessages.CustomReportNameUsed),
                CustomReportSaveStatus.ColumnsInvalid => (ErrorCodes.UnprocessableEntity, ParishMessages.CustomReportColumnsInvalid),
                CustomReportSaveStatus.Done => (ErrorCodes.InternalServerError, ErrorMessages.SaveFailed),
                _ => (ErrorCodes.InternalServerError, ErrorMessages.SaveFailed)
            };
        }

        #endregion Helpers
    }
}
