namespace CatholicConnect.Parish.Application.Contracts.WorshipPlanner
{
    /// <summary>
    /// Business operations of the worship settings of the signed-in user's parish (menu "Worship Settings", P48).
    /// </summary>
    public interface IWorshipSettingService
    {
        /// <summary>Returns the default times of the parish.</summary>
        /// <returns>ResultArgs containing the settings (all null when none are saved).</returns>
        Task<ResultArgs> GetSettingAsync();

        /// <summary>Saves the default times of the parish.</summary>
        /// <param name="input">The twelve times.</param>
        /// <returns>ResultArgs with the outcome.</returns>
        Task<ResultArgs> SaveSettingAsync(WorshipSettingDTO input);
    }
}
