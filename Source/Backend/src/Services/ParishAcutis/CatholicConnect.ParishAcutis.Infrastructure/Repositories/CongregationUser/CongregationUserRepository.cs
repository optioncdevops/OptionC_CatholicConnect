namespace CatholicConnect.ParishAcutis.Infrastructure.Repositories.CongregationUser
{
    /// <summary>
    /// Dapper (SQL Server) implementation of ICongregationUserRepository for the ParishAcutis microservice.
    /// Infrastructure Responsibility:
    /// - Calls dbo.usp_CongregationUser_Manage through IDapperHandler without a portal scope (Acutis manages every account of a congregation); the creator and updater are the
    ///   signed-in Acutis user (UserContextData); only Result DTOs leave this layer.
    /// </summary>
    public class CongregationUserRepository(IDapperHandler dapperHandler, UserContextData userContext): ICongregationUserRepository
    {
        #region GET Methods

        /// <summary>
        /// Reads one page of the portal accounts of a congregation.
        /// </summary>
        /// <remarks>
        /// Purpose: The Users tab of the Acutis congregation form.
        /// Request Flow: ICongregationUserService.GetUserListAsync() -> ICongregationUserRepository.GetUserListAsync() -> SQL Server.
        /// Validation Details: None; CongregationUserQueryDTOValidator ran before the action.
        /// Business Logic: Every account of the congregation (Provincials and Local Superiors); page and total count in one round trip.
        /// Repository Interaction: Runs StoredProcedure.CongregationUserManage with ActionId DefaultNumber.Five through IDapperHandler.QueryMultipleAsync.
        /// Response Details: A PagedResult of CongregationUserResult.
        /// </remarks>
        /// <param name="query">The congregation, paging, search, sort, role and status values.</param>
        /// <returns>The page and the total count.</returns>
        public async Task<PagedResult<CongregationUserResult>> GetUserListAsync(CongregationUserQueryDTO query)
        {
            ArgumentNullException.ThrowIfNull(query);
            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.ActionId, (int)DefaultNumber.Five, DbType.Int32);
            parameters.Add(Params.Common.CongregationId, query.CongregationId, DbType.Int32);
            parameters.Add(Params.CongregationUser.Role, query.Role, DbType.Byte);
            parameters.Add(Params.Common.IsActive, query.IsActive, DbType.Boolean);
            parameters.Add(Params.Common.PageNumber, query.PageNumber, DbType.Int32);
            parameters.Add(Params.Common.PageSize, query.PageSize, DbType.Int32);
            parameters.Add(Params.Common.Search, query.Search, DbType.String, size: Constant.Paging.MaxSearchLength);
            parameters.Add(Params.Common.SortBy, query.SortBy, DbType.String, size: Constant.Paging.MaxSortByLength);
            parameters.Add(Params.Common.SortDescending, query.SortDescending, DbType.Boolean);
            var page = await dapperHandler.QueryMultipleAsync(StoredProcedure.CongregationUserManage, parameters, async grid => new PagedResult<CongregationUserResult>
            {
                Items = [.. await grid.ReadAsync<CongregationUserResult>()],
                TotalCount = await grid.ReadSingleAsync<int>(),
                PageNumber = query.PageNumber,
                PageSize = query.PageSize
            }, CommandType.StoredProcedure);
            return page;
        }

        #endregion GET Methods

        #region POST Methods

        /// <summary>
        /// Creates a Provincial of a congregation (or of one of its provinces).
        /// </summary>
        /// <remarks>
        /// Purpose: The onboarding of a congregation or a province (Add User of the Users tab).
        /// Request Flow: ICongregationUserService.AddUserAsync() -> ICongregationUserRepository.AddUserAsync() -> SQL Server.
        /// Validation Details: Parameter mapping only; CongregationUserDTOValidator ran before the action.
        /// Business Logic: The role is always Provincial; the password is encrypted in SQL Server; the creator is UserContextData.UserId.
        /// Repository Interaction: Runs StoredProcedure.CongregationUserManage with ActionId DefaultNumber.One through IDapperHandler.QuerySingleAsync.
        /// Response Details: The new account id, or a negative CongregationUserOutcome.
        /// </remarks>
        /// <param name="input">The congregation, names, e-mail, province and password.</param>
        /// <returns>The new account id, or a negative CongregationUserOutcome.</returns>
        public async Task<int> AddUserAsync(CongregationUserDTO input)
        {
            ArgumentNullException.ThrowIfNull(input);
            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.ActionId, (int)DefaultNumber.One, DbType.Int32);
            parameters.Add(Params.Common.CongregationId, input.CongregationId, DbType.Int32);
            parameters.Add(Params.CongregationUser.PortalRole, (byte)CongregationPortalRole.Provincial, DbType.Byte);
            parameters.Add(Params.CongregationUser.ProvinceId, input.ProvinceId, DbType.Int32);
            parameters.Add(Params.Common.FirstName, input.FirstName, DbType.String, size: CongregationUserLimits.NameMaxLength);
            parameters.Add(Params.Common.LastName, input.LastName, DbType.String, size: CongregationUserLimits.NameMaxLength);
            parameters.Add(Params.Common.Email, input.Email, DbType.String, size: AuthenticationLimits.EmailMaxLength);
            parameters.Add(Params.Common.Password, input.Password, DbType.String, size: AuthenticationLimits.PasswordMaxLength);
            parameters.Add(Params.Common.CreatedBy, userContext.UserId, DbType.Int32);
            int outcome = await dapperHandler.QuerySingleAsync<int>(StoredProcedure.CongregationUserManage, parameters, CommandType.StoredProcedure);
            return outcome;
        }

        #endregion POST Methods

        #region PUT Methods

        /// <summary>
        /// Updates a portal account of a congregation.
        /// </summary>
        /// <remarks>
        /// Purpose: The edit dialog of the Users tab.
        /// Request Flow: ICongregationUserService.UpdateUserAsync() -> ICongregationUserRepository.UpdateUserAsync() -> SQL Server.
        /// Validation Details: Parameter mapping only; CongregationUserUpdateDTOValidator ran before the action.
        /// Business Logic: Names, e-mail, status; the province of a Provincial (a Local Superior keeps the province of the house); the updater is UserContextData.UserId.
        /// Repository Interaction: Runs StoredProcedure.CongregationUserManage with ActionId DefaultNumber.Two through IDapperHandler.QuerySingleAsync.
        /// Response Details: A CongregationUserOutcome.
        /// </remarks>
        /// <param name="input">The account and its new values.</param>
        /// <returns>A CongregationUserOutcome.</returns>
        public async Task<int> UpdateUserAsync(CongregationUserUpdateDTO input)
        {
            ArgumentNullException.ThrowIfNull(input);
            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.ActionId, (int)DefaultNumber.Two, DbType.Int32);
            parameters.Add(Params.Common.CongregationId, input.CongregationId, DbType.Int32);
            parameters.Add(Params.Common.Id, input.Id, DbType.Int32);
            parameters.Add(Params.CongregationUser.ProvinceId, input.ProvinceId, DbType.Int32);
            parameters.Add(Params.Common.FirstName, input.FirstName, DbType.String, size: CongregationUserLimits.NameMaxLength);
            parameters.Add(Params.Common.LastName, input.LastName, DbType.String, size: CongregationUserLimits.NameMaxLength);
            parameters.Add(Params.Common.Email, input.Email, DbType.String, size: AuthenticationLimits.EmailMaxLength);
            parameters.Add(Params.Common.IsActive, input.IsActive, DbType.Boolean);
            parameters.Add(Params.Common.UpdatedBy, userContext.UserId, DbType.Int32);
            int outcome = await dapperHandler.QuerySingleAsync<int>(StoredProcedure.CongregationUserManage, parameters, CommandType.StoredProcedure);
            return outcome;
        }

        /// <summary>
        /// Deactivates a portal account of a congregation.
        /// </summary>
        /// <remarks>
        /// Purpose: The Deactivate action of the Users tab.
        /// Request Flow: ICongregationUserService.DeactivateUserAsync() -> ICongregationUserRepository.DeactivateUserAsync() -> SQL Server.
        /// Validation Details: Parameter mapping only.
        /// Business Logic: The account can no longer sign in; its unused tokens are spent; the updater is UserContextData.UserId.
        /// Repository Interaction: Runs StoredProcedure.CongregationUserManage with ActionId DefaultNumber.Three through IDapperHandler.QuerySingleAsync.
        /// Response Details: A CongregationUserOutcome.
        /// </remarks>
        /// <param name="input">The account and its congregation.</param>
        /// <returns>A CongregationUserOutcome.</returns>
        public async Task<int> DeactivateUserAsync(CongregationUserKeyDTO input)
        {
            ArgumentNullException.ThrowIfNull(input);
            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.ActionId, (int)DefaultNumber.Three, DbType.Int32);
            parameters.Add(Params.Common.CongregationId, input.CongregationId, DbType.Int32);
            parameters.Add(Params.Common.Id, input.Id, DbType.Int32);
            parameters.Add(Params.Common.UpdatedBy, userContext.UserId, DbType.Int32);
            int outcome = await dapperHandler.QuerySingleAsync<int>(StoredProcedure.CongregationUserManage, parameters, CommandType.StoredProcedure);
            return outcome;
        }

        /// <summary>
        /// Sets a new password of a portal account of a congregation.
        /// </summary>
        /// <remarks>
        /// Purpose: The Reset Password action of the Users tab (mail is off; the administrator tells the user the new password).
        /// Request Flow: ICongregationUserService.ResetUserPasswordAsync() -> ICongregationUserRepository.ResetUserPasswordAsync() -> SQL Server.
        /// Validation Details: Parameter mapping only; CongregationUserPasswordDTOValidator ran before the action.
        /// Business Logic: The password is encrypted in SQL Server; earlier reset links are spent; the updater is UserContextData.UserId.
        /// Repository Interaction: Runs StoredProcedure.CongregationUserManage with ActionId DefaultNumber.Six through IDapperHandler.QuerySingleAsync.
        /// Response Details: A CongregationUserOutcome.
        /// </remarks>
        /// <param name="input">The account, its congregation and the new password.</param>
        /// <returns>A CongregationUserOutcome.</returns>
        public async Task<int> ResetUserPasswordAsync(CongregationUserPasswordDTO input)
        {
            ArgumentNullException.ThrowIfNull(input);
            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.ActionId, (int)DefaultNumber.Six, DbType.Int32);
            parameters.Add(Params.Common.CongregationId, input.CongregationId, DbType.Int32);
            parameters.Add(Params.Common.Id, input.Id, DbType.Int32);
            parameters.Add(Params.Common.Password, input.NewPassword, DbType.String, size: AuthenticationLimits.PasswordMaxLength);
            parameters.Add(Params.Common.UpdatedBy, userContext.UserId, DbType.Int32);
            int outcome = await dapperHandler.QuerySingleAsync<int>(StoredProcedure.CongregationUserManage, parameters, CommandType.StoredProcedure);
            return outcome;
        }

        #endregion PUT Methods
    }
}
