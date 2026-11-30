namespace CatholicConnect.Parish.Application.Contracts.StoreSaleSetting
{
    /// <summary>
    /// Business-logic contract of the sales settings of the Virtual Store (feature 118) for the Parish microservice. Every method answers a ResultArgs with an explicit
    /// StatusCode and StatusMessage; the parish and the user are the token's (UserContextData).
    /// </summary>
    public interface IStoreSaleSettingService
    {
        #region GET Methods

        /// <summary>
        /// Returns the sales settings of the parish.
        /// </summary>
        /// <remarks>
        /// Purpose: Fill the Sales Settings page.
        /// Request Flow: StoreSaleSettingController.GetSalesSettings() -> IStoreSaleSettingService.GetSalesSettingsAsync() -> IStoreSaleSettingRepository.GetAsync().
        /// Validation Details: The request must carry a user.
        /// Business Logic: None; the defaults are answered when the parish has no row yet.
        /// Repository Interaction: Calls IStoreSaleSettingRepository.GetAsync().
        /// Response Details: Success with the settings; UnAuthorized; InternalServerError (logged).
        /// </remarks>
        /// <returns>ResultArgs containing the settings.</returns>
        Task<ResultArgs> GetSalesSettingsAsync();

        #endregion GET Methods

        #region POST Methods

        /// <summary>
        /// Saves the sales settings of the parish.
        /// </summary>
        /// <remarks>
        /// Purpose: Save the Sales Settings page.
        /// Request Flow: StoreSaleSettingController.SaveSalesSettings() -> IStoreSaleSettingService.SaveSalesSettingsAsync() -> IStoreSaleSettingRepository.SaveAsync().
        /// Validation Details: StoreSalesSettingDTOValidator ran before the action; the request must carry a user.
        /// Business Logic: Maps the procedure outcome to a status code and a catalog message.
        /// Repository Interaction: Calls IStoreSaleSettingRepository.SaveAsync().
        /// Response Details: Success with "Updated Successfully."; UnAuthorized; NotFound; UnprocessableEntity; InternalServerError (logged).
        /// </remarks>
        /// <param name="input">The settings.</param>
        /// <returns>ResultArgs with the outcome.</returns>
        Task<ResultArgs> SaveSalesSettingsAsync(StoreSalesSettingDTO input);

        #endregion POST Methods
    }
}
