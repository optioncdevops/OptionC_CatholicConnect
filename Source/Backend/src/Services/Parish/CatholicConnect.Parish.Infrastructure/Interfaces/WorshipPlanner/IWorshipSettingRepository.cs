namespace CatholicConnect.Parish.Infrastructure.Interfaces.WorshipPlanner
{
    /// <summary>
    /// Data access of the worship settings (Parish.usp_WorshipSetting_Manage) of the signed-in user's parish.
    /// </summary>
    public interface IWorshipSettingRepository
    {
        /// <summary>Reads the default times and the office periods of the parish.</summary>
        /// <returns>The settings, or null when the parish has saved none.</returns>
        Task<WorshipSettingResult?> GetAsync();

        /// <summary>Inserts or updates the default times of the parish and replaces its office periods.</summary>
        /// <param name="input">The twelve times and the office periods.</param>
        /// <returns>The outcome.</returns>
        Task<WorshipPlannerSaveResult> SaveAsync(WorshipSettingDTO input);
    }
}
