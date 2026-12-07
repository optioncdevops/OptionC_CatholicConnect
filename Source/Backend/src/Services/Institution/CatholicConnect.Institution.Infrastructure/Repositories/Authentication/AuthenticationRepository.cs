namespace CatholicConnect.Institution.Infrastructure.Repositories.Authentication
{
    /// <summary>
    /// Dapper (SQL Server) implementation of IAuthenticationRepository for the Institution microservice (Institutions phase IN2).
    /// Infrastructure Responsibility:
    /// - Calls Institution.usp_Authentication_Manage and Institution.usp_PasswordReset_Manage through IDapperHandler; the signed-in account comes from UserContextData; passwords
    ///   are only passed to SQL Server (encrypted and compared there); only Result DTOs leave this layer.
    /// </summary>
    public class AuthenticationRepository(IDapperHandler dapperHandler, UserContextData userContext): IAuthenticationRepository
    {
        #region GET Methods

        /// <summary>
        /// Reads an Institution portal account by its e-mail with the outcome of the password check made in SQL Server.
        /// </summary>
        /// <remarks>
        /// Purpose: The sign-in of the Institution portal.
        /// Request Flow: AuthenticationService.SignInAsync() -> AuthenticationRepository.GetAccountByEmailAsync() -> SQL Server.
        /// Validation Details: None; SignInDTOValidator ran before the action.
        /// Business Logic: The password is compared in SQL Server and never returned.
        /// Repository Interaction: Runs StoredProcedure.AuthenticationManage with ActionId DefaultNumber.One through IDapperHandler.QueryFirstOrDefaultAsync.
        /// Response Details: The account, or null.
        /// </remarks>
        /// <param name="email">The e-mail typed on the sign-in form.</param>
        /// <param name="password">The password typed on the sign-in form.</param>
        /// <returns>The account, or null when no Institution portal account has the e-mail.</returns>
        public async Task<AccountCredentialResult?> GetAccountByEmailAsync(string email, string password)
        {
            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.ActionId, (int)DefaultNumber.One, DbType.Int32);
            parameters.Add(Params.Common.Email, email, DbType.String, size: AuthenticationLimits.EmailMaxLength);
            parameters.Add(Params.Authentication.Password, password, DbType.String, size: AuthenticationLimits.PasswordMaxLength);
            return await dapperHandler.QueryFirstOrDefaultAsync<AccountCredentialResult>(StoredProcedure.AuthenticationManage, parameters, CommandType.StoredProcedure);
        }

        /// <summary>
        /// Reads an Institution portal account by its identifier (no password check).
        /// </summary>
        /// <remarks>
        /// Purpose: The start of a session after a proven sign-in (password, CFR launch, the token of SelectInstitution).
        /// Request Flow: AuthenticationService.StartSessionAsync() -> AuthenticationRepository.GetAccountByIdAsync() -> SQL Server.
        /// Validation Details: None.
        /// Business Logic: The account is read fresh, never trusted from the token.
        /// Repository Interaction: Runs StoredProcedure.AuthenticationManage with ActionId DefaultNumber.One through IDapperHandler.QueryFirstOrDefaultAsync.
        /// Response Details: The account, or null.
        /// </remarks>
        /// <param name="userId">The account identifier.</param>
        /// <returns>The account, or null.</returns>
        public async Task<AccountCredentialResult?> GetAccountByIdAsync(int userId)
        {
            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.ActionId, (int)DefaultNumber.One, DbType.Int32);
            parameters.Add(Params.Common.UserId, userId, DbType.Int32);
            return await dapperHandler.QueryFirstOrDefaultAsync<AccountCredentialResult>(StoredProcedure.AuthenticationManage, parameters, CommandType.StoredProcedure);
        }

        /// <summary>
        /// Reads the institutions an account may open (Choose Your Institution).
        /// </summary>
        /// <remarks>
        /// Purpose: The Choose Your Institution list (IN19) and the choice of a session.
        /// Request Flow: AuthenticationService.StartSessionAsync() / GetInstitutionsAsync() -> AuthenticationRepository.GetInstitutionsAsync() -> SQL Server.
        /// Validation Details: None.
        /// Business Logic: Only active rows of live, active, open institutions; a handful per person, not paged.
        /// Repository Interaction: Runs StoredProcedure.AuthenticationManage with ActionId DefaultNumber.Two through IDapperHandler.QueryAsync.
        /// Response Details: The institutions ordered by name.
        /// </remarks>
        /// <param name="userId">The account identifier.</param>
        /// <returns>The institutions, ordered by name.</returns>
        public async Task<List<InstitutionOptionResult>> GetInstitutionsAsync(int userId)
        {
            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.ActionId, (int)DefaultNumber.Two, DbType.Int32);
            parameters.Add(Params.Common.UserId, userId, DbType.Int32);
            return [.. await dapperHandler.QueryAsync<InstitutionOptionResult>(StoredProcedure.AuthenticationManage, parameters, CommandType.StoredProcedure)];
        }

        /// <summary>
        /// Reads an account in one institution: its role, row and the state of the account, the row and the institution.
        /// </summary>
        /// <remarks>
        /// Purpose: The session, the choice of an institution and the access check before every guarded action.
        /// Request Flow: AuthenticationService / MenuService -> AuthenticationRepository.GetAccountInInstitutionAsync() -> SQL Server.
        /// Validation Details: None; the institution is the token's or one the account was just shown.
        /// Business Logic: IsActive is false when the account, the row or the institution is inactive, or the institution is closed (IN21).
        /// Repository Interaction: Runs StoredProcedure.AuthenticationManage with ActionId DefaultNumber.Three through IDapperHandler.QueryFirstOrDefaultAsync.
        /// Response Details: The account in the institution, or null.
        /// </remarks>
        /// <param name="userId">The account identifier.</param>
        /// <param name="institutionId">The institution.</param>
        /// <returns>The account in the institution, or null when it has no row there.</returns>
        public async Task<AccountInstitutionResult?> GetAccountInInstitutionAsync(int userId, int institutionId)
        {
            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.ActionId, (int)DefaultNumber.Three, DbType.Int32);
            parameters.Add(Params.Common.UserId, userId, DbType.Int32);
            parameters.Add(Params.Common.InstitutionId, institutionId, DbType.Int32);
            return await dapperHandler.QueryFirstOrDefaultAsync<AccountInstitutionResult>(StoredProcedure.AuthenticationManage, parameters, CommandType.StoredProcedure);
        }

        /// <summary>
        /// Finds the one live Institution portal account with an e-mail (the CFR launch).
        /// </summary>
        /// <remarks>
        /// Purpose: The CFR launch sign-in (IN19, the e-mail-only rule of script 605).
        /// Request Flow: CfrLaunchService.AuthenticateLaunchAsync() -> AuthenticationRepository.FindLaunchUserIdAsync() -> SQL Server.
        /// Validation Details: None; the e-mail is the one CFR proved.
        /// Business Logic: A locked or inactive account is found (the service answers 403 afterwards).
        /// Repository Interaction: Runs StoredProcedure.AuthenticationManage with ActionId DefaultNumber.Six through IDapperHandler.ExecuteScalarAsync.
        /// Response Details: The account identifier, or 0.
        /// </remarks>
        /// <param name="email">The e-mail CFR proved.</param>
        /// <returns>The account identifier, or 0 when none.</returns>
        public async Task<int> FindLaunchUserIdAsync(string email)
        {
            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.ActionId, (int)DefaultNumber.Six, DbType.Int32);
            parameters.Add(Params.Common.Email, email, DbType.String, size: AuthenticationLimits.EmailMaxLength);
            return await dapperHandler.ExecuteScalarAsync<int?>(StoredProcedure.AuthenticationManage, parameters, CommandType.StoredProcedure) ?? (int)DefaultNumber.Zero;
        }

        #endregion GET Methods

        #region POST Methods

        /// <summary>
        /// Writes the time of a successful sign-in into an institution.
        /// </summary>
        /// <remarks>
        /// Purpose: The last sign-in of the account in the institution (the staff list of IN3).
        /// Request Flow: AuthenticationService.StartSessionAsync() -> AuthenticationRepository.RecordSignInAsync() -> SQL Server.
        /// Validation Details: None.
        /// Business Logic: Institution.InstitutionUser.LastSignInAt = now (UTC) on the active row.
        /// Repository Interaction: Runs StoredProcedure.AuthenticationManage with ActionId DefaultNumber.Four through IDapperHandler.ExecuteScalarAsync.
        /// Response Details: The number of rows changed.
        /// </remarks>
        /// <param name="userId">The account identifier.</param>
        /// <param name="institutionId">The institution.</param>
        /// <returns>The number of rows changed.</returns>
        public async Task<int> RecordSignInAsync(int userId, int institutionId)
        {
            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.ActionId, (int)DefaultNumber.Four, DbType.Int32);
            parameters.Add(Params.Common.UserId, userId, DbType.Int32);
            parameters.Add(Params.Common.InstitutionId, institutionId, DbType.Int32);
            return await dapperHandler.ExecuteScalarAsync<int>(StoredProcedure.AuthenticationManage, parameters, CommandType.StoredProcedure);
        }

        /// <summary>
        /// Replaces the signed-in account's password when the current one is right.
        /// </summary>
        /// <remarks>
        /// Purpose: The Change Password page (IN20).
        /// Request Flow: AuthenticationService.ChangePasswordAsync() -> AuthenticationRepository.ChangePasswordAsync() -> SQL Server.
        /// Validation Details: ChangePasswordDTOValidator ran before the action.
        /// Business Logic: The account is UserContextData.UserId; the current password is checked and the new one encrypted in SQL Server.
        /// Repository Interaction: Runs StoredProcedure.AuthenticationManage with ActionId DefaultNumber.Five through IDapperHandler.ExecuteScalarAsync.
        /// Response Details: 1 changed, 0 not changed.
        /// </remarks>
        /// <param name="input">The current and the new password.</param>
        /// <returns>1 changed, 0 the current password is wrong.</returns>
        public async Task<int> ChangePasswordAsync(ChangePasswordDTO input)
        {
            ArgumentNullException.ThrowIfNull(input);
            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.ActionId, (int)DefaultNumber.Five, DbType.Int32);
            parameters.Add(Params.Common.UserId, userContext.UserId, DbType.Int32);
            parameters.Add(Params.Authentication.CurrentPassword, input.CurrentPassword, DbType.String, size: AuthenticationLimits.PasswordMaxLength);
            parameters.Add(Params.Authentication.NewPassword, input.NewPassword, DbType.String, size: AuthenticationLimits.PasswordMaxLength);
            return await dapperHandler.ExecuteScalarAsync<int>(StoredProcedure.AuthenticationManage, parameters, CommandType.StoredProcedure);
        }

        /// <summary>
        /// Stores the hash of a new forgot-password token for the account of an e-mail when it may use the portal and is under its request limit.
        /// </summary>
        /// <remarks>
        /// Purpose: The Forgot Password page.
        /// Request Flow: AuthenticationService.ForgotPasswordAsync() -> AuthenticationRepository.CreateResetTokenAsync() -> SQL Server.
        /// Validation Details: ForgotPasswordDTOValidator ran before the action.
        /// Business Logic: The limits (expiry, requests per window) come from PasswordResetLimits; only the hash reaches the database.
        /// Repository Interaction: Runs StoredProcedure.PasswordResetManage with ActionId DefaultNumber.One through IDapperHandler.QueryFirstOrDefaultAsync.
        /// Response Details: The account to mail, or null.
        /// </remarks>
        /// <param name="email">The e-mail address.</param>
        /// <param name="tokenHash">The SHA-256 hash of the token.</param>
        /// <returns>The account to mail, or null.</returns>
        public async Task<ResetUserResult?> CreateResetTokenAsync(string email, string tokenHash)
        {
            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.ActionId, (int)DefaultNumber.One, DbType.Int32);
            parameters.Add(Params.Common.Email, email, DbType.String, size: AuthenticationLimits.EmailMaxLength);
            parameters.Add(Params.Authentication.TokenHash, tokenHash, DbType.AnsiStringFixedLength, size: PasswordResetLimits.TokenHashLength);
            parameters.Add(Params.Authentication.ExpiryMinutes, PasswordResetLimits.ExpiryMinutes, DbType.Int32);
            parameters.Add(Params.Authentication.MaxRequests, PasswordResetLimits.MaxRequests, DbType.Int32);
            parameters.Add(Params.Authentication.WindowMinutes, PasswordResetLimits.WindowMinutes, DbType.Int32);
            return await dapperHandler.QueryFirstOrDefaultAsync<ResetUserResult>(StoredProcedure.PasswordResetManage, parameters, CommandType.StoredProcedure);
        }

        /// <summary>
        /// Consumes an invitation or forgot-password token and sets the new password in one transaction.
        /// </summary>
        /// <remarks>
        /// Purpose: The Set Password page (the invitation of IN8 and the forgot-password link).
        /// Request Flow: AuthenticationService.SetPasswordAsync() -> AuthenticationRepository.SetPasswordAsync() -> SQL Server.
        /// Validation Details: SetPasswordDTOValidator ran before the action.
        /// Business Logic: The token works once, even under two concurrent calls; the password is encrypted in SQL Server.
        /// Repository Interaction: Runs StoredProcedure.PasswordResetManage with ActionId DefaultNumber.Two through IDapperHandler.ExecuteScalarAsync.
        /// Response Details: 1 set, 0 refused.
        /// </remarks>
        /// <param name="tokenHash">The SHA-256 hash of the token.</param>
        /// <param name="newPassword">The new password.</param>
        /// <returns>1 set, 0 the token is unknown, used or expired.</returns>
        public async Task<int> SetPasswordAsync(string tokenHash, string newPassword)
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
