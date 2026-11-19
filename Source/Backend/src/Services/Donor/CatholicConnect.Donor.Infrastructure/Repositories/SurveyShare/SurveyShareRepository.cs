namespace CatholicConnect.Donor.Infrastructure.Repositories.SurveyShare
{
    /// <summary>
    /// Dapper (SQL Server) implementation of ISurveyShareRepository for the Donor microservice.
    /// Infrastructure Responsibility:
    /// - Runs Donor.usp_SurveyShare_Manage through IDapperHandler with the names of Params. Every call passes @UserId, @OrgId and @RoleId of
    ///   UserContextData (legacy share-survey took the organisation, the recipients and the link from the browser, defect 16); a token reaches the
    ///   database only as its SHA-256 hash; lists of ids are Donor.IdList, the recipients Donor.SurveyShareRecipientList.
    /// </summary>
    public class SurveyShareRepository(IDapperHandler dapperHandler, UserContextData userContext): ISurveyShareRepository
    {
        #region GET Methods

        /// <summary>
        /// Returns one page of the donors a survey can be sent to.
        /// </summary>
        /// <remarks>
        /// Purpose: The donor list of Send Survey (legacy Donor.ShareSurveyDonorList with the organisation from the browser).
        /// Request Flow: SurveyShareService -> SurveyShareRepository.GetDonorsAsync() -> Donor.usp_SurveyShare_Manage.
        /// Validation Details: None; SurveySharePickerQueryDTOValidator ran before the action.
        /// Business Logic: Passes the token scope, the survey, the search, paging and sort; result set 1 the page, 2 the count.
        /// Repository Interaction: Donor.usp_SurveyShare_Manage ActionId 1 (DefaultNumber.One) through IDapperHandler.QueryMultipleAsync.
        /// Response Details: A PagedResult of SurveyShareDonorResult.
        /// </remarks>
        /// <param name="query">The survey, paging, search and sort.</param>
        /// <returns>The page.</returns>
        public async Task<PagedResult<SurveyShareDonorResult>> GetDonorsAsync(SurveySharePickerQueryDTO query)
        {
            ArgumentNullException.ThrowIfNull(query);
            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.ActionId, (int)DefaultNumber.One, DbType.Int32);
            parameters.Add(Params.Common.UserId, userContext.UserId, DbType.Int32);
            parameters.Add(Params.Common.OrgId, userContext.OrganizationId, DbType.Int32);
            parameters.Add(Params.Common.RoleId, userContext.RoleId, DbType.Int32);
            parameters.Add(Params.Common.SurveyId, query.SurveyId, DbType.Int32);
            parameters.Add(Params.Common.PageNumber, query.PageNumber, DbType.Int32);
            parameters.Add(Params.Common.PageSize, query.PageSize, DbType.Int32);
            parameters.Add(Params.Common.Search, string.IsNullOrWhiteSpace(query.Search) ? null : query.Search.Trim(), DbType.String, size: Constant.Paging.MaxSearchLength);
            parameters.Add(Params.Common.SortBy, query.SortBy, DbType.AnsiString, size: Constant.Paging.MaxSortByLength);
            parameters.Add(Params.Common.SortDescending, query.SortDescending, DbType.Boolean);
            var page = await dapperHandler.QueryMultipleAsync(StoredProcedure.SurveyShareManage, parameters, async grid => new PagedResult<SurveyShareDonorResult> { Items = [.. await grid.ReadAsync<SurveyShareDonorResult>()], TotalCount = await grid.ReadSingleAsync<int>(), PageNumber = query.PageNumber, PageSize = query.PageSize }, CommandType.StoredProcedure);
            return page;
        }

        /// <summary>
        /// Returns one page of the groups a survey can be sent to.
        /// </summary>
        /// <remarks>
        /// Purpose: The group list of Send Survey.
        /// Request Flow: SurveyShareService -> SurveyShareRepository.GetGroupsAsync() -> Donor.usp_SurveyShare_Manage.
        /// Validation Details: None; SurveySharePickerQueryDTOValidator ran before the action.
        /// Business Logic: As GetDonorsAsync; result set 1 the page, 2 the count.
        /// Repository Interaction: Donor.usp_SurveyShare_Manage ActionId 2 (DefaultNumber.Two) through IDapperHandler.QueryMultipleAsync.
        /// Response Details: A PagedResult of SurveyShareGroupResult.
        /// </remarks>
        /// <param name="query">The survey, paging, search and sort.</param>
        /// <returns>The page.</returns>
        public async Task<PagedResult<SurveyShareGroupResult>> GetGroupsAsync(SurveySharePickerQueryDTO query)
        {
            ArgumentNullException.ThrowIfNull(query);
            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.ActionId, (int)DefaultNumber.Two, DbType.Int32);
            parameters.Add(Params.Common.UserId, userContext.UserId, DbType.Int32);
            parameters.Add(Params.Common.OrgId, userContext.OrganizationId, DbType.Int32);
            parameters.Add(Params.Common.RoleId, userContext.RoleId, DbType.Int32);
            parameters.Add(Params.Common.SurveyId, query.SurveyId, DbType.Int32);
            parameters.Add(Params.Common.PageNumber, query.PageNumber, DbType.Int32);
            parameters.Add(Params.Common.PageSize, query.PageSize, DbType.Int32);
            parameters.Add(Params.Common.Search, string.IsNullOrWhiteSpace(query.Search) ? null : query.Search.Trim(), DbType.String, size: Constant.Paging.MaxSearchLength);
            parameters.Add(Params.Common.SortBy, query.SortBy, DbType.AnsiString, size: Constant.Paging.MaxSortByLength);
            parameters.Add(Params.Common.SortDescending, query.SortDescending, DbType.Boolean);
            var page = await dapperHandler.QueryMultipleAsync(StoredProcedure.SurveyShareManage, parameters, async grid => new PagedResult<SurveyShareGroupResult> { Items = [.. await grid.ReadAsync<SurveyShareGroupResult>()], TotalCount = await grid.ReadSingleAsync<int>(), PageNumber = query.PageNumber, PageSize = query.PageSize }, CommandType.StoredProcedure);
            return page;
        }

        #endregion GET Methods

        #region POST Methods

        /// <summary>
        /// Resolves the chosen donors and groups into the new recipients.
        /// </summary>
        /// <remarks>
        /// Purpose: The first step of Send Survey (legacy Donor.FetchShareSurveyDonorList expanded the groups and wrote in the same call).
        /// Request Flow: SurveyShareService -> SurveyShareRepository.GetRecipientsAsync() -> Donor.usp_SurveyShare_Manage.
        /// Validation Details: None; SurveyShareDTOValidator ran before the action.
        /// Business Logic: Passes the token scope, the survey, the donors and the groups as Donor.IdList; result set 1 the outcome, 2 the donors.
        /// Repository Interaction: Donor.usp_SurveyShare_Manage ActionId 3 (DefaultNumber.Three) through IDapperHandler.QueryMultipleAsync.
        /// Response Details: The outcome and the recipients.
        /// </remarks>
        /// <param name="input">The survey, the donors and the groups.</param>
        /// <returns>The outcome and the recipients.</returns>
        public async Task<SurveyShareRecipientsResult> GetRecipientsAsync(SurveyShareDTO input)
        {
            ArgumentNullException.ThrowIfNull(input);
            using var donors = new DataTable();
            donors.Columns.Add("Id", typeof(int));
            foreach (int donorId in input.DonorIds)
            {
                donors.Rows.Add(donorId);
            }

            using var groups = new DataTable();
            groups.Columns.Add("Id", typeof(int));
            foreach (int groupId in input.GroupIds)
            {
                groups.Rows.Add(groupId);
            }

            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.ActionId, (int)DefaultNumber.Three, DbType.Int32);
            parameters.Add(Params.Common.UserId, userContext.UserId, DbType.Int32);
            parameters.Add(Params.Common.OrgId, userContext.OrganizationId, DbType.Int32);
            parameters.Add(Params.Common.RoleId, userContext.RoleId, DbType.Int32);
            parameters.Add(Params.Common.SurveyId, input.SurveyId, DbType.Int32);
            parameters.Add(Params.SurveyShare.Donors, donors.AsTableValuedParameter(StoredProcedure.IdListType));
            parameters.Add(Params.SurveyShare.Groups, groups.AsTableValuedParameter(StoredProcedure.IdListType));
            var recipients = await dapperHandler.QueryMultipleAsync(StoredProcedure.SurveyShareManage, parameters, async grid =>
            {
                var outcome = await grid.ReadSingleAsync<SurveyShareRecipientsResult>();
                outcome.DonorIds = [.. await grid.ReadAsync<int>()];
                return outcome;
            }, CommandType.StoredProcedure);
            return recipients;
        }

        /// <summary>
        /// Stores the share: one share row and one link per new recipient, one row per new group.
        /// </summary>
        /// <remarks>
        /// Purpose: The second step of Send Survey (legacy: ids in clear in the link, no transaction, defect 16).
        /// Request Flow: SurveyShareService -> SurveyShareRepository.ShareAsync() -> Donor.usp_SurveyShare_Manage.
        /// Validation Details: None; the service built the input from a validated DTO.
        /// Business Logic: Passes the token scope, the survey, the groups as Donor.IdList and the recipients with their hashes as
        /// Donor.SurveyShareRecipientList.
        /// Repository Interaction: Donor.usp_SurveyShare_Manage ActionId 4 (DefaultNumber.Four).
        /// Response Details: The outcome row (Outcome, RecipientCount).
        /// </remarks>
        /// <param name="input">The survey, the groups and the recipients with their token hashes.</param>
        /// <returns>The outcome row.</returns>
        public async Task<SurveyShareSaveResult> ShareAsync(SurveyShareSaveDTO input)
        {
            ArgumentNullException.ThrowIfNull(input);
            using var groups = new DataTable();
            groups.Columns.Add("Id", typeof(int));
            foreach (int groupId in input.GroupIds)
            {
                groups.Rows.Add(groupId);
            }

            using var recipients = new DataTable();
            recipients.Columns.Add(nameof(SurveyShareRecipientDTO.DonorId), typeof(int));
            recipients.Columns.Add(nameof(SurveyShareRecipientDTO.TokenHash), typeof(string));
            foreach (var recipient in input.Recipients)
            {
                recipients.Rows.Add(recipient.DonorId, recipient.TokenHash);
            }

            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.ActionId, (int)DefaultNumber.Four, DbType.Int32);
            parameters.Add(Params.Common.UserId, userContext.UserId, DbType.Int32);
            parameters.Add(Params.Common.OrgId, userContext.OrganizationId, DbType.Int32);
            parameters.Add(Params.Common.RoleId, userContext.RoleId, DbType.Int32);
            parameters.Add(Params.Common.SurveyId, input.SurveyId, DbType.Int32);
            parameters.Add(Params.SurveyShare.Groups, groups.AsTableValuedParameter(StoredProcedure.IdListType));
            parameters.Add(Params.SurveyShare.Recipients, recipients.AsTableValuedParameter(StoredProcedure.SurveyShareRecipientListType));
            var saved = await dapperHandler.QuerySingleAsync<SurveyShareSaveResult>(StoredProcedure.SurveyShareManage, parameters, CommandType.StoredProcedure);
            return saved;
        }

        /// <summary>
        /// Returns the survey title and organisation name of a valid link, or null.
        /// </summary>
        /// <remarks>
        /// Purpose: The anonymous landing (legacy Login/index?SurveyId=... landed on an empty page, defect 9).
        /// Request Flow: SurveyShareService.ResolveAsync() -> SurveyShareRepository.ResolveAsync() -> Donor.usp_SurveyShare_Manage.
        /// Validation Details: None; ShareTokenDTOValidator ran before the action.
        /// Business Logic: Passes only the hash; no user (the call is anonymous).
        /// Repository Interaction: Donor.usp_SurveyShare_Manage ActionId 5 (DefaultNumber.Five).
        /// Response Details: The names, or null.
        /// </remarks>
        /// <param name="tokenHash">The SHA-256 hash of the token.</param>
        /// <returns>The names, or null.</returns>
        public async Task<SurveyShareResolveResult?> ResolveAsync(string tokenHash)
        {
            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.ActionId, (int)DefaultNumber.Five, DbType.Int32);
            parameters.Add(Params.Common.UserId, userContext.UserId, DbType.Int32);
            parameters.Add(Params.SurveyShare.TokenHash, tokenHash, DbType.AnsiStringFixedLength, size: EventShareLimits.TokenHashLength);
            var names = await dapperHandler.QueryFirstOrDefaultAsync<SurveyShareResolveResult>(StoredProcedure.SurveyShareManage, parameters, CommandType.StoredProcedure);
            return names;
        }

        /// <summary>
        /// Opens a valid link for its recipient: marks the share read and returns the survey and event, or null.
        /// </summary>
        /// <remarks>
        /// Purpose: The landing after sign-in (legacy: DonorSurvey?SurveyId rendered nothing, defect 9).
        /// Request Flow: SurveyShareService.OpenAsync() -> SurveyShareRepository.OpenAsync() -> Donor.usp_SurveyShare_Manage.
        /// Validation Details: None; ShareTokenDTOValidator ran before the action.
        /// Business Logic: Passes the caller and the hash; the procedure checks that the caller is the recipient.
        /// Repository Interaction: Donor.usp_SurveyShare_Manage ActionId 6 (DefaultNumber.Six).
        /// Response Details: The survey and event, or null.
        /// </remarks>
        /// <param name="tokenHash">The SHA-256 hash of the token.</param>
        /// <returns>The survey and event, or null.</returns>
        public async Task<SurveyShareOpenResult?> OpenAsync(string tokenHash)
        {
            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.ActionId, (int)DefaultNumber.Six, DbType.Int32);
            parameters.Add(Params.Common.UserId, userContext.UserId, DbType.Int32);
            parameters.Add(Params.SurveyShare.TokenHash, tokenHash, DbType.AnsiStringFixedLength, size: EventShareLimits.TokenHashLength);
            var opened = await dapperHandler.QueryFirstOrDefaultAsync<SurveyShareOpenResult>(StoredProcedure.SurveyShareManage, parameters, CommandType.StoredProcedure);
            return opened;
        }

        #endregion POST Methods
    }
}
