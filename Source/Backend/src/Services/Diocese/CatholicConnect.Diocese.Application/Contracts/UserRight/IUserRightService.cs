namespace CatholicConnect.Diocese.Application.Contracts.UserRight
{
    /// <summary>
    /// Service contract for the User Rights screen of the Diocese microservice (the rights of the roles in the signed-in user's diocese).
    /// Acts as the business-logic layer between UserRightController and IUserRightRepository.
    /// Responsibility:
    /// - Declares the role list, read and save methods and wraps every outcome in ResultArgs with an explicit status code and message.
    /// </summary>
    public interface IUserRightService
    {
        #region GET Methods

        /// <summary>
        /// Returns the roles the signed-in user's diocese can edit.
        /// </summary>
        /// <remarks>
        /// Purpose: Fill the Role select of the screen.
        /// Request Flow: UserRightController.GetRightRoles() -> IUserRightService.GetRightRoleListAsync() -> IUserRightRepository.GetRightRoleListAsync().
        /// Validation Details: The request must carry a user and a diocese.
        /// Business Logic: A bounded list returned whole; the diocese comes from the token.
        /// Repository Interaction: Calls IUserRightRepository.GetRightRoleListAsync().
        /// Response Details: Success with "Data Retrieved Successfully." and the roles; UnAuthorized; InternalServerError (logged).
        /// </remarks>
        /// <returns>ResultArgs containing the roles.</returns>
        Task<ResultArgs> GetRightRoleListAsync();

        /// <summary>
        /// Returns the feature tree of the Diocese menu with the effective access of one role in the signed-in user's diocese.
        /// </summary>
        /// <remarks>
        /// Purpose: Fill the feature tree of the screen.
        /// Request Flow: UserRightController.GetRights() -> IUserRightService.GetRightsAsync() -> IUserRightRepository.GetRightsAsync().
        /// Validation Details: UserRightScopeDTOValidator ran before the action; the request must carry a user and a diocese.
        /// Business Logic: A role the diocese cannot edit answers UnprocessableEntity; a feature with no stored right is shown as Deny.
        /// Repository Interaction: Calls IUserRightRepository.GetRightsAsync().
        /// Response Details: Success with "Data Retrieved Successfully." and the tree; UnAuthorized; UnprocessableEntity; InternalServerError (logged).
        /// </remarks>
        /// <param name="query">The role.</param>
        /// <returns>ResultArgs containing the tree.</returns>
        Task<ResultArgs> GetRightsAsync(UserRightScopeDTO query);

        #endregion GET Methods

        #region PUT Methods

        /// <summary>
        /// Saves the rights of one role in the signed-in user's diocese.
        /// </summary>
        /// <remarks>
        /// Purpose: The Save button of the screen.
        /// Request Flow: UserRightController.SaveRights() -> IUserRightService.SaveRightsAsync() -> IUserRightRepository.SaveRightsAsync().
        /// Validation Details: UserRightDTOValidator ran before the action; the request must carry a user and a diocese.
        /// Business Logic: Maps the procedure outcome: Success with "Updated Successfully." and the number of rights changed, UnprocessableEntity for a role, feature
        /// or access right that is not valid, Conflict when the save would take away the signed-in user's own User Rights access or lower the Admin role.
        /// Repository Interaction: Calls IUserRightRepository.SaveRightsAsync().
        /// Response Details: Success; UnAuthorized; UnprocessableEntity; Conflict; InternalServerError (logged).
        /// </remarks>
        /// <param name="input">The role and the rights.</param>
        /// <returns>ResultArgs with the outcome.</returns>
        Task<ResultArgs> SaveRightsAsync(UserRightDTO input);

        #endregion PUT Methods
    }
}
