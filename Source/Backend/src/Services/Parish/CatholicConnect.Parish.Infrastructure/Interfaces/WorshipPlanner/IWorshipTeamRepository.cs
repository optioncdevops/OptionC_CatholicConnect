namespace CatholicConnect.Parish.Infrastructure.Interfaces.WorshipPlanner
{
    /// <summary>
    /// Data access of the worship teams (Parish.usp_WorshipTeam_Manage) of the signed-in user's parish, in a scope: the parish-level teams (null) or the teams of
    /// one worship service.
    /// </summary>
    public interface IWorshipTeamRepository
    {
        /// <summary>Reads the teams of the scope with their member counts.</summary>
        /// <param name="serviceId">The scope: null for the parish-level teams, else the worship service.</param>
        /// <returns>The teams by name.</returns>
        Task<List<WorshipTeamListResult>> GetListAsync(int? serviceId);

        /// <summary>Reads one team of the scope with its members.</summary>
        /// <param name="serviceId">The scope.</param>
        /// <param name="id">The team identifier.</param>
        /// <returns>The team, or null.</returns>
        Task<WorshipTeamResult?> GetByIdAsync(int? serviceId, int id);

        /// <summary>Reads the lists of the team form.</summary>
        /// <param name="serviceId">The scope.</param>
        /// <returns>The worship roles and the sign-in roles.</returns>
        Task<WorshipTeamOptionsResult> GetOptionsAsync(int? serviceId);

        /// <summary>Reads the active users of the parish, optionally only those holding a sign-in role.</summary>
        /// <param name="serviceId">The scope.</param>
        /// <param name="roleId">The sign-in role (dbo.Role), or null for every user.</param>
        /// <returns>The users by name.</returns>
        Task<List<LookupResult>> GetUsersAsync(int? serviceId, int? roleId);

        /// <summary>Adds a team with its members.</summary>
        /// <param name="serviceId">The scope.</param>
        /// <param name="input">The form.</param>
        /// <returns>The outcome.</returns>
        Task<WorshipPlannerSaveResult> AddAsync(int? serviceId, WorshipTeamDTO input);

        /// <summary>Updates a team and replaces its members.</summary>
        /// <param name="serviceId">The scope.</param>
        /// <param name="input">The form with the identifier.</param>
        /// <returns>The outcome.</returns>
        Task<WorshipPlannerSaveResult> UpdateAsync(int? serviceId, WorshipTeamUpdateDTO input);

        /// <summary>Deletes (soft delete) a team.</summary>
        /// <param name="serviceId">The scope.</param>
        /// <param name="id">The team identifier.</param>
        /// <returns>The outcome.</returns>
        Task<WorshipPlannerSaveResult> DeleteAsync(int? serviceId, int id);
    }
}
