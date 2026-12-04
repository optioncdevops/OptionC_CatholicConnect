namespace CatholicConnect.Event.Infrastructure.Interfaces.Authentication
{
    /// <summary>
    /// Repository interface for sign-in, session, access and password data of the Event microservice.
    /// Repository Responsibility:
    /// - Declares the stored procedure calls used by AuthenticationService (Event.usp_Authentication_GetUser,
    ///   Event.usp_ModuleRight_GetAccess, Event.usp_Authentication_ChangePassword).
    /// </summary>
    public interface IAuthenticationRepository
    {
        #region GET Methods

        /// <summary>
        /// Reads an account by its e-mail address, with its held roles and its menu, and checks the typed password in the database.
        /// </summary>
        /// <remarks>
        /// Purpose: Load what the sign-in check needs.
        /// Request Flow: IAuthenticationService.SignInAsync() -> IAuthenticationRepository.GetAccountByEmailAsync() -> SQL Server.
        /// Validation Details: Parameter mapping only.
        /// Business Logic: Finds an account that is not deleted, in a parish that is not deleted, that may use the Event portal (the portal flag or the
        /// administrator of the parish); the role is the primary role. The procedure compares the password with the encrypted one
        /// (dbo.fn_PasswordMatches) and returns only the outcome, never the password.
        /// Repository Interaction: Runs StoredProcedure.AuthenticationGetUser with @Email and @Password (three result sets in one round trip).
        /// Response Details: The account (null when not found) with PasswordMatches and its state, its roles and its menu.
        /// </remarks>
        /// <param name="email">The e-mail address typed on the sign-in form.</param>
        /// <param name="password">The password typed on the sign-in form.</param>
        /// <returns>The account, roles and menu.</returns>
        Task<AccountLookupResult> GetAccountByEmailAsync(string email, string password);

        /// <summary>
        /// Reads how long an e-mail address is still locked after too many wrong passwords.
        /// </summary>
        /// <remarks>
        /// Purpose: The check run before a password is compared, so a locked address is refused even with the right password.
        /// Request Flow: IAuthenticationService.SignInAsync() -> IAuthenticationRepository.GetSignInLockSecondsAsync() -> SQL Server.
        /// Validation Details: None.
        /// Business Logic: The procedure looks the typed e-mail address up in Event.SignInThrottle (also an unknown address, so nothing tells whether an account exists).
        /// Repository Interaction: Runs StoredProcedure.SignInThrottleManage with ActionId 1.
        /// Response Details: The seconds still locked, 0 when the address is not locked.
        /// </remarks>
        /// <param name="email">The e-mail address typed on the sign-in form.</param>
        /// <returns>The seconds still locked.</returns>
        Task<int> GetSignInLockSecondsAsync(string email);

        /// <summary>
        /// Counts one wrong password of an e-mail address and locks it when the limit is reached.
        /// </summary>
        /// <remarks>
        /// Purpose: The brute-force protection of the sign-in form.
        /// Request Flow: IAuthenticationService.SignInAsync() -> IAuthenticationRepository.RecordSignInFailureAsync() -> SQL Server.
        /// Validation Details: None.
        /// Business Logic: AuthenticationLimits.SignInMaxFailures wrong passwords within SignInWindowMinutes lock the address for SignInLockMinutes.
        /// Repository Interaction: Runs StoredProcedure.SignInThrottleManage with ActionId 2 and the three limits.
        /// Response Details: The seconds the address is now locked, 0 when it is not locked.
        /// </remarks>
        /// <param name="email">The e-mail address typed on the sign-in form.</param>
        /// <returns>The seconds the address is locked after this failure.</returns>
        Task<int> RecordSignInFailureAsync(string email);

        /// <summary>
        /// Forgets the wrong passwords of an e-mail address after a good sign-in.
        /// </summary>
        /// <remarks>
        /// Purpose: A user who signs in correctly starts again with an empty count.
        /// Request Flow: IAuthenticationService.SignInAsync() -> IAuthenticationRepository.ClearSignInFailuresAsync() -> SQL Server.
        /// Validation Details: None.
        /// Business Logic: Deletes the row of the address in Event.SignInThrottle.
        /// Repository Interaction: Runs StoredProcedure.SignInThrottleManage with ActionId 3.
        /// Response Details: None.
        /// </remarks>
        /// <param name="email">The e-mail address typed on the sign-in form.</param>
        /// <returns>A task that completes when the count is cleared.</returns>
        Task ClearSignInFailuresAsync(string email);

        /// <summary>
        /// Reads an account by its identifier, with its held roles and the menu of the given role.
        /// </summary>
        /// <remarks>
        /// Purpose: Load the session of the signed-in user (role switch, session refresh, password change).
        /// Request Flow: IAuthenticationService -> IAuthenticationRepository.GetAccountByIdAsync() -> SQL Server.
        /// Validation Details: Parameter mapping only.
        /// Business Logic: The role is used only when the account holds it; otherwise the procedure falls back to the primary role.
        /// Repository Interaction: Runs StoredProcedure.AuthenticationGetUser with @UserId and @RoleId.
        /// Response Details: The account (null when not found), its roles and the menu of the active role.
        /// </remarks>
        /// <param name="userId">The account identifier.</param>
        /// <param name="roleId">The role to load the menu for.</param>
        /// <returns>The account, roles and menu.</returns>
        Task<AccountLookupResult> GetAccountByIdAsync(int userId, int roleId);

        /// <summary>
        /// Reads the access of the signed-in user to one feature.
        /// </summary>
        /// <remarks>
        /// Purpose: The server-side permission check run before every Event API action.
        /// Request Flow: FeatureAccessFilter -> IAuthenticationService.CheckFeatureAccessAsync() -> IAuthenticationRepository.GetAccessRightAsync() -> SQL Server.
        /// Validation Details: None.
        /// Business Logic: The parish, user and role come from UserContextData (the token); the procedure re-reads the account, so a
        /// disabled, locked or moved account, or a role taken away, has no access even with a valid token.
        /// Repository Interaction: Runs StoredProcedure.ModuleRightGetAccess.
        /// Response Details: 1 Read/Write, 2 Read Only, 0 Deny.
        /// </remarks>
        /// <param name="featureId">The feature (Event.ModuleFeature.Id).</param>
        /// <returns>The access right value.</returns>
        Task<int> GetAccessRightAsync(int featureId);

        #endregion GET Methods

        #region POST Methods

        /// <summary>
        /// Replaces the password of the signed-in user when the current password is right.
        /// </summary>
        /// <remarks>
        /// Purpose: Save a password change; the database checks the current password and encrypts the new one.
        /// Request Flow: IAuthenticationService.ChangePasswordAsync() -> IAuthenticationRepository.ChangePasswordAsync() -> SQL Server.
        /// Validation Details: Parameter mapping only.
        /// Business Logic: The account is the signed-in user (UserContextData.UserId), who is also stamped as UpdatedBy.
        /// Repository Interaction: Runs StoredProcedure.AuthenticationChangePassword with @CurrentPassword and @NewPassword.
        /// Response Details: The number of rows changed (0 when the current password is wrong or the account no longer exists).
        /// </remarks>
        /// <param name="input">The current and the new password.</param>
        /// <returns>The number of rows changed.</returns>
        Task<int> ChangePasswordAsync(ChangePasswordDTO input);

        /// <summary>
        /// Ends every session of the signed-in user that was issued before the given time (QA D71).
        /// </summary>
        /// <remarks>
        /// Purpose: After a password change the other sessions of the user must stop working.
        /// Request Flow: IAuthenticationService.ChangePasswordAsync() -> IAuthenticationRepository.SetTokenCutoffAsync() -> SQL Server.
        /// Validation Details: Parameter mapping only.
        /// Business Logic: The user is the signed-in user (UserContextData.UserId); the cut-off only moves forward.
        /// Repository Interaction: Runs StoredProcedure.TokenCutoffManage with ActionId 1.
        /// Response Details: 1 when the cut-off is stored.
        /// </remarks>
        /// <param name="validFromUtc">Tokens issued before this time (UTC) are refused from now on.</param>
        /// <returns>The procedure's result.</returns>
        Task<int> SetTokenCutoffAsync(DateTime validFromUtc);

        #endregion POST Methods
    }
}
