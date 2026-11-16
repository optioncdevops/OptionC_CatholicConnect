namespace CatholicConnect.ParishAcutis.Infrastructure.Interfaces.LiturgyReadingImport
{
    /// <summary>
    /// Repository interface for the Excel import of the liturgy readings in the ParishAcutis microservice.
    /// Repository Responsibility:
    /// - Declares the two steps of ParishAcutis.usp_LiturgyReading_Import used by LiturgyReadingImportService: the existing-date check and the all-or-nothing commit.
    /// </summary>
    public interface ILiturgyReadingImportRepository
    {
        #region GET Methods

        /// <summary>
        /// Finds which dates of the import rows already have a reading.
        /// </summary>
        /// <remarks>
        /// Purpose: The validate and commit steps refuse a date that is taken.
        /// Request Flow: ILiturgyReadingImportService -> ILiturgyReadingImportRepository.GetExistingDatesAsync() -> SQL Server.
        /// Validation Details: None; the rows were read and checked by the service.
        /// Business Logic: Sends only the row numbers and the dates (the texts are not needed and are sent empty) in one call; a deleted reading does not count.
        /// Repository Interaction: Runs StoredProcedure.LiturgyReadingImport with ActionId DefaultNumber.One (existing dates) and the rows as the table type StoredProcedure.LiturgyReadingImportType through IDapperHandler.QueryAsync.
        /// Response Details: The row number and date of every row whose date is taken (empty when none).
        /// </remarks>
        /// <param name="rows">The rows that have a usable date.</param>
        /// <returns>The rows whose date already has a reading.</returns>
        Task<List<LiturgyImportExistingDateResult>> GetExistingDatesAsync(List<LiturgyReadingImportRowDTO> rows);

        #endregion GET Methods

        #region POST Methods

        /// <summary>
        /// Saves every row of the import file in one transaction.
        /// </summary>
        /// <remarks>
        /// Purpose: The Save Data step of the import.
        /// Request Flow: ILiturgyReadingImportService -> ILiturgyReadingImportRepository.ImportRowsAsync() -> SQL Server.
        /// Validation Details: Parameter mapping only; the rows were checked by the service.
        /// Business Logic: Passes UserContextData.UserId as CreatedBy; the procedure inserts all rows or none (a taken date answers -1).
        /// Repository Interaction: Runs StoredProcedure.LiturgyReadingImport with ActionId DefaultNumber.Two (commit) and the rows as the table type StoredProcedure.LiturgyReadingImportType through IDapperHandler.QuerySingleAsync.
        /// Response Details: The outcome row: the number of readings inserted, or a negative LiturgyReadingSaveStatus.
        /// </remarks>
        /// <param name="rows">The rows to save (every one without an error).</param>
        /// <returns>The outcome of the commit.</returns>
        Task<LiturgyImportSaveResult> ImportRowsAsync(List<LiturgyReadingImportRowDTO> rows);

        #endregion POST Methods
    }
}
