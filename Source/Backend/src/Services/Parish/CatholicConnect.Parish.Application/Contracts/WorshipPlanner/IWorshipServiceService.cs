namespace CatholicConnect.Parish.Application.Contracts.WorshipPlanner
{
    /// <summary>
    /// Business operations of the worship services of the signed-in user's parish (menu "Worship Services").
    /// </summary>
    public interface IWorshipServiceService
    {
        /// <summary>Returns one page of the services.</summary>
        /// <param name="query">The paging, search and sort values.</param>
        /// <returns>ResultArgs containing the page.</returns>
        Task<ResultArgs> GetServicesAsync(WorshipServiceQueryDTO query);

        /// <summary>Returns one service.</summary>
        /// <param name="id">The service identifier.</param>
        /// <returns>ResultArgs containing the service.</returns>
        Task<ResultArgs> GetServiceAsync(int id);

        /// <summary>Returns the default times that prefill a new service.</summary>
        /// <returns>ResultArgs containing the worship settings (all null when none are saved).</returns>
        Task<ResultArgs> GetOptionsAsync();

        /// <summary>Adds a service.</summary>
        /// <param name="input">The form.</param>
        /// <returns>ResultArgs with the outcome and the new identifier.</returns>
        Task<ResultArgs> AddServiceAsync(WorshipServiceDTO input);

        /// <summary>Clones a service with its teams, members, items, songs and rehearsals.</summary>
        /// <param name="input">The new service and the source.</param>
        /// <returns>ResultArgs with the outcome and the new identifier.</returns>
        Task<ResultArgs> CloneServiceAsync(WorshipServiceCloneDTO input);

        /// <summary>Updates a service and its template flag.</summary>
        /// <param name="input">The form with the identifier.</param>
        /// <returns>ResultArgs with the outcome.</returns>
        Task<ResultArgs> UpdateServiceAsync(WorshipServiceUpdateDTO input);

        /// <summary>Deletes a service.</summary>
        /// <param name="id">The service identifier.</param>
        /// <returns>ResultArgs with the outcome.</returns>
        Task<ResultArgs> DeleteServiceAsync(int id);
    }
}
