namespace CatholicConnect.Diocese.Application.Services.CustomReport
{
    /// <summary>
    /// Business-logic implementation of ICustomReportService for the Diocese microservice.
    /// Service Responsibility:
    /// - Owns the ResultArgs responses of the custom report pages, maps the procedure results to messages, refuses a column that is not in the server-owned catalogue before anything is read,
    ///   turns the cells of a run into headers and rows and logs failures.
    /// </summary>
    public class CustomReportService(ICustomReportRepository repository, UserContextData userContext, ILogger<CustomReportService> logger): ICustomReportService
    {
        #region GET Methods

        /// <summary>
        /// Returns one page of the custom reports of the diocese.
        /// </summary>
        /// <remarks>
        /// Purpose: The custom report list.
        /// Request Flow: CustomReportController.GetCustomReports() -> CustomReportService.GetCustomReportListAsync() -> ICustomReportRepository.GetCustomReportListAsync().
        /// Validation Details: CustomReportQueryDTOValidator ran before the action; the request must carry a user.
        /// Business Logic: None; paging, search and sort are passed on as given (the validator owns the limits).
        /// Repository Interaction: Calls ICustomReportRepository.GetCustomReportListAsync().
        /// Response Details: Success with "Data Retrieved Successfully." and the page; UnAuthorized; InternalServerError (logged).
        /// </remarks>
        /// <param name="query">Paging, search and sort.</param>
        /// <returns>ResultArgs containing the page.</returns>
        public async Task<ResultArgs> GetCustomReportListAsync(CustomReportQueryDTO query)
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
                    result.ResultData = await repository.GetCustomReportListAsync(query);
                    result.StatusCode = ErrorCodes.Success;
                    result.StatusMessage = ErrorMessages.DataRetrievedSuccessfully;
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, DioceseLogMessages.GetCustomReportsFailed, userContext.DioceseId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        /// <summary>
        /// Returns one custom report of the diocese with its column ids.
        /// </summary>
        /// <remarks>
        /// Purpose: Fill the builder when a report is edited or viewed.
        /// Request Flow: CustomReportController.GetCustomReport() -> CustomReportService.GetCustomReportByIdAsync() -> ICustomReportRepository.GetCustomReportByIdAsync().
        /// Validation Details: The request must carry a user.
        /// Business Logic: A report of another diocese or a deleted one answers NotFound with "No Record Found.".
        /// Repository Interaction: Calls ICustomReportRepository.GetCustomReportByIdAsync().
        /// Response Details: Success with "Data Retrieved Successfully."; UnAuthorized; NotFound; InternalServerError (logged).
        /// </remarks>
        /// <param name="id">The report identifier.</param>
        /// <returns>ResultArgs containing the report.</returns>
        public async Task<ResultArgs> GetCustomReportByIdAsync(int id)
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
                    var report = await repository.GetCustomReportByIdAsync(id);
                    result.StatusCode = report is null ? ErrorCodes.NotFound : ErrorCodes.Success;
                    result.StatusMessage = report is null ? ErrorMessages.NoRecordFound : ErrorMessages.DataRetrievedSuccessfully;
                    result.ResultData = report;
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, DioceseLogMessages.GetCustomReportFailed, id);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        /// <summary>
        /// Returns the column catalogue of a report type, grouped by category.
        /// </summary>
        /// <remarks>
        /// Purpose: Fill the column picker of the builder.
        /// Request Flow: CustomReportController.GetCustomReportColumns() -> CustomReportService.GetCustomReportColumnsAsync() -> ICustomReportRepository.GetCustomReportColumnsAsync().
        /// Validation Details: CustomReportColumnsQueryDTOValidator ran before the action; the request must carry a user.
        /// Business Logic: Groups the flat catalogue rows by category, in the catalogue order.
        /// Repository Interaction: Calls ICustomReportRepository.GetCustomReportColumnsAsync().
        /// Response Details: Success with "Data Retrieved Successfully." and the column groups; UnAuthorized; InternalServerError (logged).
        /// </remarks>
        /// <param name="query">The report type.</param>
        /// <returns>ResultArgs containing the column groups.</returns>
        public async Task<ResultArgs> GetCustomReportColumnsAsync(CustomReportColumnsQueryDTO query)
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
                    var columns = await repository.GetCustomReportColumnsAsync(query.TypeId);
                    result.ResultData = columns.GroupBy(column => column.Category).Select(group => new CustomReportColumnGroupResult { Category = group.Key, Columns = [.. group] }).ToList();
                    result.StatusCode = ErrorCodes.Success;
                    result.StatusMessage = ErrorMessages.DataRetrievedSuccessfully;
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, DioceseLogMessages.GetCustomReportColumnsFailed, query.TypeId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        /// <summary>
        /// Runs a custom report, a saved one or the builder preview, and returns one page of it.
        /// </summary>
        /// <remarks>
        /// Purpose: The report viewer and the builder preview.
        /// Request Flow: CustomReportController.RunCustomReport() -> CustomReportService.RunCustomReportAsync() -> ICustomReportRepository.GetCustomReportByIdAsync(),
        /// ICustomReportRepository.GetCustomReportColumnsAsync() and ICustomReportRepository.RunCustomReportAsync().
        /// Validation Details: CustomReportRunQueryDTOValidator ran before the action; the request must carry a user.
        /// Business Logic: A saved report is read first (another diocese's id is NotFound) and gives the type and the columns; the builder preview gives them in the request. The columns are
        /// checked against the active catalogue of the type BEFORE anything is read: a preview with a column that is not in it is UnprocessableEntity (the legacy ignored it and returned an empty
        /// set); a saved report drops the columns deactivated since it was saved and is UnprocessableEntity only when none is left. The cells of the page are then turned into one array of
        /// values per person, aligned with the headers.
        /// Repository Interaction: Calls ICustomReportRepository.GetCustomReportByIdAsync() (saved report only), GetCustomReportColumnsAsync() and RunCustomReportAsync().
        /// Response Details: Success with "Data Retrieved Successfully." and the columns and rows; UnAuthorized; NotFound; UnprocessableEntity; InternalServerError (logged).
        /// </remarks>
        /// <param name="query">Paging, search, sort and the saved report or the type with its columns.</param>
        /// <returns>ResultArgs containing the columns and the rows of the page.</returns>
        public async Task<ResultArgs> RunCustomReportAsync(CustomReportRunQueryDTO query)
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
                    var saved = query.ReportId is null ? null : await repository.GetCustomReportByIdAsync(query.ReportId.Value);
                    if (query.ReportId is not null && saved is null)
                    {
                        result.StatusCode = ErrorCodes.NotFound;
                        result.StatusMessage = ErrorMessages.NoRecordFound;
                    }
                    else
                    {
                        int typeId = saved?.TypeId ?? query.TypeId ?? 0;
                        var requested = saved?.ColumnIds ?? query.ColumnIds;
                        var catalogue = await repository.GetCustomReportColumnsAsync(typeId);
                        var chosen = requested.Where(id => catalogue.Any(column => column.Id == id)).ToList();
                        bool allowed = saved is null ? chosen.Count == requested.Count && chosen.Count > 0 : chosen.Count > 0;
                        if (!allowed)
                        {
                            AppLogger.LogWarning(logger, null, DioceseLogMessages.CustomReportColumnsRefused, userContext.UserId, typeId);
                            result.StatusCode = ErrorCodes.UnprocessableEntity;
                            result.StatusMessage = DioceseMessages.CustomReportColumnInvalid;
                        }
                        else
                        {
                            var page = await repository.RunCustomReportAsync(typeId, chosen, query);
                            result.ResultData = new CustomReportRunResult
                            {
                                Columns = [.. chosen.Select(id => catalogue.First(column => column.Id == id))],
                                Rows = [.. page.Cells.GroupBy(cell => cell.RowNo).OrderBy(row => row.Key).Select(row => row.Select(cell => cell.Value).ToList())],
                                TotalCount = page.TotalCount,
                                PageNumber = query.PageNumber,
                                PageSize = query.PageSize
                            };
                            result.StatusCode = ErrorCodes.Success;
                            result.StatusMessage = ErrorMessages.DataRetrievedSuccessfully;
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, DioceseLogMessages.RunCustomReportFailed, userContext.DioceseId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        #endregion GET Methods

        #region POST Methods

        /// <summary>
        /// Adds a custom report to the diocese.
        /// </summary>
        /// <remarks>
        /// Purpose: Save the builder of a new report.
        /// Request Flow: CustomReportController.SaveCustomReport() -> CustomReportService.AddCustomReportAsync() -> ICustomReportRepository.AddCustomReportAsync().
        /// Validation Details: CustomReportDTOValidator ran before the action; the request must carry a user.
        /// Business Logic: A positive result is the new id (Created, "Saved Successfully."); a name used by a live report of the type is Conflict; a column that is not an active catalogue column of
        /// the type, and a type that is not offered, are UnprocessableEntity.
        /// Repository Interaction: Calls ICustomReportRepository.AddCustomReportAsync().
        /// Response Details: Created with the new id; UnAuthorized; Conflict; UnprocessableEntity; InternalServerError (logged).
        /// </remarks>
        /// <param name="input">The values of the new report.</param>
        /// <returns>ResultArgs with the outcome.</returns>
        public async Task<ResultArgs> AddCustomReportAsync(CustomReportDTO input)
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
                    int saved = await repository.AddCustomReportAsync(input);
                    (result.StatusCode, result.StatusMessage) = saved > 0 ? (ErrorCodes.Created, ErrorMessages.SavedSuccessfully) : (CustomReportSaveStatus)saved switch
                    {
                        CustomReportSaveStatus.NameExists => (ErrorCodes.Conflict, DioceseMessages.CustomReportNameExists),
                        CustomReportSaveStatus.ColumnsInvalid => (ErrorCodes.UnprocessableEntity, DioceseMessages.CustomReportColumnInvalid),
                        CustomReportSaveStatus.TypeInvalid => (ErrorCodes.UnprocessableEntity, DioceseMessages.CustomReportTypeInvalid),
                        CustomReportSaveStatus.NotFound or CustomReportSaveStatus.Done => (ErrorCodes.InternalServerError, ErrorMessages.SaveFailed),
                        _ => (ErrorCodes.InternalServerError, ErrorMessages.SaveFailed)
                    };
                    result.ResultData = saved > 0 ? saved : null;
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, DioceseLogMessages.SaveCustomReportFailed, userContext.DioceseId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        #endregion POST Methods

        #region PUT Methods

        /// <summary>
        /// Updates a custom report of the diocese.
        /// </summary>
        /// <remarks>
        /// Purpose: Save the builder of an existing report.
        /// Request Flow: CustomReportController.UpdateCustomReport() -> CustomReportService.UpdateCustomReportAsync() -> ICustomReportRepository.UpdateCustomReportAsync().
        /// Validation Details: CustomReportUpdateDTOValidator ran before the action; the request must carry a user.
        /// Business Logic: Done is "Updated Successfully."; NotFound is "No Record Found." (another diocese's report is not found); a duplicate name is Conflict; a column that is not valid is
        /// UnprocessableEntity. The type of the report never changes.
        /// Repository Interaction: Calls ICustomReportRepository.UpdateCustomReportAsync().
        /// Response Details: Success; UnAuthorized; NotFound; Conflict; UnprocessableEntity; InternalServerError (logged).
        /// </remarks>
        /// <param name="input">The identifier and the new values.</param>
        /// <returns>ResultArgs with the outcome.</returns>
        public async Task<ResultArgs> UpdateCustomReportAsync(CustomReportUpdateDTO input)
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
                    var status = await repository.UpdateCustomReportAsync(input);
                    (result.StatusCode, result.StatusMessage) = status switch
                    {
                        CustomReportSaveStatus.Done => (ErrorCodes.Success, ErrorMessages.UpdatedSuccessfully),
                        CustomReportSaveStatus.NotFound => (ErrorCodes.NotFound, ErrorMessages.NoRecordFound),
                        CustomReportSaveStatus.NameExists => (ErrorCodes.Conflict, DioceseMessages.CustomReportNameExists),
                        CustomReportSaveStatus.ColumnsInvalid => (ErrorCodes.UnprocessableEntity, DioceseMessages.CustomReportColumnInvalid),
                        CustomReportSaveStatus.TypeInvalid => (ErrorCodes.InternalServerError, ErrorMessages.SaveFailed),
                        _ => (ErrorCodes.InternalServerError, ErrorMessages.SaveFailed)
                    };
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, DioceseLogMessages.UpdateCustomReportFailed, input.Id);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        #endregion PUT Methods

        #region DELETE Methods

        /// <summary>
        /// Deletes a custom report of the diocese (soft delete).
        /// </summary>
        /// <remarks>
        /// Purpose: The delete action of the list.
        /// Request Flow: CustomReportController.DeleteCustomReport() -> CustomReportService.DeleteCustomReportAsync() -> ICustomReportRepository.DeleteCustomReportAsync().
        /// Validation Details: The request must carry a user.
        /// Business Logic: Done is "Deleted Successfully."; NotFound is "No Record Found." (another diocese's report is not found).
        /// Repository Interaction: Calls ICustomReportRepository.DeleteCustomReportAsync().
        /// Response Details: Success; UnAuthorized; NotFound; InternalServerError (logged).
        /// </remarks>
        /// <param name="id">The report identifier.</param>
        /// <returns>ResultArgs with the outcome.</returns>
        public async Task<ResultArgs> DeleteCustomReportAsync(int id)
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
                    var status = await repository.DeleteCustomReportAsync(id);
                    (result.StatusCode, result.StatusMessage) = status switch
                    {
                        CustomReportSaveStatus.Done => (ErrorCodes.Success, ErrorMessages.DeleteSuccess),
                        CustomReportSaveStatus.NotFound => (ErrorCodes.NotFound, ErrorMessages.NoRecordFound),
                        CustomReportSaveStatus.NameExists or CustomReportSaveStatus.ColumnsInvalid or CustomReportSaveStatus.TypeInvalid => (ErrorCodes.InternalServerError, ErrorMessages.DeleteFailed),
                        _ => (ErrorCodes.InternalServerError, ErrorMessages.DeleteFailed)
                    };
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, DioceseLogMessages.DeleteCustomReportFailed, id);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        #endregion DELETE Methods
    }
}
