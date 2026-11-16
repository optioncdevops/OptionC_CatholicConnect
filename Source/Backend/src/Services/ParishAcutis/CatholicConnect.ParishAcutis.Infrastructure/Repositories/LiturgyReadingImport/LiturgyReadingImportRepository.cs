namespace CatholicConnect.ParishAcutis.Infrastructure.Repositories.LiturgyReadingImport
{
    /// <summary>
    /// Dapper (SQL Server) implementation of ILiturgyReadingImportRepository for the ParishAcutis microservice.
    /// Infrastructure Responsibility:
    /// - Calls ParishAcutis.usp_LiturgyReading_Import through IDapperHandler with the rows as a table-valued parameter; the creator column comes from UserContextData; only Result DTOs leave this layer.
    /// </summary>
    public class LiturgyReadingImportRepository(IDapperHandler dapperHandler, UserContextData userContext): ILiturgyReadingImportRepository
    {
        #region GET Methods

        /// <summary>
        /// Finds which dates of the import rows already have a reading.
        /// </summary>
        /// <remarks>
        /// Purpose: The validate and commit steps refuse a date that is taken.
        /// Request Flow: ILiturgyReadingImportService -> ILiturgyReadingImportRepository.GetExistingDatesAsync() -> SQL Server.
        /// Validation Details: None; the rows were read and checked by the service.
        /// Business Logic: Sends only the row numbers and the dates (the texts are sent empty, the procedure does not read them) in one call; a deleted reading does not count.
        /// Repository Interaction: Runs StoredProcedure.LiturgyReadingImport with ActionId DefaultNumber.One (existing dates) and the rows as the table type StoredProcedure.LiturgyReadingImportType through IDapperHandler.QueryAsync.
        /// Response Details: The row number and date of every row whose date is taken (empty when none).
        /// </remarks>
        /// <param name="rows">The rows that have a usable date.</param>
        /// <returns>The rows whose date already has a reading.</returns>
        public async Task<List<LiturgyImportExistingDateResult>> GetExistingDatesAsync(List<LiturgyReadingImportRowDTO> rows)
        {
            ArgumentNullException.ThrowIfNull(rows);
            using var table = new DataTable();
            table.Columns.Add(nameof(LiturgyReadingImportRowDTO.RowNumber), typeof(int));
            table.Columns.Add(nameof(LiturgyReadingImportRowDTO.LiturgyDate), typeof(DateTime));
            table.Columns.Add(nameof(LiturgyReadingImportRowDTO.LiturgyTitle), typeof(string));
            table.Columns.Add(nameof(LiturgyReadingImportRowDTO.FirstReading), typeof(string));
            table.Columns.Add(nameof(LiturgyReadingImportRowDTO.Psalms), typeof(string));
            table.Columns.Add(nameof(LiturgyReadingImportRowDTO.SecondReading), typeof(string));
            table.Columns.Add(nameof(LiturgyReadingImportRowDTO.Alleluia), typeof(string));
            table.Columns.Add(nameof(LiturgyReadingImportRowDTO.Gospel), typeof(string));
            table.Columns.Add(nameof(LiturgyReadingImportRowDTO.DayOfSpecial), typeof(string));
            table.Columns.Add(nameof(LiturgyReadingImportRowDTO.Notes), typeof(string));
            foreach (var row in rows)
            {
                table.Rows.Add(row.RowNumber, row.LiturgyDate?.ToDateTime(TimeOnly.MinValue), string.Empty, string.Empty, null, null, string.Empty, string.Empty, null, null);
            }

            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.ActionId, (int)DefaultNumber.One, DbType.Int32);
            parameters.Add(Params.LiturgyReadingImport.Rows, table.AsTableValuedParameter(StoredProcedure.LiturgyReadingImportType));
            var existing = await dapperHandler.QueryAsync<LiturgyImportExistingDateResult>(StoredProcedure.LiturgyReadingImport, parameters, CommandType.StoredProcedure);
            return [.. existing];
        }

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
        public async Task<LiturgyImportSaveResult> ImportRowsAsync(List<LiturgyReadingImportRowDTO> rows)
        {
            ArgumentNullException.ThrowIfNull(rows);
            using var table = new DataTable();
            table.Columns.Add(nameof(LiturgyReadingImportRowDTO.RowNumber), typeof(int));
            table.Columns.Add(nameof(LiturgyReadingImportRowDTO.LiturgyDate), typeof(DateTime));
            table.Columns.Add(nameof(LiturgyReadingImportRowDTO.LiturgyTitle), typeof(string));
            table.Columns.Add(nameof(LiturgyReadingImportRowDTO.FirstReading), typeof(string));
            table.Columns.Add(nameof(LiturgyReadingImportRowDTO.Psalms), typeof(string));
            table.Columns.Add(nameof(LiturgyReadingImportRowDTO.SecondReading), typeof(string));
            table.Columns.Add(nameof(LiturgyReadingImportRowDTO.Alleluia), typeof(string));
            table.Columns.Add(nameof(LiturgyReadingImportRowDTO.Gospel), typeof(string));
            table.Columns.Add(nameof(LiturgyReadingImportRowDTO.DayOfSpecial), typeof(string));
            table.Columns.Add(nameof(LiturgyReadingImportRowDTO.Notes), typeof(string));
            foreach (var row in rows)
            {
                table.Rows.Add(row.RowNumber, row.LiturgyDate?.ToDateTime(TimeOnly.MinValue), row.LiturgyTitle, row.FirstReading, row.Psalms, row.SecondReading, row.Alleluia, row.Gospel, row.DayOfSpecial, row.Notes);
            }

            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.ActionId, (int)DefaultNumber.Two, DbType.Int32);
            parameters.Add(Params.LiturgyReadingImport.Rows, table.AsTableValuedParameter(StoredProcedure.LiturgyReadingImportType));
            parameters.Add(Params.Common.CreatedBy, userContext.UserId, DbType.Int32);
            var outcome = await dapperHandler.QuerySingleAsync<LiturgyImportSaveResult>(StoredProcedure.LiturgyReadingImport, parameters, CommandType.StoredProcedure);
            return outcome;
        }

        #endregion POST Methods
    }
}
