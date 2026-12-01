namespace CatholicConnect.ParishAcutis.Infrastructure.Interfaces.CfrSyncQueue
{
    /// <summary>
    /// Data access of the CFR user worker (script 606): which single users still have to be pushed to CFR, and what became of each push.
    /// </summary>
    public interface ICfrSyncUserRepository
    {
        #region GET Methods

        /// <summary>
        /// Reads the users that have to be pushed: new in an enabled diocese or parish, with a changed e-mail, or due for a retry.
        /// </summary>
        /// <remarks>
        /// Purpose: Find the users added or changed in the Diocese and Parish portals without a trigger in their write procedures.
        /// Request Flow: ICfrSyncUserProcessor.ProcessPendingAsync() -> ICfrSyncUserRepository.GetPendingCfrSyncUsersAsync() -> SQL Server.
        /// Validation Details: None; the processor gives the limits.
        /// Business Logic: The procedure lists only users whose organization is enabled in CFR (its latest real push succeeded) and compares the e-mail hash with the one last pushed.
        /// Repository Interaction: Runs StoredProcedure.CfrSyncUserManage with ActionId DefaultNumber.One through IDapperHandler.QueryAsync.
        /// Response Details: The user entry type, account id and failed attempts of each user, lowest id first.
        /// </remarks>
        /// <param name="query">The kind of page, the batch size and the attempt limit.</param>
        /// <returns>The users to push.</returns>
        Task<List<CfrSyncUserItemResult>> GetPendingCfrSyncUsersAsync(CfrSyncUserQueryDTO query);

        #endregion GET Methods

        #region POST Methods

        /// <summary>
        /// Records the result of the push of one user with its current e-mail.
        /// </summary>
        /// <remarks>
        /// Purpose: Remember what was pushed, so a user is pushed again only after a change of the e-mail or a due retry.
        /// Request Flow: ICfrSyncUserProcessor.ProcessPendingAsync() -> ICfrSyncUserRepository.SaveCfrSyncUserResultAsync() -> SQL Server.
        /// Validation Details: None.
        /// Business Logic: Only a hash of the e-mail is stored; a failure waits the given minutes.
        /// Repository Interaction: Runs StoredProcedure.CfrSyncUserManage with ActionId DefaultNumber.Two through IDapperHandler.ExecuteScalarAsync.
        /// Response Details: The rows written: 1, or 0 when the user is no longer a CFR user entry.
        /// </remarks>
        /// <param name="input">The user entry, the outcome, the attempts so far and the retry delay.</param>
        /// <returns>The rows written.</returns>
        Task<int> SaveCfrSyncUserResultAsync(CfrSyncUserResultDTO input);

        #endregion POST Methods
    }
}
