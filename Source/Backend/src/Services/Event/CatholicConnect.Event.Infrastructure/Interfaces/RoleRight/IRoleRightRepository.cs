namespace CatholicConnect.Event.Infrastructure.Interfaces.RoleRight
{
    /// <summary>
    /// Repository contract for the role rights of the Event microservice.
    /// Infrastructure Responsibility:
    /// - Declares the three operations of Event.usp_RoleRight_Manage: the editable roles, the effective page rights of a role and the save of the page rights of a role.
    /// </summary>
    public interface IRoleRightRepository
    {
        #region GET Methods

        /// <summary>
        /// Reads the roles whose page rights can be edited.
        /// </summary>
        /// <remarks>
        /// Purpose: Fill the role picker of the Role Rights page.
        /// Request Flow: IRoleRightService.GetRoleRightRolesAsync() -> IRoleRightRepository.GetRoleRightRolesAsync() -> SQL Server.
        /// Validation Details: None.
        /// Business Logic: None.
        /// Repository Interaction: Runs StoredProcedure.RoleRightManage with ActionId DefaultNumber.One.
        /// Response Details: The roles, possibly none.
        /// </remarks>
        /// <returns>The roles.</returns>
        Task<List<RoleRightRoleResult>> GetRoleRightRolesAsync();

        /// <summary>
        /// Reads every page of the portal with the effective access of one role in the signed-in organisation.
        /// </summary>
        /// <remarks>
        /// Purpose: Fill the grid of the Role Rights page.
        /// Request Flow: IRoleRightService.GetRoleRightsAsync() -> IRoleRightRepository.GetRoleRightsAsync() -> SQL Server.
        /// Validation Details: None.
        /// Business Logic: The organisation is UserContextData.ParishId; the organisation row wins over the default row.
        /// Repository Interaction: Runs StoredProcedure.RoleRightManage with ActionId DefaultNumber.Two.
        /// Response Details: One row per page; empty for a role that cannot be edited.
        /// </remarks>
        /// <param name="query">The role.</param>
        /// <returns>The pages with their access.</returns>
        Task<List<RoleRightResult>> GetRoleRightsAsync(RoleRightQueryDTO query);

        #endregion GET Methods

        #region PUT Methods

        /// <summary>
        /// Saves the page rights of one role for the signed-in organisation in one transaction.
        /// </summary>
        /// <remarks>
        /// Purpose: The Save button of the Role Rights page.
        /// Request Flow: IRoleRightService.UpdateRoleRightsAsync() -> IRoleRightRepository.UpdateRoleRightsAsync() -> SQL Server.
        /// Validation Details: None; the validator has run.
        /// Business Logic: The procedure refuses a role that cannot be edited and a page that does not exist or is a header.
        /// Repository Interaction: Runs StoredProcedure.RoleRightManage with ActionId DefaultNumber.Three; the rights are sent as JSON.
        /// Response Details: The outcome row, a RoleRightSaveStatus.
        /// </remarks>
        /// <param name="input">The role and its page rights.</param>
        /// <returns>The outcome.</returns>
        Task<EventSaveResult> UpdateRoleRightsAsync(RoleRightDTO input);

        #endregion PUT Methods
    }
}
