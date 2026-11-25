namespace CatholicConnect.Event.Infrastructure.Interfaces.User
{
    /// <summary>
    /// Repository interface for the Event staff users of an organisation in the Event microservice.
    /// Infrastructure Responsibility:
    /// - Declares the data operations of Event.usp_User_Manage; the organisation and the caller come from UserContextData; only Result DTOs leave the layer and no
    ///   password is ever returned.
    /// </summary>
    public interface IUserRepository
    {
        #region GET Methods

        /// <summary>
        /// Reads one page of the staff users of the organisation.
        /// </summary>
        /// <remarks>
        /// Purpose: The Users list.
        /// Request Flow: IUserService.GetUserListAsync() -> IUserRepository.GetUserListAsync() -> SQL Server.
        /// Validation Details: None; the query DTO was validated before the action ran.
        /// Business Logic: Paging, search and sort are applied in SQL; the total count comes in the same call.
        /// Repository Interaction: Runs StoredProcedure.UserManage with ActionId DefaultNumber.Five.
        /// Response Details: A PagedResult of UserResult.
        /// </remarks>
        /// <param name="query">The paging, search and sort values.</param>
        /// <returns>The page and the total count.</returns>
        Task<PagedResult<UserResult>> GetUserListAsync(UserQueryDTO query);

        /// <summary>
        /// Reads one staff user of the organisation.
        /// </summary>
        /// <remarks>
        /// Purpose: The edit form.
        /// Request Flow: IUserService.GetUserByIdAsync() -> IUserRepository.GetUserByIdAsync() -> SQL Server.
        /// Validation Details: None.
        /// Business Logic: A user who is not staff of the organisation gives no row.
        /// Repository Interaction: Runs StoredProcedure.UserManage with ActionId DefaultNumber.Four.
        /// Response Details: The user, or null.
        /// </remarks>
        /// <param name="id">The user identifier.</param>
        /// <returns>The user, or null.</returns>
        Task<UserResult?> GetUserByIdAsync(int id);

        #endregion GET Methods

        #region POST Methods

        /// <summary>
        /// Inserts an Event staff user.
        /// </summary>
        /// <remarks>
        /// Purpose: The add form.
        /// Request Flow: IUserService.AddUserAsync() -> IUserRepository.AddUserAsync() -> SQL Server.
        /// Validation Details: Parameter mapping only.
        /// Business Logic: The procedure refuses an e-mail that already has an account and stores the password encrypted.
        /// Repository Interaction: Runs StoredProcedure.UserManage with ActionId DefaultNumber.One.
        /// Response Details: The outcome row: the new id, or a UserSaveStatus.
        /// </remarks>
        /// <param name="input">The user.</param>
        /// <returns>The outcome row.</returns>
        Task<ContentSaveResult> AddUserAsync(UserDTO input);

        #endregion POST Methods

        #region PUT Methods

        /// <summary>
        /// Updates the name, the phone and the role of an Event staff user.
        /// </summary>
        /// <remarks>
        /// Purpose: The edit form.
        /// Request Flow: IUserService.UpdateUserAsync() -> IUserRepository.UpdateUserAsync() -> SQL Server.
        /// Validation Details: Parameter mapping only.
        /// Business Logic: The procedure changes a user of the home organisation only; the e-mail never changes.
        /// Repository Interaction: Runs StoredProcedure.UserManage with ActionId DefaultNumber.Two.
        /// Response Details: The outcome row: 1, or a UserSaveStatus.
        /// </remarks>
        /// <param name="id">The user identifier.</param>
        /// <param name="input">The name, the phone and the role.</param>
        /// <returns>The outcome row.</returns>
        Task<ContentSaveResult> UpdateUserAsync(int id, UserBaseDTO input);

        /// <summary>
        /// Sets the password of an Event staff user.
        /// </summary>
        /// <remarks>
        /// Purpose: The Set Password dialog.
        /// Request Flow: IUserService.SetUserPasswordAsync() -> IUserRepository.SetUserPasswordAsync() -> SQL Server.
        /// Validation Details: Parameter mapping only.
        /// Business Logic: The procedure encrypts the password into PasswordEncrypted for a user of the home organisation only; nothing is returned but the outcome.
        /// Repository Interaction: Runs StoredProcedure.UserManage with ActionId DefaultNumber.Six.
        /// Response Details: The outcome row: 1, or a UserSaveStatus.
        /// </remarks>
        /// <param name="id">The user identifier.</param>
        /// <param name="input">The new password.</param>
        /// <returns>The outcome row.</returns>
        Task<ContentSaveResult> SetUserPasswordAsync(int id, UserPasswordDTO input);

        #endregion PUT Methods

        #region DELETE Methods

        /// <summary>
        /// Deletes (soft) an Event staff user.
        /// </summary>
        /// <remarks>
        /// Purpose: The delete button of a user.
        /// Request Flow: IUserService.DeleteUserAsync() -> IUserRepository.DeleteUserAsync() -> SQL Server.
        /// Validation Details: None.
        /// Business Logic: The procedure sets IsDeleted; it refuses the caller himself and the last Event Manager of the organisation.
        /// Repository Interaction: Runs StoredProcedure.UserManage with ActionId DefaultNumber.Three.
        /// Response Details: The outcome row: 1, or a UserSaveStatus.
        /// </remarks>
        /// <param name="id">The user identifier.</param>
        /// <returns>The outcome row.</returns>
        Task<ContentSaveResult> DeleteUserAsync(int id);

        #endregion DELETE Methods
    }
}
