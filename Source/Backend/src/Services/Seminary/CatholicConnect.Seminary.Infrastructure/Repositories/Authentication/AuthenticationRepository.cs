namespace CatholicConnect.Seminary.Infrastructure.Repositories.Authentication
{
    /// <summary>
    /// Dapper (SQL Server) implementation of IAuthenticationRepository for the Seminary microservice.
    /// Infrastructure Responsibility:
    /// - Calls Seminary.usp_Authentication_Manage through IDapperHandler; only Result DTOs leave this layer; the password goes to SQL Server and is never read back.
    /// </summary>
    public class AuthenticationRepository(IDapperHandler dapperHandler): IAuthenticationRepository
    {
        #region GET Methods

        /// <summary>
        /// Reads an account by its e-mail with the outcome of the password check made in SQL Server.
        /// </summary>
        /// <remarks>
        /// Purpose: The sign-in of the Seminary Portal.
        /// Request Flow: AuthenticationService.SignInAsync() -> AuthenticationRepository.GetAccountByEmailAsync() -> SQL Server.
        /// Validation Details: None; SignInDTOValidator ran before the action.
        /// Business Logic: The password is passed typed (nvarchar(40)) and compared in SQL Server by dbo.fn_PasswordMatches.
        /// Repository Interaction: Runs StoredProcedure.AuthenticationManage with ActionId DefaultNumber.One through IDapperHandler.QueryFirstOrDefaultAsync.
        /// Response Details: The account, or null.
        /// </remarks>
        /// <param name="email">The e-mail typed on the sign-in form.</param>
        /// <param name="password">The password typed on the sign-in form.</param>
        /// <returns>The account, or null when no account has the e-mail.</returns>
        public async Task<AccountCredentialResult?> GetAccountByEmailAsync(string email, string password)
        {
            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.ActionId, (int)DefaultNumber.One, DbType.Int32);
            parameters.Add(Params.Common.Email, email, DbType.String, size: AuthenticationLimits.EmailMaxLength);
            parameters.Add(Params.Common.Password, password, DbType.String, size: AuthenticationLimits.PasswordMaxLength);
            return await dapperHandler.QueryFirstOrDefaultAsync<AccountCredentialResult>(StoredProcedure.AuthenticationManage, parameters, CommandType.StoredProcedure);
        }

        /// <summary>
        /// Reads an account by its identifier, without a password check.
        /// </summary>
        /// <remarks>
        /// Purpose: The session refresh, the seminary choice and the access check before every guarded action.
        /// Request Flow: AuthenticationService -> AuthenticationRepository.GetAccountByIdAsync() -> SQL Server.
        /// Validation Details: None.
        /// Business Logic: The account is read fresh, never trusted from the token.
        /// Repository Interaction: Runs StoredProcedure.AuthenticationManage with ActionId DefaultNumber.One through IDapperHandler.QueryFirstOrDefaultAsync.
        /// Response Details: The account, or null.
        /// </remarks>
        /// <param name="userId">The account identifier.</param>
        /// <returns>The account, or null when it is unknown or deleted.</returns>
        public async Task<AccountCredentialResult?> GetAccountByIdAsync(int userId)
        {
            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.ActionId, (int)DefaultNumber.One, DbType.Int32);
            parameters.Add(Params.Common.UserId, userId, DbType.Int32);
            return await dapperHandler.QueryFirstOrDefaultAsync<AccountCredentialResult>(StoredProcedure.AuthenticationManage, parameters, CommandType.StoredProcedure);
        }

        /// <summary>
        /// Lists the seminaries an account may enter today.
        /// </summary>
        /// <remarks>
        /// Purpose: The Choose Seminary page and the seminary switcher.
        /// Request Flow: AuthenticationService -> AuthenticationRepository.GetMembershipsAsync() -> SQL Server.
        /// Validation Details: None.
        /// Business Logic: Resolved in SQL Server (script 623, action 2).
        /// Repository Interaction: Runs StoredProcedure.AuthenticationManage with ActionId DefaultNumber.Two through IDapperHandler.QueryAsync.
        /// Response Details: The seminaries, by name.
        /// </remarks>
        /// <param name="userId">The account identifier.</param>
        /// <returns>The seminaries the account may enter.</returns>
        public async Task<List<SeminaryChoiceResult>> GetMembershipsAsync(int userId)
        {
            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.ActionId, (int)DefaultNumber.Two, DbType.Int32);
            parameters.Add(Params.Common.UserId, userId, DbType.Int32);
            return [.. await dapperHandler.QueryAsync<SeminaryChoiceResult>(StoredProcedure.AuthenticationManage, parameters, CommandType.StoredProcedure)];
        }

        /// <summary>
        /// Reads the membership of an account in one seminary with its right on one feature.
        /// </summary>
        /// <remarks>
        /// Purpose: The server-side permission check before every guarded action, and the session of a seminary choice.
        /// Request Flow: AuthenticationService -> AuthenticationRepository.GetAccessAsync() -> SQL Server.
        /// Validation Details: None.
        /// Business Logic: Resolved in SQL Server (script 623, action 3); the feature's IsActive is not read, so an inactive menu entry still guards its actions.
        /// Repository Interaction: Runs StoredProcedure.AuthenticationManage with ActionId DefaultNumber.Three through IDapperHandler.QueryFirstOrDefaultAsync.
        /// Response Details: The membership with its right, or null.
        /// </remarks>
        /// <param name="userId">The account identifier.</param>
        /// <param name="seminaryId">The seminary.</param>
        /// <param name="featureId">The Seminary.ModuleFeature, or null when only the membership is asked for.</param>
        /// <returns>The membership, or null.</returns>
        public async Task<MembershipAccessResult?> GetAccessAsync(int userId, int seminaryId, int? featureId)
        {
            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.ActionId, (int)DefaultNumber.Three, DbType.Int32);
            parameters.Add(Params.Common.UserId, userId, DbType.Int32);
            parameters.Add(Params.Common.SeminaryId, seminaryId, DbType.Int32);
            parameters.Add(Params.Authentication.FeatureId, featureId, DbType.Int32);
            return await dapperHandler.QueryFirstOrDefaultAsync<MembershipAccessResult>(StoredProcedure.AuthenticationManage, parameters, CommandType.StoredProcedure);
        }

        /// <summary>
        /// Reads the menu of an account in one seminary.
        /// </summary>
        /// <remarks>
        /// Purpose: The menu of the session after the sign-in, a seminary choice or a reload.
        /// Request Flow: AuthenticationService -> AuthenticationRepository.GetMenuAsync() -> SQL Server.
        /// Validation Details: None.
        /// Business Logic: Resolved in SQL Server (script 623, action 4).
        /// Repository Interaction: Runs StoredProcedure.AuthenticationManage with ActionId DefaultNumber.Four through IDapperHandler.QueryAsync.
        /// Response Details: The menu entries in menu order.
        /// </remarks>
        /// <param name="userId">The account identifier.</param>
        /// <param name="seminaryId">The seminary.</param>
        /// <returns>The menu entries.</returns>
        public async Task<List<MenuEntryResult>> GetMenuAsync(int userId, int seminaryId)
        {
            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.ActionId, (int)DefaultNumber.Four, DbType.Int32);
            parameters.Add(Params.Common.UserId, userId, DbType.Int32);
            parameters.Add(Params.Common.SeminaryId, seminaryId, DbType.Int32);
            return [.. await dapperHandler.QueryAsync<MenuEntryResult>(StoredProcedure.AuthenticationManage, parameters, CommandType.StoredProcedure)];
        }

        #endregion GET Methods

        #region POST Methods

        /// <summary>
        /// Writes a Sign In row to the audit log of a seminary.
        /// </summary>
        /// <remarks>
        /// Purpose: URD 9.2, every sign-in into a seminary is in its audit log.
        /// Request Flow: AuthenticationService -> AuthenticationRepository.RecordSignInAsync() -> SQL Server.
        /// Validation Details: None.
        /// Business Logic: Seminary.AuditLog Action 7 Sign In.
        /// Repository Interaction: Runs StoredProcedure.AuthenticationManage with ActionId DefaultNumber.Five through IDapperHandler.ExecuteScalarAsync.
        /// Response Details: The rows written.
        /// </remarks>
        /// <param name="userId">The account that signed in.</param>
        /// <param name="seminaryId">The seminary entered.</param>
        /// <returns>The rows written.</returns>
        public async Task<int> RecordSignInAsync(int userId, int seminaryId)
        {
            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.ActionId, (int)DefaultNumber.Five, DbType.Int32);
            parameters.Add(Params.Common.UserId, userId, DbType.Int32);
            parameters.Add(Params.Common.SeminaryId, seminaryId, DbType.Int32);
            return await dapperHandler.ExecuteScalarAsync<int>(StoredProcedure.AuthenticationManage, parameters, CommandType.StoredProcedure);
        }

        #endregion POST Methods
    }
}
