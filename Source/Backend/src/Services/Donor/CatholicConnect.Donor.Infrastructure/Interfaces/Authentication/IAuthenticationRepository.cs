namespace CatholicConnect.Donor.Infrastructure.Interfaces.Authentication
{
    /// <summary>
    /// Repository interface of the sign-in, session, access check and password change of the Donor app.
    /// Repository Responsibility:
    /// - Calls Donor.usp_Authentication_GetUser, _GetAccess and _ChangePassword through IDapperHandler; the password is encrypted and
    ///   compared in SQL Server, so no password, encrypted or not, comes back.
    /// </summary>
    public interface IAuthenticationRepository
    {
        #region GET Methods

        /// <summary>
        /// Reads an account by its e-mail for the sign-in, with the outcome of the password check.
        /// </summary>
        /// <remarks>
        /// Purpose: The sign-in.
        /// Request Flow: AuthenticationService.SignInAsync() -> IAuthenticationRepository.GetAccountByEmailAsync() -> Donor.usp_Authentication_GetUser.
        /// Validation Details: None; SignInDTOValidator ran before.
        /// Business Logic: None; the procedure checks the password, works out the roles, the organisation and the menu, and on a successful
        /// sign-in writes LastLoginDate and the first JoinedDate.
        /// Repository Interaction: Donor.usp_Authentication_GetUser with @Email and @Password (four result sets).
        /// Response Details: The account (null when not found), its roles, the organisations to choose from and the menu.
        /// </remarks>
        /// <param name="email">The e-mail address.</param>
        /// <param name="password">The typed password.</param>
        /// <returns>The look-up.</returns>
        Task<AccountLookupResult> GetAccountByEmailAsync(string email, string password);

        /// <summary>
        /// Reads an account by its id for the session, the role switch and the organisation choice.
        /// </summary>
        /// <remarks>
        /// Purpose: Re-read the account, its roles and its menu fresh from the database.
        /// Request Flow: AuthenticationService -> IAuthenticationRepository.GetAccountByIdAsync() -> Donor.usp_Authentication_GetUser.
        /// Validation Details: None.
        /// Business Logic: None; the procedure uses the role and the organisation only when the user holds them.
        /// Repository Interaction: Donor.usp_Authentication_GetUser with @UserId, @OrgId and @RoleId (four result sets).
        /// Response Details: The account (null when not found or deleted), its roles, the organisations to choose from and the menu.
        /// </remarks>
        /// <param name="userId">The account.</param>
        /// <param name="organizationId">The organisation asked for, or 0.</param>
        /// <param name="roleId">The role asked for, or 0 for the global role.</param>
        /// <returns>The look-up.</returns>
        Task<AccountLookupResult> GetAccountByIdAsync(int userId, int organizationId, int roleId);

        /// <summary>
        /// Checks that the signed-in user still holds the role of the token in the organisation of the token.
        /// </summary>
        /// <remarks>
        /// Purpose: The server-side check of DonorRoleAccessFilter before every guarded action.
        /// Request Flow: AuthenticationService.CheckRoleAccessAsync() -> IAuthenticationRepository.HasAccessAsync() -> Donor.usp_Authentication_GetAccess.
        /// Validation Details: None.
        /// Business Logic: None; the user, the organisation and the role come from UserContextData (the validated token).
        /// Repository Interaction: Donor.usp_Authentication_GetAccess with @UserId, @OrgId and @RoleId.
        /// Response Details: True when the account is active, holds the role there and the licence is active.
        /// </remarks>
        /// <returns>True when access is allowed.</returns>
        Task<bool> HasAccessAsync();

        #endregion GET Methods

        #region POST Methods

        /// <summary>
        /// Changes the signed-in user's password when the current password matches.
        /// </summary>
        /// <remarks>
        /// Purpose: The change password form.
        /// Request Flow: AuthenticationService.ChangePasswordAsync() -> IAuthenticationRepository.ChangePasswordAsync() -> Donor.usp_Authentication_ChangePassword.
        /// Validation Details: None; ChangePasswordDTOValidator ran before.
        /// Business Logic: None; the procedure compares the current password and encrypts the new one.
        /// Repository Interaction: Donor.usp_Authentication_ChangePassword with @UserId (UserContextData), @CurrentPassword and @NewPassword.
        /// Response Details: 1 when changed, 0 when the current password is wrong.
        /// </remarks>
        /// <param name="input">The current and the new password.</param>
        /// <returns>The rows changed.</returns>
        Task<int> ChangePasswordAsync(ChangePasswordDTO input);

        #endregion POST Methods
    }
}
