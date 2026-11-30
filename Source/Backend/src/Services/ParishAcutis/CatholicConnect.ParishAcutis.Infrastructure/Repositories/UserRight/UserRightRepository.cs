namespace CatholicConnect.ParishAcutis.Infrastructure.Repositories.UserRight
{
    /// <summary>
    /// Dapper (SQL Server) implementation of IUserRightRepository for the ParishAcutis microservice.
    /// Infrastructure Responsibility:
    /// - Calls ParishAcutis.usp_UserRight_Manage through IDapperHandler; the creator and updater columns come from UserContextData; only Result DTOs
    ///   leave this layer.
    /// </summary>
    public class UserRightRepository(IDapperHandler dapperHandler, UserContextData userContext): IUserRightRepository
    {
        #region GET Methods

        /// <summary>
        /// Reads the roles of a portal that the User Rights screen can edit.
        /// </summary>
        /// <remarks>
        /// Purpose: Fill the Role select of the screen.
        /// Request Flow: IUserRightService.GetRightRoleListAsync() -> IUserRightRepository.GetRightRoleListAsync() -> SQL Server.
        /// Validation Details: None; the query DTO was validated before the action ran.
        /// Business Logic: The Acutis portal lists the Acutis roles; the Diocese portal lists the global roles of the diocese role types plus those the diocese added; the Parish portal lists the global roles plus those the parish added; for all dioceses or all parishes (ApplyToAll) only the global roles.
        /// Repository Interaction: Runs StoredProcedure.UserRightManage with ActionId DefaultNumber.One (roles of a portal) through IDapperHandler.QueryAsync.
        /// Response Details: The roles by name.
        /// </remarks>
        /// <param name="query">The portal and, for the Diocese and Parish portals, the diocese or the parish.</param>
        /// <returns>The roles.</returns>
        public async Task<List<UserRightOptionResult>> GetRightRoleListAsync(UserRightPortalDTO query)
        {
            ArgumentNullException.ThrowIfNull(query);
            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.ActionId, (int)DefaultNumber.One, DbType.Int32);
            parameters.Add(Params.UserRight.PortalId, query.PortalId, DbType.Int32);
            parameters.Add(Params.Common.DioceseId, query.DioceseId, DbType.Int32);
            parameters.Add(Params.UserRight.ParishId, query.ParishId, DbType.Int32);
            parameters.Add(Params.UserRight.ApplyToAll, query.ApplyToAll, DbType.Boolean);
            var roles = await dapperHandler.QueryAsync<UserRightOptionResult>(StoredProcedure.UserRightManage, parameters, CommandType.StoredProcedure);
            return [.. roles];
        }

        /// <summary>
        /// Reads one page of the dioceses for the diocese selector.
        /// </summary>
        /// <remarks>
        /// Purpose: Fill the searchable Diocese select of the Diocese portal.
        /// Request Flow: IUserRightService.GetRightDioceseListAsync() -> IUserRightRepository.GetRightDioceseListAsync() -> SQL Server.
        /// Validation Details: None; the query DTO was validated before the action ran.
        /// Business Logic: Passes the paging and the search as given; the page and the total count are read in one round trip.
        /// Repository Interaction: Runs StoredProcedure.UserRightManage with ActionId DefaultNumber.Four (dioceses) through IDapperHandler.QueryMultipleAsync.
        /// Response Details: A PagedResult of UserRightDioceseResult.
        /// </remarks>
        /// <param name="query">The paging and search values.</param>
        /// <returns>The page and the total count.</returns>
        public async Task<PagedResult<UserRightDioceseResult>> GetRightDioceseListAsync(UserRightDioceseQueryDTO query)
        {
            ArgumentNullException.ThrowIfNull(query);
            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.ActionId, (int)DefaultNumber.Four, DbType.Int32);
            parameters.Add(Params.Common.PageNumber, query.PageNumber, DbType.Int32);
            parameters.Add(Params.Common.PageSize, query.PageSize, DbType.Int32);
            parameters.Add(Params.Common.Search, query.Search, DbType.String, size: Constant.Paging.MaxSearchLength);
            var page = await dapperHandler.QueryMultipleAsync(StoredProcedure.UserRightManage, parameters, async grid => new PagedResult<UserRightDioceseResult>
            {
                Items = [.. await grid.ReadAsync<UserRightDioceseResult>()],
                TotalCount = await grid.ReadSingleAsync<int>(),
                PageNumber = query.PageNumber,
                PageSize = query.PageSize
            }, CommandType.StoredProcedure);
            return page;
        }

        /// <summary>
        /// Reads the feature tree of a portal with the effective access of one role.
        /// </summary>
        /// <remarks>
        /// Purpose: Fill the feature tree of the screen.
        /// Request Flow: IUserRightService.GetRightsAsync() -> IUserRightRepository.GetRightsAsync() -> SQL Server.
        /// Validation Details: None; the scope DTO was validated before the action ran.
        /// Business Logic: A feature with no stored right has the access 0 (Deny); for all dioceses or all parishes (ApplyToAll) the access they share, or null when they differ; the outcome says whether the role, the diocese and the parish are valid for the portal.
        /// Repository Interaction: Runs StoredProcedure.UserRightManage with ActionId DefaultNumber.Two (get the rights) through IDapperHandler.QueryMultipleAsync.
        /// Response Details: The outcome, the names and the features.
        /// </remarks>
        /// <param name="query">The portal, the diocese or parish and the role.</param>
        /// <returns>The header and the features.</returns>
        public async Task<UserRightsReadResult> GetRightsAsync(UserRightScopeDTO query)
        {
            ArgumentNullException.ThrowIfNull(query);
            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.ActionId, (int)DefaultNumber.Two, DbType.Int32);
            parameters.Add(Params.UserRight.PortalId, query.PortalId, DbType.Int32);
            parameters.Add(Params.Common.DioceseId, query.DioceseId, DbType.Int32);
            parameters.Add(Params.UserRight.ParishId, query.ParishId, DbType.Int32);
            parameters.Add(Params.UserRight.ApplyToAll, query.ApplyToAll, DbType.Boolean);
            parameters.Add(Params.Common.RoleId, query.RoleId, DbType.Int32);
            var rights = await dapperHandler.QueryMultipleAsync(StoredProcedure.UserRightManage, parameters, async grid =>
            {
                var header = await grid.ReadSingleAsync<UserRightHeaderResult>();
                return new UserRightsReadResult { Result = header.Result, RoleName = header.RoleName, DioceseName = header.DioceseName, ParishName = header.ParishName, Features = [.. await grid.ReadAsync<UserRightFeatureResult>()] };
            }, CommandType.StoredProcedure);
            return rights;
        }

        /// <summary>
        /// Reads one page of the main parishes for the parish selector.
        /// </summary>
        /// <remarks>
        /// Purpose: Fill the searchable Parish select of the Parish portal.
        /// Request Flow: IUserRightService.GetRightParishListAsync() -> IUserRightRepository.GetRightParishListAsync() -> SQL Server.
        /// Validation Details: None; the query DTO was validated before the action ran.
        /// Business Logic: Passes the paging, the search and the diocese filter as given; the page and the total count are read in one round trip.
        /// Repository Interaction: Runs StoredProcedure.UserRightManage with ActionId DefaultNumber.Five (parishes) through IDapperHandler.QueryMultipleAsync.
        /// Response Details: A PagedResult of UserRightParishResult.
        /// </remarks>
        /// <param name="query">The paging, search and diocese values.</param>
        /// <returns>The page and the total count.</returns>
        public async Task<PagedResult<UserRightParishResult>> GetRightParishListAsync(UserRightParishQueryDTO query)
        {
            ArgumentNullException.ThrowIfNull(query);
            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.ActionId, (int)DefaultNumber.Five, DbType.Int32);
            parameters.Add(Params.Common.DioceseId, query.DioceseId, DbType.Int32);
            parameters.Add(Params.Common.PageNumber, query.PageNumber, DbType.Int32);
            parameters.Add(Params.Common.PageSize, query.PageSize, DbType.Int32);
            parameters.Add(Params.Common.Search, query.Search, DbType.String, size: Constant.Paging.MaxSearchLength);
            var page = await dapperHandler.QueryMultipleAsync(StoredProcedure.UserRightManage, parameters, async grid => new PagedResult<UserRightParishResult>
            {
                Items = [.. await grid.ReadAsync<UserRightParishResult>()],
                TotalCount = await grid.ReadSingleAsync<int>(),
                PageNumber = query.PageNumber,
                PageSize = query.PageSize
            }, CommandType.StoredProcedure);
            return page;
        }

        #endregion GET Methods

        #region PUT Methods

        /// <summary>
        /// Saves the rights of one role in one transaction.
        /// </summary>
        /// <remarks>
        /// Purpose: The Save button of the screen.
        /// Request Flow: IUserRightService.SaveRightsAsync() -> IUserRightRepository.SaveRightsAsync() -> SQL Server.
        /// Validation Details: Parameter mapping only; the DTO was validated before the action ran.
        /// Business Logic: Passes UserContextData.UserId as CreatedBy and UpdatedBy; the procedure checks the scope, the features, the access rights and the lock-out rules and
        /// writes the rights with the scope columns in one transaction; with ApplyToAll it writes every live diocese and the new-diocese template (Diocese portal), or the
        /// default of every parish and removes the parishes' own rows of the saved features (Parish portal).
        /// Repository Interaction: Runs StoredProcedure.UserRightManage with ActionId DefaultNumber.Three (save) and the rights as the table type StoredProcedure.UserRightType
        /// through IDapperHandler.QuerySingleAsync.
        /// Response Details: The outcome row: a UserRightStatus and the number of rights changed.
        /// </remarks>
        /// <param name="input">The scope and the rights.</param>
        /// <returns>The outcome of the save.</returns>
        public async Task<UserRightSaveResult> SaveRightsAsync(UserRightDTO input)
        {
            ArgumentNullException.ThrowIfNull(input);
            using var rights = new DataTable();
            rights.Columns.Add(nameof(UserRightItemDTO.FeatureId), typeof(int));
            rights.Columns.Add(nameof(UserRightItemDTO.AccessRight), typeof(byte));
            foreach (var item in input.Rights)
            {
                rights.Rows.Add(item.FeatureId, (byte)item.AccessRight);
            }

            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.ActionId, (int)DefaultNumber.Three, DbType.Int32);
            parameters.Add(Params.UserRight.PortalId, input.PortalId, DbType.Int32);
            parameters.Add(Params.Common.DioceseId, input.DioceseId, DbType.Int32);
            parameters.Add(Params.UserRight.ParishId, input.ParishId, DbType.Int32);
            parameters.Add(Params.UserRight.ApplyToAll, input.ApplyToAll, DbType.Boolean);
            parameters.Add(Params.Common.RoleId, input.RoleId, DbType.Int32);
            parameters.Add(Params.UserRight.Rights, rights.AsTableValuedParameter(StoredProcedure.UserRightType));
            parameters.Add(Params.Common.CreatedBy, userContext.UserId, DbType.Int32);
            parameters.Add(Params.Common.UpdatedBy, userContext.UserId, DbType.Int32);
            var outcome = await dapperHandler.QuerySingleAsync<UserRightSaveResult>(StoredProcedure.UserRightManage, parameters, CommandType.StoredProcedure);
            return outcome;
        }

        #endregion PUT Methods
    }
}
