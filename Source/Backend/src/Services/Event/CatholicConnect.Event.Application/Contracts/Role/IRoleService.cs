namespace CatholicConnect.Event.Application.Contracts.Role
{
    /// <summary>
    /// Service contract for the roles of an organisation in the Event microservice.
    /// Service Responsibility:
    /// - Declares the operations of the Roles page and the Role field of the user form; each returns ResultArgs; the organisation and the caller are the signed-in user's.
    /// </summary>
    public interface IRoleService
    {
        #region GET Methods

        /// <summary>
        /// Returns one page of the roles of the organisation.
        /// </summary>
        /// <remarks>
        /// Purpose: Fill the Roles list.
        /// Request Flow: RoleController.GetRoles() -> IRoleService.GetRoleListAsync() -> IRoleRepository.GetRoleListAsync().
        /// Validation Details: RoleQueryDTOValidator ran before the action; the request must carry a user.
        /// Business Logic: The page is read as given; an empty page is a normal answer.
        /// Repository Interaction: Calls IRoleRepository.GetRoleListAsync().
        /// Response Details: Success with "Data retrieved successfully." and the page; UnAuthorized; InternalServerError (logged).
        /// </remarks>
        /// <param name="query">The paging, search and sort values.</param>
        /// <returns>ResultArgs containing the page.</returns>
        Task<ResultArgs> GetRoleListAsync(RoleQueryDTO query);

        /// <summary>
        /// Returns one role of the organisation.
        /// </summary>
        /// <remarks>
        /// Purpose: Fill the edit form.
        /// Request Flow: RoleController.GetRoleById() -> IRoleService.GetRoleByIdAsync() -> IRoleRepository.GetRoleByIdAsync().
        /// Validation Details: The request must carry a user; an id below 1 answers BadRequest with "Role is invalid.".
        /// Business Logic: A role that is not one of the organisation answers NotFound with "No record found.".
        /// Repository Interaction: Calls IRoleRepository.GetRoleByIdAsync().
        /// Response Details: Success with "Data retrieved successfully." and the role; BadRequest; UnAuthorized; NotFound; InternalServerError (logged).
        /// </remarks>
        /// <param name="id">The role identifier.</param>
        /// <returns>ResultArgs containing the role.</returns>
        Task<ResultArgs> GetRoleByIdAsync(int id);

        /// <summary>
        /// Returns every role of the organisation for a pick list.
        /// </summary>
        /// <remarks>
        /// Purpose: Fill the Role field of the user form.
        /// Request Flow: RoleController.GetRoleOptions() -> IRoleService.GetRoleOptionsAsync() -> IRoleRepository.GetRoleOptionsAsync().
        /// Validation Details: The request must carry a user.
        /// Business Logic: None.
        /// Repository Interaction: Calls IRoleRepository.GetRoleOptionsAsync().
        /// Response Details: Success with "Data retrieved successfully." and the roles; UnAuthorized; InternalServerError (logged).
        /// </remarks>
        /// <returns>ResultArgs containing the roles.</returns>
        Task<ResultArgs> GetRoleOptionsAsync();

        #endregion GET Methods

        #region POST Methods

        /// <summary>
        /// Adds a role.
        /// </summary>
        /// <remarks>
        /// Purpose: Save the add form.
        /// Request Flow: RoleController.SaveRole() -> IRoleService.AddRoleAsync() -> IRoleRepository.AddRoleAsync().
        /// Validation Details: RoleDTOValidator ran before the action; the request must carry a user.
        /// Business Logic: Created with the new id and "Saved successfully."; Conflict for a name a role of the organisation already has; UnprocessableEntity for an empty name.
        /// Repository Interaction: Calls IRoleRepository.AddRoleAsync().
        /// Response Details: Created; UnAuthorized; Conflict; UnprocessableEntity; InternalServerError (logged).
        /// </remarks>
        /// <param name="input">The role.</param>
        /// <returns>ResultArgs with the outcome.</returns>
        Task<ResultArgs> AddRoleAsync(RoleDTO input);

        #endregion POST Methods

        #region PUT Methods

        /// <summary>
        /// Renames a role.
        /// </summary>
        /// <remarks>
        /// Purpose: Save the edit form.
        /// Request Flow: RoleController.UpdateRole() -> IRoleService.UpdateRoleAsync() -> IRoleRepository.UpdateRoleAsync().
        /// Validation Details: RoleDTOValidator ran before the action; the request must carry a user; an id below 1 answers BadRequest.
        /// Business Logic: Success with "Updated successfully."; NotFound for a role that is not one of the organisation; Forbidden for the built-in role; Conflict for a name already used.
        /// Repository Interaction: Calls IRoleRepository.UpdateRoleAsync().
        /// Response Details: Success; BadRequest; UnAuthorized; NotFound; Forbidden; Conflict; UnprocessableEntity; InternalServerError (logged).
        /// </remarks>
        /// <param name="id">The role identifier.</param>
        /// <param name="input">The new name.</param>
        /// <returns>ResultArgs with the outcome.</returns>
        Task<ResultArgs> UpdateRoleAsync(int id, RoleDTO input);

        #endregion PUT Methods

        #region DELETE Methods

        /// <summary>
        /// Deletes (soft) a role.
        /// </summary>
        /// <remarks>
        /// Purpose: The delete button of a role.
        /// Request Flow: RoleController.DeleteRole() -> IRoleService.DeleteRoleAsync() -> IRoleRepository.DeleteRoleAsync().
        /// Validation Details: The request must carry a user; an id below 1 answers BadRequest.
        /// Business Logic: Success with "Deleted successfully."; NotFound for a role that is not one of the organisation; Forbidden for the built-in role; Conflict while staff hold the role.
        /// Repository Interaction: Calls IRoleRepository.DeleteRoleAsync().
        /// Response Details: Success; BadRequest; UnAuthorized; NotFound; Forbidden; Conflict; InternalServerError (logged).
        /// </remarks>
        /// <param name="id">The role identifier.</param>
        /// <returns>ResultArgs with the outcome.</returns>
        Task<ResultArgs> DeleteRoleAsync(int id);

        #endregion DELETE Methods
    }
}
