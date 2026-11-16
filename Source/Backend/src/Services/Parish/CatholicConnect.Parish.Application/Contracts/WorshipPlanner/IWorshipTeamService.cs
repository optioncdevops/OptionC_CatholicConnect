namespace CatholicConnect.Parish.Application.Contracts.WorshipPlanner
{
    /// <summary>
    /// Business operations of the worship teams of the signed-in user's parish in a scope the controller fixes: the parish-level teams (null, the Teams and Roles
    /// page) or the teams of one worship service.
    /// </summary>
    public interface IWorshipTeamService
    {
        /// <summary>Returns the teams of the scope.</summary>
        /// <param name="serviceId">The scope: null for the parish-level teams, else the worship service.</param>
        /// <returns>ResultArgs containing the teams.</returns>
        Task<ResultArgs> GetTeamsAsync(int? serviceId);

        /// <summary>Returns one team of the scope with its members.</summary>
        /// <param name="serviceId">The scope.</param>
        /// <param name="id">The team identifier.</param>
        /// <returns>ResultArgs containing the team.</returns>
        Task<ResultArgs> GetTeamAsync(int? serviceId, int id);

        /// <summary>Returns the lists of the team form.</summary>
        /// <param name="serviceId">The scope.</param>
        /// <returns>ResultArgs containing the worship roles and the sign-in roles.</returns>
        Task<ResultArgs> GetOptionsAsync(int? serviceId);

        /// <summary>Returns the active users of the parish, optionally only those holding a sign-in role.</summary>
        /// <param name="serviceId">The scope.</param>
        /// <param name="roleId">The sign-in role, or null for every user.</param>
        /// <returns>ResultArgs containing the users.</returns>
        Task<ResultArgs> GetUsersAsync(int? serviceId, int? roleId);

        /// <summary>Adds a team to the scope.</summary>
        /// <param name="serviceId">The scope.</param>
        /// <param name="input">The form.</param>
        /// <returns>ResultArgs with the outcome and the new identifier.</returns>
        Task<ResultArgs> AddTeamAsync(int? serviceId, WorshipTeamDTO input);

        /// <summary>Updates a team of the scope.</summary>
        /// <param name="serviceId">The scope.</param>
        /// <param name="input">The form with the identifier.</param>
        /// <returns>ResultArgs with the outcome.</returns>
        Task<ResultArgs> UpdateTeamAsync(int? serviceId, WorshipTeamUpdateDTO input);

        /// <summary>Deletes a team of the scope.</summary>
        /// <param name="serviceId">The scope.</param>
        /// <param name="id">The team identifier.</param>
        /// <returns>ResultArgs with the outcome.</returns>
        Task<ResultArgs> DeleteTeamAsync(int? serviceId, int id);
    }
}
