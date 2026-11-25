namespace CatholicConnect.Event.Application.Contracts.RoleRight
{
    /// <summary>
    /// Service contract for the role rights (the page access of a role) of the Event microservice.
    /// Acts as the business-logic layer between RoleRightController and IRoleRightRepository.
    /// Responsibility:
    /// - Declares the list of editable roles, the read of the effective page rights of a role and the save of them.
    /// </summary>
    public interface IRoleRightService
    {
        #region GET Methods

        /// <summary>
        /// Returns the roles whose page rights can be edited.
        /// </summary>
        /// <remarks>
        /// Purpose: Fill the role picker of the Role Rights page.
        /// Request Flow: RoleRightController.GetRoleRightRoles() -> IRoleRightService.GetRoleRightRolesAsync() -> IRoleRightRepository.GetRoleRightRolesAsync().
        /// Validation Details: The request must carry a user.
        /// Business Logic: None.
        /// Repository Interaction: Calls IRoleRightRepository.GetRoleRightRolesAsync().
        /// Response Details: Success with the roles; UnAuthorized; InternalServerError.
        /// </remarks>
        /// <returns>ResultArgs containing the roles.</returns>
        Task<ResultArgs> GetRoleRightRolesAsync();

        /// <summary>
        /// Returns every page with the effective access of one role.
        /// </summary>
        /// <remarks>
        /// Purpose: Fill the grid of the Role Rights page.
        /// Request Flow: RoleRightController.GetRoleRights() -> IRoleRightService.GetRoleRightsAsync() -> IRoleRightRepository.GetRoleRightsAsync().
        /// Validation Details: The request must carry a user.
        /// Business Logic: A role that cannot be edited answers NotFound.
        /// Repository Interaction: Calls IRoleRightRepository.GetRoleRightsAsync().
        /// Response Details: Success with the pages; UnAuthorized; NotFound; InternalServerError.
        /// </remarks>
        /// <param name="query">The role.</param>
        /// <returns>ResultArgs containing the pages.</returns>
        Task<ResultArgs> GetRoleRightsAsync(RoleRightQueryDTO query);

        #endregion GET Methods

        #region PUT Methods

        /// <summary>
        /// Saves the page rights of one role.
        /// </summary>
        /// <remarks>
        /// Purpose: Save the Role Rights page.
        /// Request Flow: RoleRightController.UpdateRoleRights() -> IRoleRightService.UpdateRoleRightsAsync() -> IRoleRightRepository.UpdateRoleRightsAsync().
        /// Validation Details: The request must carry a user.
        /// Business Logic: The signed-in user's own role cannot lose access to the Role Rights page; the procedure outcome is mapped to a catalog message.
        /// Repository Interaction: Calls IRoleRightRepository.UpdateRoleRightsAsync().
        /// Response Details: Success; UnAuthorized; Forbidden; NotFound; UnprocessableEntity; InternalServerError.
        /// </remarks>
        /// <param name="input">The role and its page rights.</param>
        /// <returns>ResultArgs with the outcome.</returns>
        Task<ResultArgs> UpdateRoleRightsAsync(RoleRightDTO input);

        #endregion PUT Methods
    }
}
