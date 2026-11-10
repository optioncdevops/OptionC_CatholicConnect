namespace CatholicConnect.ParishAcutis.Infrastructure.Interfaces.UserRight
{
    /// <summary>
    /// Repository interface for the User Rights screen of the ParishAcutis microservice.
    /// Repository Responsibility:
    /// - Declares the ParishAcutis.usp_UserRight_Manage calls used by UserRightService; only Result DTOs leave this layer.
    /// </summary>
    public interface IUserRightRepository
    {
        #region GET Methods

        /// <summary>
        /// Reads the roles of a portal that the User Rights screen can edit.
        /// </summary>
        /// <remarks>
        /// Purpose: Fill the Role select of the screen.
        /// Request Flow: IUserRightService.GetRightRoleListAsync() -> IUserRightRepository.GetRightRoleListAsync() -> SQL Server.
        /// Validation Details: None; the query DTO was validated before the action ran.
        /// Business Logic: The Acutis portal lists the Acutis roles; the Diocese portal lists the global roles of the diocese role types plus those the diocese added.
        /// Repository Interaction: Runs StoredProcedure.UserRightManage with ActionId DefaultNumber.One (roles of a portal) through IDapperHandler.QueryAsync.
        /// Response Details: The roles by name.
        /// </remarks>
        /// <param name="query">The portal and, for the Diocese portal, the diocese.</param>
        /// <returns>The roles.</returns>
        Task<List<UserRightOptionResult>> GetRightRoleListAsync(UserRightPortalDTO query);

        /// <summary>
        /// Reads one page of the dioceses for the diocese selector.
        /// </summary>
        /// <remarks>
        /// Purpose: Fill the searchable Diocese select of the Diocese portal.
        /// Request Flow: IUserRightService.GetRightDioceseListAsync() -> IUserRightRepository.GetRightDioceseListAsync() -> SQL Server.
        /// Validation Details: None; the query DTO was validated before the action ran.
        /// Business Logic: Passes the paging and the search as given; the page and the total count are read in one round trip.
        /// Repository Interaction: Runs StoredProcedure.UserRightManage with ActionId DefaultNumber.Four (dioceses) through IDapperHandler.QueryMultipleAsync.
        /// Response Details: A PagedResult of UserRightDioceseResult.
        /// </remarks>
        /// <param name="query">The paging and search values.</param>
        /// <returns>The page and the total count.</returns>
        Task<PagedResult<UserRightDioceseResult>> GetRightDioceseListAsync(UserRightDioceseQueryDTO query);

        /// <summary>
        /// Reads the feature tree of a portal with the effective access of one role.
        /// </summary>
        /// <remarks>
        /// Purpose: Fill the feature tree of the screen.
        /// Request Flow: IUserRightService.GetRightsAsync() -> IUserRightRepository.GetRightsAsync() -> SQL Server.
        /// Validation Details: None; the scope DTO was validated before the action ran.
        /// Business Logic: A feature with no stored right has the access 0 (Deny); the outcome says whether the role and the diocese are valid for the portal.
        /// Repository Interaction: Runs StoredProcedure.UserRightManage with ActionId DefaultNumber.Two (get the rights) through IDapperHandler.QueryMultipleAsync.
        /// Response Details: The outcome, the names and the features.
        /// </remarks>
        /// <param name="query">The portal, the diocese and the role.</param>
        /// <returns>The header and the features.</returns>
        Task<UserRightsReadResult> GetRightsAsync(UserRightScopeDTO query);

        #endregion GET Methods

        #region PUT Methods

        /// <summary>
        /// Saves the rights of one role in one transaction.
        /// </summary>
        /// <remarks>
        /// Purpose: The Save button of the screen.
        /// Request Flow: IUserRightService.SaveRightsAsync() -> IUserRightRepository.SaveRightsAsync() -> SQL Server.
        /// Validation Details: Parameter mapping only; the DTO was validated before the action ran.
        /// Business Logic: Passes UserContextData.UserId as CreatedBy and UpdatedBy; the procedure checks the scope, the features, the access rights and the lock-out rules and
        /// writes the rights with the scope columns in one transaction.
        /// Repository Interaction: Runs StoredProcedure.UserRightManage with ActionId DefaultNumber.Three (save) and the rights as the table type StoredProcedure.UserRightType
        /// through IDapperHandler.QuerySingleAsync.
        /// Response Details: The outcome row: a UserRightStatus and the number of rights changed.
        /// </remarks>
        /// <param name="input">The scope and the rights.</param>
        /// <returns>The outcome of the save.</returns>
        Task<UserRightSaveResult> SaveRightsAsync(UserRightDTO input);

        #endregion PUT Methods
    }
}
