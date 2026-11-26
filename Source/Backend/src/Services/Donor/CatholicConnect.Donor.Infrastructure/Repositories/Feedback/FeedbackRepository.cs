namespace CatholicConnect.Donor.Infrastructure.Repositories.Feedback
{
    /// <summary>
    /// Dapper (SQL Server) implementation of IFeedbackRepository for the Donor microservice.
    /// Infrastructure Responsibility:
    /// - Runs Donor.usp_Feedback_Manage through IDapperHandler with the names of Params. Every call passes @UserId, @OrgId and @RoleId of
    ///   UserContextData (legacy defect 1: the donor, the organisation and the replier came from the browser).
    /// </summary>
    public class FeedbackRepository(IDapperHandler dapperHandler, UserContextData userContext): IFeedbackRepository
    {
        #region GET Methods

        /// <summary>
        /// Returns the caller's organisations with the counts of his feedback.
        /// </summary>
        /// <remarks>
        /// Purpose: The organisation select and the sections of Add Feedback (legacy getfeedback-donor tables 0 and 2).
        /// Request Flow: FeedbackService -> FeedbackRepository.GetMyOrganizationsAsync() -> Donor.usp_Feedback_Manage.
        /// Validation Details: None.
        /// Business Logic: Passes the caller only.
        /// Repository Interaction: Donor.usp_Feedback_Manage ActionId 2 (DefaultNumber.Two).
        /// Response Details: The organisations.
        /// </remarks>
        /// <returns>The organisations.</returns>
        public async Task<List<FeedbackOrganizationResult>> GetMyOrganizationsAsync()
        {
            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.ActionId, (int)DefaultNumber.Two, DbType.Int32);
            parameters.Add(Params.Common.UserId, userContext.UserId, DbType.Int32);
            var rows = await dapperHandler.QueryAsync<FeedbackOrganizationResult>(StoredProcedure.FeedbackManage, parameters, CommandType.StoredProcedure);
            return [.. rows];
        }

        /// <summary>
        /// Returns the fund-raising, not-deleted events of an organisation, or null when the caller may not use the organisation.
        /// </summary>
        /// <remarks>
        /// Purpose: The Events selects (legacy getfeedback-donor ActionId 2 listed deleted events of Event.Events, defect 19).
        /// Request Flow: FeedbackService -> FeedbackRepository.GetEventsAsync() -> Donor.usp_Feedback_Manage.
        /// Validation Details: None; FeedbackOrganizationKeyDTOValidator ran before the action.
        /// Business Logic: Result set 1 the organisation (no row when not allowed), 2 the events.
        /// Repository Interaction: Donor.usp_Feedback_Manage ActionId 3 (DefaultNumber.Three) through IDapperHandler.QueryMultipleAsync.
        /// Response Details: The events, or null.
        /// </remarks>
        /// <param name="key">The organisation.</param>
        /// <returns>The events, or null.</returns>
        public async Task<List<FeedbackEventResult>?> GetEventsAsync(FeedbackOrganizationKeyDTO key)
        {
            ArgumentNullException.ThrowIfNull(key);
            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.ActionId, (int)DefaultNumber.Three, DbType.Int32);
            parameters.Add(Params.Common.UserId, userContext.UserId, DbType.Int32);
            parameters.Add(Params.Common.OrgId, userContext.OrganizationId, DbType.Int32);
            parameters.Add(Params.Common.RoleId, userContext.RoleId, DbType.Int32);
            parameters.Add(Params.Common.OrganizationId, key.OrganizationId, DbType.Int32);
            var events = await dapperHandler.QueryMultipleAsync(StoredProcedure.FeedbackManage, parameters, async grid =>
            {
                var allowed = await grid.ReadFirstOrDefaultAsync<FeedbackOrganizationKeyResult>();
                var rows = await grid.ReadAsync<FeedbackEventResult>();
                return allowed is null ? null : rows.ToList();
            }, CommandType.StoredProcedure);
            return events;
        }

        /// <summary>
        /// Returns one page of the caller's own feedback.
        /// </summary>
        /// <remarks>
        /// Purpose: The Feedback List of Add Feedback (legacy getfeedback-donor table 1, the whole list, texts concatenated into HTML).
        /// Request Flow: FeedbackService -> FeedbackRepository.GetMineAsync() -> Donor.usp_Feedback_Manage.
        /// Validation Details: None; MyFeedbackQueryDTOValidator ran before the action.
        /// Business Logic: Passes the caller, the optional organisation, the search, paging and sort; result set 1 the page, 2 the count.
        /// Repository Interaction: Donor.usp_Feedback_Manage ActionId 4 (DefaultNumber.Four) through IDapperHandler.QueryMultipleAsync.
        /// Response Details: A PagedResult of MyFeedbackResult.
        /// </remarks>
        /// <param name="query">Paging, search, sort and the organisation.</param>
        /// <returns>The page.</returns>
        public async Task<PagedResult<MyFeedbackResult>> GetMineAsync(MyFeedbackQueryDTO query)
        {
            ArgumentNullException.ThrowIfNull(query);
            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.ActionId, (int)DefaultNumber.Four, DbType.Int32);
            parameters.Add(Params.Common.UserId, userContext.UserId, DbType.Int32);
            parameters.Add(Params.Common.OrganizationId, query.OrganizationId, DbType.Int32);
            parameters.Add(Params.Common.PageNumber, query.PageNumber, DbType.Int32);
            parameters.Add(Params.Common.PageSize, query.PageSize, DbType.Int32);
            parameters.Add(Params.Common.Search, string.IsNullOrWhiteSpace(query.Search) ? null : query.Search.Trim(), DbType.String, size: Constant.Paging.MaxSearchLength);
            parameters.Add(Params.Common.SortBy, query.SortBy, DbType.AnsiString, size: Constant.Paging.MaxSortByLength);
            parameters.Add(Params.Common.SortDescending, query.SortDescending, DbType.Boolean);
            var page = await dapperHandler.QueryMultipleAsync(StoredProcedure.FeedbackManage, parameters, async grid => new PagedResult<MyFeedbackResult> { Items = [.. await grid.ReadAsync<MyFeedbackResult>()], TotalCount = await grid.ReadSingleAsync<int>(), PageNumber = query.PageNumber, PageSize = query.PageSize }, CommandType.StoredProcedure);
            return page;
        }

        /// <summary>
        /// Returns one page of the donors with feedback to the token's organisation in the filter.
        /// </summary>
        /// <remarks>
        /// Purpose: The donor cards of the Admin's Feedback page (legacy getfeedback-donoradmin table 0, counted over all dates, defect 18).
        /// Request Flow: FeedbackService -> FeedbackRepository.GetDonorSummaryAsync() -> Donor.usp_Feedback_Manage.
        /// Validation Details: None; FeedbackFilterQueryDTOValidator ran before the action.
        /// Business Logic: Passes the token's organisation, the filters, the search, paging and sort; result set 1 the page, 2 the count.
        /// Repository Interaction: Donor.usp_Feedback_Manage ActionId 5 (DefaultNumber.Five) through IDapperHandler.QueryMultipleAsync.
        /// Response Details: A PagedResult of FeedbackDonorSummaryResult.
        /// </remarks>
        /// <param name="query">Paging, search, sort and the filters.</param>
        /// <returns>The page.</returns>
        public async Task<PagedResult<FeedbackDonorSummaryResult>> GetDonorSummaryAsync(FeedbackFilterQueryDTO query)
        {
            ArgumentNullException.ThrowIfNull(query);
            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.ActionId, (int)DefaultNumber.Five, DbType.Int32);
            parameters.Add(Params.Common.UserId, userContext.UserId, DbType.Int32);
            parameters.Add(Params.Common.OrgId, userContext.OrganizationId, DbType.Int32);
            parameters.Add(Params.Common.RoleId, userContext.RoleId, DbType.Int32);
            parameters.Add(Params.Common.DonorId, query.DonorId, DbType.Int32);
            parameters.Add(Params.Common.EventId, query.EventId, DbType.Int32);
            parameters.Add(Params.Feedback.FeedbackTypeId, query.FeedbackTypeId, DbType.Int32);
            parameters.Add(Params.Common.DateFrom, query.StartDate?.Date, DbType.Date);
            parameters.Add(Params.Common.DateTo, query.EndDate?.Date, DbType.Date);
            parameters.Add(Params.Common.PageNumber, query.PageNumber, DbType.Int32);
            parameters.Add(Params.Common.PageSize, query.PageSize, DbType.Int32);
            parameters.Add(Params.Common.Search, string.IsNullOrWhiteSpace(query.Search) ? null : query.Search.Trim(), DbType.String, size: Constant.Paging.MaxSearchLength);
            parameters.Add(Params.Common.SortBy, query.SortBy, DbType.AnsiString, size: Constant.Paging.MaxSortByLength);
            parameters.Add(Params.Common.SortDescending, query.SortDescending, DbType.Boolean);
            var page = await dapperHandler.QueryMultipleAsync(StoredProcedure.FeedbackManage, parameters, async grid => new PagedResult<FeedbackDonorSummaryResult> { Items = [.. await grid.ReadAsync<FeedbackDonorSummaryResult>()], TotalCount = await grid.ReadSingleAsync<int>(), PageNumber = query.PageNumber, PageSize = query.PageSize }, CommandType.StoredProcedure);
            return page;
        }

        /// <summary>
        /// Returns one page of the feedback of the token's organisation in the filter.
        /// </summary>
        /// <remarks>
        /// Purpose: The feedback rows of the Admin's Feedback page (legacy getfeedback-donoradmin table 2).
        /// Request Flow: FeedbackService -> FeedbackRepository.GetListAsync() -> Donor.usp_Feedback_Manage.
        /// Validation Details: None; FeedbackFilterQueryDTOValidator ran before the action.
        /// Business Logic: As GetDonorSummaryAsync; result set 1 the page, 2 the count.
        /// Repository Interaction: Donor.usp_Feedback_Manage ActionId 6 (DefaultNumber.Six) through IDapperHandler.QueryMultipleAsync.
        /// Response Details: A PagedResult of FeedbackListResult.
        /// </remarks>
        /// <param name="query">Paging, search, sort and the filters.</param>
        /// <returns>The page.</returns>
        public async Task<PagedResult<FeedbackListResult>> GetListAsync(FeedbackFilterQueryDTO query)
        {
            ArgumentNullException.ThrowIfNull(query);
            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.ActionId, (int)DefaultNumber.Six, DbType.Int32);
            parameters.Add(Params.Common.UserId, userContext.UserId, DbType.Int32);
            parameters.Add(Params.Common.OrgId, userContext.OrganizationId, DbType.Int32);
            parameters.Add(Params.Common.RoleId, userContext.RoleId, DbType.Int32);
            parameters.Add(Params.Common.DonorId, query.DonorId, DbType.Int32);
            parameters.Add(Params.Common.EventId, query.EventId, DbType.Int32);
            parameters.Add(Params.Feedback.FeedbackTypeId, query.FeedbackTypeId, DbType.Int32);
            parameters.Add(Params.Common.DateFrom, query.StartDate?.Date, DbType.Date);
            parameters.Add(Params.Common.DateTo, query.EndDate?.Date, DbType.Date);
            parameters.Add(Params.Common.PageNumber, query.PageNumber, DbType.Int32);
            parameters.Add(Params.Common.PageSize, query.PageSize, DbType.Int32);
            parameters.Add(Params.Common.Search, string.IsNullOrWhiteSpace(query.Search) ? null : query.Search.Trim(), DbType.String, size: Constant.Paging.MaxSearchLength);
            parameters.Add(Params.Common.SortBy, query.SortBy, DbType.AnsiString, size: Constant.Paging.MaxSortByLength);
            parameters.Add(Params.Common.SortDescending, query.SortDescending, DbType.Boolean);
            var page = await dapperHandler.QueryMultipleAsync(StoredProcedure.FeedbackManage, parameters, async grid => new PagedResult<FeedbackListResult> { Items = [.. await grid.ReadAsync<FeedbackListResult>()], TotalCount = await grid.ReadSingleAsync<int>(), PageNumber = query.PageNumber, PageSize = query.PageSize }, CommandType.StoredProcedure);
            return page;
        }

        /// <summary>
        /// Returns the donors who posted feedback to the token's organisation.
        /// </summary>
        /// <remarks>
        /// Purpose: The Donor List filter (legacy getfeedback-donoradmin table 3).
        /// Request Flow: FeedbackService -> FeedbackRepository.GetDonorsAsync() -> Donor.usp_Feedback_Manage.
        /// Validation Details: None.
        /// Business Logic: Passes the token's organisation.
        /// Repository Interaction: Donor.usp_Feedback_Manage ActionId 7 (DefaultNumber.Seven).
        /// Response Details: The donors.
        /// </remarks>
        /// <returns>The donors.</returns>
        public async Task<List<FeedbackDonorResult>> GetDonorsAsync()
        {
            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.ActionId, (int)DefaultNumber.Seven, DbType.Int32);
            parameters.Add(Params.Common.UserId, userContext.UserId, DbType.Int32);
            parameters.Add(Params.Common.OrgId, userContext.OrganizationId, DbType.Int32);
            parameters.Add(Params.Common.RoleId, userContext.RoleId, DbType.Int32);
            var rows = await dapperHandler.QueryAsync<FeedbackDonorResult>(StoredProcedure.FeedbackManage, parameters, CommandType.StoredProcedure);
            return [.. rows];
        }

        #endregion GET Methods

        #region POST Methods

        /// <summary>
        /// Saves a feedback of the caller.
        /// </summary>
        /// <remarks>
        /// Purpose: Save of Add Feedback (legacy savefeedback-donor: the donor and the organisation from the browser, no check, defect 17).
        /// Request Flow: FeedbackService -> FeedbackRepository.SaveAsync() -> Donor.usp_Feedback_Manage.
        /// Validation Details: None; FeedbackDTOValidator ran before the action.
        /// Business Logic: Passes the caller, the organisation, the optional event, the type and the trimmed text (nvarchar, as the column since 051).
        /// Repository Interaction: Donor.usp_Feedback_Manage ActionId 1 (DefaultNumber.One).
        /// Response Details: The outcome row (Outcome, FeedbackId).
        /// </remarks>
        /// <param name="input">The feedback.</param>
        /// <returns>The outcome row.</returns>
        public async Task<FeedbackSaveResult> SaveAsync(FeedbackDTO input)
        {
            ArgumentNullException.ThrowIfNull(input);
            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.ActionId, (int)DefaultNumber.One, DbType.Int32);
            parameters.Add(Params.Common.UserId, userContext.UserId, DbType.Int32);
            parameters.Add(Params.Common.RoleId, userContext.RoleId, DbType.Int32);
            parameters.Add(Params.Common.OrganizationId, input.OrganizationId, DbType.Int32);
            parameters.Add(Params.Common.EventId, input.EventId, DbType.Int32);
            parameters.Add(Params.Feedback.FeedbackTypeId, input.FeedbackTypeId, DbType.Int32);
            parameters.Add(Params.Feedback.Text, input.Feedback.Trim(), DbType.String, size: FeedbackLimits.TextMaxLength);
            var saved = await dapperHandler.QuerySingleAsync<FeedbackSaveResult>(StoredProcedure.FeedbackManage, parameters, CommandType.StoredProcedure);
            return saved;
        }

        /// <summary>
        /// Saves the reply of the caller (an Admin) to a feedback of his organisation.
        /// </summary>
        /// <remarks>
        /// Purpose: Reply (legacy savefeedback-donoradmin through the read procedure, defect 18).
        /// Request Flow: FeedbackService -> FeedbackRepository.ReplyAsync() -> Donor.usp_Feedback_Manage.
        /// Validation Details: None; FeedbackReplyDTOValidator ran before the action.
        /// Business Logic: Passes the caller as the replier, the token's organisation, the feedback and the trimmed reply.
        /// Repository Interaction: Donor.usp_Feedback_Manage ActionId 8 (DefaultNumber.Eight).
        /// Response Details: The outcome row.
        /// </remarks>
        /// <param name="input">The feedback and the reply.</param>
        /// <returns>The outcome row.</returns>
        public async Task<OutcomeResult> ReplyAsync(FeedbackReplyDTO input)
        {
            ArgumentNullException.ThrowIfNull(input);
            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.ActionId, (int)DefaultNumber.Eight, DbType.Int32);
            parameters.Add(Params.Common.UserId, userContext.UserId, DbType.Int32);
            parameters.Add(Params.Common.OrgId, userContext.OrganizationId, DbType.Int32);
            parameters.Add(Params.Common.RoleId, userContext.RoleId, DbType.Int32);
            parameters.Add(Params.Feedback.FeedbackId, input.FeedbackId, DbType.Int32);
            parameters.Add(Params.Feedback.Response, input.Response.Trim(), DbType.String, size: FeedbackLimits.ReplyMaxLength);
            var outcome = await dapperHandler.QuerySingleAsync<OutcomeResult>(StoredProcedure.FeedbackManage, parameters, CommandType.StoredProcedure);
            return outcome;
        }

        #endregion POST Methods
    }
}
