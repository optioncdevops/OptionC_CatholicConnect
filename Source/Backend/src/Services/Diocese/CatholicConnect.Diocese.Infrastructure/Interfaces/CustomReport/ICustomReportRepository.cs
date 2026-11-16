namespace CatholicConnect.Diocese.Infrastructure.Interfaces.CustomReport
{
    /// <summary>
    /// Repository interface for the Custom Report pages of the Diocese microservice.
    /// Repository Responsibility:
    /// - Declares the Diocese.usp_CustomReport_Manage and Diocese.usp_CustomReport_Run calls used by CustomReportService; the diocese and the user come from UserContextData, never from a request.
    /// </summary>
    public interface ICustomReportRepository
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
        Task<PagedResult<CustomReportSummaryResult>> GetCustomReportListAsync(CustomReportQueryDTO query);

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
        Task<CustomReportResult?> GetCustomReportByIdAsync(int id);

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
        Task<List<CustomReportColumnResult>> GetCustomReportColumnsAsync(int typeId);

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
        Task<CustomReportPageResult> RunCustomReportAsync(int typeId, List<int> columnIds, PagedQueryDTO paging);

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
        Task<int> AddCustomReportAsync(CustomReportDTO input);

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
        Task<CustomReportSaveStatus> UpdateCustomReportAsync(CustomReportUpdateDTO input);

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
        Task<CustomReportSaveStatus> DeleteCustomReportAsync(int id);

        #endregion DELETE Methods
    }
}
