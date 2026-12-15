namespace CatholicConnect.Parish.Infrastructure.Repositories.SacramentApplication
{
    /// <summary>
    /// Dapper (SQL Server) implementation of ISacramentApplicationRepository for the Parish microservice.
    /// Infrastructure Responsibility:
    /// - Calls Parish.usp_SacramentApplication_Manage through IDapperHandler for the parish and the caller of UserContextData; only Result DTOs leave this layer.
    /// </summary>
    public class SacramentApplicationRepository(IDapperHandler dapperHandler, UserContextData userContext): ISacramentApplicationRepository
    {
        #region GET Methods

        /// <summary>
        /// Reads one page of the applications of the parish.
        /// </summary>
        /// <remarks>
        /// Purpose: The Sacrament Applications tab of New Registrations.
        /// Request Flow: ISacramentApplicationService.GetApplicationsAsync() -> ISacramentApplicationRepository.GetListAsync() -> SQL Server.
        /// Validation Details: None; the query DTO was validated before the action ran.
        /// Business Logic: Passes the filters, the search and the paging; the page and the count come in one round trip.
        /// Repository Interaction: Runs StoredProcedure.SacramentApplicationManage with ActionId DefaultNumber.Three (parish list) through IDapperHandler.QueryMultipleAsync.
        /// Response Details: A PagedResult of SacramentApplicationResult.
        /// </remarks>
        /// <param name="query">The paging, the search and the filters.</param>
        /// <returns>The page and the total count.</returns>
        public async Task<PagedResult<SacramentApplicationResult>> GetListAsync(SacramentApplicationQueryDTO query)
        {
            ArgumentNullException.ThrowIfNull(query);
            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.ActionId, (int)DefaultNumber.Three, DbType.Int32);
            parameters.Add(Params.Common.ParishId, userContext.ParishId, DbType.Int32);
            parameters.Add(Params.Authentication.UserId, userContext.UserId, DbType.Int32);
            parameters.Add(Params.SacramentApplication.Kind, query.Kind, DbType.Byte);
            parameters.Add(Params.SacramentApplication.Status, query.Status, DbType.Byte);
            parameters.Add(Params.Common.PageNumber, query.PageNumber, DbType.Int32);
            parameters.Add(Params.Common.PageSize, query.PageSize, DbType.Int32);
            parameters.Add(Params.Common.Search, query.Search, DbType.String, size: Constant.Paging.MaxSearchLength);
            parameters.Add(Params.Common.SortBy, query.SortBy, DbType.String, size: Constant.Paging.MaxSortByLength);
            parameters.Add(Params.Common.SortDescending, query.SortDescending, DbType.Boolean);
            var page = await dapperHandler.QueryMultipleAsync(StoredProcedure.SacramentApplicationManage, parameters, async grid => new PagedResult<SacramentApplicationResult>
            {
                Items = [.. await grid.ReadAsync<SacramentApplicationResult>()],
                TotalCount = await grid.ReadSingleAsync<int>(),
                PageNumber = query.PageNumber,
                PageSize = query.PageSize
            }, CommandType.StoredProcedure);
            return page;
        }

        /// <summary>
        /// Reads one page of the signed-in member's applications: the family's for its head, the own for another member.
        /// </summary>
        /// <remarks>
        /// Purpose: The Sacrament Applications page of the Member Portal.
        /// Request Flow: ISacramentApplicationService.GetMyApplicationsAsync() -> ISacramentApplicationRepository.GetMyListAsync() -> SQL Server.
        /// Validation Details: None; the query DTO was validated before the action ran.
        /// Business Logic: The procedure finds the member of UserContextData.UserId in UserContextData.ParishId and its family; an account without a member reads nothing.
        /// Repository Interaction: Runs StoredProcedure.SacramentApplicationManage with ActionId DefaultNumber.Four (my list) through IDapperHandler.QueryMultipleAsync.
        /// Response Details: A PagedResult of SacramentApplicationResult.
        /// </remarks>
        /// <param name="query">The paging, the search and the filters.</param>
        /// <returns>The page and the total count.</returns>
        public async Task<PagedResult<SacramentApplicationResult>> GetMyListAsync(SacramentApplicationQueryDTO query)
        {
            ArgumentNullException.ThrowIfNull(query);
            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.ActionId, (int)DefaultNumber.Four, DbType.Int32);
            parameters.Add(Params.Common.ParishId, userContext.ParishId, DbType.Int32);
            parameters.Add(Params.Authentication.UserId, userContext.UserId, DbType.Int32);
            parameters.Add(Params.SacramentApplication.Kind, query.Kind, DbType.Byte);
            parameters.Add(Params.SacramentApplication.Status, query.Status, DbType.Byte);
            parameters.Add(Params.Common.PageNumber, query.PageNumber, DbType.Int32);
            parameters.Add(Params.Common.PageSize, query.PageSize, DbType.Int32);
            parameters.Add(Params.Common.Search, query.Search, DbType.String, size: Constant.Paging.MaxSearchLength);
            parameters.Add(Params.Common.SortBy, query.SortBy, DbType.String, size: Constant.Paging.MaxSortByLength);
            parameters.Add(Params.Common.SortDescending, query.SortDescending, DbType.Boolean);
            var page = await dapperHandler.QueryMultipleAsync(StoredProcedure.SacramentApplicationManage, parameters, async grid => new PagedResult<SacramentApplicationResult>
            {
                Items = [.. await grid.ReadAsync<SacramentApplicationResult>()],
                TotalCount = await grid.ReadSingleAsync<int>(),
                PageNumber = query.PageNumber,
                PageSize = query.PageSize
            }, CommandType.StoredProcedure);
            return page;
        }

        /// <summary>
        /// Reads whether the signed-in member heads the family and the members the head may apply for.
        /// </summary>
        /// <remarks>
        /// Purpose: The New Application form of the Member Portal.
        /// Request Flow: ISacramentApplicationService.GetMyOptionsAsync() -> ISacramentApplicationRepository.GetOptionsAsync() -> SQL Server.
        /// Validation Details: None.
        /// Business Logic: The members are those of the head's family other than the head, live, not archived and not deceased, with what each received (any parish)
        /// and has open; a member who is not the head gets IsHead false and no member.
        /// Repository Interaction: Runs StoredProcedure.SacramentApplicationManage with ActionId DefaultNumber.Five (options) through IDapperHandler.QueryMultipleAsync.
        /// Response Details: A SacramentApplicationOptionsResult.
        /// </remarks>
        /// <returns>The options.</returns>
        public async Task<SacramentApplicationOptionsResult> GetOptionsAsync()
        {
            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.ActionId, (int)DefaultNumber.Five, DbType.Int32);
            parameters.Add(Params.Common.ParishId, userContext.ParishId, DbType.Int32);
            parameters.Add(Params.Authentication.UserId, userContext.UserId, DbType.Int32);
            var options = await dapperHandler.QueryMultipleAsync(StoredProcedure.SacramentApplicationManage, parameters, async grid => new SacramentApplicationOptionsResult
            {
                IsHead = await grid.ReadSingleAsync<bool>(),
                Members = [.. await grid.ReadAsync<SacramentApplicationMemberResult>()]
            }, CommandType.StoredProcedure);
            return options;
        }

        #endregion GET Methods

        #region POST Methods

        /// <summary>
        /// Saves an application of the signed-in Head of Family.
        /// </summary>
        /// <remarks>
        /// Purpose: The New Application form of the Member Portal.
        /// Request Flow: ISacramentApplicationService.AddApplicationAsync() -> ISacramentApplicationRepository.AddAsync() -> SQL Server.
        /// Validation Details: Parameter mapping only.
        /// Business Logic: Passes UserContextData.UserId as the applicant; the procedure checks the head, the family, what was received, the order and the open
        /// application, and notifies the parish Admins and Pastors.
        /// Repository Interaction: Runs StoredProcedure.SacramentApplicationManage with ActionId DefaultNumber.One (add) through IDapperHandler.QuerySingleAsync.
        /// Response Details: The outcome row.
        /// </remarks>
        /// <param name="input">The member, the sacrament, the preferred date and the notes.</param>
        /// <returns>The outcome.</returns>
        public async Task<SacramentApplicationSaveResult> AddAsync(SacramentApplicationDTO input)
        {
            ArgumentNullException.ThrowIfNull(input);
            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.ActionId, (int)DefaultNumber.One, DbType.Int32);
            parameters.Add(Params.Common.ParishId, userContext.ParishId, DbType.Int32);
            parameters.Add(Params.Authentication.UserId, userContext.UserId, DbType.Int32);
            parameters.Add(Params.Common.MemberId, input.MemberId, DbType.Int32);
            parameters.Add(Params.SacramentApplication.Kind, input.Kind, DbType.Byte);
            parameters.Add(Params.SacramentApplication.PreferredDate, input.PreferredDate?.Date, DbType.Date);
            parameters.Add(Params.Common.Notes, input.Notes, DbType.String, size: SacramentApplicationLimits.TextMaxLength);
            var outcome = await dapperHandler.QuerySingleAsync<SacramentApplicationSaveResult>(StoredProcedure.SacramentApplicationManage, parameters, CommandType.StoredProcedure);
            return outcome;
        }

        #endregion POST Methods

        #region PUT Methods

        /// <summary>
        /// Approves or rejects a pending application of the parish.
        /// </summary>
        /// <remarks>
        /// Purpose: The Approve and Reject actions of the Sacrament Applications tab.
        /// Request Flow: ISacramentApplicationService.ApproveAsync() / RejectAsync() -> ISacramentApplicationRepository.DecideAsync() -> SQL Server.
        /// Validation Details: Parameter mapping only.
        /// Business Logic: Passes UserContextData.UserId as the decider; an application of another parish is not found; the head gets a notification.
        /// Repository Interaction: Runs StoredProcedure.SacramentApplicationManage with ActionId DefaultNumber.Two (decide) through IDapperHandler.QuerySingleAsync.
        /// Response Details: The outcome row.
        /// </remarks>
        /// <param name="input">The application and the note.</param>
        /// <param name="state">The decision.</param>
        /// <returns>The outcome.</returns>
        public async Task<SacramentApplicationSaveResult> DecideAsync(SacramentApplicationDecisionDTO input, SacramentApplicationState state)
        {
            ArgumentNullException.ThrowIfNull(input);
            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.ActionId, (int)DefaultNumber.Two, DbType.Int32);
            parameters.Add(Params.Common.ParishId, userContext.ParishId, DbType.Int32);
            parameters.Add(Params.Authentication.UserId, userContext.UserId, DbType.Int32);
            parameters.Add(Params.Common.Id, input.Id, DbType.Int32);
            parameters.Add(Params.SacramentApplication.Status, (byte)state, DbType.Byte);
            parameters.Add(Params.SacramentApplication.DecisionNote, input.Note, DbType.String, size: SacramentApplicationLimits.TextMaxLength);
            var outcome = await dapperHandler.QuerySingleAsync<SacramentApplicationSaveResult>(StoredProcedure.SacramentApplicationManage, parameters, CommandType.StoredProcedure);
            return outcome;
        }

        #endregion PUT Methods
    }
}
