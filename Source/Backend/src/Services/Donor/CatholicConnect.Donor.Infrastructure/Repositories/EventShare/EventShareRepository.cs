namespace CatholicConnect.Donor.Infrastructure.Repositories.EventShare
{
    /// <summary>
    /// Dapper (SQL Server) implementation of IEventShareRepository for the Donor microservice.
    /// Infrastructure Responsibility:
    /// - Runs Donor.usp_EventShare_Manage through IDapperHandler with the names of Params. Every call passes @UserId, @OrgId and @RoleId of
    ///   UserContextData (legacy defects 3, 4 and 9: the sharer, the receiver, the event's organisation and the role came from the browser); a
    ///   token reaches the database only as its SHA-256 hash (legacy defect 1); lists of links and groups are typed lists (Donor.ShareLinkList,
    ///   Donor.IdList).
    /// </summary>
    public class EventShareRepository(IDapperHandler dapperHandler, UserContextData userContext): IEventShareRepository
    {
        #region GET Methods

        /// <summary>
        /// Returns the event and the caller's joined groups of its organisation where the event is not shared yet.
        /// </summary>
        /// <remarks>
        /// Purpose: The group picker of Share Via Group (legacy GetGroupsByEvent, read through the save procedure, defect 10).
        /// Request Flow: EventShareService -> EventShareRepository.GetGroupsAsync() -> Donor.usp_EventShare_Manage.
        /// Validation Details: None; EventShareKeyDTOValidator ran before the action.
        /// Business Logic: Result set 1 the event (no row when the caller may not share it), 2 the groups.
        /// Repository Interaction: Donor.usp_EventShare_Manage ActionId 4 (DefaultNumber.Four) through IDapperHandler.QueryMultipleAsync.
        /// Response Details: The picker, or null.
        /// </remarks>
        /// <param name="key">The event.</param>
        /// <returns>The picker, or null.</returns>
        public async Task<ShareGroupPickerResult?> GetGroupsAsync(EventShareKeyDTO key)
        {
            ArgumentNullException.ThrowIfNull(key);
            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.ActionId, (int)DefaultNumber.Four, DbType.Int32);
            parameters.Add(Params.Common.UserId, userContext.UserId, DbType.Int32);
            parameters.Add(Params.Common.OrgId, userContext.OrganizationId, DbType.Int32);
            parameters.Add(Params.Common.RoleId, userContext.RoleId, DbType.Int32);
            parameters.Add(Params.Common.EventId, key.EventId, DbType.Int32);
            var picker = await dapperHandler.QueryMultipleAsync(StoredProcedure.EventShareManage, parameters, async grid =>
            {
                var header = await grid.ReadFirstOrDefaultAsync<ShareGroupPickerResult>();
                var groups = await grid.ReadAsync<PledgeFormGroupResult>();
                header?.Groups = [.. groups];
                return header;
            }, CommandType.StoredProcedure);
            return picker;
        }

        /// <summary>
        /// Returns one page of the shares in the caller's joined, subscribed groups.
        /// </summary>
        /// <remarks>
        /// Purpose: The Shared Events tab of Group Details (legacy GetSharedEventsByGroup with the donor from the browser).
        /// Request Flow: EventShareService -> EventShareRepository.GetGroupSharedEventsAsync() -> Donor.usp_EventShare_Manage.
        /// Validation Details: None; GroupSharedEventQueryDTOValidator ran before the action.
        /// Business Logic: Passes the caller, the optional group, the search, paging and sort; result set 1 the page, 2 the count.
        /// Repository Interaction: Donor.usp_EventShare_Manage ActionId 6 (DefaultNumber.Six) through IDapperHandler.QueryMultipleAsync.
        /// Response Details: A PagedResult of GroupSharedEventResult.
        /// </remarks>
        /// <param name="query">Paging, search, sort and the optional group.</param>
        /// <returns>The page.</returns>
        public async Task<PagedResult<GroupSharedEventResult>> GetGroupSharedEventsAsync(GroupSharedEventQueryDTO query)
        {
            ArgumentNullException.ThrowIfNull(query);
            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.ActionId, (int)DefaultNumber.Six, DbType.Int32);
            parameters.Add(Params.Common.UserId, userContext.UserId, DbType.Int32);
            parameters.Add(Params.Common.OrgId, userContext.OrganizationId, DbType.Int32);
            parameters.Add(Params.Common.RoleId, userContext.RoleId, DbType.Int32);
            parameters.Add(Params.Common.GroupId, query.GroupId, DbType.Int32);
            parameters.Add(Params.Common.PageNumber, query.PageNumber, DbType.Int32);
            parameters.Add(Params.Common.PageSize, query.PageSize, DbType.Int32);
            parameters.Add(Params.Common.Search, string.IsNullOrWhiteSpace(query.Search) ? null : query.Search.Trim(), DbType.String, size: Constant.Paging.MaxSearchLength);
            parameters.Add(Params.Common.SortBy, query.SortBy, DbType.AnsiString, size: Constant.Paging.MaxSortByLength);
            parameters.Add(Params.Common.SortDescending, query.SortDescending, DbType.Boolean);
            var page = await dapperHandler.QueryMultipleAsync(StoredProcedure.EventShareManage, parameters, async grid => new PagedResult<GroupSharedEventResult> { Items = [.. await grid.ReadAsync<GroupSharedEventResult>()], TotalCount = await grid.ReadSingleAsync<int>(), PageNumber = query.PageNumber, PageSize = query.PageSize }, CommandType.StoredProcedure);
            return page;
        }

        #endregion GET Methods

        #region POST Methods

        /// <summary>
        /// Stores the links of a social or e-mail share.
        /// </summary>
        /// <remarks>
        /// Purpose: CreateLink and ShareByEmail (legacy GetEncryptedLink and ShareEventsToEmail built deterministic encrypted links of any ids).
        /// Request Flow: EventShareService -> EventShareRepository.CreateLinksAsync() -> Donor.usp_EventShare_Manage.
        /// Validation Details: None; the service built the input from a validated DTO.
        /// Business Logic: Passes the caller, his organisation and role, the event, the channel and the hashed links as a Donor.ShareLinkList; the
        /// procedure checks that the caller may share the event (and its global share switch for a donor).
        /// Repository Interaction: Donor.usp_EventShare_Manage ActionId 1 (DefaultNumber.One).
        /// Response Details: The outcome row (Outcome, EventId, LinkCount).
        /// </remarks>
        /// <param name="input">The event, the channel and the hashed links.</param>
        /// <returns>The outcome row.</returns>
        public async Task<ShareLinkSaveResult> CreateLinksAsync(ShareLinkSaveDTO input)
        {
            ArgumentNullException.ThrowIfNull(input);
            using var rows = new DataTable();
            rows.Columns.Add(nameof(ShareLinkRowDTO.TokenHash), typeof(string));
            rows.Columns.Add(nameof(ShareLinkRowDTO.RecipientEmail), typeof(string));
            foreach (var link in input.Links)
            {
                rows.Rows.Add(link.TokenHash, (object?)link.RecipientEmail ?? DBNull.Value);
            }

            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.ActionId, (int)DefaultNumber.One, DbType.Int32);
            parameters.Add(Params.Common.UserId, userContext.UserId, DbType.Int32);
            parameters.Add(Params.Common.OrgId, userContext.OrganizationId, DbType.Int32);
            parameters.Add(Params.Common.RoleId, userContext.RoleId, DbType.Int32);
            parameters.Add(Params.Common.EventId, input.EventId, DbType.Int32);
            parameters.Add(Params.EventShare.Channel, input.Channel, DbType.Byte);
            parameters.Add(Params.EventShare.Links, rows.AsTableValuedParameter(StoredProcedure.ShareLinkListType));
            var outcome = await dapperHandler.QuerySingleAsync<ShareLinkSaveResult>(StoredProcedure.EventShareManage, parameters, CommandType.StoredProcedure);
            return outcome;
        }

        /// <summary>
        /// Shares the event in groups of the caller.
        /// </summary>
        /// <remarks>
        /// Purpose: Share Via Group (legacy SaveSharedEventsViaGroup 2: a GET, no membership, organisation or status check, defects 10 and 12).
        /// Request Flow: EventShareService -> EventShareRepository.ShareToGroupsAsync() -> Donor.usp_EventShare_Manage.
        /// Validation Details: None; ShareGroupsDTOValidator ran before the action.
        /// Business Logic: Passes the caller, the event, the groups as a Donor.IdList and the description; result set 1 the outcome, 2 the rows.
        /// Repository Interaction: Donor.usp_EventShare_Manage ActionId 5 (DefaultNumber.Five) through IDapperHandler.QueryMultipleAsync.
        /// Response Details: The outcome with one row per group.
        /// </remarks>
        /// <param name="input">The event, the groups and the description.</param>
        /// <returns>The outcome and the rows.</returns>
        public async Task<ShareGroupsSaveResult> ShareToGroupsAsync(ShareGroupsDTO input)
        {
            ArgumentNullException.ThrowIfNull(input);
            using var groups = new DataTable();
            groups.Columns.Add(nameof(ShareGroupRowResult.GroupId), typeof(int));
            foreach (int groupId in input.GroupIds)
            {
                groups.Rows.Add(groupId);
            }

            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.ActionId, (int)DefaultNumber.Five, DbType.Int32);
            parameters.Add(Params.Common.UserId, userContext.UserId, DbType.Int32);
            parameters.Add(Params.Common.OrgId, userContext.OrganizationId, DbType.Int32);
            parameters.Add(Params.Common.RoleId, userContext.RoleId, DbType.Int32);
            parameters.Add(Params.Common.EventId, input.EventId, DbType.Int32);
            parameters.Add(Params.EventShare.Groups, groups.AsTableValuedParameter(StoredProcedure.IdListType));
            parameters.Add(Params.Common.Description, string.IsNullOrWhiteSpace(input.Description) ? null : input.Description.Trim(), DbType.AnsiString, size: EventShareLimits.DescriptionMaxLength);
            var saved = await dapperHandler.QueryMultipleAsync(StoredProcedure.EventShareManage, parameters, async grid =>
            {
                var outcome = await grid.ReadSingleAsync<ShareGroupsSaveResult>();
                outcome.Rows = [.. await grid.ReadAsync<ShareGroupRowResult>()];
                return outcome;
            }, CommandType.StoredProcedure);
            return saved;
        }

        /// <summary>
        /// Returns the event and organisation names of a valid link.
        /// </summary>
        /// <remarks>
        /// Purpose: The anonymous share landing (legacy Login/Index decrypted every id of the link and offered sign-up into the link's organisation).
        /// Request Flow: EventShareService.ResolveAsync() -> EventShareRepository.ResolveAsync() -> Donor.usp_EventShare_Manage.
        /// Validation Details: None; ShareTokenDTOValidator ran before the action.
        /// Business Logic: Passes only the hash; no user (the call is anonymous).
        /// Repository Interaction: Donor.usp_EventShare_Manage ActionId 2 (DefaultNumber.Two).
        /// Response Details: The two names, or null.
        /// </remarks>
        /// <param name="tokenHash">The SHA-256 hash of the token.</param>
        /// <returns>The names, or null.</returns>
        public async Task<ShareResolveResult?> ResolveAsync(string tokenHash)
        {
            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.ActionId, (int)DefaultNumber.Two, DbType.Int32);
            parameters.Add(Params.Common.UserId, userContext.UserId, DbType.Int32);
            parameters.Add(Params.EventShare.TokenHash, tokenHash, DbType.AnsiStringFixedLength, size: EventShareLimits.TokenHashLength);
            var names = await dapperHandler.QueryFirstOrDefaultAsync<ShareResolveResult>(StoredProcedure.EventShareManage, parameters, CommandType.StoredProcedure);
            return names;
        }

        /// <summary>
        /// Accepts a link for the caller: the referral and the membership of the event's organisation.
        /// </summary>
        /// <remarks>
        /// Purpose: Accept after sign-in (legacy Donor.DonorRegister and the anonymous save-eventshare-treeview, defects 3 to 7).
        /// Request Flow: EventShareService.AcceptAsync() -> EventShareRepository.AcceptAsync() -> Donor.usp_EventShare_Manage.
        /// Validation Details: None; ShareTokenDTOValidator ran before the action.
        /// Business Logic: Passes the caller and the hash; the procedure writes the referral row and the membership in one transaction.
        /// Repository Interaction: Donor.usp_EventShare_Manage ActionId 3 (DefaultNumber.Three).
        /// Response Details: The outcome row (Outcome, EventId, IsJoined, IsReferred).
        /// </remarks>
        /// <param name="tokenHash">The SHA-256 hash of the token.</param>
        /// <returns>The outcome row.</returns>
        public async Task<ShareAcceptResult> AcceptAsync(string tokenHash)
        {
            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.ActionId, (int)DefaultNumber.Three, DbType.Int32);
            parameters.Add(Params.Common.UserId, userContext.UserId, DbType.Int32);
            parameters.Add(Params.EventShare.TokenHash, tokenHash, DbType.AnsiStringFixedLength, size: EventShareLimits.TokenHashLength);
            var outcome = await dapperHandler.QuerySingleAsync<ShareAcceptResult>(StoredProcedure.EventShareManage, parameters, CommandType.StoredProcedure);
            return outcome;
        }

        #endregion POST Methods
    }
}
