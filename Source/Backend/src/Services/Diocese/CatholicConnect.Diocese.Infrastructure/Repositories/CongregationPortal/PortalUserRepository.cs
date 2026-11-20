namespace CatholicConnect.Diocese.Infrastructure.Repositories.CongregationPortal
{
    /// <summary>
    /// Dapper (SQL Server) implementation of IPortalUserRepository for the Diocese microservice.
    /// Infrastructure Responsibility:
    /// - Calls dbo.usp_CongregationUser_Manage through IDapperHandler with the scope of the token (congregation, province), the managed role Local Superior and the signed-in
    ///   Provincial as the creator or updater (UserContextData); only Result DTOs leave this layer.
    /// </summary>
    public class PortalUserRepository(IDapperHandler dapperHandler, UserContextData userContext): IPortalUserRepository
    {
        #region GET Methods

        /// <summary>
        /// Reads one page of the accounts in the Provincial's scope.
        /// </summary>
        /// <remarks>
        /// Purpose: The Users page of the portal.
        /// Request Flow: PortalUserService.GetUserListAsync() -> PortalUserRepository.GetUserListAsync() -> SQL Server.
        /// Validation Details: None; PortalUserQueryDTOValidator ran before the action.
        /// Business Logic: Every account of the congregation within the token's province (the Provincials included, read only); page and total count in one round trip.
        /// Repository Interaction: Runs StoredProcedure.CongregationUserManage with ActionId DefaultNumber.Five through IDapperHandler.QueryMultipleAsync.
        /// Response Details: A PagedResult of PortalUserResult.
        /// </remarks>
        /// <param name="query">The paging, search, sort, role and status values.</param>
        /// <returns>The page and the total count.</returns>
        public async Task<PagedResult<PortalUserResult>> GetUserListAsync(PortalUserQueryDTO query)
        {
            ArgumentNullException.ThrowIfNull(query);
            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.ActionId, (int)DefaultNumber.Five, DbType.Int32);
            parameters.Add(Params.Common.CongregationId, userContext.CongregationId, DbType.Int32);
            parameters.Add(Params.PortalUser.ScopeProvinceId, userContext.ProvinceId > 0 ? userContext.ProvinceId : null, DbType.Int32);
            parameters.Add(Params.PortalUser.Role, query.Role, DbType.Byte);
            parameters.Add(Params.Common.IsActive, query.IsActive, DbType.Boolean);
            parameters.Add(Params.Common.PageNumber, query.PageNumber, DbType.Int32);
            parameters.Add(Params.Common.PageSize, query.PageSize, DbType.Int32);
            parameters.Add(Params.Common.Search, query.Search, DbType.String, size: Constant.Paging.MaxSearchLength);
            parameters.Add(Params.Common.SortBy, query.SortBy, DbType.String, size: Constant.Paging.MaxSortByLength);
            parameters.Add(Params.Common.SortDescending, query.SortDescending, DbType.Boolean);
            var page = await dapperHandler.QueryMultipleAsync(StoredProcedure.CongregationUserManage, parameters, async grid => new PagedResult<PortalUserResult>
            {
                Items = [.. await grid.ReadAsync<PortalUserResult>()],
                TotalCount = await grid.ReadSingleAsync<int>(),
                PageNumber = query.PageNumber,
                PageSize = query.PageSize
            }, CommandType.StoredProcedure);
            return page;
        }

        /// <summary>
        /// Reads one account in the Provincial's scope.
        /// </summary>
        /// <remarks>
        /// Purpose: Fill the edit dialog of the Users page.
        /// Request Flow: PortalUserService.GetUserByIdAsync() -> PortalUserRepository.GetUserByIdAsync() -> SQL Server.
        /// Validation Details: None.
        /// Business Logic: An account of another congregation or province is not found.
        /// Repository Interaction: Runs StoredProcedure.CongregationUserManage with ActionId DefaultNumber.Four through IDapperHandler.QueryFirstOrDefaultAsync.
        /// Response Details: The account, or null.
        /// </remarks>
        /// <param name="id">The account identifier.</param>
        /// <returns>The account, or null when it is not in scope.</returns>
        public async Task<PortalUserResult?> GetUserByIdAsync(int id)
        {
            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.ActionId, (int)DefaultNumber.Four, DbType.Int32);
            parameters.Add(Params.Common.CongregationId, userContext.CongregationId, DbType.Int32);
            parameters.Add(Params.PortalUser.ScopeProvinceId, userContext.ProvinceId > 0 ? userContext.ProvinceId : null, DbType.Int32);
            parameters.Add(Params.Common.Id, id, DbType.Int32);
            var user = await dapperHandler.QueryFirstOrDefaultAsync<PortalUserResult>(StoredProcedure.CongregationUserManage, parameters, CommandType.StoredProcedure);
            return user;
        }

        #endregion GET Methods

        #region POST Methods

        /// <summary>
        /// Creates a Local Superior account with a random password and stores the hash of its invite token.
        /// </summary>
        /// <remarks>
        /// Purpose: The invite of the Users page.
        /// Request Flow: PortalUserService.AddUserAsync() -> PortalUserRepository.AddUserAsync() -> SQL Server.
        /// Validation Details: Parameter mapping only; PortalUserBaseDTOValidator ran before the action.
        /// Business Logic: The role is always Local Superior and the creator is the signed-in Provincial; the house must be in the token's congregation and province. The invite token
        /// is valid CongregationPortalLimits.InviteExpiryMinutes.
        /// Repository Interaction: Runs StoredProcedure.CongregationUserManage with ActionId DefaultNumber.One through IDapperHandler.QuerySingleAsync.
        /// Response Details: The new account id, or a negative CongregationUserOutcome.
        /// </remarks>
        /// <param name="input">The names, e-mail and house.</param>
        /// <param name="password">The random starting password (nobody knows it).</param>
        /// <param name="tokenHash">The SHA-256 hash of the invite token.</param>
        /// <returns>The new account id, or a negative CongregationUserOutcome.</returns>
        public async Task<int> AddUserAsync(PortalUserBaseDTO input, string password, string tokenHash)
        {
            ArgumentNullException.ThrowIfNull(input);
            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.ActionId, (int)DefaultNumber.One, DbType.Int32);
            parameters.Add(Params.Common.CongregationId, userContext.CongregationId, DbType.Int32);
            parameters.Add(Params.PortalUser.ScopeProvinceId, userContext.ProvinceId > 0 ? userContext.ProvinceId : null, DbType.Int32);
            parameters.Add(Params.PortalUser.PortalRole, (byte)CongregationPortalRole.LocalSuperior, DbType.Byte);
            parameters.Add(Params.Common.HouseId, input.HouseId, DbType.Int32);
            parameters.Add(Params.Common.FirstName, input.FirstName, DbType.String, size: CongregationPortalLimits.NameMaxLength);
            parameters.Add(Params.Common.LastName, input.LastName, DbType.String, size: CongregationPortalLimits.NameMaxLength);
            parameters.Add(Params.Common.Email, input.Email, DbType.String, size: AuthenticationLimits.EmailMaxLength);
            parameters.Add(Params.Common.Password, password, DbType.String, size: AuthenticationLimits.PasswordMaxLength);
            parameters.Add(Params.Common.TokenHash, tokenHash, DbType.AnsiStringFixedLength, size: PasswordResetLimits.TokenHashLength);
            parameters.Add(Params.Common.ExpiryMinutes, CongregationPortalLimits.InviteExpiryMinutes, DbType.Int32);
            parameters.Add(Params.Common.CreatedBy, userContext.UserId, DbType.Int32);
            int outcome = await dapperHandler.QuerySingleAsync<int>(StoredProcedure.CongregationUserManage, parameters, CommandType.StoredProcedure);
            return outcome;
        }

        #endregion POST Methods

        #region PUT Methods

        /// <summary>
        /// Updates a Local Superior account in the Provincial's scope.
        /// </summary>
        /// <remarks>
        /// Purpose: The edit dialog of the Users page.
        /// Request Flow: PortalUserService.UpdateUserAsync() -> PortalUserRepository.UpdateUserAsync() -> SQL Server.
        /// Validation Details: Parameter mapping only; PortalUserDTOValidator ran before the action.
        /// Business Logic: Only a Local Superior of the token's congregation and province is changed (ManagedRole 2); the status is kept (Deactivate changes it).
        /// Repository Interaction: Runs StoredProcedure.CongregationUserManage with ActionId DefaultNumber.Two through IDapperHandler.QuerySingleAsync.
        /// Response Details: A CongregationUserOutcome.
        /// </remarks>
        /// <param name="input">The account and its new values.</param>
        /// <returns>A CongregationUserOutcome.</returns>
        public async Task<int> UpdateUserAsync(PortalUserDTO input)
        {
            ArgumentNullException.ThrowIfNull(input);
            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.ActionId, (int)DefaultNumber.Two, DbType.Int32);
            parameters.Add(Params.Common.CongregationId, userContext.CongregationId, DbType.Int32);
            parameters.Add(Params.PortalUser.ScopeProvinceId, userContext.ProvinceId > 0 ? userContext.ProvinceId : null, DbType.Int32);
            parameters.Add(Params.PortalUser.ManagedRole, (byte)CongregationPortalRole.LocalSuperior, DbType.Byte);
            parameters.Add(Params.Common.Id, input.Id, DbType.Int32);
            parameters.Add(Params.Common.HouseId, input.HouseId, DbType.Int32);
            parameters.Add(Params.Common.FirstName, input.FirstName, DbType.String, size: CongregationPortalLimits.NameMaxLength);
            parameters.Add(Params.Common.LastName, input.LastName, DbType.String, size: CongregationPortalLimits.NameMaxLength);
            parameters.Add(Params.Common.Email, input.Email, DbType.String, size: AuthenticationLimits.EmailMaxLength);
            parameters.Add(Params.Common.UpdatedBy, userContext.UserId, DbType.Int32);
            int outcome = await dapperHandler.QuerySingleAsync<int>(StoredProcedure.CongregationUserManage, parameters, CommandType.StoredProcedure);
            return outcome;
        }

        /// <summary>
        /// Deactivates a Local Superior account in the Provincial's scope.
        /// </summary>
        /// <remarks>
        /// Purpose: The Deactivate action of the Users page.
        /// Request Flow: PortalUserService.DeactivateUserAsync() -> PortalUserRepository.DeactivateUserAsync() -> SQL Server.
        /// Validation Details: Parameter mapping only.
        /// Business Logic: Only a Local Superior of the token's congregation and province; its unused tokens are spent.
        /// Repository Interaction: Runs StoredProcedure.CongregationUserManage with ActionId DefaultNumber.Three through IDapperHandler.QuerySingleAsync.
        /// Response Details: A CongregationUserOutcome.
        /// </remarks>
        /// <param name="id">The account identifier.</param>
        /// <returns>A CongregationUserOutcome.</returns>
        public async Task<int> DeactivateUserAsync(int id)
        {
            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.ActionId, (int)DefaultNumber.Three, DbType.Int32);
            parameters.Add(Params.Common.CongregationId, userContext.CongregationId, DbType.Int32);
            parameters.Add(Params.PortalUser.ScopeProvinceId, userContext.ProvinceId > 0 ? userContext.ProvinceId : null, DbType.Int32);
            parameters.Add(Params.PortalUser.ManagedRole, (byte)CongregationPortalRole.LocalSuperior, DbType.Byte);
            parameters.Add(Params.Common.Id, id, DbType.Int32);
            parameters.Add(Params.Common.UpdatedBy, userContext.UserId, DbType.Int32);
            int outcome = await dapperHandler.QuerySingleAsync<int>(StoredProcedure.CongregationUserManage, parameters, CommandType.StoredProcedure);
            return outcome;
        }

        /// <summary>
        /// Stores a new reset token for a Local Superior account in the Provincial's scope (the earlier unused tokens are spent).
        /// </summary>
        /// <remarks>
        /// Purpose: The Reset Password action of the Users page (a new link is mailed; the Provincial never sees or sets the password).
        /// Request Flow: PortalUserService.ResetUserPasswordAsync() -> PortalUserRepository.ResetUserPasswordAsync() -> SQL Server.
        /// Validation Details: Parameter mapping only.
        /// Business Logic: Only a Local Superior of the token's congregation and province; the link is valid CongregationPortalLimits.InviteExpiryMinutes.
        /// Repository Interaction: Runs StoredProcedure.CongregationUserManage with ActionId DefaultNumber.Six through IDapperHandler.QuerySingleAsync.
        /// Response Details: A CongregationUserOutcome.
        /// </remarks>
        /// <param name="id">The account identifier.</param>
        /// <param name="tokenHash">The SHA-256 hash of the token.</param>
        /// <returns>A CongregationUserOutcome.</returns>
        public async Task<int> ResetUserPasswordAsync(int id, string tokenHash)
        {
            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.ActionId, (int)DefaultNumber.Six, DbType.Int32);
            parameters.Add(Params.Common.CongregationId, userContext.CongregationId, DbType.Int32);
            parameters.Add(Params.PortalUser.ScopeProvinceId, userContext.ProvinceId > 0 ? userContext.ProvinceId : null, DbType.Int32);
            parameters.Add(Params.PortalUser.ManagedRole, (byte)CongregationPortalRole.LocalSuperior, DbType.Byte);
            parameters.Add(Params.Common.Id, id, DbType.Int32);
            parameters.Add(Params.Common.TokenHash, tokenHash, DbType.AnsiStringFixedLength, size: PasswordResetLimits.TokenHashLength);
            parameters.Add(Params.Common.ExpiryMinutes, CongregationPortalLimits.InviteExpiryMinutes, DbType.Int32);
            parameters.Add(Params.Common.UpdatedBy, userContext.UserId, DbType.Int32);
            int outcome = await dapperHandler.QuerySingleAsync<int>(StoredProcedure.CongregationUserManage, parameters, CommandType.StoredProcedure);
            return outcome;
        }

        #endregion PUT Methods
    }
}
