namespace CatholicConnect.Diocese.Infrastructure.Repositories.BishopMessage
{
    /// <summary>
    /// Repository of the Bishop's Message page of the Diocese microservice.
    /// Repository Responsibility:
    /// - Calls Diocese.usp_BishopMessage_Manage through IDapperHandler; the diocese and the user come from UserContextData, never from the request.
    /// </summary>
    public class BishopMessageRepository(IDapperHandler dapperHandler, UserContextData userContext): IBishopMessageRepository
    {
        #region GET Methods

        /// <summary>
        /// Reads the Bishop's message of the diocese with its current version.
        /// </summary>
        /// <remarks>
        /// Purpose: Fill the Bishop's Message page.
        /// Request Flow: IBishopMessageService.GetMessageAsync() -> BishopMessageRepository.GetMessageAsync() -> SQL Server.
        /// Validation Details: None.
        /// Business Logic: Passes the diocese of the token.
        /// Repository Interaction: Runs StoredProcedure.BishopMessageManage with ActionId DefaultNumber.One (get) through IDapperHandler.QueryFirstOrDefaultAsync.
        /// Response Details: The message with VersionNo, UpdatedOn and UpdatedByName, or null when the diocese has none yet.
        /// </remarks>
        /// <returns>The message or null.</returns>
        public async Task<BishopMessageResult?> GetMessageAsync()
        {
            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.ActionId, (int)DefaultNumber.One, DbType.Int32);
            parameters.Add(Params.Common.DioceseId, userContext.DioceseId, DbType.Int32);
            var message = await dapperHandler.QueryFirstOrDefaultAsync<BishopMessageResult>(StoredProcedure.BishopMessageManage, parameters, CommandType.StoredProcedure);
            return message;
        }

