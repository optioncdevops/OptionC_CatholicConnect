namespace CatholicConnect.Parish.Application.Contracts.StoreOrderSetting
{
    /// <summary>
    /// Business-logic contract of the order settings of the Virtual Store (feature 118) for the Parish microservice: whether members may order, the hold time, the limits and the
    /// pickup instructions of the parish.
    /// </summary>
    public interface IStoreOrderSettingService
    {
        #region GET Methods

        /// <summary>
        /// Returns the order settings of the parish.
        /// </summary>
        /// <remarks>
        /// Purpose: Fill the Order Settings page.
        /// Request Flow: StoreOrderSettingController.GetOrderSettings() -> IStoreOrderSettingService.GetOrderSettingsAsync() -> IStoreOrderSettingRepository.GetAsync().
        /// Validation Details: The request must carry a user.
        /// Business Logic: A parish that never saved the settings gets the defaults (ordering off).
        /// Repository Interaction: Calls IStoreOrderSettingRepository.GetAsync().
        /// Response Details: Success with the settings; UnAuthorized; InternalServerError (logged).
        /// </remarks>
        /// <returns>ResultArgs containing the settings.</returns>
        Task<ResultArgs> GetOrderSettingsAsync();

        #endregion GET Methods

        #region POST Methods

        /// <summary>
        /// Saves the order settings of the parish.
        /// </summary>
        /// <remarks>
        /// Purpose: Save the Order Settings page.
        /// Request Flow: StoreOrderSettingController.SaveOrderSettings() -> IStoreOrderSettingService.SaveOrderSettingsAsync() -> IStoreOrderSettingRepository.SaveAsync().
        /// Validation Details: StoreOrderSettingDTOValidator ran before the action; the request must carry a user.
        /// Business Logic: The procedure creates the row of the parish or updates it; turning ordering off never touches the orders already placed.
        /// Repository Interaction: Calls IStoreOrderSettingRepository.SaveAsync().
        /// Response Details: Success with "Updated Successfully."; UnAuthorized; NotFound; UnprocessableEntity (a value out of range); InternalServerError (logged).
        /// </remarks>
        /// <param name="input">The settings.</param>
        /// <returns>ResultArgs with the outcome.</returns>
        Task<ResultArgs> SaveOrderSettingsAsync(StoreOrderSettingDTO input);

        #endregion POST Methods
    }
}
