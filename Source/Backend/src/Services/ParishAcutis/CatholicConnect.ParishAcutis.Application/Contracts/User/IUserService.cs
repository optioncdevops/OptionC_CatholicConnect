namespace CatholicConnect.ParishAcutis.Application.Contracts.User
{
    /// <summary>
    /// Service contract for the Acutis user screens in the ParishAcutis microservice.
    /// Acts as the business-logic layer between UserController and IUserRepository.
    /// Responsibility:
    /// - Declares the methods that list, read, add, update and delete Acutis users and their photos and wraps every outcome in ResultArgs.
    /// </summary>
    public interface IUserService
    {
        #region GET Methods

        /// <summary>
        /// Returns one page of the Acutis users.
        /// </summary>
        /// <remarks>
        /// Purpose: The user list (server-side paging, search and sort).
        /// Request Flow: UserController.GetUsers() -> IUserService.GetUserListAsync() -> IUserRepository.GetUserListAsync().
        /// Validation Details: UserQueryDTOValidator ran before the action; the request must carry a user.
        /// Business Logic: Passes paging, search and sort on as given (the validator owns the limits); no password or hash is ever returned.
        /// Repository Interaction: Calls IUserRepository.GetUserListAsync().
        /// Response Details: Success with "Data Retrieved Successfully." and the page; UnAuthorized; InternalServerError (logged).
        /// </remarks>
        /// <param name="query">Paging, search and sort values.</param>
        /// <returns>ResultArgs containing the page.</returns>
        Task<ResultArgs> GetUserListAsync(UserQueryDTO query);

        /// <summary>
        /// Returns one Acutis user.
        /// </summary>
        /// <remarks>
        /// Purpose: Fill the user edit form.
        /// Request Flow: UserController.GetUser() -> IUserService.GetUserByIdAsync() -> IUserRepository.GetUserByIdAsync().
        /// Validation Details: The request must carry a user.
        /// Business Logic: A deleted user, or an account that is not an Acutis user, answers NotFound with "No Record Found.".
        /// Repository Interaction: Calls IUserRepository.GetUserByIdAsync().
        /// Response Details: Success with "Data Retrieved Successfully."; UnAuthorized; NotFound; InternalServerError (logged).
        /// </remarks>
        /// <param name="id">The user identifier.</param>
        /// <returns>ResultArgs containing the user.</returns>
        Task<ResultArgs> GetUserByIdAsync(int id);

        /// <summary>
        /// Returns the roles an Acutis user can have.
        /// </summary>
        /// <remarks>
        /// Purpose: Fill the role select of the user form.
        /// Request Flow: UserController.GetRoles() -> IUserService.GetRoleListAsync() -> IUserRepository.GetRoleListAsync().
        /// Validation Details: The request must carry a user.
        /// Business Logic: The roles of type 4 (Acutis), returned whole.
        /// Repository Interaction: Calls IUserRepository.GetRoleListAsync().
        /// Response Details: Success with "Data Retrieved Successfully." and the roles; UnAuthorized; InternalServerError (logged).
        /// </remarks>
        /// <returns>ResultArgs containing the roles.</returns>
        Task<ResultArgs> GetRoleListAsync();

        /// <summary>
        /// Returns the photo of an Acutis user.
        /// </summary>
        /// <remarks>
        /// Purpose: Show the photo on the user form and list.
        /// Request Flow: UserController.GetPhoto() -> IUserService.GetUserPhotoAsync() -> IUserRepository.GetPhotoFileNameAsync() and IFileHandlerService.GetFileAsync().
        /// Validation Details: The request must carry a user.
        /// Business Logic: Reads the file under the service file root only; a user without a photo, or a missing file, answers NotFound.
        /// Repository Interaction: Calls IUserRepository.GetPhotoFileNameAsync().
        /// Response Details: Success with a FileDownloadResult; UnAuthorized; NotFound; InternalServerError (logged).
        /// </remarks>
        /// <param name="id">The user identifier.</param>
        /// <returns>ResultArgs containing the file bytes and media type.</returns>
        Task<ResultArgs> GetUserPhotoAsync(int id);

        #endregion GET Methods

        #region POST Methods

        /// <summary>
        /// Adds an Acutis user.
        /// </summary>
        /// <remarks>
        /// Purpose: Save the add form.
        /// Request Flow: UserController.SaveUser() -> IUserService.AddUserAsync() -> IUserRepository.AddUserAsync().
        /// Validation Details: UserDTOValidator ran before the action; the request must carry a user.
        /// Business Logic: Hashes the password, stores the photo under a server-chosen name, and maps the procedure outcome: Created with the new
        /// id, Conflict for a used e-mail, UnprocessableEntity for a role, country or state that is not valid; a photo of a failed save is removed.
        /// Repository Interaction: Calls IUserRepository.AddUserAsync().
        /// Response Details: Created with the new id and "Saved Successfully."; UnAuthorized; Conflict; UnprocessableEntity; InternalServerError (logged).
        /// </remarks>
        /// <param name="input">The values of the new user.</param>
        /// <returns>ResultArgs with the outcome.</returns>
        Task<ResultArgs> AddUserAsync(UserDTO input);

        #endregion POST Methods

        #region PUT Methods

        /// <summary>
        /// Updates an Acutis user.
        /// </summary>
        /// <remarks>
        /// Purpose: Save the edit form.
        /// Request Flow: UserController.UpdateUser() -> IUserService.UpdateUserAsync() -> IUserRepository.UpdateUserAsync().
        /// Validation Details: UserUpdateDTOValidator ran before the action; the request must carry a user.
        /// Business Logic: Stores a new photo under a server-chosen name and removes the replaced or removed file after the update; maps the
        /// outcome: NotFound, Conflict for a used e-mail or for the last active administrator, UnprocessableEntity for an invalid role, country or state.
        /// Repository Interaction: Calls IUserRepository.UpdateUserAsync().
        /// Response Details: Success with "Updated Successfully."; UnAuthorized; NotFound; Conflict; UnprocessableEntity; InternalServerError (logged).
        /// </remarks>
        /// <param name="input">The identifier and the new values.</param>
        /// <returns>ResultArgs with the outcome.</returns>
        Task<ResultArgs> UpdateUserAsync(UserUpdateDTO input);

        /// <summary>
        /// Activates or deactivates an Acutis user.
        /// </summary>
        /// <remarks>
        /// Purpose: The Active / Deactivate action of the user grid.
        /// Request Flow: UserController.UpdateUserStatus() -> IUserService.UpdateUserStatusAsync() -> IUserRepository.UpdateUserStatusAsync().
        /// Validation Details: UserStatusDTOValidator ran before the action; the request must carry a user.
        /// Business Logic: Success with "Activated Successfully." or "Deactivated Successfully.", NotFound, Conflict for the own account or the last active Acutis Admin, Forbidden for an Acutis Admin account when the caller is not one.
        /// Repository Interaction: Calls IUserRepository.UpdateUserStatusAsync().
        /// Response Details: Success; UnAuthorized; Forbidden; NotFound; Conflict; InternalServerError (logged).
        /// </remarks>
        /// <param name="input">The identifier and the new state.</param>
        /// <returns>ResultArgs with the outcome.</returns>
        Task<ResultArgs> UpdateUserStatusAsync(UserStatusDTO input);

        /// <summary>
        /// Sets a new password of an Acutis user.
        /// </summary>
        /// <remarks>
        /// Purpose: The Change Password popup of the user grid.
        /// Request Flow: UserController.ResetUserPassword() -> IUserService.ResetUserPasswordAsync() -> IUserRepository.ResetUserPasswordAsync().
        /// Validation Details: UserPasswordDTOValidator ran before the action; the request must carry a user.
        /// Business Logic: Success with "Password Changed Successfully.", NotFound, Conflict for the own account (the profile page changes it), Forbidden for an Acutis Admin account when the caller is not one.
        /// Repository Interaction: Calls IUserRepository.ResetUserPasswordAsync().
        /// Response Details: Success; UnAuthorized; Forbidden; NotFound; Conflict; InternalServerError (logged).
        /// </remarks>
        /// <param name="input">The identifier and the new password.</param>
        /// <returns>ResultArgs with the outcome.</returns>
        Task<ResultArgs> ResetUserPasswordAsync(UserPasswordDTO input);

        #endregion PUT Methods

        #region DELETE Methods

        /// <summary>
        /// Deletes (soft delete) an Acutis user.
        /// </summary>
        /// <remarks>
        /// Purpose: The delete action of the list.
        /// Request Flow: UserController.DeleteUser() -> IUserService.DeleteUserAsync() -> IUserRepository.DeleteUserAsync().
        /// Validation Details: The request must carry a user.
        /// Business Logic: Answers the truth: Success when deleted, NotFound when there is no such user, Conflict when the user is the signed-in
        /// user or the last active Acutis Admin; the photo file of a deleted user is removed.
        /// Repository Interaction: Calls IUserRepository.DeleteUserAsync().
        /// Response Details: Success with "Deleted Successfully."; UnAuthorized; NotFound; Conflict; InternalServerError (logged).
        /// </remarks>
        /// <param name="id">The user identifier.</param>
        /// <returns>ResultArgs with the outcome.</returns>
        Task<ResultArgs> DeleteUserAsync(int id);

        #endregion DELETE Methods
    }
}
