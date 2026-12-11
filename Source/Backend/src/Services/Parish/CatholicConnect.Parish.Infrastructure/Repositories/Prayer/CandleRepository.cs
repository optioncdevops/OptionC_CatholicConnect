namespace CatholicConnect.Parish.Infrastructure.Repositories.Prayer
{
    /// <summary>
    /// Dapper (SQL Server) implementation of ICandleRepository for the Parish microservice.
    /// Infrastructure Responsibility:
    /// - Calls Parish.usp_Candle_Manage through IDapperHandler with the parish and the user of UserContextData; only Result DTOs leave this layer.
    /// </summary>
    public class CandleRepository(IDapperHandler dapperHandler, UserContextData userContext): ICandleRepository
    {
        #region POST Methods

        /// <summary>
        /// Lights a candle with a private intention.
        /// </summary>
        /// <remarks>
        /// Purpose: The Light Candle button of the Today tab.
        /// Request Flow: ICandleService.LightAsync() -> ICandleRepository.LightAsync() -> SQL Server.
        /// Validation Details: None; the form was validated before the action ran.
        /// Business Logic: The procedure refuses a second candle while the caller has one burning; a candle burns for 24 hours.
        /// Repository Interaction: Runs StoredProcedure.CandleManage with ActionId DefaultNumber.One through IDapperHandler.QuerySingleAsync.
        /// Response Details: The outcome in Result (1 lit, -1 already burning).
        /// </remarks>
        /// <param name="input">The intention.</param>
        /// <returns>The outcome in Result.</returns>
        public async Task<CandleSaveResult> LightAsync(CandleDTO input)
        {
            ArgumentNullException.ThrowIfNull(input);
            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.ActionId, (int)DefaultNumber.One, DbType.Int32);
            parameters.Add(Params.Common.ParishId, userContext.ParishId, DbType.Int32);
            parameters.Add(Params.Authentication.UserId, userContext.UserId, DbType.Int32);
            parameters.Add(Params.Candle.Intention, input.Intention, DbType.String, size: PrayerTodayLimits.CandleIntentionMaxLength);
            var outcome = await dapperHandler.QuerySingleAsync<CandleSaveResult>(StoredProcedure.CandleManage, parameters, CommandType.StoredProcedure);
            return outcome;
        }

        #endregion POST Methods
    }
}
