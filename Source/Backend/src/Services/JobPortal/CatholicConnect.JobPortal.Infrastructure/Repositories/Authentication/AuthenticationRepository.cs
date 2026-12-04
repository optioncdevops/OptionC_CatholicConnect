namespace CatholicConnect.JobPortal.Infrastructure.Repositories.Authentication
{
    /// <summary>
    /// Dapper implementation of IAuthenticationRepository: JobPortal.usp_Account_Manage on optionccom_parish (IDapperHandler) and one read-only query on the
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
            parameters.Add(Params.Authentication.Id, accountId, DbType.Int32);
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
            parameters.Add(Params.Authentication.Id, accountId, DbType.Int32);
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
            parameters.Add(Params.Authentication.OrganizationUsers, organizationUsersJson, DbType.String, size: (int)DefaultNumber.NegativeOne);
            return [.. await dapperHandler.QueryAsync<AccountResult>(StoredProcedure.AccountManage, parameters, CommandType.StoredProcedure)];
        }

        #endregion POST Methods
    }
}
