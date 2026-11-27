namespace CatholicConnect.Parish.Infrastructure.Interfaces.StoreSetting
{
    /// <summary>
    /// Data access of the Virtual Store settings (Parish.usp_StoreSetting_Manage) for the signed-in user's parish and user.
    /// </summary>
    public interface IStoreSettingRepository
    {
        #region GET Methods

        /// <summary>Reads the store settings of the parish with the seven opening hours.</summary>
        /// <returns>The settings, or null when the parish is gone.</returns>
        Task<StoreSettingResult?> GetAsync();

        #endregion GET Methods

        #region POST Methods

        /// <summary>Saves the store settings and the opening hours of the parish in one transaction.</summary>
        /// <param name="input">The settings and the hours.</param>
        /// <returns>The outcome: 1, or a StoreSaveStatus.</returns>
        Task<StoreOutcomeResult> SaveAsync(StoreSettingDTO input);

        #endregion POST Methods
    }
}
