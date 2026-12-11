namespace CatholicConnect.JobPortal.Infrastructure.Repositories.Authentication
{
    /// <summary>
    /// Dapper implementation of IAuthenticationRepository: JobPortal.usp_Account_Manage, usp_Authentication_SignIn and usp_PasswordReset_Manage on optionccom_parish (IDapperHandler) and one read-only query on the
    /// Donor and Event database optionccom_ed (IEdDapperHandler). Nothing is ever written to optionccom_ed.
    /// </summary>
    public class AuthenticationRepository(IDapperHandler dapperHandler, IEdDapperHandler edDapperHandler): IAuthenticationRepository
    {
        #region GET Methods

        /// <summary>
        /// Reads the organization users of an e-mail from the Donor and Event database (optionccom_ed), read only.
        /// </summary>
        /// <remarks>
        /// Repository Interaction: QueryText.OrganizationUsersByEmail through IEdDapperHandler; the e-mail is passed as varchar of 255 characters (the column is
        /// varchar(50): a longer parameter is never truncated into a false match).
        /// </remarks>
        /// <param name="email">The e-mail CFR proved.</param>
        /// <returns>The organization users of the e-mail; empty when there is none.</returns>
        public async Task<List<OrganizationUserResult>> GetOrganizationUsersAsync(string email)
        {
            var parameters = new DynamicParameters();
            parameters.Add(Params.Authentication.Email, email, DbType.AnsiString, size: AuthenticationLimits.EmailMaxLength);
            return [.. await edDapperHandler.QueryAsync<OrganizationUserResult>(QueryText.OrganizationUsersByEmail, parameters)];
        }

        /// <summary>
        /// Reads one active Job Portal account.
        /// </summary>
        /// <remarks>
        /// Repository Interaction: JobPortal.usp_Account_Manage with ActionId 2 (DefaultNumber.Two).
        /// </remarks>
        /// <param name="accountId">The Job Portal account id.</param>
        /// <returns>The account, or null when it does not exist or is inactive.</returns>
        public async Task<AccountResult?> GetAccountByIdAsync(int accountId)
        {
            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.ActionId, (int)DefaultNumber.Two, DbType.Int32);
            parameters.Add(Params.Common.Id, accountId, DbType.Int32);
            return await dapperHandler.QueryFirstOrDefaultAsync<AccountResult>(StoredProcedure.AccountManage, parameters, CommandType.StoredProcedure);
        }

        /// <summary>
        /// Reads the active accounts that share the e-mail of an active account.
        /// </summary>
        /// <remarks>
        /// Repository Interaction: JobPortal.usp_Account_Manage with ActionId 3 (DefaultNumber.Three).
        /// </remarks>
        /// <param name="accountId">The Job Portal account id whose e-mail is used.</param>
        /// <returns>The accounts of the e-mail, Poster roles first; empty when the account is inactive or unknown.</returns>
        public async Task<List<AccountResult>> GetAccountsSharingEmailAsync(int accountId)
        {
            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.ActionId, (int)DefaultNumber.Three, DbType.Int32);
            parameters.Add(Params.Common.Id, accountId, DbType.Int32);
            return [.. await dapperHandler.QueryAsync<AccountResult>(StoredProcedure.AccountManage, parameters, CommandType.StoredProcedure)];
        }

        #endregion GET Methods

        #region POST Methods

        /// <summary>
        /// Inserts or refreshes every account of an e-mail and returns the active ones.
        /// </summary>
        /// <remarks>
        /// Repository Interaction: JobPortal.usp_Account_Manage with ActionId 1 (DefaultNumber.One): parish database users and parishioners are found by the
        /// procedure itself; the organization users read from optionccom_ed are passed in as JSON. One transaction in the procedure.
        /// </remarks>
        /// <param name="email">The e-mail CFR proved.</param>
        /// <param name="organizationUsersJson">The organization users of the e-mail as a JSON array.</param>
        /// <returns>The active accounts of the e-mail, Poster roles first; empty when the e-mail has no account in our system.</returns>
        public async Task<List<AccountResult>> SyncAccountsAsync(string email, string organizationUsersJson)
        {
            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.ActionId, (int)DefaultNumber.One, DbType.Int32);
            parameters.Add(Params.Authentication.Email, email, DbType.String, size: AuthenticationLimits.EmailMaxLength);
            parameters.Add(Params.Authentication.OrganizationUsers, organizationUsersJson, DbType.String, size: JobLimits.SqlMaxSize);
            return [.. await dapperHandler.QueryAsync<AccountResult>(StoredProcedure.AccountManage, parameters, CommandType.StoredProcedure)];
        }

        /// <summary>
        /// Checks a password for an e-mail and counts a failure toward the lockout.
        /// </summary>
        /// <remarks>
        /// Purpose: The password sign-in (phase JP0b).
        /// Request Flow: IAuthenticationService.SignInAsync() -> AuthenticationRepository.CheckPasswordAsync() -> SQL Server.
        /// Validation Details: None; the body was validated before the action ran.
        /// Business Logic: The procedure answers a locked e-mail before any check, compares the password with dbo.fn_PasswordMatches (equal work for an unknown
        /// e-mail), and counts a failure under an update lock; the lockout limits are passed from SignInLimits. The password is passed as a typed parameter only.
        /// Repository Interaction: Runs StoredProcedure.AuthenticationSignIn (one purpose, no ActionId) through IDapperHandler.QueryFirstOrDefaultAsync.
        /// Response Details: The PasswordSignInOutcome value (1 matched, 0 refused, -1 locked) and, for 1 only, the dbo.UserDetails id (script 701); no row reads as
        /// refused.
        /// </remarks>
        /// <param name="input">The e-mail (trimmed by the service) and the password as typed.</param>
        /// <returns>The outcome of the check and the matched user id.</returns>
        public async Task<PasswordCheckResult> CheckPasswordAsync(PasswordSignInDTO input)
        {
            ArgumentNullException.ThrowIfNull(input);
            var parameters = new DynamicParameters();
            parameters.Add(Params.Authentication.Email, input.Email, DbType.String, size: AuthenticationLimits.EmailMaxLength);
            parameters.Add(Params.Authentication.Password, input.Password, DbType.String, size: AuthenticationLimits.PasswordMaxLength);
            parameters.Add(Params.Authentication.MaxFailures, SignInLimits.MaxFailures, DbType.Int32);
            parameters.Add(Params.Common.WindowMinutes, SignInLimits.WindowMinutes, DbType.Int32);
            parameters.Add(Params.Authentication.LockMinutes, SignInLimits.LockMinutes, DbType.Int32);
            return await dapperHandler.QueryFirstOrDefaultAsync<PasswordCheckResult>(StoredProcedure.AuthenticationSignIn, parameters, CommandType.StoredProcedure) ?? new PasswordCheckResult { Outcome = (int)PasswordSignInOutcome.Refused };
        }

        /// <summary>
        /// Inserts or refreshes the one account of a dbo.UserDetails user whose password matched.
        /// </summary>
        /// <remarks>
        /// Purpose: The password sign-in (phase JP0b, security review): a password proves only its own dbo.UserDetails user, so it never reaches the parishioner or
        /// organization accounts that share the e-mail.
        /// Request Flow: IAuthenticationService.SignInAsync() -> AuthenticationRepository.SyncPasswordAccountAsync() -> SQL Server.
        /// Business Logic: JobPortal.usp_Account_PasswordSignIn (script 702, one purpose, no ActionId) merges only the kind-1 account of the user, stamps
        /// LastSignInAt (the session start), switches nothing off and returns that account; a locked or deleted user returns no row.
        /// Repository Interaction: Runs StoredProcedure.AccountPasswordSignIn through IDapperHandler.QueryFirstOrDefaultAsync.
        /// </remarks>
        /// <param name="userId">The dbo.UserDetails id the password check answered.</param>
        /// <returns>The account, or null when the user may not sign in.</returns>
        public async Task<AccountResult?> SyncPasswordAccountAsync(int userId)
        {
            var parameters = new DynamicParameters();
            parameters.Add(Params.Authentication.UserId, userId, DbType.Int32);
            return await dapperHandler.QueryFirstOrDefaultAsync<AccountResult>(StoredProcedure.AccountPasswordSignIn, parameters, CommandType.StoredProcedure);
        }

        /// <summary>
        /// Creates a reset token for an e-mail.
        /// </summary>
        /// <remarks>
        /// Purpose: The forgot-password request (phase JP0b).
        /// Request Flow: IAuthenticationService.ForgotPasswordAsync() -> AuthenticationRepository.CreateResetTokenAsync() -> SQL Server.
        /// Validation Details: None; the e-mail was validated before the action ran.
        /// Business Logic: The procedure finds a live dbo.UserDetails user of the e-mail, applies the request limit, marks the user's earlier unused tokens as used
        /// and stores the new hash in one transaction; the limits are passed from PasswordResetLimits.
        /// Repository Interaction: Runs StoredProcedure.PasswordResetManage with ActionId DefaultNumber.One (create a token) through IDapperHandler.QueryFirstOrDefaultAsync.
        /// Response Details: The user the mail is for, or null when there is no live user or its request limit is reached.
        /// </remarks>
        /// <param name="email">The e-mail address, trimmed.</param>
        /// <param name="tokenHash">The SHA-256 hash of the new token as lower-case hexadecimal.</param>
        /// <returns>The user the mail is for, or null.</returns>
        public async Task<PasswordResetUserResult?> CreateResetTokenAsync(string email, string tokenHash)
        {
            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.ActionId, (int)DefaultNumber.One, DbType.Int32);
            parameters.Add(Params.Authentication.Email, email, DbType.String, size: AuthenticationLimits.EmailMaxLength);
            parameters.Add(Params.Authentication.TokenHash, tokenHash, DbType.AnsiStringFixedLength, size: PasswordResetLimits.TokenHashLength);
            parameters.Add(Params.Authentication.ExpiryMinutes, PasswordResetLimits.ExpiryMinutes, DbType.Int32);
            parameters.Add(Params.Authentication.MaxRequests, PasswordResetLimits.MaxRequests, DbType.Int32);
            parameters.Add(Params.Common.WindowMinutes, PasswordResetLimits.WindowMinutes, DbType.Int32);
            return await dapperHandler.QueryFirstOrDefaultAsync<PasswordResetUserResult>(StoredProcedure.PasswordResetManage, parameters, CommandType.StoredProcedure);
        }

        /// <summary>
        /// Replaces the password of the user of a reset token and consumes the token.
        /// </summary>
        /// <remarks>
        /// Purpose: The reset-password form (phase JP0b).
        /// Request Flow: IAuthenticationService.ResetPasswordAsync() -> AuthenticationRepository.ResetPasswordAsync() -> SQL Server.
        /// Validation Details: None; the body was validated before the action ran.
        /// Business Logic: One transaction; the token is consumed by one UPDATE, so it works once even under two concurrent calls; the procedure encrypts the
        /// password (dbo.usp_Password_Encrypt), marks the user's other tokens used and removes the lockout of the e-mail.
        /// Repository Interaction: Runs StoredProcedure.PasswordResetManage with ActionId DefaultNumber.Two (reset the password) through IDapperHandler.ExecuteScalarAsync.
        /// Response Details: 1 when the password was replaced, 0 when the token is unknown, used or expired, or its user may no longer sign in.
        /// </remarks>
        /// <param name="tokenHash">The SHA-256 hash of the token as lower-case hexadecimal.</param>
        /// <param name="newPassword">The new password; the procedure encrypts it.</param>
        /// <returns>The number of passwords replaced (1 or 0).</returns>
        public async Task<int> ResetPasswordAsync(string tokenHash, string newPassword)
        {
            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.ActionId, (int)DefaultNumber.Two, DbType.Int32);
            parameters.Add(Params.Authentication.TokenHash, tokenHash, DbType.AnsiStringFixedLength, size: PasswordResetLimits.TokenHashLength);
            parameters.Add(Params.Authentication.NewPassword, newPassword, DbType.String, size: AuthenticationLimits.PasswordMaxLength);
            return await dapperHandler.ExecuteScalarAsync<int>(StoredProcedure.PasswordResetManage, parameters, CommandType.StoredProcedure);
        }

        #endregion POST Methods
    }
}
