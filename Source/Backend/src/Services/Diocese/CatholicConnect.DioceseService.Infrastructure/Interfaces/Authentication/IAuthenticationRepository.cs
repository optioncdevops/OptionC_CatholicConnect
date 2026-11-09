namespace CatholicConnect.Diocese.Infrastructure.Interfaces.Authentication
{
    /// <summary>
    /// Repository interface for sign-in, session, access and password data of the Diocese microservice.
    /// Repository Responsibility:
    /// - Declares the stored procedure calls used by AuthenticationService (Diocese.usp_Authentication_GetUser,
    ///   Diocese.usp_ModuleRight_GetAccess, Diocese.usp_Authentication_ChangePassword).
    /// </summary>
    public interface IAuthenticationRepository
    {
        #region GET Methods

        /// <summary>
        /// Reads an account by its e-mail address, with its held roles and its menu.
        /// </summary>
        /// <remarks>
        /// Purpose: Load what the sign-in check needs.
        /// Request Flow: IAuthenticationService.SignInAsync() -> IAuthenticationRepository.GetAccountByEmailAsync() -> SQL Server.
        /// Validation Details: Parameter mapping only.
        /// Business Logic: Finds an account that is not deleted, in a diocese that is not deleted; the role is the primary role.
        /// Repository Interaction: Runs StoredProcedure.AuthenticationGetUser with @Email (three result sets in one round trip).
        /// Response Details: The account (null when not found) with its password hash and state, its roles and its menu.
        /// </remarks>
        /// <param name="email">The e-mail address typed on the sign-in form.</param>
        /// <returns>The account, roles and menu.</returns>
        Task<AccountLookupResult> GetAccountByEmailAsync(string email);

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
        /// Purpose: The server-side permission check run before every Diocese API action.
        /// Request Flow: FeatureAccessFilter -> IAuthenticationService.CheckFeatureAccessAsync() -> IAuthenticationRepository.GetAccessRightAsync() -> SQL Server.
        /// Validation Details: None.
        /// Business Logic: The diocese, user and role come from UserContextData (the token); the procedure re-reads the account, so a
        /// disabled, locked or moved account, or a role taken away, has no access even with a valid token.
        /// Repository Interaction: Runs StoredProcedure.ModuleRightGetAccess.
        /// Response Details: 1 Read/Write, 2 Read Only, 0 Deny.
        /// </remarks>
        /// <param name="featureId">The feature (Diocese.ModuleFeature.Id).</param>
        /// <returns>The access right value.</returns>
        Task<int> GetAccessRightAsync(int featureId);

        #endregion GET Methods

        #region POST Methods

        /// <summary>
        /// Stores a new password hash for the signed-in user.
        /// </summary>
        /// <remarks>
        /// Purpose: Save a password change after the service checked the current password.
        /// Request Flow: IAuthenticationService.ChangePasswordAsync() -> IAuthenticationRepository.ChangePasswordAsync() -> SQL Server.
        /// Validation Details: Parameter mapping only.
        /// Business Logic: The account is the signed-in user (UserContextData.UserId), who is also stamped as UpdatedBy.
        /// Repository Interaction: Runs StoredProcedure.AuthenticationChangePassword.
        /// Response Details: The number of rows changed (0 when the account no longer exists).
        /// </remarks>
        /// <param name="passwordHash">The new hash (HashEncryption.HashPassword output).</param>
        /// <returns>The number of rows changed.</returns>
        Task<int> ChangePasswordAsync(string passwordHash);

        #endregion POST Methods
    }
}
