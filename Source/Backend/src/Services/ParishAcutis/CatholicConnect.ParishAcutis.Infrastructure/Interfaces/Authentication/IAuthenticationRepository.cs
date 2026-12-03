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
        /// Reads an Acutis account by its e-mail address, with the menu of its role, and checks the typed password in the database.
        /// </summary>
        /// <remarks>
        /// Purpose: Load what the sign-in check needs.
        /// Request Flow: IAuthenticationService.SignInAsync() -> IAuthenticationRepository.GetAccountByEmailAsync() -> SQL Server.
        /// Validation Details: Parameter mapping only.
        /// Business Logic: Finds an account that is not deleted and has the Acutis portal flag. The procedure compares the password with the
        /// encrypted one (dbo.fn_PasswordMatches) and returns only the outcome, never the password.
        /// Repository Interaction: Runs StoredProcedure.AuthenticationGetUser with @Email and @Password (two result sets in one round trip).
        /// Response Details: The account (null when not found) with PasswordMatches and its state, and the menu of its role.
        /// </remarks>
        /// <param name="email">The e-mail address typed on the sign-in form.</param>
        /// <param name="password">The password typed on the sign-in form.</param>
        /// <returns>The account and menu.</returns>
        Task<AccountLookupResult> GetAccountByEmailAsync(string email, string password);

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

        /// <summary>
        /// Reads the profile of the signed-in Acutis user.
        /// </summary>
        /// <remarks>
        /// Purpose: Fill the profile page and find the photo of the signed-in user.
        /// Request Flow: IAuthenticationService.GetProfileAsync() or GetMyPhotoAsync() -> IAuthenticationRepository.GetProfileAsync() -> SQL Server.
        /// Validation Details: None; the user is the one in the token.
        /// Business Logic: Passes UserContextData.UserId, never an identifier of the request, so a user can only read his own profile.
        /// Repository Interaction: Runs StoredProcedure.AuthenticationGetProfile with @UserId through IDapperHandler.QueryFirstOrDefaultAsync.
        /// Response Details: The profile (null when the user does not exist or is deleted); the photo file name is read but never sent to the client.
        /// </remarks>
        /// <returns>The profile.</returns>
        Task<UserProfileResult?> GetProfileAsync();

        #endregion GET Methods

        #region POST Methods

        /// <summary>
        /// Replaces the password of the signed-in user when the current password is right.
        /// </summary>
        /// <remarks>
        /// Purpose: Save a password change; the database checks the current password and encrypts the new one.
        /// Request Flow: IAuthenticationService.ChangePasswordAsync() -> IAuthenticationRepository.ChangePasswordAsync() -> SQL Server.
        /// Validation Details: Parameter mapping only.
        /// Business Logic: The account and the UpdatedBy stamp are the signed-in user (UserContextData.UserId).
        /// Repository Interaction: Runs StoredProcedure.AuthenticationChangePassword with @CurrentPassword and @NewPassword.
        /// Response Details: The number of rows changed (0 when the current password is wrong or the account no longer exists).
        /// </remarks>
        /// <param name="input">The current and the new password.</param>
        /// <returns>The number of rows changed.</returns>
        Task<int> ChangePasswordAsync(ChangePasswordDTO input);

        /// <summary>
        /// Records a successful sign-in in the login history and sets the last sign-in of the user.
        /// </summary>
        /// <remarks>
        /// Purpose: Keep who signed in, when, from which address and browser, and show the latest sign-in in the user list.
        /// Request Flow: IAuthenticationService.SignInAsync() -> IAuthenticationRepository.RecordLoginAsync() -> SQL Server.
        /// Validation Details: Parameter mapping only; the values were trimmed and capped before they reach this method.
        /// Business Logic: The procedure inserts the history row and sets LastLoginOn in one transaction.
        /// Repository Interaction: Runs StoredProcedure.AuthenticationRecordLogin through IDapperHandler.ExecuteScalarAsync.
        /// Response Details: 1 when recorded, 0 when the user does not exist.
        /// </remarks>
        /// <param name="userId">The user who signed in.</param>
        /// <param name="client">The client address and browser, or null when unknown.</param>
        /// <returns>The procedure result.</returns>
        Task<int> RecordLoginAsync(int userId, SignInClientDTO? client);

        #endregion POST Methods
    }
}
