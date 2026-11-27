namespace CatholicConnect.Parish.Infrastructure.Repositories.StoreSaleSetting
{
    /// <summary>
    /// Dapper (SQL Server) implementation of IStoreSaleSettingRepository for the Parish microservice.
    /// Infrastructure Responsibility:
    /// - Calls Parish.usp_StoreSale_Manage (ActionIds 10 and 11) through IDapperHandler with the parish and the user of UserContextData; only Result DTOs leave this layer.
    /// </summary>
    public class StoreSaleSettingRepository(IDapperHandler dapperHandler, UserContextData userContext): IStoreSaleSettingRepository
    {
        #region GET Methods

        /// <summary>
        /// Reads the sales settings of the parish.
        /// </summary>
        /// <remarks>
        /// Purpose: Fill the Sales Settings page.
        /// Request Flow: IStoreSaleSettingService.GetSalesSettingsAsync() -> IStoreSaleSettingRepository.GetAsync() -> SQL Server.
        /// Validation Details: None.
        /// Business Logic: The row of the parish, or the defaults when it has none yet; the currency is the one of the store settings.
        /// Repository Interaction: Runs StoredProcedure.StoreSaleManage with ActionId DefaultNumber.Ten through IDapperHandler.QuerySingleAsync.
        /// Response Details: The settings.
        /// </remarks>
        /// <returns>The settings.</returns>
        public async Task<StoreSalesSettingResult> GetAsync()
        {
            var settings = await dapperHandler.QuerySingleAsync<StoreSalesSettingResult>(StoredProcedure.StoreSaleManage, Scope(DefaultNumber.Ten), CommandType.StoredProcedure);
            return settings;
        }

        #endregion GET Methods

        #region POST Methods

        /// <summary>
        /// Saves the sales settings of the parish.
        /// </summary>
        /// <remarks>
        /// Purpose: Save the Sales Settings page.
        /// Request Flow: IStoreSaleSettingService.SaveSalesSettingsAsync() -> IStoreSaleSettingRepository.SaveAsync() -> SQL Server.
        /// Validation Details: Parameter mapping only.
        /// Business Logic: Passes the parish and UserContextData.UserId; the procedure creates the row of the parish or updates it.
        /// Repository Interaction: Runs StoredProcedure.StoreSaleManage with ActionId DefaultNumber.Eleven through IDapperHandler.QuerySingleAsync.
        /// Response Details: The outcome row: 1 when saved, or a StoreSaveStatus.
        /// </remarks>
        /// <param name="input">The settings.</param>
        /// <returns>The outcome.</returns>
        public async Task<StoreOutcomeResult> SaveAsync(StoreSalesSettingDTO input)
        {
            ArgumentNullException.ThrowIfNull(input);
            var parameters = Scope(DefaultNumber.Eleven);
            parameters.Add(Params.Common.RoleId, userContext.RoleId, DbType.Int32);
            parameters.Add(Params.StoreSale.TaxRate, input.TaxRate, DbType.Decimal);
            parameters.Add(Params.StoreSale.ReceiptPrefix, input.ReceiptPrefix, DbType.String, size: StoreLimits.ReceiptPrefixMaxLength);
            parameters.Add(Params.StoreSale.ReceiptFooter, input.ReceiptFooter, DbType.String, size: StoreLimits.ReceiptFooterMaxLength);
            parameters.Add(Params.StoreSale.ReturnPeriodDays, input.ReturnPeriodDays, DbType.Int32);
            parameters.Add(Params.StoreSale.StaffMaxDiscountPercent, input.StaffMaxDiscountPercent, DbType.Decimal);
            var outcome = await dapperHandler.QuerySingleAsync<StoreOutcomeResult>(StoredProcedure.StoreSaleManage, parameters, CommandType.StoredProcedure);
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
