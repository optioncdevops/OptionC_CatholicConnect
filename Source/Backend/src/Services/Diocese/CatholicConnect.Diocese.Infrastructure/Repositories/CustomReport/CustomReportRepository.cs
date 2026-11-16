namespace CatholicConnect.Diocese.Infrastructure.Repositories.CustomReport
{
    /// <summary>
    /// Dapper (SQL Server) implementation of ICustomReportRepository for the Diocese microservice.
    /// Infrastructure Responsibility:
    /// - Calls Diocese.usp_CustomReport_Manage and Diocese.usp_CustomReport_Run through IDapperHandler, limited to UserContextData.DioceseId; only Result DTOs leave this layer.
    /// </summary>
    public class CustomReportRepository(IDapperHandler dapperHandler, UserContextData userContext): ICustomReportRepository
    {
        #region GET Methods

        /// <summary>
        /// Reads one page of the custom reports of the diocese.
        /// </summary>
        /// <remarks>
        /// Purpose: Fill the custom report list.
        /// Request Flow: ICustomReportService.GetCustomReportListAsync() -> ICustomReportRepository.GetCustomReportListAsync() -> SQL Server.
        /// Validation Details: None; the query DTO was validated before the action ran.
        /// Business Logic: Passes paging, search and sort as given and the diocese of the token.
        /// Repository Interaction: Runs StoredProcedure.CustomReportManage with ActionId DefaultNumber.Five (get list) through IDapperHandler.QueryMultipleAsync.
        /// Response Details: A PagedResult of CustomReportSummaryResult.
        /// </remarks>
        /// <param name="query">Paging, search and sort.</param>
        /// <returns>The page and the total count.</returns>
        public async Task<PagedResult<CustomReportSummaryResult>> GetCustomReportListAsync(CustomReportQueryDTO query)
        {
            ArgumentNullException.ThrowIfNull(query);
            var parameters = ReportParameters.ForPage(query, (int)DefaultNumber.Five, userContext);
            var page = await dapperHandler.QueryMultipleAsync(StoredProcedure.CustomReportManage, parameters, async grid => new PagedResult<CustomReportSummaryResult>
            {
                Items = [.. await grid.ReadAsync<CustomReportSummaryResult>()],
                TotalCount = await grid.ReadSingleAsync<int>(),
                PageNumber = query.PageNumber,
                PageSize = query.PageSize
            }, CommandType.StoredProcedure);
            return page;
        }

        /// <summary>
        /// Reads one custom report of the diocese with its column ids.
        /// </summary>
        /// <remarks>
        /// Purpose: Fill the builder when a report is edited or viewed, and give the run its columns.
        /// Request Flow: ICustomReportService.GetCustomReportByIdAsync() -> ICustomReportRepository.GetCustomReportByIdAsync() -> SQL Server.
        /// Validation Details: None.
        /// Business Logic: Passes the diocese of the token, so a report of another diocese is not found.
        /// Repository Interaction: Runs StoredProcedure.CustomReportManage with ActionId DefaultNumber.Four (get by id) through IDapperHandler.QueryMultipleAsync (the row, then the column ids).
        /// Response Details: The report, or null.
        /// </remarks>
        /// <param name="id">The report identifier.</param>
        /// <returns>The report or null.</returns>
        public async Task<CustomReportResult?> GetCustomReportByIdAsync(int id)
        {
            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.ActionId, (int)DefaultNumber.Four, DbType.Int32);
            parameters.Add(Params.Common.DioceseId, userContext.DioceseId, DbType.Int32);
            parameters.Add(Params.Common.Id, id, DbType.Int32);
            var report = await dapperHandler.QueryMultipleAsync(StoredProcedure.CustomReportManage, parameters, async grid =>
            {
                var row = await grid.ReadFirstOrDefaultAsync<CustomReportResult>();
                var columnIds = await grid.ReadAsync<int>();
                row?.ColumnIds = [.. columnIds];
                return row;
            }, CommandType.StoredProcedure);
            return report;
        }

        /// <summary>
        /// Reads the column catalogue of a report type.
        /// </summary>
        /// <remarks>
        /// Purpose: Fill the column picker of the builder, and let the service refuse a column that is not in the catalogue.
        /// Request Flow: ICustomReportService.GetCustomReportColumnsAsync() -> ICustomReportRepository.GetCustomReportColumnsAsync() -> SQL Server.
        /// Validation Details: None; the type was validated before the action ran.
        /// Business Logic: Passes the type; the list is the active columns of the type by category and position, a bounded list returned whole.
        /// Repository Interaction: Runs StoredProcedure.CustomReportManage with ActionId DefaultNumber.Six (column catalogue) through IDapperHandler.QueryAsync.
        /// Response Details: The columns of the type.
        /// </remarks>
        /// <param name="typeId">The report type: 4 to 7.</param>
        /// <returns>The active catalogue columns of the type.</returns>
        public async Task<List<CustomReportColumnResult>> GetCustomReportColumnsAsync(int typeId)
        {
            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.ActionId, (int)DefaultNumber.Six, DbType.Int32);
            parameters.Add(Params.Common.DioceseId, userContext.DioceseId, DbType.Int32);
            parameters.Add(Params.CustomReport.TypeId, typeId, DbType.Int32);
            var columns = await dapperHandler.QueryAsync<CustomReportColumnResult>(StoredProcedure.CustomReportManage, parameters, CommandType.StoredProcedure);
            return [.. columns];
        }

        /// <summary>
        /// Runs a report: reads the cells of one page of the people of the type for the chosen columns.
        /// </summary>
        /// <remarks>
        /// Purpose: The report viewer and the builder preview.
        /// Request Flow: ICustomReportService.RunCustomReportAsync() -> ICustomReportRepository.RunCustomReportAsync() -> SQL Server.
        /// Validation Details: None; the service has already checked the columns against the catalogue.
        /// Business Logic: Passes the diocese of the token, the type, the chosen ids as a JSON array and the paging, search and sort; the people are the diocese's own.
        /// Repository Interaction: Runs StoredProcedure.CustomReportRun through IDapperHandler.QueryMultipleAsync (the cells, then the total count).
        /// Response Details: The cells and the total count.
        /// </remarks>
        /// <param name="typeId">The report type: 4 to 7.</param>
        /// <param name="columnIds">The ids of the columns to show, in display order.</param>
        /// <param name="paging">The page, the search text and the sort.</param>
        /// <returns>The cells of the page and the total count.</returns>
        public async Task<CustomReportPageResult> RunCustomReportAsync(int typeId, List<int> columnIds, PagedQueryDTO paging)
        {
            ArgumentNullException.ThrowIfNull(columnIds);
            ArgumentNullException.ThrowIfNull(paging);
            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.DioceseId, userContext.DioceseId, DbType.Int32);
            parameters.Add(Params.CustomReport.TypeId, typeId, DbType.Int32);
            parameters.Add(Params.CustomReport.Columns, CommonMethods.SerializeObject(columnIds), DbType.String);
            parameters.Add(Params.Common.PageNumber, paging.PageNumber, DbType.Int32);
            parameters.Add(Params.Common.PageSize, paging.PageSize, DbType.Int32);
            parameters.Add(Params.Common.Search, paging.Search, DbType.String, size: Constant.Paging.MaxSearchLength);
            parameters.Add(Params.Common.SortBy, paging.SortBy, DbType.String, size: Constant.Paging.MaxSortByLength);
            parameters.Add(Params.Common.SortDescending, paging.SortDescending, DbType.Boolean);
            var page = await dapperHandler.QueryMultipleAsync(StoredProcedure.CustomReportRun, parameters, async grid => new CustomReportPageResult
            {
                Cells = [.. await grid.ReadAsync<CustomReportCellResult>()],
                TotalCount = await grid.ReadSingleAsync<int>()
            }, CommandType.StoredProcedure);
            return page;
        }

        #endregion GET Methods

        #region POST Methods

        /// <summary>
        /// Adds a custom report to the diocese with its columns.
        /// </summary>
        /// <remarks>
        /// Purpose: Save the builder of a new report.
        /// Request Flow: ICustomReportService.AddCustomReportAsync() -> ICustomReportRepository.AddCustomReportAsync() -> SQL Server.
        /// Validation Details: None; the validators checked the shape, the procedure checks the columns against the catalogue and the name.
        /// Business Logic: Passes the diocese of the token, the signed-in user as CreatedBy and the column ids as a JSON array in display order.
        /// Repository Interaction: Runs StoredProcedure.CustomReportManage with ActionId DefaultNumber.One (insert) through IDapperHandler.ExecuteScalarAsync.
        /// Response Details: The new id when positive, or -3 (type), -2 (columns), -99 (name exists).
        /// </remarks>
        /// <param name="input">The values of the new report.</param>
        /// <returns>The new id or a negative code.</returns>
        public async Task<int> AddCustomReportAsync(CustomReportDTO input)
        {
            ArgumentNullException.ThrowIfNull(input);
            var parameters = CustomReportParameters.ForSave(input, (int)DefaultNumber.One, userContext);
            parameters.Add(Params.CustomReport.TypeId, input.TypeId, DbType.Int32);
            parameters.Add(Params.Common.CreatedBy, userContext.UserId, DbType.Int32);
            int result = await dapperHandler.ExecuteScalarAsync<int>(StoredProcedure.CustomReportManage, parameters, CommandType.StoredProcedure);
            return result;
        }

        #endregion POST Methods

        #region PUT Methods

        /// <summary>
        /// Updates a custom report of the diocese and replaces its columns.
        /// </summary>
        /// <remarks>
        /// Purpose: Save the builder of an existing report.
        /// Request Flow: ICustomReportService.UpdateCustomReportAsync() -> ICustomReportRepository.UpdateCustomReportAsync() -> SQL Server.
        /// Validation Details: None.
        /// Business Logic: Passes the diocese of the token and the signed-in user as UpdatedBy; the report type and the diocese are never changed.
        /// Repository Interaction: Runs StoredProcedure.CustomReportManage with ActionId DefaultNumber.Two (update) through IDapperHandler.ExecuteScalarAsync.
        /// Response Details: Done, NotFound, ColumnsInvalid or NameExists.
        /// </remarks>
        /// <param name="input">The identifier and the new values.</param>
        /// <returns>The outcome.</returns>
        public async Task<CustomReportSaveStatus> UpdateCustomReportAsync(CustomReportUpdateDTO input)
        {
            ArgumentNullException.ThrowIfNull(input);
            var parameters = CustomReportParameters.ForSave(input, (int)DefaultNumber.Two, userContext);
            parameters.Add(Params.Common.Id, input.Id, DbType.Int32);
            parameters.Add(Params.Common.UpdatedBy, userContext.UserId, DbType.Int32);
            int status = await dapperHandler.ExecuteScalarAsync<int>(StoredProcedure.CustomReportManage, parameters, CommandType.StoredProcedure);
            return (CustomReportSaveStatus)status;
        }

        #endregion PUT Methods

        #region DELETE Methods

        /// <summary>
        /// Deletes a custom report of the diocese (soft delete).
        /// </summary>
        /// <remarks>
        /// Purpose: The delete action of the list.
        /// Request Flow: ICustomReportService.DeleteCustomReportAsync() -> ICustomReportRepository.DeleteCustomReportAsync() -> SQL Server.
        /// Validation Details: None.
        /// Business Logic: Passes the diocese of the token and the signed-in user as UpdatedBy.
        /// Repository Interaction: Runs StoredProcedure.CustomReportManage with ActionId DefaultNumber.Three (delete) through IDapperHandler.ExecuteScalarAsync.
        /// Response Details: Done or NotFound.
        /// </remarks>
        /// <param name="id">The report identifier.</param>
        /// <returns>The outcome.</returns>
        public async Task<CustomReportSaveStatus> DeleteCustomReportAsync(int id)
        {
            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.ActionId, (int)DefaultNumber.Three, DbType.Int32);
            parameters.Add(Params.Common.DioceseId, userContext.DioceseId, DbType.Int32);
            parameters.Add(Params.Common.Id, id, DbType.Int32);
            parameters.Add(Params.Common.UpdatedBy, userContext.UserId, DbType.Int32);
            int status = await dapperHandler.ExecuteScalarAsync<int>(StoredProcedure.CustomReportManage, parameters, CommandType.StoredProcedure);
            return (CustomReportSaveStatus)status;
        }

        #endregion DELETE Methods
    }
}
