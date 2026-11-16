namespace CatholicConnect.Parish.Infrastructure.Interfaces.WorshipPlanner
{
    /// <summary>
    /// Data access of the rehearsals of the worship services (Parish.usp_Rehearsal_Manage) of the signed-in user's parish.
    /// </summary>
    public interface IRehearsalRepository
    {
        /// <summary>Reads the rehearsals of a service by date and start.</summary>
        /// <param name="serviceId">The worship service.</param>
        /// <returns>The rehearsals.</returns>
        Task<List<RehearsalListResult>> GetListAsync(int serviceId);

        /// <summary>Reads one rehearsal.</summary>
        /// <param name="id">The rehearsal identifier.</param>
        /// <returns>The rehearsal, or null.</returns>
        Task<RehearsalResult?> GetByIdAsync(int id);

        /// <summary>Reads the schedule items of a service for the Schedule select.</summary>
        /// <param name="serviceId">The worship service.</param>
        /// <returns>The items by order number.</returns>
        Task<List<WorshipItemOptionResult>> GetOptionsAsync(int serviceId);

        /// <summary>Adds a rehearsal.</summary>
        /// <param name="input">The form with the service.</param>
        /// <returns>The outcome.</returns>
        Task<WorshipPlannerSaveResult> AddAsync(RehearsalDTO input);

        /// <summary>Updates a rehearsal.</summary>
        /// <param name="input">The form with the identifier.</param>
        /// <returns>The outcome.</returns>
        Task<WorshipPlannerSaveResult> UpdateAsync(RehearsalUpdateDTO input);

        /// <summary>Deletes (soft delete) a rehearsal.</summary>
        /// <param name="id">The rehearsal identifier.</param>
        /// <returns>The outcome.</returns>
        Task<WorshipPlannerSaveResult> DeleteAsync(int id);
    }
}
