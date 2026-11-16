namespace CatholicConnect.Parish.Application.Contracts.WorshipPlanner
{
    /// <summary>
    /// Business operations of the rehearsals of the worship services of the signed-in user's parish.
    /// </summary>
    public interface IRehearsalService
    {
        /// <summary>Returns the rehearsals of a service.</summary>
        /// <param name="serviceId">The worship service.</param>
        /// <returns>ResultArgs containing the rehearsals.</returns>
        Task<ResultArgs> GetRehearsalsAsync(int serviceId);

        /// <summary>Returns one rehearsal.</summary>
        /// <param name="id">The rehearsal identifier.</param>
        /// <returns>ResultArgs containing the rehearsal.</returns>
        Task<ResultArgs> GetRehearsalAsync(int id);

        /// <summary>Returns the schedule items of a service for the Schedule select.</summary>
        /// <param name="serviceId">The worship service.</param>
        /// <returns>ResultArgs containing the items.</returns>
        Task<ResultArgs> GetOptionsAsync(int serviceId);

        /// <summary>Adds a rehearsal.</summary>
        /// <param name="input">The form with the service.</param>
        /// <returns>ResultArgs with the outcome and the new identifier.</returns>
        Task<ResultArgs> AddRehearsalAsync(RehearsalDTO input);

        /// <summary>Updates a rehearsal.</summary>
        /// <param name="input">The form with the identifier.</param>
        /// <returns>ResultArgs with the outcome.</returns>
        Task<ResultArgs> UpdateRehearsalAsync(RehearsalUpdateDTO input);

        /// <summary>Deletes a rehearsal.</summary>
        /// <param name="id">The rehearsal identifier.</param>
        /// <returns>ResultArgs with the outcome.</returns>
        Task<ResultArgs> DeleteRehearsalAsync(int id);
    }
}
