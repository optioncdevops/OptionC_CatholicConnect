namespace CatholicConnect.Diocese.Infrastructure.Interfaces.BishopMessage
{
    /// <summary>
    /// Repository interface for the Bishop's Message page of the Diocese microservice.
    /// Repository Responsibility:
    /// - Declares the Diocese.usp_BishopMessage_Manage calls used by BishopMessageService; the diocese and the user come from UserContextData.
    /// </summary>
    public interface IBishopMessageRepository
    {
        #region GET Methods

        /// <summary>
        /// Reads the Bishop's message of the diocese.
        /// </summary>
        /// <remarks>
        /// Purpose: Fill the Bishop's Message page.
        /// Request Flow: IBishopMessageService.GetMessageAsync() -> IBishopMessageRepository.GetMessageAsync() -> SQL Server.
        /// Validation Details: None.
        /// Business Logic: Passes the diocese of the token.
        /// Repository Interaction: Runs StoredProcedure.BishopMessageManage with ActionId DefaultNumber.One (get) through IDapperHandler.QueryFirstOrDefaultAsync.
        /// Response Details: The message, or null when the diocese has none yet.
        /// </remarks>
        /// <returns>The message or null.</returns>
        Task<BishopMessageResult?> GetMessageAsync();

        #endregion GET Methods

        #region PUT Methods

        /// <summary>
        /// Saves the Bishop's message of the diocese (inserts the first one, replaces the current one).
        /// </summary>
        /// <remarks>
        /// Purpose: Save the Bishop's Message page.
        /// Request Flow: IBishopMessageService.SaveMessageAsync() -> IBishopMessageRepository.SaveMessageAsync() -> SQL Server.
        /// Validation Details: None; the validator checked the text.
        /// Business Logic: Passes the diocese of the token and the signed-in user as CreatedBy and UpdatedBy (the procedure uses the one that applies).
        /// Repository Interaction: Runs StoredProcedure.BishopMessageManage with ActionId DefaultNumber.Two (save) through IDapperHandler.ExecuteScalarAsync.
        /// Response Details: 1 when saved.
        /// </remarks>
        /// <param name="input">The message.</param>
        /// <returns>The procedure result: 1 when saved.</returns>
        Task<int> SaveMessageAsync(BishopMessageDTO input);

        #endregion PUT Methods
    }
}
