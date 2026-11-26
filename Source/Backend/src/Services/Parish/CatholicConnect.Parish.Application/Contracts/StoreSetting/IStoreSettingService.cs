namespace CatholicConnect.Parish.Application.Contracts.StoreSetting
{
    /// <summary>
    /// Business operations of the Virtual Store settings of the parish (feature Store Settings, the Admin by default): read and save.
    /// </summary>
    public interface IStoreSettingService
    {
        #region GET Methods

        /// <summary>Returns the store settings of the parish with the seven opening hours.</summary>
        /// <returns>ResultArgs containing the settings.</returns>
        Task<ResultArgs> GetStoreSettingAsync();

        #endregion GET Methods

        #region POST Methods

        /// <summary>Saves the store settings and the opening hours of the parish.</summary>
        /// <param name="input">The settings and the hours.</param>
        /// <returns>ResultArgs with the outcome.</returns>
        Task<ResultArgs> SaveStoreSettingAsync(StoreSettingDTO input);

        #endregion POST Methods
    }
}
