namespace CatholicConnect.Parish.Infrastructure.Interfaces.WorshipPlanner
{
    /// <summary>
    /// Data access of the worship roles (Parish.usp_WorshipRole_Manage) of the signed-in user's parish.
    /// </summary>
    public interface IWorshipRoleRepository
    {
        /// <summary>Reads the roles of the parish with their usage.</summary>
        /// <returns>The roles by name.</returns>
        Task<List<WorshipRoleResult>> GetListAsync();

        /// <summary>Adds (Id 0) or renames a role.</summary>
        /// <param name="input">The role.</param>
        /// <returns>The outcome.</returns>
        Task<WorshipPlannerSaveResult> SaveAsync(WorshipRoleDTO input);

        /// <summary>Deletes (soft delete) a role.</summary>
        /// <param name="id">The role identifier.</param>
        /// <returns>The outcome.</returns>
        Task<WorshipPlannerSaveResult> DeleteAsync(int id);
    }
}
