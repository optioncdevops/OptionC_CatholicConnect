namespace CatholicConnect.Event.Application.Contracts.User
{
    /// <summary>
    /// Service interface for the staff users of an organisation in the Event microservice.
    /// Service Responsibility:
    /// - Declares the business operations of the Users page (list, form, add, update, set password, delete); every method answers a ResultArgs with an explicit status
    ///   code and a catalog message; the organisation and the caller are the signed-in user's; no password is ever returned or logged.
    /// </summary>
    public interface IUserService
    {
        #region GET Methods

        /// <summary>
        /// Returns one page of the staff users of the organisation.
        /// </summary>
        /// <remarks>
        /// Purpose: Fill the Users list.
        /// Request Flow: UserController.GetUsers() -> IUserService.GetUserListAsync() -> IUserRepository.GetUserListAsync().
        /// Validation Details: UserQueryDTOValidator ran before the action; the request must carry a user.
        /// Business Logic: The page is read as given.
        /// Repository Interaction: Calls IUserRepository.GetUserListAsync().
        /// Response Details: Success with the page; UnAuthorized; InternalServerError.
        /// </remarks>
        /// <param name="query">The paging, search and sort values.</param>
        /// <returns>ResultArgs containing the page.</returns>
        Task<ResultArgs> GetUserListAsync(UserQueryDTO query);

        /// <summary>
        /// Returns one staff user of the organisation.
        /// </summary>
        /// <remarks>
        /// Purpose: Fill the edit form.
        /// Request Flow: UserController.GetUserById() -> IUserService.GetUserByIdAsync() -> IUserRepository.GetUserByIdAsync().
        /// Validation Details: The request must carry a user; an id below 1 is a bad request.
        /// Business Logic: A user who is not staff of the organisation answers NotFound.
        /// Repository Interaction: Calls IUserRepository.GetUserByIdAsync().
        /// Response Details: Success with the user; BadRequest; UnAuthorized; NotFound; InternalServerError.
        /// </remarks>
        /// <param name="id">The user identifier.</param>
        /// <returns>ResultArgs containing the user.</returns>
        Task<ResultArgs> GetUserByIdAsync(int id);

        #endregion GET Methods

        #region POST Methods

        /// <summary>
        /// Adds a staff user.
        /// </summary>
        /// <remarks>
        /// Purpose: Save the add form.
        /// Request Flow: UserController.SaveUser() -> IUserService.AddUserAsync() -> IUserRepository.AddUserAsync().
        /// Validation Details: UserDTOValidator ran before the action; the request must carry a user.
        /// Business Logic: Created with the new id; Conflict for an e-mail that already has an account (never taken over) or a removed account; UnprocessableEntity for a value
        /// that cannot be stored.
        /// Repository Interaction: Calls IUserRepository.AddUserAsync().
        /// Response Details: Created; UnAuthorized; Conflict; UnprocessableEntity; InternalServerError.
        /// </remarks>
        /// <param name="input">The user.</param>
        /// <returns>ResultArgs with the outcome.</returns>
        Task<ResultArgs> AddUserAsync(UserDTO input);

        #endregion POST Methods

        #region PUT Methods

        /// <summary>
        /// Updates the name, the phone and the role of a staff user.
        /// </summary>
        /// <remarks>
        /// Purpose: Save the edit form.
        /// Request Flow: UserController.UpdateUser() -> IUserService.UpdateUserAsync() -> IUserRepository.UpdateUserAsync().
        /// Validation Details: UserBaseDTOValidator ran before the action; an id below 1 is a bad request.
        /// Business Logic: Success; NotFound for a user of another organisation; Forbidden for a member who belongs to another organisation.
        /// Repository Interaction: Calls IUserRepository.UpdateUserAsync().
        /// Response Details: Success; BadRequest; UnAuthorized; NotFound; Forbidden; UnprocessableEntity; InternalServerError.
        /// </remarks>
        /// <param name="id">The user identifier.</param>
        /// <param name="input">The name, the phone and the role.</param>
        /// <returns>ResultArgs with the outcome.</returns>
        Task<ResultArgs> UpdateUserAsync(int id, UserBaseDTO input);

        /// <summary>
        /// Sets the password of a staff user.
        /// </summary>
        /// <remarks>
        /// Purpose: The Set Password dialog.
        /// Request Flow: UserController.SetUserPassword() -> IUserService.SetUserPasswordAsync() -> IUserRepository.SetUserPasswordAsync().
        /// Validation Details: UserPasswordDTOValidator ran before the action; an id below 1 is a bad request.
        /// Business Logic: Success with "Password changed successfully."; NotFound for a user of another organisation; Forbidden for a member of another organisation.
        /// Repository Interaction: Calls IUserRepository.SetUserPasswordAsync().
        /// Response Details: Success; BadRequest; UnAuthorized; NotFound; Forbidden; UnprocessableEntity; InternalServerError.
        /// </remarks>
        /// <param name="id">The user identifier.</param>
        /// <param name="input">The new password.</param>
        /// <returns>ResultArgs with the outcome.</returns>
        Task<ResultArgs> SetUserPasswordAsync(int id, UserPasswordDTO input);

        #endregion PUT Methods

        #region DELETE Methods

        /// <summary>
        /// Deletes (soft) a staff user.
        /// </summary>
        /// <remarks>
        /// Purpose: The delete button of a user.
        /// Request Flow: UserController.DeleteUser() -> IUserService.DeleteUserAsync() -> IUserRepository.DeleteUserAsync().
        /// Validation Details: An id below 1 is a bad request.
        /// Business Logic: Success with "Deleted successfully."; NotFound; Forbidden for a member of another organisation; Conflict for the caller himself or the last Event Manager.
        /// Repository Interaction: Calls IUserRepository.DeleteUserAsync().
        /// Response Details: Success; BadRequest; UnAuthorized; NotFound; Forbidden; Conflict; InternalServerError.
        /// </remarks>
        /// <param name="id">The user identifier.</param>
        /// <returns>ResultArgs with the outcome.</returns>
        Task<ResultArgs> DeleteUserAsync(int id);

        #endregion DELETE Methods
    }
}
