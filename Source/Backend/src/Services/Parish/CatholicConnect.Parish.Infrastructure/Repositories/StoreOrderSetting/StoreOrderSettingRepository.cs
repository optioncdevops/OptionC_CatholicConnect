namespace CatholicConnect.Parish.Infrastructure.Repositories.StoreOrderSetting
{
    /// <summary>
    /// Dapper (SQL Server) implementation of IStoreOrderSettingRepository for the Parish microservice.
    /// Infrastructure Responsibility:
    /// - Calls Parish.usp_StoreOrder_Manage (ActionIds 8 and 9) through IDapperHandler with the parish and the user of UserContextData; only Result DTOs leave this layer.
    /// </summary>
    public class StoreOrderSettingRepository(IDapperHandler dapperHandler, UserContextData userContext): IStoreOrderSettingRepository
    {
        #region GET Methods

        /// <summary>
        /// Reads the order settings of the parish.
        /// </summary>
        /// <remarks>
        /// Purpose: Fill the Order Settings page.
        /// Request Flow: IStoreOrderSettingService.GetOrderSettingsAsync() -> IStoreOrderSettingRepository.GetAsync() -> SQL Server.
        /// Validation Details: None.
        /// Business Logic: The row of the parish, or the defaults (ordering off) when it has none yet.
        /// Repository Interaction: Runs StoredProcedure.StoreOrderManage with ActionId DefaultNumber.Eight through IDapperHandler.QuerySingleAsync.
        /// Response Details: The settings.
        /// </remarks>
        /// <returns>The settings.</returns>
        public async Task<StoreOrderSettingResult> GetAsync()
        {
            var settings = await dapperHandler.QuerySingleAsync<StoreOrderSettingResult>(StoredProcedure.StoreOrderManage, Scope(DefaultNumber.Eight), CommandType.StoredProcedure);
            return settings;
        }

        #endregion GET Methods

        #region POST Methods

        /// <summary>
        /// Saves the order settings of the parish.
        /// </summary>
        /// <remarks>
        /// Purpose: Save the Order Settings page.
        /// Request Flow: IStoreOrderSettingService.SaveOrderSettingsAsync() -> IStoreOrderSettingRepository.SaveAsync() -> SQL Server.
        /// Validation Details: Parameter mapping only.
        /// Business Logic: Passes the parish and UserContextData.UserId; the procedure creates the row of the parish or updates it; the delivery setting (DeliveryEnabled, AllowCashOnDelivery, DeliveryNote) is passed too and left untouched by the procedure when DeliveryEnabled is null.
        /// Repository Interaction: Runs StoredProcedure.StoreOrderManage with ActionId DefaultNumber.Nine through IDapperHandler.QuerySingleAsync.
        /// Response Details: The outcome row: 1 when saved, or a StoreSaveStatus.
        /// </remarks>
        /// <param name="input">The settings.</param>
        /// <returns>The outcome.</returns>
        public async Task<StoreOutcomeResult> SaveAsync(StoreOrderSettingDTO input)
        {
            ArgumentNullException.ThrowIfNull(input);
            var parameters = Scope(DefaultNumber.Nine);
            parameters.Add(Params.StoreOrder.OrderingEnabled, input.OrderingEnabled, DbType.Boolean);
            parameters.Add(Params.StoreOrder.ReservationHours, input.ReservationHours, DbType.Int32);
            parameters.Add(Params.StoreOrder.MaxOpenOrdersPerMember, input.MaxOpenOrdersPerMember, DbType.Int32);
            parameters.Add(Params.StoreOrder.MaxLinesPerOrder, input.MaxLinesPerOrder, DbType.Int32);
            parameters.Add(Params.StoreOrder.PickupInstructions, input.PickupInstructions, DbType.String, size: StoreLimits.PickupInstructionsMaxLength);
            parameters.Add(Params.StoreOrder.DeliveryEnabled, input.DeliveryEnabled, DbType.Boolean);
            parameters.Add(Params.StoreOrder.AllowCashOnDelivery, input.AllowCashOnDelivery, DbType.Boolean);
            parameters.Add(Params.StoreOrder.DeliveryNote, input.DeliveryNote, DbType.String, size: StoreLimits.DeliverySettingNoteMaxLength);
            var outcome = await dapperHandler.QuerySingleAsync<StoreOutcomeResult>(StoredProcedure.StoreOrderManage, parameters, CommandType.StoredProcedure);
            return outcome;
        }

        #endregion POST Methods

        #region Helpers

        /// <summary>
        /// Starts the parameter set of a call: the action, the parish and the user of the token.
        /// </summary>
        /// <param name="action">The ActionId.</param>
        /// <returns>The parameter set.</returns>
        public DynamicParameters Scope(DefaultNumber action)
        {
            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.ActionId, (int)action, DbType.Int32);
            parameters.Add(Params.Common.ParishId, userContext.ParishId, DbType.Int32);
            parameters.Add(Params.Authentication.UserId, userContext.UserId, DbType.Int32);
            return parameters;
        }

        #endregion Helpers
    }
}
