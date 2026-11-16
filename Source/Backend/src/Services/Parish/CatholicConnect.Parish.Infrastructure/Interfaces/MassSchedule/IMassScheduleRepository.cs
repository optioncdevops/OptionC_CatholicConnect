namespace CatholicConnect.Parish.Infrastructure.Interfaces.MassSchedule
{
    /// <summary>
    /// Data access of the mass schedule (Parish.usp_MassSchedule_Manage, Parish.usp_MassPlace_Manage) for the signed-in user's parish and its mission parishes.
    /// </summary>
    public interface IMassScheduleRepository
    {
        /// <summary>Reads the parish and its mission parishes with their schedule counts.</summary>
        /// <returns>The churches.</returns>
        Task<List<MassChurchResult>> GetChurchesAsync();

        /// <summary>Reads the schedule of one church, one row per time.</summary>
        /// <param name="churchId">The parish or one of its mission parishes.</param>
        /// <returns>The rows.</returns>
        Task<List<MassScheduleRowResult>> GetScheduleAsync(int churchId);

        /// <summary>Reads one schedule with its days and times.</summary>
        /// <param name="id">The schedule identifier.</param>
        /// <returns>The schedule, or null.</returns>
        Task<MassScheduleResult?> GetByIdAsync(int id);

        /// <summary>Reads the lists of the schedule form.</summary>
        /// <returns>The types, days, places and languages.</returns>
        Task<MassScheduleOptionsResult> GetOptionsAsync();

        /// <summary>Adds a schedule.</summary>
        /// <param name="input">The form with the church and the type.</param>
        /// <returns>The outcome.</returns>
        Task<MassScheduleSaveResult> AddAsync(MassScheduleDTO input);

        /// <summary>Updates a schedule.</summary>
        /// <param name="input">The form with the identifier.</param>
        /// <returns>The outcome.</returns>
        Task<MassScheduleSaveResult> UpdateAsync(MassScheduleUpdateDTO input);

        /// <summary>Deletes (soft delete) a schedule.</summary>
        /// <param name="id">The schedule identifier.</param>
        /// <returns>The outcome.</returns>
        Task<MassScheduleSaveResult> DeleteAsync(int id);

        /// <summary>Reads the places of the parish with their usage.</summary>
        /// <returns>The places.</returns>
        Task<List<MassPlaceResult>> GetPlacesAsync();

        /// <summary>Adds (Id 0) or renames a place.</summary>
        /// <param name="input">The place.</param>
        /// <returns>The outcome.</returns>
        Task<MassScheduleSaveResult> SavePlaceAsync(MassPlaceDTO input);

        /// <summary>Deletes (soft delete) a place.</summary>
        /// <param name="id">The place identifier.</param>
        /// <returns>The outcome.</returns>
        Task<MassScheduleSaveResult> DeletePlaceAsync(int id);
    }
}
