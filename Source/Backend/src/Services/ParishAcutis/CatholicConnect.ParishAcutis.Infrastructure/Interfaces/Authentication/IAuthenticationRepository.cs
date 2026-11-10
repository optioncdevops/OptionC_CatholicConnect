namespace CatholicConnect.ParishAcutis.Infrastructure.Interfaces.Authentication
{
    /// <summary>
    /// Repository interface for sign-in, session, access and password data of the ParishAcutis microservice.
    /// Repository Responsibility:
    /// - Declares the stored procedure calls used by AuthenticationService (ParishAcutis.usp_Authentication_GetUser,
    ///   ParishAcutis.usp_ModuleRight_GetAccess, ParishAcutis.usp_Authentication_ChangePassword).
    /// </summary>
    public interface IAuthenticationRepository
    {
        #region GET Methods

        /// <summary>
        /// Reads an Acutis account by its e-mail address, with the menu of its role.
        /// </summary>
        /// <remarks>
        /// Purpose: Load what the sign-in check needs.
        /// Request Flow: IAuthenticationService.SignInAsync() -> IAuthenticationRepository.GetAccountByEmailAsync() -> SQL Server.
        /// Validation Details: Parameter mapping only.
        /// Business Logic: Finds an account that is not deleted and has the Acutis portal flag.
        /// Repository Interaction: Runs StoredProcedure.AuthenticationGetUser with @Email (two result sets in one round trip).
        /// Response Details: The account (null when not found) with its password hash and state, and the menu of its role.
        /// </remarks>
        /// <param name="email">The e-mail address typed on the sign-in form.</param>
        /// <returns>The account and menu.</returns>
        Task<AccountLookupResult> GetAccountByEmailAsync(string email);

        /// <summary>
        /// Reads the signed-in Acutis account by its identifier, with the menu of its role.
        /// </summary>
        /// <remarks>
        /// Purpose: Load the session of the signed-in user.
        /// Request Flow: IAuthenticationService -> IAuthenticationRepository.GetAccountByIdAsync() -> SQL Server.
        /// Validation Details: Parameter mapping only.
        /// Business Logic: The account is the one in the token (UserContextData.UserId).
        /// Repository Interaction: Runs StoredProcedure.AuthenticationGetUser with @UserId (two result sets in one round trip).
        /// Response Details: The account (null when not found) and the menu of its role.
        /// </remarks>
        /// <returns>The account and menu.</returns>
        Task<AccountLookupResult> GetAccountByIdAsync();

        /// <summary>
        /// Reads the access of the signed-in user to one feature.
        /// </summary>
        /// <remarks>
        /// Purpose: The server-side permission check run before every Acutis API action.
        /// Request Flow: IAuthenticationService.CheckFeatureAccessAsync() -> IAuthenticationRepository.GetAccessRightAsync() -> SQL Server.
        /// Validation Details: None.
        /// Business Logic: Passes the user and role of UserContextData; the procedure re-reads the account.
        /// Repository Interaction: Runs StoredProcedure.ModuleRightGetAccess through IDapperHandler.ExecuteScalarAsync.
        /// Response Details: 1 Read/Write, 2 Read Only, 0 Deny.
        /// </remarks>
        /// <param name="featureId">The feature (ParishAcutis.ModuleFeature.Id).</param>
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
        /// Business Logic: The account and the UpdatedBy stamp are the signed-in user (UserContextData.UserId).
        /// Repository Interaction: Runs StoredProcedure.AuthenticationChangePassword through IDapperHandler.ExecuteScalarAsync.
        /// Response Details: The number of rows changed.
        /// </remarks>
        /// <param name="passwordHash">The new hash (HashEncryption.HashPassword output).</param>
        /// <returns>The number of rows changed.</returns>
        Task<int> ChangePasswordAsync(string passwordHash);

        #endregion POST Methods
    }
}
