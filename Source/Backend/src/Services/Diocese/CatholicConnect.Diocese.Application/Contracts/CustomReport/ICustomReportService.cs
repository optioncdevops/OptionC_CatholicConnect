namespace CatholicConnect.Diocese.Application.Contracts.CustomReport
{
    /// <summary>
    /// Service contract for the Custom Report pages of the Diocese microservice (the report types Pastor, Staff, Religious Men and Religious Women).
    /// Service Responsibility:
    /// - Declares the custom report operations that return ResultArgs; every operation is limited to the signed-in user's diocese, and a column is only ever one of the server-owned catalogue.
    /// </summary>
    public interface ICustomReportService
    {
        #region GET Methods

        /// <summary>
        /// Returns one page of the custom reports of the diocese.
        /// </summary>
        /// <remarks>
        /// Purpose: The custom report list.
        /// Request Flow: CustomReportController.GetCustomReports() -> ICustomReportService.GetCustomReportListAsync().
        /// Validation Details: CustomReportQueryDTOValidator ran before the action.
        /// Business Logic: Delegates to the repository.
        /// Response Details: Success with a PagedResult of CustomReportSummaryResult; UnAuthorized; InternalServerError.
        /// </remarks>
        /// <param name="query">Paging, search and sort.</param>
        /// <returns>ResultArgs containing the page.</returns>
        Task<ResultArgs> GetCustomReportListAsync(CustomReportQueryDTO query);

        /// <summary>
        /// Returns one custom report of the diocese with its column ids.
        /// </summary>
        /// <remarks>
        /// Purpose: Fill the builder when a report is edited or viewed.
        /// Request Flow: CustomReportController.GetCustomReport() -> ICustomReportService.GetCustomReportByIdAsync().
        /// Validation Details: None.
        /// Business Logic: A report of another diocese or a deleted one answers NotFound.
        /// Response Details: Success with a CustomReportResult; UnAuthorized; NotFound; InternalServerError.
        /// </remarks>
        /// <param name="id">The report identifier.</param>
        /// <returns>ResultArgs containing the report.</returns>
        Task<ResultArgs> GetCustomReportByIdAsync(int id);

        /// <summary>
        /// Returns the column catalogue of a report type, grouped by category.
        /// </summary>
        /// <remarks>
        /// Purpose: Fill the column picker of the builder.
        /// Request Flow: CustomReportController.GetCustomReportColumns() -> ICustomReportService.GetCustomReportColumnsAsync().
        /// Validation Details: CustomReportColumnsQueryDTOValidator ran before the action.
        /// Business Logic: Groups the flat catalogue rows by category, in the catalogue order.
        /// Response Details: Success with a list of CustomReportColumnGroupResult; UnAuthorized; InternalServerError.
        /// </remarks>
        /// <param name="query">The report type.</param>
        /// <returns>ResultArgs containing the column groups.</returns>
        Task<ResultArgs> GetCustomReportColumnsAsync(CustomReportColumnsQueryDTO query);

        /// <summary>
        /// Runs a custom report, a saved one or the builder preview, and returns one page of it.
        /// </summary>
        /// <remarks>
        /// Purpose: The report viewer and the builder preview.
        /// Request Flow: CustomReportController.RunCustomReport() -> ICustomReportService.RunCustomReportAsync().
        /// Validation Details: CustomReportRunQueryDTOValidator ran before the action.
        /// Business Logic: A column id that is not an active catalogue column of the type is refused before anything is read (a saved report drops columns deactivated since it was saved).
        /// Response Details: Success with a CustomReportRunResult (the headers and the rows as arrays); UnAuthorized; NotFound; UnprocessableEntity; InternalServerError.
        /// </remarks>
        /// <param name="query">Paging, search, sort and the saved report or the type with its columns.</param>
        /// <returns>ResultArgs containing the columns and the rows of the page.</returns>
        Task<ResultArgs> RunCustomReportAsync(CustomReportRunQueryDTO query);

        #endregion GET Methods

        #region POST Methods

        /// <summary>
        /// Adds a custom report to the diocese.
        /// </summary>
        /// <remarks>
        /// Purpose: Save the builder of a new report.
        /// Request Flow: CustomReportController.SaveCustomReport() -> ICustomReportService.AddCustomReportAsync().
        /// Validation Details: CustomReportDTOValidator ran before the action.
        /// Business Logic: A positive result is the new id (Created); a duplicate name is Conflict; a column that is not valid is UnprocessableEntity.
        /// Response Details: Created with the new id; UnAuthorized; Conflict; UnprocessableEntity; InternalServerError.
        /// </remarks>
        /// <param name="input">The values of the new report.</param>
        /// <returns>ResultArgs with the outcome.</returns>
        Task<ResultArgs> AddCustomReportAsync(CustomReportDTO input);

        #endregion POST Methods

        #region PUT Methods

        /// <summary>
        /// Updates a custom report of the diocese.
        /// </summary>
        /// <remarks>
        /// Purpose: Save the builder of an existing report.
        /// Request Flow: CustomReportController.UpdateCustomReport() -> ICustomReportService.UpdateCustomReportAsync().
        /// Validation Details: CustomReportUpdateDTOValidator ran before the action.
        /// Business Logic: Done is "Updated Successfully."; NotFound is "No Record Found."; a duplicate name is Conflict; a column that is not valid is UnprocessableEntity.
        /// Response Details: Success; UnAuthorized; NotFound; Conflict; UnprocessableEntity; InternalServerError.
        /// </remarks>
        /// <param name="input">The identifier and the new values.</param>
        /// <returns>ResultArgs with the outcome.</returns>
        Task<ResultArgs> UpdateCustomReportAsync(CustomReportUpdateDTO input);

        #endregion PUT Methods

        #region DELETE Methods

        /// <summary>
        /// Deletes a custom report of the diocese (soft delete).
        /// </summary>
        /// <remarks>
        /// Purpose: The delete action of the list.
        /// Request Flow: CustomReportController.DeleteCustomReport() -> ICustomReportService.DeleteCustomReportAsync().
        /// Validation Details: None.
        /// Business Logic: Done is "Deleted Successfully."; NotFound is "No Record Found.".
        /// Response Details: Success; UnAuthorized; NotFound; InternalServerError.
        /// </remarks>
        /// <param name="id">The report identifier.</param>
        /// <returns>ResultArgs with the outcome.</returns>
        Task<ResultArgs> DeleteCustomReportAsync(int id);

        #endregion DELETE Methods
    }
}
