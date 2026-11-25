namespace CatholicConnect.Event.Infrastructure.Repositories.User
{
    /// <summary>
    /// Dapper (SQL Server) implementation of IUserRepository for the Event microservice.
    /// Infrastructure Responsibility:
    /// - Calls Event.usp_User_Manage through IDapperHandler; the organisation (the tenant slot ParishId) and the caller come from UserContextData, never from the request;
    ///   only Result DTOs leave this layer and no password is ever returned.
    /// </summary>
    public class UserRepository(IDapperHandler dapperHandler, UserContextData userContext): IUserRepository
    {
        #region GET Methods

        /// <summary>
        /// Reads one page of the staff users of the organisation.
        /// </summary>
        /// <remarks>
        /// Purpose: The Users list.
        /// Request Flow: IUserService.GetUserListAsync() -> UserRepository.GetUserListAsync() -> SQL Server.
        /// Validation Details: None; the query DTO was validated before the action ran.
        /// Business Logic: Passes the paging, search and sort as given; the page and the count are read in one round trip.
        /// Repository Interaction: Runs StoredProcedure.UserManage with ActionId DefaultNumber.Five through IDapperHandler.QueryMultipleAsync.
        /// Response Details: A PagedResult of UserResult.
        /// </remarks>
        /// <param name="query">The paging, search and sort values.</param>
        /// <returns>The page and the total count.</returns>
        public async Task<PagedResult<UserResult>> GetUserListAsync(UserQueryDTO query)
        {
            ArgumentNullException.ThrowIfNull(query);
            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.ActionId, (int)DefaultNumber.Five, DbType.Int32);
            parameters.Add(Params.Common.ParishId, userContext.ParishId, DbType.Int32);
            parameters.Add(Params.Common.UserId, userContext.UserId, DbType.Int32);
            parameters.Add(Params.Common.PageNumber, query.PageNumber, DbType.Int32);
            parameters.Add(Params.Common.PageSize, query.PageSize, DbType.Int32);
            parameters.Add(Params.Common.Search, query.Search, DbType.String, size: Constant.Paging.MaxSearchLength);
            parameters.Add(Params.Common.SortBy, query.SortBy, DbType.String, size: Constant.Paging.MaxSortByLength);
            parameters.Add(Params.Common.SortDescending, query.SortDescending, DbType.Boolean);
            var page = await dapperHandler.QueryMultipleAsync(StoredProcedure.UserManage, parameters, async grid => new PagedResult<UserResult>
            {
                Items = [.. await grid.ReadAsync<UserResult>()],
                TotalCount = await grid.ReadSingleAsync<int>(),
                PageNumber = query.PageNumber,
                PageSize = query.PageSize
            }, CommandType.StoredProcedure);
            return page;
        }

        /// <summary>
        /// Reads one staff user of the organisation.
        /// </summary>
        /// <remarks>
        /// Purpose: The edit form.
        /// Request Flow: IUserService.GetUserByIdAsync() -> UserRepository.GetUserByIdAsync() -> SQL Server.
        /// Validation Details: None.
        /// Business Logic: A user who is not staff of the organisation gives no row.
        /// Repository Interaction: Runs StoredProcedure.UserManage with ActionId DefaultNumber.Four through IDapperHandler.QueryFirstOrDefaultAsync.
        /// Response Details: The user, or null.
        /// </remarks>
        /// <param name="id">The user identifier.</param>
        /// <returns>The user, or null.</returns>
        public async Task<UserResult?> GetUserByIdAsync(int id)
        {
            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.ActionId, (int)DefaultNumber.Four, DbType.Int32);
            parameters.Add(Params.Common.ParishId, userContext.ParishId, DbType.Int32);
            parameters.Add(Params.Common.UserId, userContext.UserId, DbType.Int32);
            parameters.Add(Params.Common.Id, id, DbType.Int32);
            var row = await dapperHandler.QueryFirstOrDefaultAsync<UserResult>(StoredProcedure.UserManage, parameters, CommandType.StoredProcedure);
            return row;
        }

        #endregion GET Methods

        #region POST Methods

        /// <summary>
        /// Inserts an Event staff user.
        /// </summary>
        /// <remarks>
        /// Purpose: The add form.
        /// Request Flow: IUserService.AddUserAsync() -> UserRepository.AddUserAsync() -> SQL Server.
        /// Validation Details: Parameter mapping only.
        /// Business Logic: The procedure refuses an e-mail that already has an account and stores the password encrypted (the typed password is a bound parameter, never logged).
        /// Repository Interaction: Runs StoredProcedure.UserManage with ActionId DefaultNumber.One through IDapperHandler.QuerySingleAsync.
        /// Response Details: The outcome row: the new id, or a UserSaveStatus.
        /// </remarks>
        /// <param name="input">The user.</param>
        /// <returns>The outcome row.</returns>
        public async Task<ContentSaveResult> AddUserAsync(UserDTO input)
        {
            ArgumentNullException.ThrowIfNull(input);
            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.ActionId, (int)DefaultNumber.One, DbType.Int32);
            parameters.Add(Params.Common.ParishId, userContext.ParishId, DbType.Int32);
            parameters.Add(Params.Common.UserId, userContext.UserId, DbType.Int32);
            parameters.Add(Params.Common.FirstName, input.FirstName, DbType.String, size: UserLimits.NameMaxLength);
            parameters.Add(Params.Common.LastName, input.LastName, DbType.String, size: UserLimits.NameMaxLength);
            parameters.Add(Params.Common.Email, input.Email, DbType.String, size: UserLimits.EmailMaxLength);
            parameters.Add(Params.Common.Phone, input.Phone, DbType.String, size: UserLimits.PhoneMaxLength);
            parameters.Add(Params.Common.RoleId, input.RoleId, DbType.Int32);
            parameters.Add(Params.Common.Password, input.Password, DbType.String, size: UserLimits.PasswordMaxLength);
            var outcome = await dapperHandler.QuerySingleAsync<ContentSaveResult>(StoredProcedure.UserManage, parameters, CommandType.StoredProcedure);
            return outcome;
        }

        #endregion POST Methods

        #region PUT Methods

        /// <summary>
        /// Updates the name, the phone and the role of an Event staff user.
        /// </summary>
        /// <remarks>
        /// Purpose: The edit form.
        /// Request Flow: IUserService.UpdateUserAsync() -> UserRepository.UpdateUserAsync() -> SQL Server.
        /// Validation Details: Parameter mapping only.
        /// Business Logic: The procedure changes a user of the home organisation only; the e-mail never changes.
        /// Repository Interaction: Runs StoredProcedure.UserManage with ActionId DefaultNumber.Two through IDapperHandler.QuerySingleAsync.
        /// Response Details: The outcome row: 1, or a UserSaveStatus.
        /// </remarks>
        /// <param name="id">The user identifier.</param>
        /// <param name="input">The name, the phone and the role.</param>
        /// <returns>The outcome row.</returns>
        public async Task<ContentSaveResult> UpdateUserAsync(int id, UserBaseDTO input)
        {
            ArgumentNullException.ThrowIfNull(input);
            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.ActionId, (int)DefaultNumber.Two, DbType.Int32);
            parameters.Add(Params.Common.ParishId, userContext.ParishId, DbType.Int32);
            parameters.Add(Params.Common.UserId, userContext.UserId, DbType.Int32);
            parameters.Add(Params.Common.Id, id, DbType.Int32);
            parameters.Add(Params.Common.FirstName, input.FirstName, DbType.String, size: UserLimits.NameMaxLength);
            parameters.Add(Params.Common.LastName, input.LastName, DbType.String, size: UserLimits.NameMaxLength);
            parameters.Add(Params.Common.Phone, input.Phone, DbType.String, size: UserLimits.PhoneMaxLength);
            parameters.Add(Params.Common.RoleId, input.RoleId, DbType.Int32);
            var outcome = await dapperHandler.QuerySingleAsync<ContentSaveResult>(StoredProcedure.UserManage, parameters, CommandType.StoredProcedure);
            return outcome;
        }

        /// <summary>
        /// Sets the password of an Event staff user.
        /// </summary>
        /// <remarks>
        /// Purpose: The Set Password dialog.
        /// Request Flow: IUserService.SetUserPasswordAsync() -> UserRepository.SetUserPasswordAsync() -> SQL Server.
        /// Validation Details: Parameter mapping only.
        /// Business Logic: The procedure encrypts the password into PasswordEncrypted for a user of the home organisation only; nothing is returned but the outcome.
        /// Repository Interaction: Runs StoredProcedure.UserManage with ActionId DefaultNumber.Six through IDapperHandler.QuerySingleAsync.
        /// Response Details: The outcome row: 1, or a UserSaveStatus.
        /// </remarks>
        /// <param name="id">The user identifier.</param>
        /// <param name="input">The new password.</param>
        /// <returns>The outcome row.</returns>
        public async Task<ContentSaveResult> SetUserPasswordAsync(int id, UserPasswordDTO input)
        {
            ArgumentNullException.ThrowIfNull(input);
            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.ActionId, (int)DefaultNumber.Six, DbType.Int32);
            parameters.Add(Params.Common.ParishId, userContext.ParishId, DbType.Int32);
            parameters.Add(Params.Common.UserId, userContext.UserId, DbType.Int32);
            parameters.Add(Params.Common.Id, id, DbType.Int32);
            parameters.Add(Params.Common.Password, input.Password, DbType.String, size: UserLimits.PasswordMaxLength);
            var outcome = await dapperHandler.QuerySingleAsync<ContentSaveResult>(StoredProcedure.UserManage, parameters, CommandType.StoredProcedure);
            return outcome;
        }

        #endregion PUT Methods

        #region DELETE Methods

        /// <summary>
        /// Deletes (soft) an Event staff user.
        /// </summary>
        /// <remarks>
        /// Purpose: The delete button of a user.
        /// Request Flow: IUserService.DeleteUserAsync() -> UserRepository.DeleteUserAsync() -> SQL Server.
        /// Validation Details: None.
        /// Business Logic: The procedure sets IsDeleted; it refuses the caller himself and the last Event Manager of the organisation.
        /// Repository Interaction: Runs StoredProcedure.UserManage with ActionId DefaultNumber.Three through IDapperHandler.QuerySingleAsync.
        /// Response Details: The outcome row: 1, or a UserSaveStatus.
        /// </remarks>
        /// <param name="id">The user identifier.</param>
        /// <returns>The outcome row.</returns>
        public async Task<ContentSaveResult> DeleteUserAsync(int id)
        {
            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.ActionId, (int)DefaultNumber.Three, DbType.Int32);
            parameters.Add(Params.Common.ParishId, userContext.ParishId, DbType.Int32);
            parameters.Add(Params.Common.UserId, userContext.UserId, DbType.Int32);
            parameters.Add(Params.Common.Id, id, DbType.Int32);
            var outcome = await dapperHandler.QuerySingleAsync<ContentSaveResult>(StoredProcedure.UserManage, parameters, CommandType.StoredProcedure);
            return outcome;
        }

        #endregion DELETE Methods
    }
}
