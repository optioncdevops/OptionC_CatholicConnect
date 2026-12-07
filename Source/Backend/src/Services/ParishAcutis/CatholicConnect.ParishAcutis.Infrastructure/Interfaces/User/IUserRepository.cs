namespace CatholicConnect.ParishAcutis.Infrastructure.Interfaces.User
{
    /// <summary>
    /// Repository interface for the Acutis user screens of the ParishAcutis microservice.
    /// Repository Responsibility:
    /// - Declares the ParishAcutis.usp_User_Manage calls used by UserService; only Result DTOs leave this layer and no password or hash is ever read.
    /// </summary>
    public interface IUserRepository
    {
        #region GET Methods

        /// <summary>
        /// Reads one page of the Acutis users.
        /// </summary>
        /// <remarks>
        /// Purpose: Fill the user list.
        /// Request Flow: IUserService.GetUserListAsync() -> IUserRepository.GetUserListAsync() -> SQL Server.
        /// Validation Details: None; the query DTO was validated before the action ran.
        /// Business Logic: Passes paging, search and sort as given and reads the page and the total count in one round trip.
        /// Repository Interaction: Runs StoredProcedure.UserManage with ActionId DefaultNumber.Five (get list) through IDapperHandler.QueryMultipleAsync.
        /// Response Details: A PagedResult of UserBaseResult.
        /// </remarks>
        /// <param name="query">Paging, search and sort values.</param>
        /// <returns>The page and the total count.</returns>
        Task<PagedResult<UserBaseResult>> GetUserListAsync(UserQueryDTO query);

        /// <summary>
        /// Reads one Acutis user with the profile.
        /// </summary>
        /// <remarks>
        /// Purpose: Fill the user edit form.
        /// Request Flow: IUserService.GetUserByIdAsync() -> IUserRepository.GetUserByIdAsync() -> SQL Server.
        /// Validation Details: None.
        /// Business Logic: A deleted user, or an account without the Acutis flag, is not found.
        /// Repository Interaction: Runs StoredProcedure.UserManage with ActionId DefaultNumber.Four (get by id) through IDapperHandler.QueryFirstOrDefaultAsync.
        /// Response Details: The user, or null.
        /// </remarks>
        /// <param name="id">The user identifier.</param>
        /// <returns>The user or null.</returns>
        Task<UserResult?> GetUserByIdAsync(int id);

        /// <summary>
        /// Reads the roles an Acutis user can have.
        /// </summary>
        /// <remarks>
        /// Purpose: Fill the role list of the user form.
        /// Request Flow: IUserService.GetRoleListAsync() -> IUserRepository.GetRoleListAsync() -> SQL Server.
        /// Validation Details: None.
        /// Business Logic: The roles of ParishAcutis.Role (the Acutis roles); a bounded list returned whole.
        /// Repository Interaction: Runs StoredProcedure.UserManage with ActionId DefaultNumber.Six (roles) through IDapperHandler.QueryAsync.
        /// Response Details: The roles.
        /// </remarks>
        /// <returns>The Acutis roles.</returns>
        Task<List<RoleResult>> GetRoleListAsync();

        /// <summary>
        /// Reads the stored photo file name of an Acutis user.
        /// </summary>
        /// <remarks>
        /// Purpose: Let the service find the photo file to hand out.
        /// Request Flow: IUserService.GetUserPhotoAsync() -> IUserRepository.GetPhotoFileNameAsync() -> SQL Server.
        /// Validation Details: None.
        /// Business Logic: A deleted user, a user without a photo and an account without the Acutis flag give null.
        /// Repository Interaction: Runs StoredProcedure.UserManage with ActionId DefaultNumber.Seven (photo file name) through IDapperHandler.QueryFirstOrDefaultAsync.
        /// Response Details: The file name, or null.
        /// </remarks>
        /// <param name="id">The user identifier.</param>
        /// <returns>The file name or null.</returns>
        Task<string?> GetPhotoFileNameAsync(int id);

        #endregion GET Methods

        #region POST Methods

        /// <summary>
        /// Adds an Acutis user and its profile in one transaction.
        /// </summary>
        /// <remarks>
        /// Purpose: Save the add form.
        /// Request Flow: IUserService.AddUserAsync() -> IUserRepository.AddUserAsync() -> SQL Server.
        /// Validation Details: Parameter mapping only.
        /// Business Logic: Passes UserContextData.UserId as CreatedBy; the procedure sets the Acutis flag, no diocese and honours the status.
        /// Repository Interaction: Runs StoredProcedure.UserManage with ActionId DefaultNumber.One (insert) through IDapperHandler.QuerySingleAsync.
        /// Response Details: The outcome row: the new identifier, or a negative UserSaveStatus.
        /// </remarks>
        /// <param name="input">The values of the new user.</param>
        /// <param name="password">The password as typed; the procedure encrypts it (dbo.usp_Password_Encrypt).</param>
        /// <param name="photoFileName">The server-chosen name of the stored photo, or null.</param>
        /// <returns>The outcome of the insert.</returns>
        Task<UserSaveResult> AddUserAsync(UserDTO input, string password, string? photoFileName);

        #endregion POST Methods

        #region PUT Methods

        /// <summary>
        /// Updates an Acutis user and its profile in one transaction.
        /// </summary>
        /// <remarks>
        /// Purpose: Save the edit form.
        /// Request Flow: IUserService.UpdateUserAsync() -> IUserRepository.UpdateUserAsync() -> SQL Server.
        /// Validation Details: Parameter mapping only.
        /// Business Logic: Passes UserContextData.UserId as UpdatedBy; the procedure changes only the columns the form edits.
        /// Repository Interaction: Runs StoredProcedure.UserManage with ActionId DefaultNumber.Two (update) through IDapperHandler.QuerySingleAsync.
        /// Response Details: The outcome row: a UserSaveStatus and the photo file to remove.
        /// </remarks>
        /// <param name="input">The identifier and the new values.</param>
        /// <param name="photoFileName">The server-chosen name of a new stored photo, or null to keep (or remove) the current one.</param>
        /// <returns>The outcome of the update.</returns>
        Task<UserSaveResult> UpdateUserAsync(UserUpdateDTO input, string? photoFileName);

        /// <summary>
        /// Activates or deactivates an Acutis user.
        /// </summary>
        /// <remarks>
        /// Purpose: The Active / Deactivate action of the user grid.
        /// Request Flow: IUserService.UpdateUserStatusAsync() -> IUserRepository.UpdateUserStatusAsync() -> SQL Server.
        /// Validation Details: Parameter mapping only.
        /// Business Logic: Passes UserContextData.UserId as UpdatedBy; the procedure refuses the own account, the last active Acutis Admin and an Acutis Admin account for a caller who is not one.
        /// Repository Interaction: Runs StoredProcedure.UserManage with ActionId DefaultNumber.Eight (set status) through IDapperHandler.QuerySingleAsync.
        /// Response Details: The outcome row: a UserSaveStatus.
        /// </remarks>
        /// <param name="input">The identifier and the new state.</param>
        /// <returns>The outcome of the change.</returns>
        Task<UserSaveResult> UpdateUserStatusAsync(UserStatusDTO input);

        /// <summary>
        /// Sets a new password of an Acutis user.
        /// </summary>
        /// <remarks>
        /// Purpose: The Change Password popup of the user grid.
        /// Request Flow: IUserService.ResetUserPasswordAsync() -> IUserRepository.ResetUserPasswordAsync() -> SQL Server.
        /// Validation Details: Parameter mapping only.
        /// Business Logic: Passes UserContextData.UserId as UpdatedBy; the procedure encrypts the password (dbo.usp_Password_Encrypt) and refuses the own account and an Acutis Admin account for a caller who is not one.
        /// Repository Interaction: Runs StoredProcedure.UserManage with ActionId DefaultNumber.Nine (reset password) through IDapperHandler.QuerySingleAsync.
        /// Response Details: The outcome row: a UserSaveStatus.
        /// </remarks>
        /// <param name="input">The identifier and the new password.</param>
        /// <returns>The outcome of the change.</returns>
        Task<UserSaveResult> ResetUserPasswordAsync(UserPasswordDTO input);

        #endregion PUT Methods

        #region DELETE Methods

        /// <summary>
        /// Deletes (soft delete) an Acutis user.
        /// </summary>
        /// <remarks>
        /// Purpose: The delete action of the list.
        /// Request Flow: IUserService.DeleteUserAsync() -> IUserRepository.DeleteUserAsync() -> SQL Server.
        /// Validation Details: None.
        /// Business Logic: Passes UserContextData.UserId as UpdatedBy and as the signed-in user, which the procedure refuses to delete.
        /// Repository Interaction: Runs StoredProcedure.UserManage with ActionId DefaultNumber.Three (delete) through IDapperHandler.QuerySingleAsync.
        /// Response Details: The outcome row: a UserSaveStatus and the photo file to remove.
        /// </remarks>
        /// <param name="id">The user identifier.</param>
        /// <returns>The outcome of the delete.</returns>
        Task<UserSaveResult> DeleteUserAsync(int id);

        #endregion DELETE Methods
    }
}
