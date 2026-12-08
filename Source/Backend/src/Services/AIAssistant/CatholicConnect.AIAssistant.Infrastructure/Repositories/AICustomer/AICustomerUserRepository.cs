namespace CatholicConnect.AIAssistant.Infrastructure.Repositories.AICustomer
{
    /// <summary>
    /// Dapper implementation of IAICustomerUserRepository: every call is AIAssistant.usp_TenantUser_Manage with an ActionId from DefaultNumber. The user who grants or
    /// revokes is the signed-in user (UserContextData), never a value of the request.
    /// </summary>
    public class AICustomerUserRepository(IDapperHandler dapperHandler, UserContextData userContext): IAICustomerUserRepository
    {
        #region GET Methods

        /// <summary>
        /// Returns one page of the candidate users and the total count by AIAssistant.usp_TenantUser_Manage ActionId 5 (page and count in one call).
        /// </summary>
        /// <param name="query">The account, paging, search, sort and filters.</param>
        /// <returns>The page with the total count.</returns>
        public async Task<PagedResult<AICustomerUserResult>> GetAICustomerUserListAsync(AICustomerUserQueryDTO query)
        {
            ArgumentNullException.ThrowIfNull(query);
            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.ActionId, (int)DefaultNumber.Five, DbType.Int32);
            parameters.Add(Params.AICustomerUser.AccountId, query.AccountId, DbType.Int32);
            parameters.Add(Params.Common.ParishId, query.ParishId, DbType.Int32);
            parameters.Add(Params.AICustomerUser.OnlyAllowed, query.OnlyAllowed, DbType.Boolean);
            parameters.Add(Params.Common.PageNumber, query.PageNumber, DbType.Int32);
            parameters.Add(Params.Common.PageSize, query.PageSize, DbType.Int32);
            parameters.Add(Params.Common.Search, query.Search, DbType.String, size: Constant.Paging.MaxSearchLength);
            parameters.Add(Params.Common.SortBy, query.SortBy, DbType.String, size: Constant.Paging.MaxSortByLength);
            parameters.Add(Params.Common.SortDescending, query.SortDescending, DbType.Boolean);
            var page = await dapperHandler.QueryMultipleAsync(StoredProcedure.TenantUserManage, parameters, async grid => new PagedResult<AICustomerUserResult>
            {
                Items = [.. await grid.ReadAsync<AICustomerUserResult>()],
                TotalCount = await grid.ReadSingleAsync<int>(),
                PageNumber = query.PageNumber,
                PageSize = query.PageSize
            }, CommandType.StoredProcedure);
            return page;
        }

        #endregion GET Methods

        #region POST Methods

        /// <summary>
        /// Replaces the allowed set by AIAssistant.usp_TenantUser_Manage ActionId 2 (GrantedBy and RevokedBy are the signed-in user; the ids travel as a comma separated list).
        /// </summary>
        /// <param name="input">The account and the users that are allowed afterwards.</param>
        /// <returns>The outcome: how many users were allowed or stopped.</returns>
        public async Task<AICustomerUpdateResult> SaveAICustomerUsersAsync(AICustomerUserSetDTO input)
        {
            ArgumentNullException.ThrowIfNull(input);
            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.ActionId, (int)DefaultNumber.Two, DbType.Int32);
            parameters.Add(Params.AICustomerUser.AccountId, input.AccountId, DbType.Int32);
            parameters.Add(Params.AICustomerUser.UserIds, string.Join(',', input.UserIds), DbType.String, size: -1);
            parameters.Add(Params.AICustomerUser.GrantedBy, userContext.UserId, DbType.Int32);
            parameters.Add(Params.AICustomerUser.RevokedBy, userContext.UserId, DbType.Int32);
            var saved = await dapperHandler.QuerySingleAsync<AICustomerUpdateResult>(StoredProcedure.TenantUserManage, parameters, CommandType.StoredProcedure);
            return saved;
        }

        #endregion POST Methods

        #region PUT Methods

        /// <summary>
        /// Allows or stops one user by AIAssistant.usp_TenantUser_Manage ActionId 1 (GrantedBy and RevokedBy are the signed-in user).
        /// </summary>
        /// <param name="input">The account, the user and whether the user is allowed.</param>
        /// <returns>The outcome: 1 row changed, or 0 when the account does not exist or the user is outside its scope.</returns>
        public async Task<AICustomerUpdateResult> UpdateAICustomerUserAsync(AICustomerUserDTO input)
        {
            ArgumentNullException.ThrowIfNull(input);
            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.ActionId, (int)DefaultNumber.One, DbType.Int32);
            parameters.Add(Params.AICustomerUser.AccountId, input.AccountId, DbType.Int32);
            parameters.Add(Params.Common.UserId, input.UserId, DbType.Int32);
            parameters.Add(Params.AICustomerUser.IsAllowed, input.IsAllowed, DbType.Boolean);
            parameters.Add(Params.AICustomerUser.Language, input.Language, DbType.String, size: AICustomerLimits.LanguageMaxLength);
            parameters.Add(Params.AICustomerUser.GrantedBy, userContext.UserId, DbType.Int32);
            parameters.Add(Params.AICustomerUser.RevokedBy, userContext.UserId, DbType.Int32);
            var updated = await dapperHandler.QuerySingleAsync<AICustomerUpdateResult>(StoredProcedure.TenantUserManage, parameters, CommandType.StoredProcedure);
            return updated;
        }

        #endregion PUT Methods
    }
}
