namespace CatholicConnect.Diocese.Infrastructure.Interfaces.UserRight
{
    /// <summary>
    /// Repository interface for the User Rights screen of the Diocese microservice.
    /// Repository Responsibility:
    /// - Declares the Diocese.usp_UserRight_Manage calls used by UserRightService; the diocese is always the signed-in user's; only Result DTOs leave this layer.
    /// </summary>
    public interface IUserRightRepository
    {
        #region GET Methods

        /// <summary>
        /// Reads the roles the signed-in user's diocese can edit: the global roles and the diocese's own roles.
        /// </summary>
        /// <remarks>
        /// Purpose: Fill the Role select of the screen.
        /// Request Flow: IUserRightService.GetRightRoleListAsync() -> IUserRightRepository.GetRightRoleListAsync() -> SQL Server.
        /// Validation Details: None.
        /// Business Logic: The diocese is UserContextData.DioceseId; a bounded list returned whole, by name.
        /// Repository Interaction: Runs StoredProcedure.UserRightManage with ActionId DefaultNumber.One (roles of the diocese) through IDapperHandler.QueryAsync.
        /// Response Details: The roles by name.
        /// </remarks>
        /// <returns>The roles.</returns>
        Task<List<UserRightOptionResult>> GetRightRoleListAsync();

        /// <summary>
        /// Reads the feature tree of the Diocese menu with the effective access of one role in the signed-in user's diocese.
        /// </summary>
        /// <remarks>
        /// Purpose: Fill the feature tree of the screen.
        /// Request Flow: IUserRightService.GetRightsAsync() -> IUserRightRepository.GetRightsAsync() -> SQL Server.
        /// Validation Details: None; the scope DTO was validated before the action ran.
        /// Business Logic: The access is the row of the diocese in Diocese.ModuleRight, else Deny; the outcome says whether the role is one the diocese can edit.
        /// Repository Interaction: Runs StoredProcedure.UserRightManage with ActionId DefaultNumber.Two (get the rights) through IDapperHandler.QueryMultipleAsync.
        /// Response Details: The outcome, the role name and the features.
        /// </remarks>
        /// <param name="query">The role.</param>
        /// <returns>The header and the features.</returns>
        Task<UserRightsReadResult> GetRightsAsync(UserRightScopeDTO query);

        #endregion GET Methods

        #region PUT Methods

        /// <summary>
        /// Saves the rights of one role in the signed-in user's diocese in one transaction.
        /// </summary>
        /// <remarks>
        /// Purpose: The Save button of the screen.
        /// Request Flow: IUserRightService.SaveRightsAsync() -> IUserRightRepository.SaveRightsAsync() -> SQL Server.
        /// Validation Details: Parameter mapping only; the DTO was validated before the action ran.
        /// Business Logic: Passes UserContextData.DioceseId as the diocese and UserContextData.UserId as CreatedBy and UpdatedBy; the procedure checks the role, the
        /// features, the access rights and the lock-out rules and writes the diocese rows in one transaction.
        /// Repository Interaction: Runs StoredProcedure.UserRightManage with ActionId DefaultNumber.Three (save) and the rights as the table type StoredProcedure.UserRightType
        /// through IDapperHandler.QuerySingleAsync.
        /// Response Details: The outcome row: a UserRightStatus and the number of rights changed.
        /// </remarks>
        /// <param name="input">The role and the rights.</param>
        /// <returns>The outcome of the save.</returns>
        Task<UserRightSaveResult> SaveRightsAsync(UserRightDTO input);

        #endregion PUT Methods
    }
}
