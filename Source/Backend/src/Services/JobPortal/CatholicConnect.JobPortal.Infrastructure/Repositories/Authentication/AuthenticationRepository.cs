namespace CatholicConnect.JobPortal.Infrastructure.Repositories.Authentication
{
    /// <summary>
    /// Dapper implementation of IAuthenticationRepository: JobPortal.usp_Account_Manage on CFRSaaSApps (IDapperHandler, ConnectionStrings:ConnString).
    /// </summary>
    public class AuthenticationRepository(IDapperHandler dapperHandler): IAuthenticationRepository
    {
        #region GET Methods

        /// <summary>
        /// Reads one active Job Portal account.
        /// </summary>
        /// <remarks>
        /// Repository Interaction: JobPortal.usp_Account_Manage with ActionId 2 (DefaultNumber.Two); the procedure re-checks the CFR place and role and drops
        /// a Poster to Job Seeker while the place holds no Job Portal licence.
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
        /// Reads the active accounts of the same CFR user as an active account.
        /// </summary>
        /// <remarks>
        /// Repository Interaction: JobPortal.usp_Account_Manage with ActionId 3 (DefaultNumber.Three).
        /// </remarks>
        /// <param name="accountId">The Job Portal account id whose CFR user is used.</param>
        /// <returns>The accounts of the person, Poster roles first; empty when the account is inactive or unknown.</returns>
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
        /// Inserts or refreshes every account of a CFR user and returns the active ones.
        /// </summary>
        /// <remarks>
        /// Repository Interaction: JobPortal.usp_Account_Manage with ActionId 1 (DefaultNumber.One): one account per live CFR place of the person
        /// (auth.UserProduct of a diocese, parish or school), merged in one transaction that also starts the session.
        /// </remarks>
        /// <param name="cfrUserId">The CFR user id the launch exchange proved.</param>
        /// <returns>The active accounts of the person, Poster roles first; empty when the person has no CFR place.</returns>
        public async Task<List<AccountResult>> SyncAccountsAsync(Guid cfrUserId)
        {
            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.ActionId, (int)DefaultNumber.One, DbType.Int32);
            parameters.Add(Params.Authentication.CfrUserId, cfrUserId, DbType.Guid);
            return [.. await dapperHandler.QueryAsync<AccountResult>(StoredProcedure.AccountManage, parameters, CommandType.StoredProcedure)];
        }

        #endregion POST Methods
    }
}
