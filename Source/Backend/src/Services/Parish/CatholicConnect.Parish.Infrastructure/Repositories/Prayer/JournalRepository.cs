namespace CatholicConnect.Parish.Infrastructure.Repositories.Prayer
{
    /// <summary>
    /// Dapper (SQL Server) implementation of IJournalRepository for the Parish microservice.
    /// Infrastructure Responsibility:
    /// - Calls Parish.usp_PrayerJournal_Manage through IDapperHandler with the parish and the user of UserContextData; only Result DTOs leave this layer.
    /// </summary>
    public class JournalRepository(IDapperHandler dapperHandler, UserContextData userContext): IJournalRepository
    {
        #region GET Methods

        /// <summary>
        /// Reads one page of the caller's journal entries and the total count.
        /// </summary>
        /// <remarks>
        /// Purpose: The entries list of the prayer journal.
        /// Request Flow: IJournalService.GetEntriesAsync() -> IJournalRepository.GetEntriesAsync() -> SQL Server.
        /// Validation Details: None; the query was validated before the action ran.
        /// Business Logic: The procedure lists only the caller's own entries of the parish, newest first.
        /// Repository Interaction: Runs StoredProcedure.PrayerJournalManage with ActionId DefaultNumber.One through IDapperHandler.QueryMultipleAsync.
        /// Response Details: A PagedResult of JournalEntryResult.
        /// </remarks>
        /// <param name="query">The paging.</param>
        /// <returns>The page and the total count.</returns>
        public async Task<PagedResult<JournalEntryResult>> GetEntriesAsync(JournalQueryDTO query)
        {
            ArgumentNullException.ThrowIfNull(query);
            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.ActionId, (int)DefaultNumber.One, DbType.Int32);
            parameters.Add(Params.Common.ParishId, userContext.ParishId, DbType.Int32);
            parameters.Add(Params.Authentication.UserId, userContext.UserId, DbType.Int32);
            parameters.Add(Params.Common.PageNumber, query.PageNumber, DbType.Int32);
            parameters.Add(Params.Common.PageSize, query.PageSize, DbType.Int32);
            var page = await dapperHandler.QueryMultipleAsync(StoredProcedure.PrayerJournalManage, parameters, async grid => new PagedResult<JournalEntryResult>
            {
                Items = [.. await grid.ReadAsync<JournalEntryResult>()],
                TotalCount = await grid.ReadSingleAsync<int>(),
                PageNumber = query.PageNumber,
                PageSize = query.PageSize
            }, CommandType.StoredProcedure);
            return page;
        }

        #endregion GET Methods

        #region POST Methods

        /// <summary>
        /// Saves an entry in the caller's journal.
        /// </summary>
        /// <remarks>
        /// Purpose: The Save Entry button of the prayer journal.
        /// Request Flow: IJournalService.AddAsync() -> IJournalRepository.AddAsync() -> SQL Server.
        /// Validation Details: None; the form was validated before the action ran.
        /// Business Logic: The procedure trims the text, refuses an empty one and dates the entry with the server's date.
        /// Repository Interaction: Runs StoredProcedure.PrayerJournalManage with ActionId DefaultNumber.Two through IDapperHandler.QuerySingleAsync.
        /// Response Details: The new identifier in Result, 0 when the entry is empty.
        /// </remarks>
        /// <param name="input">The entry.</param>
        /// <returns>The new identifier in Result.</returns>
        public async Task<JournalSaveResult> AddAsync(JournalEntryDTO input)
        {
            ArgumentNullException.ThrowIfNull(input);
            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.ActionId, (int)DefaultNumber.Two, DbType.Int32);
            parameters.Add(Params.Common.ParishId, userContext.ParishId, DbType.Int32);
            parameters.Add(Params.Authentication.UserId, userContext.UserId, DbType.Int32);
            parameters.Add(Params.Journal.Entry, input.Entry, DbType.String, size: PrayerTodayLimits.JournalEntryMaxLength);
            var outcome = await dapperHandler.QuerySingleAsync<JournalSaveResult>(StoredProcedure.PrayerJournalManage, parameters, CommandType.StoredProcedure);
            return outcome;
        }

        #endregion POST Methods

        #region DELETE Methods

        /// <summary>
        /// Deletes an entry of the caller's journal.
        /// </summary>
        /// <remarks>
        /// Purpose: The delete action of a journal entry.
        /// Request Flow: IJournalService.DeleteAsync() -> IJournalRepository.DeleteAsync() -> SQL Server.
        /// Validation Details: None.
        /// Business Logic: The procedure marks only the caller's own entry as deleted.
        /// Repository Interaction: Runs StoredProcedure.PrayerJournalManage with ActionId DefaultNumber.Three through IDapperHandler.QuerySingleAsync.
        /// Response Details: 1 in Result when deleted, 0 when there is no such entry of the caller.
        /// </remarks>
        /// <param name="id">The entry identifier.</param>
        /// <returns>The outcome in Result.</returns>
        public async Task<JournalSaveResult> DeleteAsync(int id)
        {
            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.ActionId, (int)DefaultNumber.Three, DbType.Int32);
            parameters.Add(Params.Common.ParishId, userContext.ParishId, DbType.Int32);
            parameters.Add(Params.Authentication.UserId, userContext.UserId, DbType.Int32);
            parameters.Add(Params.Common.Id, id, DbType.Int32);
            var outcome = await dapperHandler.QuerySingleAsync<JournalSaveResult>(StoredProcedure.PrayerJournalManage, parameters, CommandType.StoredProcedure);
            return outcome;
        }

        #endregion DELETE Methods
    }
}
