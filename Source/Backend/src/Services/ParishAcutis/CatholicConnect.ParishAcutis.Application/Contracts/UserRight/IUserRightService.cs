namespace CatholicConnect.ParishAcutis.Application.Contracts.UserRight
{
    /// <summary>
    /// Service contract for the User Rights screen of the ParishAcutis microservice (the rights of the Acutis and Diocese portals).
    /// Acts as the business-logic layer between UserRightController and IUserRightRepository.
    /// Responsibility:
    /// - Declares the role list, diocese selector, read and save methods and wraps every outcome in ResultArgs with an explicit status code and message.
    /// </summary>
    public interface IUserRightService
    {
        #region GET Methods

        /// <summary>
        /// Returns the roles of a portal that the screen can edit.
        /// </summary>
        /// <remarks>
        /// Purpose: Fill the Role select of the screen.
        /// Request Flow: UserRightController.GetRightRoles() -> IUserRightService.GetRightRoleListAsync() -> IUserRightRepository.GetRightRoleListAsync().
        /// Validation Details: UserRightPortalDTOValidator ran before the action; the request must carry a user.
        /// Business Logic: A bounded list returned whole.
        /// Repository Interaction: Calls IUserRightRepository.GetRightRoleListAsync().
        /// Response Details: Success with "Data Retrieved Successfully." and the roles; UnAuthorized; InternalServerError (logged).
        /// </remarks>
        /// <param name="query">The portal and, for the Diocese portal, the diocese.</param>
        /// <returns>ResultArgs containing the roles.</returns>
        Task<ResultArgs> GetRightRoleListAsync(UserRightPortalDTO query);

        /// <summary>
        /// Returns one page of the dioceses for the diocese selector.
        /// </summary>
        /// <remarks>
        /// Purpose: Fill the searchable Diocese select of the Diocese portal.
        /// Request Flow: UserRightController.GetRightDioceses() -> IUserRightService.GetRightDioceseListAsync() -> IUserRightRepository.GetRightDioceseListAsync().
        /// Validation Details: UserRightDioceseQueryDTOValidator ran before the action; the request must carry a user.
        /// Business Logic: Passes the paging and the search on as given (the validator owns the limits).
        /// Repository Interaction: Calls IUserRightRepository.GetRightDioceseListAsync().
        /// Response Details: Success with "Data Retrieved Successfully." and the page; UnAuthorized; InternalServerError (logged).
        /// </remarks>
        /// <param name="query">The paging and search values.</param>
        /// <returns>ResultArgs containing the page.</returns>
        Task<ResultArgs> GetRightDioceseListAsync(UserRightDioceseQueryDTO query);

        /// <summary>
        /// Returns the feature tree of a portal with the effective access of one role.
        /// </summary>
        /// <remarks>
        /// Purpose: Fill the feature tree of the screen.
        /// Request Flow: UserRightController.GetRights() -> IUserRightService.GetRightsAsync() -> IUserRightRepository.GetRightsAsync().
        /// Validation Details: UserRightScopeDTOValidator ran before the action; the request must carry a user.
        /// Business Logic: A role that does not belong to the portal, or a diocese that is not valid, answers UnprocessableEntity; a feature with no stored right is shown as Deny.
        /// Repository Interaction: Calls IUserRightRepository.GetRightsAsync().
        /// Response Details: Success with "Data Retrieved Successfully." and the tree; UnAuthorized; UnprocessableEntity; InternalServerError (logged).
        /// </remarks>
        /// <param name="query">The portal, the diocese and the role.</param>
        /// <returns>ResultArgs containing the tree.</returns>
        Task<ResultArgs> GetRightsAsync(UserRightScopeDTO query);

        /// <summary>
        /// Returns one page of the main parishes for the parish selector.
        /// </summary>
        /// <remarks>
        /// Purpose: Fill the searchable Parish select of the Parish portal.
        /// Request Flow: UserRightController.GetRightParishes() -> IUserRightService.GetRightParishListAsync() -> IUserRightRepository.GetRightParishListAsync().
        /// Validation Details: UserRightParishQueryDTOValidator ran before the action; the request must carry a user.
        /// Business Logic: Passes the paging, the search and the diocese filter on as given (the validator owns the limits).
        /// Repository Interaction: Calls IUserRightRepository.GetRightParishListAsync().
        /// Response Details: Success with "Data Retrieved Successfully." and the page; UnAuthorized; InternalServerError (logged).
        /// </remarks>
        /// <param name="query">The paging, search and diocese values.</param>
        /// <returns>ResultArgs containing the page.</returns>
        Task<ResultArgs> GetRightParishListAsync(UserRightParishQueryDTO query);

        #endregion GET Methods

        #region PUT Methods

        /// <summary>
        /// Saves the rights of one role.
        /// </summary>
        /// <remarks>
        /// Purpose: The Save button of the screen.
        /// Request Flow: UserRightController.SaveRights() -> IUserRightService.SaveRightsAsync() -> IUserRightRepository.SaveRightsAsync().
        /// Validation Details: UserRightDTOValidator ran before the action; the request must carry a user.
        /// Business Logic: Maps the procedure outcome: Success with "Updated Successfully." and the number of rights changed, UnprocessableEntity for a role, diocese, feature or access right
        /// that is not valid, Conflict when the save would take away the signed-in user's own User Rights access or lower the Acutis Admin role.
        /// Repository Interaction: Calls IUserRightRepository.SaveRightsAsync().
        /// Response Details: Success; UnAuthorized; UnprocessableEntity; Conflict; InternalServerError (logged).
        /// </remarks>
        /// <param name="input">The scope and the rights.</param>
        /// <returns>ResultArgs with the outcome.</returns>
        Task<ResultArgs> SaveRightsAsync(UserRightDTO input);

        #endregion PUT Methods
    }
}
