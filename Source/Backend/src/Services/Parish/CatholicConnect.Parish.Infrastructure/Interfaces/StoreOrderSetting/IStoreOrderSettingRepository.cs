namespace CatholicConnect.Parish.Infrastructure.Interfaces.StoreOrderSetting
{
    /// <summary>
    /// Data-access contract of the order settings of the Virtual Store (feature 118) for the Parish microservice: whether members may order, the hold time, the limits and the
    /// pickup instructions of the parish.
    /// </summary>
    public interface IStoreOrderSettingRepository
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
        /// Repository Interaction: Runs StoredProcedure.StoreOrderManage with ActionId DefaultNumber.Eight.
        /// Response Details: The settings.
        /// </remarks>
        /// <returns>The settings.</returns>
        Task<StoreOrderSettingResult> GetAsync();

        #endregion GET Methods

        #region POST Methods

        /// <summary>
        /// Saves the order settings of the parish.
        /// </summary>
        /// <remarks>
        /// Purpose: Save the Order Settings page.
        /// Request Flow: IStoreOrderSettingService.SaveOrderSettingsAsync() -> IStoreOrderSettingRepository.SaveAsync() -> SQL Server.
        /// Validation Details: Parameter mapping only.
        /// Business Logic: Passes the parish and UserContextData.UserId; the procedure creates the row of the parish or updates it.
        /// Repository Interaction: Runs StoredProcedure.StoreOrderManage with ActionId DefaultNumber.Nine.
        /// Response Details: The outcome row: 1 when saved, or a StoreSaveStatus.
        /// </remarks>
        /// <param name="input">The settings.</param>
        /// <returns>The outcome.</returns>
        Task<StoreOutcomeResult> SaveAsync(StoreOrderSettingDTO input);

        #endregion POST Methods
    }
}
