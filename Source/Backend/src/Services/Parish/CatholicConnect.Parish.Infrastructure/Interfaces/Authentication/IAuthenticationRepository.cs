namespace CatholicConnect.Parish.Infrastructure.Interfaces.Authentication
{
    /// <summary>
    /// Repository interface for sign-in, session, access and password data of the Parish microservice.
    /// Repository Responsibility:
    /// - Declares the stored procedure calls used by AuthenticationService (Parish.usp_Authentication_GetUser,
    ///   Parish.usp_ModuleRight_GetAccess, Parish.usp_Authentication_ChangePassword, Parish.usp_SignInThrottle_Manage).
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
        /// Business Logic: Finds an account that is not deleted, in a parish that is not deleted, that may use the Parish portal; the role is the primary role. The procedure
        /// compares the password with the encrypted one (dbo.fn_PasswordMatches) and returns only the outcome, never the password.
        /// Repository Interaction: Runs StoredProcedure.AuthenticationGetUser with @Email and @Password (three result sets in one round trip).
        /// Response Details: The account (null when not found) with PasswordMatches and its state, its roles and its menu.
        /// </remarks>
        /// <param name="email">The e-mail address typed on the sign-in form.</param>
        /// <param name="password">The password typed on the sign-in form.</param>
        /// <returns>The account, roles and menu.</returns>
        Task<AccountLookupResult> GetAccountByEmailAsync(string email, string password);

        /// <summary>
        /// Reads an account by its identifier, with its held roles and the menu of the given role.
        /// </summary>
        /// <remarks>
        /// Purpose: Load the session of the signed-in user (role switch, session refresh, password change).
        /// Request Flow: IAuthenticationService -> IAuthenticationRepository.GetAccountByIdAsync() -> SQL Server.
        /// Validation Details: Parameter mapping only.
        /// Business Logic: The role is used only when the account holds it; otherwise the procedure falls back to the primary role. The parish is used only when it is
        /// the account's own parish or a live parish of its live cluster and the role has Read/Write on the Cluster Dashboard (script 856); otherwise the own parish.
        /// Repository Interaction: Runs StoredProcedure.AuthenticationGetUser with @UserId, @RoleId and @ParishId.
        /// Response Details: The account in the parish it works in (null when not found), its roles and the menu of the active role.
        /// </remarks>
        /// <param name="userId">The account identifier.</param>
        /// <param name="roleId">The role to load the menu for.</param>
        /// <param name="parishId">The parish to work in, or 0 for the account's own parish.</param>
        /// <returns>The account, roles and menu.</returns>
        Task<AccountLookupResult> GetAccountByIdAsync(int userId, int roleId, int parishId);

        /// <summary>
        /// Finds the account a CFR launch signs in: the live account with the e-mail CFR proved, when it is the only one that may use the portal.
        /// </summary>
        /// <remarks>
        /// Purpose: Match a CFR person to a Parish portal account without a password.
        /// Request Flow: IAuthenticationService.AuthenticateLaunchAsync() -> IAuthenticationRepository.FindLaunchUserIdAsync() -> SQL Server.
        /// Validation Details: Parameter mapping only.
        /// Business Logic: The procedure matches the e-mail and the portal-access flag (a deleted account or its deleted parish is not found) and returns an account only when exactly one matches. The parish is the one of the account.
        /// Repository Interaction: Runs StoredProcedure.AuthenticationFindLaunchUser through IDapperHandler.ExecuteScalarAsync.
        /// Response Details: The account id, or 0 when none matches.
        /// </remarks>
        /// <param name="email">The e-mail address CFR proved.</param>
        /// <returns>The account id, or 0.</returns>
        Task<int> FindLaunchUserIdAsync(string email);

        /// <summary>
        /// Reads the access of the signed-in user to one feature.
        /// </summary>
        /// <remarks>
        /// Purpose: The server-side permission check run before every Parish API action.
        /// Request Flow: FeatureAccessFilter -> IAuthenticationService.CheckFeatureAccessAsync() -> IAuthenticationRepository.GetAccessRightAsync() -> SQL Server.
        /// Validation Details: None.
        /// Business Logic: The parish, user and role come from UserContextData (the token); the procedure re-reads the account, so a
        /// disabled, locked or moved account, or a role taken away, has no access even with a valid token.
        /// Repository Interaction: Runs StoredProcedure.ModuleRightGetAccess.
        /// Response Details: 1 Read/Write, 2 Read Only, 0 Deny.
        /// </remarks>
        /// <param name="featureId">The feature (Parish.ModuleFeature.Id).</param>
        /// <returns>The access right value.</returns>
        Task<int> GetAccessRightAsync(int featureId);

        /// <summary>
        /// Asks how long sign-in is locked for an e-mail address, without counting an attempt.
        /// </summary>
        /// <remarks>
        /// Purpose: After a wrong password: the attempt that reached the limit already answers the lock.
        /// Request Flow: IAuthenticationService.SignInAsync() -> IAuthenticationRepository.GetSignInLockSecondsAsync() -> SQL Server.
        /// Validation Details: Parameter mapping only.
        /// Business Logic: The address does not have to be an account, so the answer never says whether one exists.
        /// Repository Interaction: Runs StoredProcedure.SignInThrottleManage with ActionId Two.
        /// Response Details: The seconds the address stays locked, 0 when it is not locked.
        /// </remarks>
        /// <param name="email">The e-mail address typed on the sign-in form.</param>
        /// <returns>The seconds left, or 0.</returns>
        Task<int> GetSignInLockSecondsAsync(string email);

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
        /// Consumes a sign-in-as transfer: marks it used and returns the account it signs in.
        /// </summary>
        /// <remarks>
        /// Purpose: The auto-login page opened by an Acutis administrator.
        /// Request Flow: IAuthenticationService.ConsumeLoginTransferAsync() -> IAuthenticationRepository.ConsumeLoginTransferAsync() -> SQL Server.
        /// Validation Details: Parameter mapping only.
        /// Business Logic: The procedure consumes the transfer in one UPDATE, so it works once; a transfer made for another portal is not consumed.
        /// Repository Interaction: Runs StoredProcedure.LoginTransferManage (dbo.usp_LoginTransfer_Manage, ActionId Three) with @TransferId and the portal of this API.
        /// Response Details: The id of the account to sign in, or 0 when the transfer is unknown, used, expired or for another portal.
        /// </remarks>
        /// <param name="transferId">The id of the transfer.</param>
        /// <returns>The id of the account, or 0.</returns>
        Task<int> ConsumeLoginTransferAsync(Guid transferId);

        /// <summary>
        /// Counts one sign-in attempt of an e-mail address before its password is checked, and refuses it while the address is locked.
        /// </summary>
        /// <remarks>
        /// Purpose: Slow down password guessing. The count comes first, so sign-ins sent at the same moment cannot have more passwords checked than the limit allows.
        /// Request Flow: IAuthenticationService.SignInAsync() -> IAuthenticationRepository.BeginSignInAttemptAsync() -> SQL Server.
        /// Validation Details: Parameter mapping only.
        /// Business Logic: The attempt that reaches AuthenticationLimits.SignInMaxFailures inside SignInWindowMinutes may go on and locks the address for SignInLockMinutes; an attempt during a lock does not extend it. A right password clears the count.
        /// Repository Interaction: Runs StoredProcedure.SignInThrottleManage with ActionId One.
        /// Response Details: 0 when the attempt may go on, otherwise the seconds the address stays locked.
        /// </remarks>
        /// <param name="email">The e-mail address typed on the sign-in form.</param>
        /// <returns>0 when the attempt may go on, otherwise the seconds left.</returns>
        Task<int> BeginSignInAttemptAsync(string email);

        /// <summary>
        /// Forgets the failed sign-ins of an e-mail address.
        /// </summary>
        /// <remarks>
        /// Purpose: A right password starts the count again.
        /// Request Flow: IAuthenticationService.SignInAsync() -> IAuthenticationRepository.ClearSignInFailuresAsync() -> SQL Server.
        /// Validation Details: Parameter mapping only.
        /// Business Logic: Removes the counter of the address.
        /// Repository Interaction: Runs StoredProcedure.SignInThrottleManage with ActionId Three.
        /// Response Details: None.
        /// </remarks>
        /// <param name="email">The e-mail address typed on the sign-in form.</param>
        /// <returns>A task that completes when the counter is removed.</returns>
        Task ClearSignInFailuresAsync(string email);

        #endregion POST Methods
    }
}
