namespace CatholicConnect.Event.Infrastructure.Interfaces.Role
{
    /// <summary>
    /// Repository interface for the roles of an organisation in the Event microservice.
    /// Infrastructure Responsibility:
    /// - Declares the data operations of Event.usp_Role_Manage; the organisation and the caller come from UserContextData; only Result DTOs leave the layer.
    /// </summary>
    public interface IRoleRepository
    {
        #region GET Methods

        /// <summary>
        /// Reads one page of the roles of the organisation.
        /// </summary>
        /// <remarks>
        /// Purpose: The Roles list.
        /// Request Flow: IRoleService.GetRoleListAsync() -> IRoleRepository.GetRoleListAsync() -> SQL Server.
        /// Validation Details: None; the query DTO was validated before the action ran.
        /// Business Logic: Paging, search and sort are applied in SQL; the total count comes in the same call.
        /// Repository Interaction: Runs StoredProcedure.RoleManage with ActionId DefaultNumber.Five.
        /// Response Details: A PagedResult of OrganizationRoleResult.
        /// </remarks>
        /// <param name="query">The paging, search and sort values.</param>
        /// <returns>The page and the total count.</returns>
        Task<PagedResult<OrganizationRoleResult>> GetRoleListAsync(RoleQueryDTO query);

        /// <summary>
        /// Reads one role of the organisation.
        /// </summary>
        /// <remarks>
        /// Purpose: The edit form.
        /// Request Flow: IRoleService.GetRoleByIdAsync() -> IRoleRepository.GetRoleByIdAsync() -> SQL Server.
        /// Validation Details: None.
        /// Business Logic: A role that is not one of the organisation gives no row.
        /// Repository Interaction: Runs StoredProcedure.RoleManage with ActionId DefaultNumber.Four.
        /// Response Details: The role, or null.
        /// </remarks>
        /// <param name="id">The role identifier.</param>
        /// <returns>The role, or null.</returns>
        Task<OrganizationRoleResult?> GetRoleByIdAsync(int id);

        /// <summary>
        /// Reads every role of the organisation for a pick list.
        /// </summary>
        /// <remarks>
        /// Purpose: The Role field of the user form.
        /// Request Flow: IRoleService.GetRoleOptionsAsync() -> IRoleRepository.GetRoleOptionsAsync() -> SQL Server.
        /// Validation Details: None.
        /// Business Logic: The built-in role and the roles the organisation added, by name; a few dozen rows at most.
        /// Repository Interaction: Runs StoredProcedure.RoleManage with ActionId DefaultNumber.Six.
        /// Response Details: The roles.
        /// </remarks>
        /// <returns>The roles.</returns>
        Task<List<RoleOptionResult>> GetRoleOptionsAsync();

        #endregion GET Methods

        #region POST Methods

        /// <summary>
        /// Inserts a role of the organisation.
        /// </summary>
        /// <remarks>
        /// Purpose: The add form.
        /// Request Flow: IRoleService.AddRoleAsync() -> IRoleRepository.AddRoleAsync() -> SQL Server.
        /// Validation Details: Parameter mapping only.
        /// Business Logic: The procedure refuses a name a live role of the organisation already has.
        /// Repository Interaction: Runs StoredProcedure.RoleManage with ActionId DefaultNumber.One.
        /// Response Details: The outcome row: the new id, or a RoleSaveStatus.
        /// </remarks>
        /// <param name="input">The role.</param>
        /// <returns>The outcome row.</returns>
        Task<ContentSaveResult> AddRoleAsync(RoleDTO input);

        #endregion POST Methods

        #region PUT Methods

        /// <summary>
        /// Renames a role of the organisation.
        /// </summary>
        /// <remarks>
        /// Purpose: The edit form.
        /// Request Flow: IRoleService.UpdateRoleAsync() -> IRoleRepository.UpdateRoleAsync() -> SQL Server.
        /// Validation Details: Parameter mapping only.
        /// Business Logic: The procedure changes a role of the organisation only, never the built-in role.
        /// Repository Interaction: Runs StoredProcedure.RoleManage with ActionId DefaultNumber.Two.
        /// Response Details: The outcome row: 1, or a RoleSaveStatus.
        /// </remarks>
        /// <param name="id">The role identifier.</param>
        /// <param name="input">The new name.</param>
        /// <returns>The outcome row.</returns>
        Task<ContentSaveResult> UpdateRoleAsync(int id, RoleDTO input);

        #endregion PUT Methods

        #region DELETE Methods

        /// <summary>
        /// Deletes (soft) a role of the organisation.
        /// </summary>
        /// <remarks>
        /// Purpose: The delete button of a role.
        /// Request Flow: IRoleService.DeleteRoleAsync() -> IRoleRepository.DeleteRoleAsync() -> SQL Server.
        /// Validation Details: None.
        /// Business Logic: The procedure sets IsDeleted and removes the page rights of the role; it refuses the built-in role and a role staff still hold.
        /// Repository Interaction: Runs StoredProcedure.RoleManage with ActionId DefaultNumber.Three.
        /// Response Details: The outcome row: 1, or a RoleSaveStatus.
        /// </remarks>
        /// <param name="id">The role identifier.</param>
        /// <returns>The outcome row.</returns>
        Task<ContentSaveResult> DeleteRoleAsync(int id);

        #endregion DELETE Methods
    }
}
