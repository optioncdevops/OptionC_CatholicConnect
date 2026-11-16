namespace CatholicConnect.Parish.Infrastructure.Interfaces.WorshipPlanner
{
    /// <summary>
    /// Data access of the worship services and templates (Parish.usp_WorshipService_Manage) of the signed-in user's parish.
    /// </summary>
    public interface IWorshipServiceRepository
    {
        /// <summary>Reads one page of the services.</summary>
        /// <param name="query">The paging, search and sort values.</param>
        /// <returns>The page and the total count.</returns>
        Task<PagedResult<WorshipServiceListResult>> GetListAsync(WorshipServiceQueryDTO query);

        /// <summary>Reads one page of the templates.</summary>
        /// <param name="query">The paging, search and sort values.</param>
        /// <returns>The page and the total count.</returns>
        Task<PagedResult<WorshipServiceListResult>> GetTemplatesAsync(WorshipTemplateQueryDTO query);

        /// <summary>Reads one service.</summary>
        /// <param name="id">The service identifier.</param>
        /// <returns>The service, or null.</returns>
        Task<WorshipServiceResult?> GetByIdAsync(int id);

        /// <summary>Adds a service.</summary>
        /// <param name="input">The form.</param>
        /// <returns>The outcome.</returns>
        Task<WorshipPlannerSaveResult> AddAsync(WorshipServiceDTO input);

        /// <summary>Clones a service with its teams, members, items, songs and rehearsals.</summary>
        /// <param name="input">The new service and the source.</param>
        /// <returns>The outcome.</returns>
        Task<WorshipPlannerSaveResult> CloneAsync(WorshipServiceCloneDTO input);

        /// <summary>Updates a service and its template flag.</summary>
        /// <param name="input">The form with the identifier.</param>
        /// <returns>The outcome.</returns>
        Task<WorshipPlannerSaveResult> UpdateAsync(WorshipServiceUpdateDTO input);

        /// <summary>Deletes (soft delete) a service.</summary>
        /// <param name="id">The service identifier.</param>
        /// <returns>The outcome.</returns>
        Task<WorshipPlannerSaveResult> DeleteAsync(int id);

        /// <summary>Clears the template flag of a template (the service stays).</summary>
        /// <param name="id">The template identifier.</param>
        /// <returns>The outcome.</returns>
        Task<WorshipPlannerSaveResult> RemoveTemplateAsync(int id);
    }
}
