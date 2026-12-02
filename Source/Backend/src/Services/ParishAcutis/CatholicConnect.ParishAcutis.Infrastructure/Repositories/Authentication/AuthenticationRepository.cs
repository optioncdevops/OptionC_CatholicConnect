namespace CatholicConnect.ParishAcutis.Infrastructure.Repositories.Authentication
{
    /// <summary>
    /// Dapper (SQL Server) implementation of IAuthenticationRepository for the ParishAcutis microservice.
    /// Infrastructure Responsibility:
    /// - Calls the sign-in, access and password procedures through IDapperHandler; the user and role of a check come from UserContextData.
    /// </summary>
    public class AuthenticationRepository(IDapperHandler dapperHandler, UserContextData userContext): IAuthenticationRepository
    {
        #region GET Methods

        /// <summary>
        /// Reads an Acutis account by its e-mail address, with the menu of its role, and checks the typed password in the database.
        /// </summary>
        /// <remarks>
        /// Purpose: Load what the sign-in check needs.
        /// Request Flow: IAuthenticationService.SignInAsync() -> IAuthenticationRepository.GetAccountByEmailAsync() -> SQL Server.
        /// Validation Details: Parameter mapping only.
        /// Business Logic: Reads the two result sets in one round trip; the procedure sets PasswordMatches from the encrypted password.
        /// Repository Interaction: Runs StoredProcedure.AuthenticationGetUser with @Email and @Password through IDapperHandler.QueryMultipleAsync.
        /// Response Details: The account (null when not found) and the menu of its role.
        /// </remarks>
        /// <param name="email">The e-mail address typed on the sign-in form.</param>
        /// <param name="password">The password typed on the sign-in form.</param>
        /// <returns>The account and menu.</returns>
        public async Task<AccountLookupResult> GetAccountByEmailAsync(string email, string password)
        {
            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.Email, email, DbType.String, size: AuthenticationLimits.EmailMaxLength);
            parameters.Add(Params.Common.Password, password, DbType.String, size: AuthenticationLimits.PasswordMaxLength);
            var account = await dapperHandler.QueryMultipleAsync(StoredProcedure.AuthenticationGetUser, parameters, async grid => new AccountLookupResult
            {
                Account = await grid.ReadFirstOrDefaultAsync<AccountCredentialResult>(),
                Menu = [.. await grid.ReadAsync<MenuFeatureResult>()]
            }, CommandType.StoredProcedure);
            return account;
        }

        /// <summary>
        /// Reads the signed-in Acutis account by its identifier, with the menu of its role.
        /// </summary>
        /// <remarks>
        /// Purpose: Load the session of the signed-in user.
        /// Request Flow: IAuthenticationService -> IAuthenticationRepository.GetAccountByIdAsync() -> SQL Server.
        /// Validation Details: Parameter mapping only.
        /// Business Logic: The account is the signed-in user (UserContextData.UserId); the two result sets are read in one round trip.
        /// Repository Interaction: Runs StoredProcedure.AuthenticationGetUser with @UserId through IDapperHandler.QueryMultipleAsync.
        /// Response Details: The account (null when not found) and the menu of its role.
        /// </remarks>
        /// <returns>The account and menu.</returns>
        public async Task<AccountLookupResult> GetAccountByIdAsync()
        {
            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.UserId, userContext.UserId, DbType.Int32);
            var account = await dapperHandler.QueryMultipleAsync(StoredProcedure.AuthenticationGetUser, parameters, async grid => new AccountLookupResult
            {
                Account = await grid.ReadFirstOrDefaultAsync<AccountCredentialResult>(),
                Menu = [.. await grid.ReadAsync<MenuFeatureResult>()]
            }, CommandType.StoredProcedure);
            return account;
        }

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
        public async Task<int> GetAccessRightAsync(int featureId)
        {
            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.UserId, userContext.UserId, DbType.Int32);
            parameters.Add(Params.Common.RoleId, userContext.RoleId, DbType.Int32);
            parameters.Add(Params.Authentication.FeatureId, featureId, DbType.Int32);
            int accessRight = await dapperHandler.ExecuteScalarAsync<int>(StoredProcedure.ModuleRightGetAccess, parameters, CommandType.StoredProcedure);
            return accessRight;
        }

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
        public async Task<UserProfileResult?> GetProfileAsync()
        {
            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.UserId, userContext.UserId, DbType.Int32);
            var profile = await dapperHandler.QueryFirstOrDefaultAsync<UserProfileResult>(StoredProcedure.AuthenticationGetProfile, parameters, CommandType.StoredProcedure);
            return profile;
        }

        #endregion GET Methods

        #region POST Methods

        /// <summary>
        /// Replaces the password of the signed-in user when the current password is right.
        /// </summary>
        /// <remarks>
        /// Purpose: Save a password change; the procedure checks the current password and encrypts the new one (dbo.usp_Password_Encrypt).
        /// Request Flow: IAuthenticationService.ChangePasswordAsync() -> IAuthenticationRepository.ChangePasswordAsync() -> SQL Server.
        /// Validation Details: Parameter mapping only.
        /// Business Logic: The account and the UpdatedBy stamp are the signed-in user (UserContextData.UserId).
        /// Repository Interaction: Runs StoredProcedure.AuthenticationChangePassword through IDapperHandler.ExecuteScalarAsync.
        /// Response Details: The number of rows changed (0 when the current password is wrong).
        /// </remarks>
        /// <param name="input">The current and the new password.</param>
        /// <returns>The number of rows changed.</returns>
        public async Task<int> ChangePasswordAsync(ChangePasswordDTO input)
        {
            ArgumentNullException.ThrowIfNull(input);
            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.UserId, userContext.UserId, DbType.Int32);
            parameters.Add(Params.Authentication.CurrentPassword, input.CurrentPassword, DbType.String, size: AuthenticationLimits.PasswordMaxLength);
            parameters.Add(Params.Common.NewPassword, input.NewPassword, DbType.String, size: AuthenticationLimits.PasswordMaxLength);
            parameters.Add(Params.Common.UpdatedBy, userContext.UserId, DbType.Int32);
            int rows = await dapperHandler.ExecuteScalarAsync<int>(StoredProcedure.AuthenticationChangePassword, parameters, CommandType.StoredProcedure);
            return rows;
        }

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
        public async Task<int> RecordLoginAsync(int userId, SignInClientDTO? client)
        {
            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.UserId, userId, DbType.Int32);
            parameters.Add(Params.Authentication.IpAddress, client?.IpAddress, DbType.String, size: AuthenticationLimits.IpAddressMaxLength);
            parameters.Add(Params.Authentication.Browser, client?.Browser, DbType.String, size: AuthenticationLimits.BrowserMaxLength);
            int result = await dapperHandler.ExecuteScalarAsync<int>(StoredProcedure.AuthenticationRecordLogin, parameters, CommandType.StoredProcedure);
            return result;
        }

        #endregion POST Methods
    }
}
