namespace CatholicConnect.Parish.Infrastructure.Repositories.Prayer
{
    /// <summary>
    /// Dapper (SQL Server) implementation of ILivestreamReminderRepository for the Parish microservice.
    /// Infrastructure Responsibility:
    /// - Calls StoredProcedure.LivestreamReminderManage through IDapperHandler with the parish and the user of UserContextData; only Result DTOs leave this layer.
    /// </summary>
    public class LivestreamReminderRepository(IDapperHandler dapperHandler, UserContextData userContext): ILivestreamReminderRepository
    {
        #region GET Methods

        /// <summary>
        /// Reads whether the caller asked for the going-live notice.
        /// </summary>
        /// <remarks>
        /// Purpose: The Notify Me switch of the Parish Livestream card.
        /// Request Flow: ILivestreamReminderService.GetLivestreamReminderAsync() -> ILivestreamReminderRepository.GetLivestreamReminderAsync() -> SQL Server.
        /// Validation Details: None.
        /// Business Logic: The procedure looks the caller up in the parish.
        /// Repository Interaction: Runs StoredProcedure.LivestreamReminderManage with ActionId DefaultNumber.One through IDapperHandler.QuerySingleAsync.
        /// Response Details: 1 in Result when opted in, else 0.
        /// </remarks>
        /// <returns>The setting in Result.</returns>
        public async Task<ContentSaveResult> GetLivestreamReminderAsync()
        {
            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.ActionId, (int)DefaultNumber.One, DbType.Int32);
            parameters.Add(Params.Common.ParishId, userContext.ParishId, DbType.Int32);
            parameters.Add(Params.Authentication.UserId, userContext.UserId, DbType.Int32);
            var outcome = await dapperHandler.QuerySingleAsync<ContentSaveResult>(StoredProcedure.LivestreamReminderManage, parameters, CommandType.StoredProcedure);
            return outcome;
        }

        #endregion GET Methods

        #region POST Methods

        /// <summary>
        /// Turns the going-live notice on or off for the caller.
        /// </summary>
        /// <remarks>
        /// Purpose: The Notify Me switch of the Parish Livestream card.
        /// Request Flow: ILivestreamReminderService.SaveLivestreamReminderAsync() -> ILivestreamReminderRepository.SaveLivestreamReminderAsync() -> SQL Server.
        /// Validation Details: None.
        /// Business Logic: The procedure adds or removes the caller's row for the parish.
        /// Repository Interaction: Runs StoredProcedure.LivestreamReminderManage with ActionId DefaultNumber.Two through IDapperHandler.QuerySingleAsync.
        /// Response Details: The saved choice in Result.
        /// </remarks>
        /// <param name="input">The choice.</param>
        /// <returns>The saved choice in Result (1 on, 0 off).</returns>
        public async Task<ContentSaveResult> SaveLivestreamReminderAsync(LivestreamReminderDTO input)
        {
            ArgumentNullException.ThrowIfNull(input);
            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.ActionId, (int)DefaultNumber.Two, DbType.Int32);
            parameters.Add(Params.Common.ParishId, userContext.ParishId, DbType.Int32);
            parameters.Add(Params.Authentication.UserId, userContext.UserId, DbType.Int32);
            parameters.Add(Params.LivestreamReminder.IsOn, input.IsOn, DbType.Boolean);
            var outcome = await dapperHandler.QuerySingleAsync<ContentSaveResult>(StoredProcedure.LivestreamReminderManage, parameters, CommandType.StoredProcedure);
            return outcome;
        }

        #endregion POST Methods
    }
}
