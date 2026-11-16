namespace CatholicConnect.Parish.Infrastructure.Repositories.Report
{
    /// <summary>
    /// Dapper (SQL Server) implementation of ICustomReportRepository for the Parish microservice.
    /// Infrastructure Responsibility:
    /// - Calls Parish.usp_CustomReport_Manage and Parish.usp_CustomReport_Run through IDapperHandler for the parish and the caller of UserContextData; only
    ///   Result DTOs leave this layer. The column names of a run come from the catalogue in SQL (decision P73); this class sends ids only.
    /// </summary>
    public class CustomReportRepository(IDapperHandler dapperHandler, UserContextData userContext): ICustomReportRepository
    {
        #region GET Methods

        /// <summary>
        /// Reads the catalogue columns of a report type.
        /// </summary>
        /// <remarks>
        /// Purpose: The column picker of the builder.
        /// Request Flow: ICustomReportService.GetColumnsAsync() -> ICustomReportRepository.GetColumnsAsync() -> SQL Server.
        /// Validation Details: None; the type was bound by the model binder (an unknown value is refused there).
        /// Business Logic: The columns of the type by category order and order.
        /// Repository Interaction: Runs StoredProcedure.CustomReportManage with ActionId DefaultNumber.Six through IDapperHandler.QueryAsync.
        /// Response Details: The columns.
        /// </remarks>
        /// <param name="reportType">The report type.</param>
        /// <returns>The columns.</returns>
        public async Task<List<CustomReportColumnResult>> GetColumnsAsync(CustomReportType reportType)
        {
            var parameters = Scope(DefaultNumber.Six);
            parameters.Add(Params.CustomReport.ReportType, (byte)reportType, DbType.Byte);
            var columns = await dapperHandler.QueryAsync<CustomReportColumnResult>(StoredProcedure.CustomReportManage, parameters, CommandType.StoredProcedure);
            return [.. columns];
        }

        /// <summary>
        /// Reads one page of the live custom reports of the signed-in user's parish.
        /// </summary>
        /// <remarks>
        /// Purpose: The Custom Reports list.
        /// Request Flow: ICustomReportService.GetReportsAsync() -> ICustomReportRepository.GetReportsAsync() -> SQL Server.
        /// Validation Details: None; the query DTO was validated before the action ran.
        /// Business Logic: Search on the prefix of the name or the code; sort name (default), code, reportType, createdAt.
        /// Repository Interaction: Runs StoredProcedure.CustomReportManage with ActionId DefaultNumber.Five through IDapperHandler.QueryMultipleAsync.
        /// Response Details: One page and the total count.
        /// </remarks>
        /// <param name="query">The paging, the search and the sort.</param>
        /// <returns>The page.</returns>
        public async Task<PagedResult<CustomReportListResult>> GetReportsAsync(CustomReportListQueryDTO query)
        {
            ArgumentNullException.ThrowIfNull(query);
            var parameters = Scope(DefaultNumber.Five);
            ReportParameters.AddPaging(parameters, query);
            var page = await dapperHandler.QueryMultipleAsync(StoredProcedure.CustomReportManage, parameters, async grid => new PagedResult<CustomReportListResult>
            {
                Items = [.. await grid.ReadAsync<CustomReportListResult>()],
                TotalCount = await grid.ReadSingleAsync<int>(),
                PageNumber = query.PageNumber,
                PageSize = query.PageSize
            }, CommandType.StoredProcedure);
            return page;
        }

        /// <summary>
        /// Reads one custom report of the signed-in user's parish with its columns.
        /// </summary>
        /// <remarks>
        /// Purpose: The edit form, the viewer, the print and the export.
        /// Request Flow: ICustomReportService -> ICustomReportRepository.GetReportAsync() -> SQL Server.
        /// Validation Details: None.
        /// Business Logic: A report of another parish or a deleted one is not found.
        /// Repository Interaction: Runs StoredProcedure.CustomReportManage with ActionId DefaultNumber.Four through IDapperHandler.QueryMultipleAsync.
        /// Response Details: The report with its columns in order, or null.
        /// </remarks>
        /// <param name="id">The report identifier.</param>
        /// <returns>The report or null.</returns>
        public async Task<CustomReportResult?> GetReportAsync(int id)
        {
            var parameters = Scope(DefaultNumber.Four);
            parameters.Add(Params.Common.Id, id, DbType.Int32);
            var report = await dapperHandler.QueryMultipleAsync(StoredProcedure.CustomReportManage, parameters, async grid =>
            {
                var header = await grid.ReadFirstOrDefaultAsync<CustomReportResult>();
                var columns = await grid.ReadAsync<CustomReportColumnResult>();
                header?.Columns = [.. columns];
                return header;
            }, CommandType.StoredProcedure);
            return report;
        }

        /// <summary>
        /// Runs a custom report for the signed-in user's parish.
        /// </summary>
        /// <remarks>
        /// Purpose: The preview of the builder, the viewer, the print and the export.
        /// Request Flow: ICustomReportService -> ICustomReportRepository.RunAsync() -> SQL Server.
        /// Validation Details: None; the procedure keeps only catalogue columns of the type that exist in the type's view (the whitelist of P73).
        /// Business Logic: Sends the type, the column ids with their order and the page; reads the columns, the rows (one value per column, by the column of the
        /// view) and the count.
        /// Repository Interaction: Runs StoredProcedure.CustomReportRun through IDapperHandler.QueryMultipleAsync.
        /// Response Details: The columns, the rows of the page and the total count.
        /// </remarks>
        /// <param name="reportType">The report type.</param>
        /// <param name="columnIds">The chosen columns, in order.</param>
        /// <param name="pageNumber">The page number.</param>
        /// <param name="pageSize">The page size.</param>
        /// <returns>The page.</returns>
        public async Task<CustomReportDataResult> RunAsync(CustomReportType reportType, IReadOnlyList<int> columnIds, int pageNumber, int pageSize)
        {
            ArgumentNullException.ThrowIfNull(columnIds);
            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.ParishId, userContext.ParishId, DbType.Int32);
            parameters.Add(Params.CustomReport.ReportType, (byte)reportType, DbType.Byte);
            parameters.Add(Params.CustomReport.Columns, ToColumnTable(columnIds).AsTableValuedParameter(StoredProcedure.CustomReportColumnType));
            parameters.Add(Params.Common.PageNumber, pageNumber, DbType.Int32);
            parameters.Add(Params.Common.PageSize, pageSize, DbType.Int32);
            var data = await dapperHandler.QueryMultipleAsync(StoredProcedure.CustomReportRun, parameters, async grid =>
            {
                List<CustomReportColumnResult> columns = [.. await grid.ReadAsync<CustomReportColumnResult>()];
                var rows = (await grid.ReadAsync()).Cast<IDictionary<string, object?>>();
                return new CustomReportDataResult
                {
                    Columns = columns,
                    Rows = [.. rows.Select(row => ToRow(row, columns))],
                    TotalCount = await grid.ReadSingleAsync<int>(),
                    PageNumber = pageNumber,
                    PageSize = pageSize
                };
            }, CommandType.StoredProcedure);
            return data;
        }

        #endregion GET Methods

        #region POST Methods

        /// <summary>
        /// Adds a custom report to the signed-in user's parish.
        /// </summary>
        /// <remarks>
        /// Purpose: Save the builder of a new report.
        /// Request Flow: ICustomReportService.SaveReportAsync() -> ICustomReportRepository.AddReportAsync() -> SQL Server.
        /// Validation Details: Parameter mapping only.
        /// Business Logic: Passes UserContextData.ParishId and UserId; the procedure checks the columns against the catalogue of the type and the name, and gives
        /// the code from Parish.CodeCounter kind 10.
        /// Repository Interaction: Runs StoredProcedure.CustomReportManage with ActionId DefaultNumber.One through IDapperHandler.QuerySingleAsync.
        /// Response Details: The outcome row: the new identifier, or a CustomReportSaveStatus.
        /// </remarks>
        /// <param name="input">The form.</param>
        /// <returns>The outcome.</returns>
        public async Task<CustomReportSaveResult> AddReportAsync(CustomReportDTO input)
        {
            ArgumentNullException.ThrowIfNull(input);
            var parameters = Scope(DefaultNumber.One);
            parameters.Add(Params.CustomReport.ReportType, (byte)input.ReportType, DbType.Byte);
            AddFormParameters(parameters, input.Name, input.Description, input.ColumnIds);
            var outcome = await dapperHandler.QuerySingleAsync<CustomReportSaveResult>(StoredProcedure.CustomReportManage, parameters, CommandType.StoredProcedure);
            return outcome;
        }

        #endregion POST Methods

        #region PUT Methods

        /// <summary>
        /// Updates a custom report of the signed-in user's parish.
        /// </summary>
        /// <remarks>
        /// Purpose: Save the builder of an existing report.
        /// Request Flow: ICustomReportService.UpdateReportAsync() -> ICustomReportRepository.UpdateReportAsync() -> SQL Server.
        /// Validation Details: Parameter mapping only.
        /// Business Logic: The type is the stored one; the columns are replaced.
        /// Repository Interaction: Runs StoredProcedure.CustomReportManage with ActionId DefaultNumber.Two through IDapperHandler.QuerySingleAsync.
        /// Response Details: The outcome row: a CustomReportSaveStatus.
        /// </remarks>
        /// <param name="input">The form with the identifier.</param>
        /// <returns>The outcome.</returns>
        public async Task<CustomReportSaveResult> UpdateReportAsync(CustomReportUpdateDTO input)
        {
            ArgumentNullException.ThrowIfNull(input);
            var parameters = Scope(DefaultNumber.Two);
            parameters.Add(Params.Common.Id, input.Id, DbType.Int32);
            AddFormParameters(parameters, input.Name, input.Description, input.ColumnIds);
            var outcome = await dapperHandler.QuerySingleAsync<CustomReportSaveResult>(StoredProcedure.CustomReportManage, parameters, CommandType.StoredProcedure);
            return outcome;
        }

        #endregion PUT Methods

        #region DELETE Methods

        /// <summary>
        /// Deletes (soft delete) a custom report of the signed-in user's parish.
        /// </summary>
        /// <remarks>
        /// Purpose: The delete action of the list.
        /// Request Flow: ICustomReportService.DeleteReportAsync() -> ICustomReportRepository.DeleteReportAsync() -> SQL Server.
        /// Validation Details: Parameter mapping only.
        /// Business Logic: A report of another parish is not found.
        /// Repository Interaction: Runs StoredProcedure.CustomReportManage with ActionId DefaultNumber.Three through IDapperHandler.QuerySingleAsync.
        /// Response Details: The outcome row: a CustomReportSaveStatus.
        /// </remarks>
        /// <param name="id">The report identifier.</param>
        /// <returns>The outcome.</returns>
        public async Task<CustomReportSaveResult> DeleteReportAsync(int id)
        {
            var parameters = Scope(DefaultNumber.Three);
            parameters.Add(Params.Common.Id, id, DbType.Int32);
            var outcome = await dapperHandler.QuerySingleAsync<CustomReportSaveResult>(StoredProcedure.CustomReportManage, parameters, CommandType.StoredProcedure);
            return outcome;
        }

        #endregion DELETE Methods

        #region Helpers

        /// <summary>
        /// Starts the parameter set of a manage call: the action, the parish of the token and the caller (the audit user).
        /// </summary>
        /// <param name="action">The ActionId.</param>
        /// <returns>The parameter set.</returns>
        public DynamicParameters Scope(DefaultNumber action)
        {
            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.ActionId, (int)action, DbType.Int32);
            parameters.Add(Params.Common.ParishId, userContext.ParishId, DbType.Int32);
            parameters.Add(Params.Authentication.UserId, userContext.UserId, DbType.Int32);
            return parameters;
        }

        /// <summary>
        /// Adds the name, the description and the columns an add and an update share.
        /// </summary>
        /// <param name="parameters">The parameter set of the call.</param>
        /// <param name="name">The name.</param>
        /// <param name="description">The description, or null.</param>
        /// <param name="columnIds">The chosen columns, in order.</param>
        public static void AddFormParameters(DynamicParameters parameters, string name, string? description, IReadOnlyList<int> columnIds)
        {
            ArgumentNullException.ThrowIfNull(parameters);
            ArgumentNullException.ThrowIfNull(columnIds);
            parameters.Add(Params.Common.Name, name, DbType.String, size: CustomReportLimits.NameMaxLength);
            parameters.Add(Params.CustomReport.Description, description, DbType.String, size: CustomReportLimits.DescriptionMaxLength);
            parameters.Add(Params.CustomReport.Columns, ToColumnTable(columnIds).AsTableValuedParameter(StoredProcedure.CustomReportColumnType));
        }

        /// <summary>
        /// Builds the table-valued parameter of the chosen columns (the table type Parish.CustomReportColumnType: the id and its position; each id once, the first
        /// position kept).
        /// </summary>
        /// <param name="columnIds">The chosen columns, in order.</param>
        /// <returns>The table to pass as StoredProcedure.CustomReportColumnType.</returns>
        public static DataTable ToColumnTable(IReadOnlyList<int> columnIds)
        {
            ArgumentNullException.ThrowIfNull(columnIds);
            var table = new DataTable();
            table.Columns.Add(CustomReportLimits.ColumnIdField, typeof(int));
            table.Columns.Add(CustomReportLimits.SortOrderField, typeof(short));
            short position = 0;
            foreach (int id in columnIds.Distinct())
            {
                position++;
                table.Rows.Add(id, position);
            }

            return table;
        }

        /// <summary>
        /// A row of a run: its key (the RowKey column, the view's Id) and the values in the order of the columns (the row is keyed by the column of the view; a
        /// missing or DBNull value is null).
        /// </summary>
        /// <param name="row">The row as read by Dapper.</param>
        /// <param name="columns">The columns, in order.</param>
        /// <returns>The row.</returns>
        public static CustomReportRowResult ToRow(IDictionary<string, object?> row, IReadOnlyList<CustomReportColumnResult> columns)
        {
            ArgumentNullException.ThrowIfNull(row);
            ArgumentNullException.ThrowIfNull(columns);
            return new CustomReportRowResult
            {
                Id = row.TryGetValue(CustomReportLimits.RowKeyField, out object? key) && key is int id ? id : 0,
                Values = [.. columns.Select(column => row.TryGetValue(column.ColumnName, out object? value) && value is not DBNull ? value : null)]
            };
        }

        #endregion Helpers
    }
}
