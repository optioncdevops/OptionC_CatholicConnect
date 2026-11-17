namespace CatholicConnect.Diocese.Infrastructure.Repositories.BishopMessage
{
    /// <summary>
    /// Dapper (SQL Server) implementation of IBishopMessageRepository for the Diocese microservice.
    /// Infrastructure Responsibility:
    /// - Calls Diocese.usp_BishopMessage_Manage through IDapperHandler, limited to UserContextData.DioceseId; only Result DTOs leave this layer.
    /// </summary>
    public class BishopMessageRepository(IDapperHandler dapperHandler, UserContextData userContext): IBishopMessageRepository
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
        public async Task<BishopMessageResult?> GetMessageAsync()
        {
            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.ActionId, (int)DefaultNumber.One, DbType.Int32);
            parameters.Add(Params.Common.DioceseId, userContext.DioceseId, DbType.Int32);
            var message = await dapperHandler.QueryFirstOrDefaultAsync<BishopMessageResult>(StoredProcedure.BishopMessageManage, parameters, CommandType.StoredProcedure);
            return message;
        }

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
        public async Task<int> SaveMessageAsync(BishopMessageDTO input)
        {
            ArgumentNullException.ThrowIfNull(input);
            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.ActionId, (int)DefaultNumber.Two, DbType.Int32);
            parameters.Add(Params.Common.DioceseId, userContext.DioceseId, DbType.Int32);
            parameters.Add(Params.BishopMessage.Message, input.Message, DbType.String, size: BishopMessageLimits.UnboundedTextSize);
            parameters.Add(Params.Common.CreatedBy, userContext.UserId, DbType.Int32);
            parameters.Add(Params.Common.UpdatedBy, userContext.UserId, DbType.Int32);
            int result = await dapperHandler.ExecuteScalarAsync<int>(StoredProcedure.BishopMessageManage, parameters, CommandType.StoredProcedure);
            return result;
        }

        #endregion PUT Methods
    }
}
