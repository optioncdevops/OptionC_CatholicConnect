namespace CatholicConnect.ParishAcutis.Infrastructure.Interfaces.Role
{
    /// <summary>
    /// Data access of the Role Details page of the Acutis portal: ParishAcutis.usp_Role_Manage through Dapper.
    /// </summary>
    public interface IRoleRepository
    {
        #region GET Methods

        /// <summary>
        /// Returns one page of the roles and the total count (ActionId 5, one round trip).
        /// </summary>
        /// <param name="query">Paging, search and sort values.</param>
        /// <returns>The page with the total count.</returns>
        Task<PagedResult<RoleItemResult>> GetRoleListAsync(RoleQueryDTO query);

        /// <summary>
        /// Returns one role (ActionId 4).
        /// </summary>
        /// <param name="key">The role identifier.</param>
        /// <returns>The role, or null when it does not exist or is deleted.</returns>
        Task<RoleItemResult?> GetRoleByIdAsync(RoleKeyDTO key);

        #endregion GET Methods

        #region POST Methods

        /// <summary>
        /// Adds a role (ActionId 1) created by the signed-in user.
        /// </summary>
        /// <param name="input">The role name.</param>
        /// <returns>The outcome: the new id, or a negative RoleSaveStatus.</returns>
        Task<RoleSaveResult> AddRoleAsync(RoleDTO input);

        #endregion POST Methods

        #region PUT Methods

        /// <summary>
        /// Renames a role (ActionId 2) updated by the signed-in user.
        /// </summary>
        /// <param name="input">The identifier and the new name.</param>
        /// <returns>The outcome as a RoleSaveStatus.</returns>
        Task<RoleSaveResult> UpdateRoleAsync(RoleUpdateDTO input);

        #endregion PUT Methods

        #region DELETE Methods

        /// <summary>
        /// Deletes a role (ActionId 3) by the signed-in user.
        /// </summary>
        /// <param name="key">The role identifier.</param>
        /// <returns>The outcome as a RoleSaveStatus.</returns>
        Task<RoleSaveResult> DeleteRoleAsync(RoleKeyDTO key);

        #endregion DELETE Methods
    }
}
