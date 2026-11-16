namespace CatholicConnect.Parish.Infrastructure.Repositories.MyMinistry
{
    /// <summary>
    /// Dapper (SQL Server) implementation of IMyMinistryRepository for the Parish microservice.
    /// Infrastructure Responsibility:
    /// - Calls Parish.usp_MyMinistry_Get through IDapperHandler for the parish and the user of UserContextData (never a value of the request); the procedure
    ///   decides whether a ministry is the user's; only Result DTOs leave this layer.
    /// </summary>
    public class MyMinistryRepository(IDapperHandler dapperHandler, UserContextData userContext): IMyMinistryRepository
    {
        #region GET Methods

        /// <summary>
        /// Reads the cards of the signed-in user's ministries.
        /// </summary>
        /// <remarks>
        /// Purpose: Fill the Groups page.
        /// Request Flow: IMyMinistryService.GetMyMinistriesAsync() -> IMyMinistryRepository.GetListAsync() -> SQL Server.
        /// Validation Details: None.
        /// Business Logic: The ministries of the parish in which the user holds an active member row (as the parishioner the user is, or as a pastor).
        /// Repository Interaction: Runs StoredProcedure.MyMinistryGet with ActionId DefaultNumber.One (the cards) through IDapperHandler.QueryAsync.
        /// Response Details: The cards, by kind and name (a handful, unpaged), each with CanEdit (the user is an active office bearer of it).
        /// </remarks>
        /// <returns>The cards.</returns>
        public async Task<List<MyMinistryCardResult>> GetListAsync()
        {
            var cards = await dapperHandler.QueryAsync<MyMinistryCardResult>(StoredProcedure.MyMinistryGet, Scope(DefaultNumber.One, null), CommandType.StoredProcedure);
            return [.. cards];
        }

        /// <summary>
        /// Reads one of the signed-in user's ministries with its member rows.
        /// </summary>
        /// <remarks>
        /// Purpose: Fill the read-only detail.
        /// Request Flow: IMyMinistryService.GetMyMinistryAsync() -> IMyMinistryRepository.GetByIdAsync() -> SQL Server.
        /// Validation Details: None.
        /// Business Logic: A ministry that is not the user's returns no result set.
        /// Repository Interaction: Runs StoredProcedure.MyMinistryGet with ActionId DefaultNumber.Two through IDapperHandler.QueryMultipleAsync.
        /// Response Details: The ministry with CanEdit and its member rows, or null.
        /// </remarks>
        /// <param name="id">The ministry identifier.</param>
        /// <returns>The ministry, or null.</returns>
        public async Task<MyMinistryResult?> GetByIdAsync(int id)
        {
            var ministry = await dapperHandler.QueryMultipleAsync(StoredProcedure.MyMinistryGet, Scope(DefaultNumber.Two, id), async grid =>
            {
                if (grid.IsConsumed)
                {
                    return null;
                }

                var row = await grid.ReadFirstOrDefaultAsync<MyMinistryResult>();
                row?.Members = [.. await grid.ReadAsync<MyMinistryMemberResult>()];
                return row;
            }, CommandType.StoredProcedure);
            return ministry;
        }

        /// <summary>
        /// Reads one page of the activities of one of the signed-in user's ministries.
        /// </summary>
        /// <remarks>
        /// Purpose: Fill the Activities grid of the detail.
        /// Request Flow: IMyMinistryService.GetActivitiesAsync() -> IMyMinistryRepository.GetActivitiesAsync() -> SQL Server.
        /// Validation Details: None; the query DTO was validated before the action ran.
        /// Business Logic: A ministry that is not the user's has an empty page; the page and the total count come in one round trip.
        /// Repository Interaction: Runs StoredProcedure.MyMinistryGet with ActionId DefaultNumber.Three through IDapperHandler.QueryMultipleAsync.
        /// Response Details: A PagedResult of MyMinistryActivityResult.
        /// </remarks>
        /// <param name="query">The ministry, the paging, search and sort values.</param>
        /// <returns>The page and the total count.</returns>
        public async Task<PagedResult<MyMinistryActivityResult>> GetActivitiesAsync(MyMinistryQueryDTO query)
        {
            ArgumentNullException.ThrowIfNull(query);
            var parameters = Paged(DefaultNumber.Three, query);
            var page = await dapperHandler.QueryMultipleAsync(StoredProcedure.MyMinistryGet, parameters, async grid => new PagedResult<MyMinistryActivityResult>
            {
                Items = [.. await grid.ReadAsync<MyMinistryActivityResult>()],
                TotalCount = await grid.ReadSingleAsync<int>(),
                PageNumber = query.PageNumber,
                PageSize = query.PageSize
            }, CommandType.StoredProcedure);
            return page;
        }

        /// <summary>
        /// Reads one page of the meetings of one of the signed-in user's ministries.
        /// </summary>
        /// <remarks>
        /// Purpose: Fill the Minutes Of Meeting grid of the detail.
        /// Request Flow: IMyMinistryService.GetMeetingsAsync() -> IMyMinistryRepository.GetMeetingsAsync() -> SQL Server.
        /// Validation Details: None; the query DTO was validated before the action ran.
        /// Business Logic: A ministry that is not the user's has an empty page; the page and the total count come in one round trip.
        /// Repository Interaction: Runs StoredProcedure.MyMinistryGet with ActionId DefaultNumber.Four through IDapperHandler.QueryMultipleAsync.
        /// Response Details: A PagedResult of MeetingBaseResult.
        /// </remarks>
        /// <param name="query">The ministry, the paging, search and sort values.</param>
        /// <returns>The page and the total count.</returns>
        public async Task<PagedResult<MeetingBaseResult>> GetMeetingsAsync(MyMinistryQueryDTO query)
        {
            ArgumentNullException.ThrowIfNull(query);
            var parameters = Paged(DefaultNumber.Four, query);
            var page = await dapperHandler.QueryMultipleAsync(StoredProcedure.MyMinistryGet, parameters, async grid => new PagedResult<MeetingBaseResult>
            {
                Items = [.. await grid.ReadAsync<MeetingBaseResult>()],
                TotalCount = await grid.ReadSingleAsync<int>(),
                PageNumber = query.PageNumber,
                PageSize = query.PageSize
            }, CommandType.StoredProcedure);
            return page;
        }

        /// <summary>
        /// Reads one meeting of one of the signed-in user's ministries with its action items and attachments.
        /// </summary>
        /// <remarks>
        /// Purpose: Fill the read-only meeting page of the detail.
        /// Request Flow: IMyMinistryService.GetMeetingAsync() -> IMyMinistryRepository.GetMeetingAsync() -> SQL Server.
        /// Validation Details: None.
        /// Business Logic: A meeting of a ministry that is not the user's (or not of that ministry) returns no result set.
        /// Repository Interaction: Runs StoredProcedure.MyMinistryGet with ActionId DefaultNumber.Five through IDapperHandler.QueryMultipleAsync.
        /// Response Details: The meeting, or null.
        /// </remarks>
        /// <param name="ministryId">The ministry.</param>
        /// <param name="meetingId">The meeting.</param>
        /// <returns>The meeting, or null.</returns>
        public async Task<MeetingResult?> GetMeetingAsync(int ministryId, int meetingId)
        {
            var parameters = Scope(DefaultNumber.Five, ministryId);
            parameters.Add(Params.MyMinistry.MeetingId, meetingId, DbType.Int32);
            var meeting = await dapperHandler.QueryMultipleAsync(StoredProcedure.MyMinistryGet, parameters, async grid =>
            {
                if (grid.IsConsumed)
                {
                    return null;
                }

                var row = await grid.ReadFirstOrDefaultAsync<MeetingResult>();
                row?.ActionItems = [.. await grid.ReadAsync<MeetingActionItemResult>()];
                row?.Attachments = [.. await grid.ReadAsync<MeetingAttachmentResult>()];
                return row;
            }, CommandType.StoredProcedure);
            return meeting;
        }

        /// <summary>
        /// Reads the file names of one attachment of a meeting of one of the signed-in user's ministries.
        /// </summary>
        /// <remarks>
        /// Purpose: Serve an attachment to a member; the browser never receives the stored name or a path.
        /// Request Flow: IMyMinistryService.GetAttachmentAsync() -> IMyMinistryRepository.GetAttachmentFileAsync() -> SQL Server.
        /// Validation Details: None.
        /// Business Logic: An attachment of another meeting or ministry, or of a ministry that is not the user's, has no row.
        /// Repository Interaction: Runs StoredProcedure.MyMinistryGet with ActionId DefaultNumber.Six through IDapperHandler.QueryFirstOrDefaultAsync.
        /// Response Details: The file names, or null.
        /// </remarks>
        /// <param name="ministryId">The ministry.</param>
        /// <param name="meetingId">The meeting.</param>
        /// <param name="attachmentId">The attachment.</param>
        /// <returns>The file names, or null.</returns>
        public async Task<MeetingAttachmentFileResult?> GetAttachmentFileAsync(int ministryId, int meetingId, int attachmentId)
        {
            var parameters = Scope(DefaultNumber.Six, ministryId);
            parameters.Add(Params.MyMinistry.MeetingId, meetingId, DbType.Int32);
            parameters.Add(Params.Meeting.AttachmentId, attachmentId, DbType.Int32);
            var file = await dapperHandler.QueryFirstOrDefaultAsync<MeetingAttachmentFileResult>(StoredProcedure.MyMinistryGet, parameters, CommandType.StoredProcedure);
            return file;
        }

        /// <summary>
        /// Reads the edit right of Groups for a ministry, or for the ministry of a member row.
        /// </summary>
        /// <remarks>
        /// Purpose: Decide whether the signed-in user may change a ministry from Groups (P64), and of which kind it is, before every change and edit read.
        /// Request Flow: IMyMinistryService (the edit methods) -> IMyMinistryRepository.GetEditRightAsync() -> SQL Server.
        /// Validation Details: None.
        /// Business Logic: The procedure answers the ministry and its kind only when the user (as the parishioner the user is, or as a pastor) holds an active
        /// member row of that live ministry of the parish with a management role other than Member; @Id wins over @MinistryMemberId.
        /// Repository Interaction: Runs StoredProcedure.MyMinistryGet with ActionId DefaultNumber.Seven through IDapperHandler.QueryFirstOrDefaultAsync.
        /// Response Details: The ministry and its kind, or null.
        /// </remarks>
        /// <param name="ministryId">The ministry, or null when the member row names it.</param>
        /// <param name="ministryMemberId">The member row whose ministry is meant, or null when the ministry is given.</param>
        /// <returns>The ministry and its kind, or null.</returns>
        public async Task<MyMinistryEditRightResult?> GetEditRightAsync(int? ministryId, int? ministryMemberId)
        {
            var parameters = Scope(DefaultNumber.Seven, ministryId);
            parameters.Add(Params.MyMinistry.MinistryMemberId, ministryMemberId, DbType.Int32);
            var right = await dapperHandler.QueryFirstOrDefaultAsync<MyMinistryEditRightResult>(StoredProcedure.MyMinistryGet, parameters, CommandType.StoredProcedure);
            return right;
        }

        #endregion GET Methods

        #region Helpers

        /// <summary>
        /// Starts the parameter set of a call: the action, the parish and the user of the token, and the ministry when there is one.
        /// </summary>
        /// <param name="action">The ActionId.</param>
        /// <param name="ministryId">The ministry, or null for the cards.</param>
        /// <returns>The parameter set.</returns>
        public DynamicParameters Scope(DefaultNumber action, int? ministryId)
        {
            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.ActionId, (int)action, DbType.Int32);
            parameters.Add(Params.Common.ParishId, userContext.ParishId, DbType.Int32);
            parameters.Add(Params.Authentication.UserId, userContext.UserId, DbType.Int32);
            parameters.Add(Params.Common.Id, ministryId, DbType.Int32);
            return parameters;
        }

        /// <summary>
        /// Starts the parameter set of a paged read: the scope of the ministry and the paging, search and sort values.
        /// </summary>
        /// <param name="action">The ActionId.</param>
        /// <param name="query">The ministry, the paging, search and sort values.</param>
        /// <returns>The parameter set.</returns>
        public DynamicParameters Paged(DefaultNumber action, MyMinistryQueryDTO query)
        {
            ArgumentNullException.ThrowIfNull(query);
            var parameters = Scope(action, query.Id);
            parameters.Add(Params.Common.PageNumber, query.PageNumber, DbType.Int32);
            parameters.Add(Params.Common.PageSize, query.PageSize, DbType.Int32);
            parameters.Add(Params.Common.Search, query.Search, DbType.String, size: Constant.Paging.MaxSearchLength);
            parameters.Add(Params.Common.SortBy, query.SortBy, DbType.String, size: Constant.Paging.MaxSortByLength);
            parameters.Add(Params.Common.SortDescending, query.SortDescending, DbType.Boolean);
            return parameters;
        }

        #endregion Helpers
    }
}
