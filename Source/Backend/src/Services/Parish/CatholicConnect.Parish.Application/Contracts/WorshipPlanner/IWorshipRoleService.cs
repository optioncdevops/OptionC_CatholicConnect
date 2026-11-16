namespace CatholicConnect.Parish.Application.Contracts.WorshipPlanner
{
    /// <summary>
    /// Business operations of the worship roles of the signed-in user's parish (the Roles tab of the Teams and Roles page).
    /// </summary>
    public interface IWorshipRoleService
    {
        /// <summary>Returns the roles of the parish with their usage.</summary>
        /// <returns>ResultArgs containing the roles.</returns>
        Task<ResultArgs> GetRolesAsync();

        /// <summary>Adds (Id 0) or renames a role.</summary>
        /// <param name="input">The role.</param>
        /// <returns>ResultArgs with the outcome (and the new identifier of an add).</returns>
        Task<ResultArgs> SaveRoleAsync(WorshipRoleDTO input);

        /// <summary>Deletes a role.</summary>
        /// <param name="id">The role identifier.</param>
        /// <returns>ResultArgs with the outcome.</returns>
        Task<ResultArgs> DeleteRoleAsync(int id);
    }
}