        /// <summary>
        /// Reads one page of the version history of the Bishop's message, newest first.
        /// </summary>
        /// <remarks>
        /// Purpose: Fill the Message History table.
        /// Request Flow: IBishopMessageService.GetMessageHistoryAsync() -> BishopMessageRepository.GetMessageHistoryAsync() -> SQL Server.
        /// Validation Details: None; the validator checked the query.
        /// Business Logic: Passes the diocese of the token, the page, the search text, the dates and the name filter; filtering and paging happen in SQL.
        /// Repository Interaction: Runs StoredProcedure.BishopMessageManage with ActionId DefaultNumber.Three (list) through IDapperHandler.QueryMultipleAsync (rows, then the total).
        /// Response Details: A page of rows with the total count.
        /// </remarks>
        /// <param name="query">Paging, search and filters.</param>
        /// <param name="updatedFromUtc">Inclusive UTC lower bound, or null.</param>
        /// <param name="updatedToUtcExclusive">Exclusive UTC upper bound, or null.</param>
        /// <returns>The page of versions.</returns>
        public async Task<PagedResult<BishopMessageVersionRowResult>> GetMessageHistoryAsync(BishopMessageHistoryQueryDTO query, DateTime? updatedFromUtc, DateTime? updatedToUtcExclusive)
        {
            ArgumentNullException.ThrowIfNull(query);
            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.ActionId, (int)DefaultNumber.Three, DbType.Int32);
            parameters.Add(Params.Common.DioceseId, userContext.DioceseId, DbType.Int32);
            parameters.Add(Params.Common.PageNumber, query.PageNumber, DbType.Int32);
            parameters.Add(Params.Common.PageSize, query.PageSize, DbType.Int32);
            parameters.Add(Params.Common.Search, query.Search, DbType.String, size: BishopMessageLimits.HistorySearchMaxLength);
            parameters.Add(Params.BishopMessage.UpdatedFromUtc, updatedFromUtc, DbType.DateTime2);
            parameters.Add(Params.BishopMessage.UpdatedToUtc, updatedToUtcExclusive, DbType.DateTime2);
            parameters.Add(Params.BishopMessage.UpdatedByName, query.UpdatedByName, DbType.String, size: BishopMessageLimits.UpdatedByNameMaxLength);
            var page = await dapperHandler.QueryMultipleAsync(StoredProcedure.BishopMessageManage, parameters, async grid => new PagedResult<BishopMessageVersionRowResult>
            {
                Items = (await grid.ReadAsync<BishopMessageVersionRowResult>()).ToList(),
                TotalCount = await grid.ReadSingleAsync<int>(),
                PageNumber = query.PageNumber,
                PageSize = query.PageSize
            }, CommandType.StoredProcedure);
            return page;
        }

        /// <summary>
        /// Reads one saved version of the Bishop's message with its text.
        /// </summary>
        /// <remarks>
        /// Purpose: View or compare a version.
        /// Request Flow: IBishopMessageService.GetMessageVersionAsync() -> BishopMessageRepository.GetMessageVersionAsync() -> SQL Server.
        /// Validation Details: None; the validator checked the number.
        /// Business Logic: Passes the diocese of the token, so a version of another diocese is never found.
        /// Repository Interaction: Runs StoredProcedure.BishopMessageManage with ActionId DefaultNumber.Four (get version) through IDapperHandler.QueryFirstOrDefaultAsync.
        /// Response Details: The version, or null when it does not exist.
        /// </remarks>
        /// <param name="versionNo">The version number.</param>
        /// <returns>The version or null.</returns>
        public async Task<BishopMessageVersionResult?> GetMessageVersionAsync(int versionNo)
        {
            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.ActionId, (int)DefaultNumber.Four, DbType.Int32);
            parameters.Add(Params.Common.DioceseId, userContext.DioceseId, DbType.Int32);
            parameters.Add(Params.BishopMessage.VersionNo, versionNo, DbType.Int32);
            var version = await dapperHandler.QueryFirstOrDefaultAsync<BishopMessageVersionResult>(StoredProcedure.BishopMessageManage, parameters, CommandType.StoredProcedure);
            return version;
        }

        /// <summary>
        /// Reads the time zone configured for the diocese of the token.
        /// </summary>
        /// <remarks>
        /// Purpose: Show and filter the history in the diocese time zone.
        /// Request Flow: IBishopMessageService -> BishopMessageRepository.GetTimeZoneIdAsync() -> SQL Server.
        /// Validation Details: None.
        /// Business Logic: Passes the diocese of the token.
        /// Repository Interaction: Runs StoredProcedure.BishopMessageManage with ActionId DefaultNumber.Six through IDapperHandler.QueryFirstOrDefaultAsync.
        /// Response Details: The IANA id, or null when none is configured.
        /// </remarks>
        /// <returns>The time zone id or null.</returns>
        public async Task<string?> GetTimeZoneIdAsync()
        {
            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.ActionId, (int)DefaultNumber.Six, DbType.Int32);
            parameters.Add(Params.Common.DioceseId, userContext.DioceseId, DbType.Int32);
            string? zone = await dapperHandler.QueryFirstOrDefaultAsync<string>(StoredProcedure.BishopMessageManage, parameters, CommandType.StoredProcedure);
            return zone;
        }

        #endregion GET Methods

        #region PUT Methods

        /// <summary>
        /// Saves the Bishop's message of the diocese (inserts the first one, replaces the current one) and records a version when the text changed.
        /// </summary>
        /// <remarks>
        /// Purpose: Save the Bishop's Message page.
        /// Request Flow: IBishopMessageService.SaveMessageAsync() -> BishopMessageRepository.SaveMessageAsync() -> SQL Server.
        /// Validation Details: None; the validator checked the text.
        /// Business Logic: Passes the diocese of the token, the signed-in user as CreatedBy and UpdatedBy, the version the administrator saw and the change summary.
        /// Repository Interaction: Runs StoredProcedure.BishopMessageManage with ActionId DefaultNumber.Two (save) through IDapperHandler.ExecuteScalarAsync.
        /// Response Details: 1 saved with a new version, 2 unchanged (no new version), 3 conflict.
        /// </remarks>
        /// <param name="input">The message.</param>
        /// <param name="changeSummary">The change summary of the new version.</param>
        /// <returns>The procedure result: 1, 2 or 3.</returns>
        public async Task<int> SaveMessageAsync(BishopMessageDTO input, string? changeSummary)
        {
            ArgumentNullException.ThrowIfNull(input);
            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.ActionId, (int)DefaultNumber.Two, DbType.Int32);
            parameters.Add(Params.Common.DioceseId, userContext.DioceseId, DbType.Int32);
            parameters.Add(Params.BishopMessage.Message, input.Message, DbType.String, size: BishopMessageLimits.UnboundedTextSize);
            parameters.Add(Params.Common.CreatedBy, userContext.UserId, DbType.Int32);
            parameters.Add(Params.Common.UpdatedBy, userContext.UserId, DbType.Int32);
            parameters.Add(Params.BishopMessage.ChangeSummary, changeSummary, DbType.String, size: BishopMessageLimits.ChangeSummaryMaxLength);
            parameters.Add(Params.BishopMessage.ExpectedVersionNo, input.ExpectedVersionNo, DbType.Int32);
            int result = await dapperHandler.ExecuteScalarAsync<int>(StoredProcedure.BishopMessageManage, parameters, CommandType.StoredProcedure);
            return result;
        }

        /// <summary>
        /// Restores a saved version as the current message, as a new version.
        /// </summary>
        /// <remarks>
        /// Purpose: Restore a version of the Bishop's message.
        /// Request Flow: IBishopMessageService.RestoreMessageVersionAsync() -> BishopMessageRepository.RestoreMessageVersionAsync() -> SQL Server.
        /// Validation Details: None; the validator checked the numbers.
        /// Business Logic: Passes the diocese of the token, the signed-in user, the version to restore, the version the administrator saw and the change summary.
        /// Repository Interaction: Runs StoredProcedure.BishopMessageManage with ActionId DefaultNumber.Five (restore) through IDapperHandler.ExecuteScalarAsync.
        /// Response Details: 1 restored, 2 version not found, 3 conflict, 4 already the current text.
        /// </remarks>
        /// <param name="input">The version and the expected current version.</param>
        /// <param name="changeSummary">The change summary of the new version.</param>
        /// <returns>The procedure result: 1, 2, 3 or 4.</returns>
        public async Task<int> RestoreMessageVersionAsync(BishopMessageRestoreDTO input, string? changeSummary)
        {
            ArgumentNullException.ThrowIfNull(input);
            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.ActionId, (int)DefaultNumber.Five, DbType.Int32);
            parameters.Add(Params.Common.DioceseId, userContext.DioceseId, DbType.Int32);
            parameters.Add(Params.Common.UpdatedBy, userContext.UserId, DbType.Int32);
            parameters.Add(Params.BishopMessage.VersionNo, input.VersionNo, DbType.Int32);
            parameters.Add(Params.BishopMessage.ExpectedVersionNo, input.ExpectedVersionNo, DbType.Int32);
            parameters.Add(Params.BishopMessage.ChangeSummary, changeSummary, DbType.String, size: BishopMessageLimits.ChangeSummaryMaxLength);
            int result = await dapperHandler.ExecuteScalarAsync<int>(StoredProcedure.BishopMessageManage, parameters, CommandType.StoredProcedure);
            return result;
        }

        #endregion PUT Methods
    }
}
