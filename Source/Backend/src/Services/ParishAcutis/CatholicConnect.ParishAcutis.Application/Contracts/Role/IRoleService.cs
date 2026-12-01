namespace CatholicConnect.ParishAcutis.Application.Contracts.Role
{
    /// <summary>
    /// Business contract of the Role Details page of the Acutis portal: list, read, add, rename and delete the roles that the User Details and User Rights pages use.
    /// </summary>
    public interface IRoleService
    {
        #region GET Methods

        /// <summary>
        /// Returns one page of the roles.
        /// </summary>
        /// <param name="query">Paging, search and sort values.</param>
        /// <returns>ResultArgs containing the page and the total count.</returns>
        Task<ResultArgs> GetRoleListAsync(RoleQueryDTO query);

        /// <summary>
        /// Returns one role for the edit form.
        /// </summary>
        /// <param name="key">The role identifier.</param>
        /// <returns>ResultArgs containing the role, or NotFound.</returns>
        Task<ResultArgs> GetRoleByIdAsync(RoleKeyDTO key);

        #endregion GET Methods

        #region POST Methods

        /// <summary>
        /// Adds a role.
        /// </summary>
        /// <param name="input">The role name.</param>
        /// <returns>ResultArgs with the new identifier, or the reason it was refused.</returns>
        Task<ResultArgs> AddRoleAsync(RoleDTO input);

        #endregion POST Methods

        #region PUT Methods

        /// <summary>
        /// Renames a role.
        /// </summary>
        /// <param name="input">The identifier and the new name.</param>
        /// <returns>ResultArgs with the outcome.</returns>
        Task<ResultArgs> UpdateRoleAsync(RoleUpdateDTO input);

        #endregion PUT Methods

        #region DELETE Methods

        /// <summary>
        /// Deletes a role that no account has.
        /// </summary>
        /// <param name="key">The role identifier.</param>
        /// <returns>ResultArgs with the outcome.</returns>
        Task<ResultArgs> DeleteRoleAsync(RoleKeyDTO key);

        #endregion DELETE Methods
    }
}
