namespace CatholicConnect.Parish.Infrastructure.Repositories.PastorMessage
{
    /// <summary>
    /// Dapper (SQL Server) implementation of IPastorMessageRepository for the Parish microservice.
    /// Infrastructure Responsibility:
    /// - Calls Parish.usp_PastorMessage_Manage through IDapperHandler for the parish of UserContextData; only Result DTOs leave this layer.
    /// </summary>
    public class PastorMessageRepository(IDapperHandler dapperHandler, UserContextData userContext): IPastorMessageRepository
    {
        #region GET Methods

        /// <summary>
        /// Reads the pastor message of the signed-in user's parish with its last change.
        /// </summary>
        /// <remarks>
        /// Purpose: Fill the Pastor Message form.
        /// Request Flow: IPastorMessageService.GetMessageAsync() -> IPastorMessageRepository.GetAsync() -> SQL Server.
        /// Validation Details: None.
        /// Business Logic: One row per parish, or none before the first save; ChangedAt is the last update, else the creation.
        /// Repository Interaction: Runs StoredProcedure.PastorMessageManage with ActionId DefaultNumber.Two (get) through IDapperHandler.QueryFirstOrDefaultAsync.
        /// Response Details: The message, or null.
        /// </remarks>
        /// <returns>The message, or null.</returns>
        public async Task<PastorMessageResult?> GetAsync()
        {
            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.ActionId, (int)DefaultNumber.Two, DbType.Int32);
            parameters.Add(Params.Common.ParishId, userContext.ParishId, DbType.Int32);
            var message = await dapperHandler.QueryFirstOrDefaultAsync<PastorMessageResult>(StoredProcedure.PastorMessageManage, parameters, CommandType.StoredProcedure);
            return message;
        }

        #endregion GET Methods

        #region POST Methods

        /// <summary>
        /// Inserts or updates the pastor message of the signed-in user's parish.
        /// </summary>
        /// <remarks>
        /// Purpose: Save the Pastor Message form.
        /// Request Flow: IPastorMessageService.SaveMessageAsync() -> IPastorMessageRepository.SaveAsync() -> SQL Server.
        /// Validation Details: Parameter mapping only.
        /// Business Logic: Passes UserContextData.ParishId and UserContextData.UserId as UpdatedBy (the procedure stamps CreatedBy with it on the first save).
        /// Repository Interaction: Runs StoredProcedure.PastorMessageManage with ActionId DefaultNumber.One (save) through IDapperHandler.QuerySingleAsync.
        /// Response Details: The outcome row: 1, or 0 when the parish is gone.
        /// </remarks>
        /// <param name="input">The message.</param>
        /// <returns>The outcome.</returns>
        public async Task<PastorMessageSaveResult> SaveAsync(PastorMessageDTO input)
        {
            ArgumentNullException.ThrowIfNull(input);
            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.ActionId, (int)DefaultNumber.One, DbType.Int32);
            parameters.Add(Params.Common.ParishId, userContext.ParishId, DbType.Int32);
            parameters.Add(Params.PastorMessage.Message, input.Message, DbType.String, size: PastorMessageLimits.UnboundedTextSize);
            parameters.Add(Params.Common.UpdatedBy, userContext.UserId, DbType.Int32);
            var outcome = await dapperHandler.QuerySingleAsync<PastorMessageSaveResult>(StoredProcedure.PastorMessageManage, parameters, CommandType.StoredProcedure);
            return outcome;
        }

        #endregion POST Methods
    }
}
