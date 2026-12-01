namespace CatholicConnect.ParishAcutis.Infrastructure.Repositories.CfrSyncQueue
{
    /// <summary>
    /// Dapper implementation of ICfrSyncUserRepository over ParishAcutis.usp_CfrSyncUser_Manage (script 606).
    /// </summary>
    public class CfrSyncUserRepository(IDapperHandler dapperHandler): ICfrSyncUserRepository
    {
        #region GET Methods

        /// <summary>
        /// Reads the users that have to be pushed: new in an enabled diocese or parish, with a changed e-mail, or due for a retry.
        /// </summary>
        /// <remarks>
        /// Purpose: Find the users added or changed in the Diocese and Parish portals without a trigger in their write procedures.
        /// Request Flow: ICfrSyncUserProcessor.ProcessPendingAsync() -> CfrSyncUserRepository.GetPendingCfrSyncUsersAsync() -> SQL Server.
        /// Validation Details: None; the processor gives the limits.
        /// Business Logic: The procedure lists only users whose organization is enabled in CFR and compares the e-mail hash with the one last pushed.
        /// Repository Interaction: Runs StoredProcedure.CfrSyncUserManage with ActionId DefaultNumber.One through IDapperHandler.QueryAsync.
        /// Response Details: The user entry type, account id and failed attempts of each user, lowest id first.
        /// </remarks>
        /// <param name="query">The kind of page, the batch size and the attempt limit.</param>
        /// <returns>The users to push.</returns>
        public async Task<List<CfrSyncUserItemResult>> GetPendingCfrSyncUsersAsync(CfrSyncUserQueryDTO query)
        {
            ArgumentNullException.ThrowIfNull(query);
            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.ActionId, (int)DefaultNumber.One, DbType.Int32);
            parameters.Add(Params.CfrSyncUser.Kind, (byte)query.Kind, DbType.Byte);
            parameters.Add(Params.CfrSyncUser.BatchSize, query.BatchSize, DbType.Int32);
            parameters.Add(Params.CfrSyncUser.MaxAttempts, query.MaxAttempts, DbType.Int32);
            var users = await dapperHandler.QueryAsync<CfrSyncUserItemResult>(StoredProcedure.CfrSyncUserManage, parameters, CommandType.StoredProcedure);
            return [.. users];
        }

        #endregion GET Methods

        #region POST Methods

        /// <summary>
        /// Records the result of the push of one user with its current e-mail.
        /// </summary>
        /// <remarks>
        /// Purpose: Remember what was pushed, so a user is pushed again only after a change of the e-mail or a due retry.
        /// Request Flow: ICfrSyncUserProcessor.ProcessPendingAsync() -> CfrSyncUserRepository.SaveCfrSyncUserResultAsync() -> SQL Server.
        /// Validation Details: None.
        /// Business Logic: Only a hash of the e-mail is stored; a failure waits the given minutes.
        /// Repository Interaction: Runs StoredProcedure.CfrSyncUserManage with ActionId DefaultNumber.Two through IDapperHandler.ExecuteScalarAsync.
        /// Response Details: The rows written: 1, or 0 when the user is no longer a CFR user entry.
        /// </remarks>
        /// <param name="input">The user entry, the outcome, the attempts so far and the retry delay.</param>
        /// <returns>The rows written.</returns>
        public async Task<int> SaveCfrSyncUserResultAsync(CfrSyncUserResultDTO input)
        {
            ArgumentNullException.ThrowIfNull(input);
            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.ActionId, (int)DefaultNumber.Two, DbType.Int32);
            parameters.Add(Params.CfrSyncUser.EntityTypeId, (byte)input.EntityType, DbType.Byte);
            parameters.Add(Params.CfrSyncUser.EntityId, input.EntityId, DbType.Int32);
            parameters.Add(Params.CfrSyncUser.Success, input.Success, DbType.Boolean);
            parameters.Add(Params.CfrSyncUser.Attempts, input.Attempts, DbType.Int32);
            parameters.Add(Params.CfrSyncUser.DelayMinutes, input.DelayMinutes, DbType.Int32);
            int rows = await dapperHandler.ExecuteScalarAsync<int>(StoredProcedure.CfrSyncUserManage, parameters, CommandType.StoredProcedure);
            return rows;
        }

        #endregion POST Methods
    }
}
