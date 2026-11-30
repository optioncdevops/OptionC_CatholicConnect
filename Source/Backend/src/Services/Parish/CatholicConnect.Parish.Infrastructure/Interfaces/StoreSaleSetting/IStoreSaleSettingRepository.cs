namespace CatholicConnect.Parish.Infrastructure.Interfaces.StoreSaleSetting
{
    /// <summary>
    /// Data-access contract of the sales settings of the Virtual Store (feature 118) for the Parish microservice: the tax rate, receipt numbering, return period and staff
    /// discount limit of the parish.
    /// </summary>
    public interface IStoreSaleSettingRepository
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
        /// Repository Interaction: Runs StoredProcedure.StoreSaleManage with ActionId DefaultNumber.Ten.
        /// Response Details: The settings.
        /// </remarks>
        /// <returns>The settings.</returns>
        Task<StoreSalesSettingResult> GetAsync();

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
        /// Repository Interaction: Runs StoredProcedure.StoreSaleManage with ActionId DefaultNumber.Eleven.
        /// Response Details: The outcome row: 1 when saved, or a StoreSaveStatus.
        /// </remarks>
        /// <param name="input">The settings.</param>
        /// <returns>The outcome.</returns>
        Task<StoreOutcomeResult> SaveAsync(StoreSalesSettingDTO input);

        #endregion POST Methods
    }
}
