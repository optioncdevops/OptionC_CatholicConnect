namespace CatholicConnect.Donor.Infrastructure.Repositories.Wishlist
{
    /// <summary>
    /// Dapper (SQL Server) implementation of IWishlistRepository for the Donor microservice.
    /// Infrastructure Responsibility:
    /// - Runs Donor.usp_Wishlist_Manage through IDapperHandler with the names of Params. Every call passes @UserId = UserContextData.UserId (the
    ///   donor); no donor id comes from the body or the query (legacy defect 4), and no SQL text is built here (legacy defect 17).
    /// </summary>
    public class WishlistRepository(IDapperHandler dapperHandler, UserContextData userContext): IWishlistRepository
    {
        #region GET Methods

        /// <summary>
        /// Returns one page of the caller's wishlist with the joined groups.
        /// </summary>
        /// <remarks>
        /// Purpose: My Wishlist (legacy donor-wishlist with the donor from the browser).
        /// Request Flow: WishlistService -> WishlistRepository.GetListAsync() -> Donor.usp_Wishlist_Manage.
        /// Validation Details: None; WishlistQueryDTOValidator ran before the action.
        /// Business Logic: Passes the caller, the search, paging and sort; result set 1 the page, 2 the count, 3 the joined groups.
        /// Repository Interaction: Donor.usp_Wishlist_Manage ActionId 3 (DefaultNumber.Three) through IDapperHandler.QueryMultipleAsync.
        /// Response Details: A WishlistPagedResult.
        /// </remarks>
        /// <param name="query">Paging, search and sort.</param>
        /// <returns>The page.</returns>
        public async Task<WishlistPagedResult> GetListAsync(WishlistQueryDTO query)
        {
            ArgumentNullException.ThrowIfNull(query);
            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.ActionId, (int)DefaultNumber.Three, DbType.Int32);
            parameters.Add(Params.Common.UserId, userContext.UserId, DbType.Int32);
            parameters.Add(Params.Common.PageNumber, query.PageNumber, DbType.Int32);
            parameters.Add(Params.Common.PageSize, query.PageSize, DbType.Int32);
            parameters.Add(Params.Common.Search, string.IsNullOrWhiteSpace(query.Search) ? null : query.Search.Trim(), DbType.AnsiString, size: Constant.Paging.MaxSearchLength);
            parameters.Add(Params.Common.SortBy, query.SortBy, DbType.AnsiString, size: Constant.Paging.MaxSortByLength);
            parameters.Add(Params.Common.SortDescending, query.SortDescending, DbType.Boolean);
            var page = await dapperHandler.QueryMultipleAsync(StoredProcedure.WishlistManage, parameters, async grid =>
            {
                List<WishlistItemResult> items = [.. await grid.ReadAsync<WishlistItemResult>()];
                int total = await grid.ReadSingleAsync<int>();
                List<PledgeFormGroupResult> groups = [.. await grid.ReadAsync<PledgeFormGroupResult>()];
                return new WishlistPagedResult { Items = items, TotalCount = total, PageNumber = query.PageNumber, PageSize = query.PageSize, Groups = groups };
            }, CommandType.StoredProcedure);
            return page;
        }

        /// <summary>
        /// Returns the number of listed rows of the caller.
        /// </summary>
        /// <remarks>
        /// Purpose: The dashboard's "events in your wishlist" check (legacy check-wishlist-exists, inline SQL with the donor from the browser).
        /// Request Flow: WishlistService -> WishlistRepository.GetCountAsync() -> Donor.usp_Wishlist_Manage.
        /// Validation Details: None.
        /// Business Logic: Passes the caller.
        /// Repository Interaction: Donor.usp_Wishlist_Manage ActionId 4 (DefaultNumber.Four).
        /// Response Details: The count.
        /// </remarks>
        /// <returns>The count.</returns>
        public async Task<WishlistCountResult> GetCountAsync()
        {
            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.ActionId, (int)DefaultNumber.Four, DbType.Int32);
            parameters.Add(Params.Common.UserId, userContext.UserId, DbType.Int32);
            var count = await dapperHandler.QuerySingleAsync<WishlistCountResult>(StoredProcedure.WishlistManage, parameters, CommandType.StoredProcedure);
            return count;
        }

        #endregion GET Methods

        #region POST Methods

        /// <summary>
        /// Adds an event to the caller's wishlist.
        /// </summary>
        /// <remarks>
        /// Purpose: The event card's Interested (legacy AddWishList, a GET with the donor from the browser).
        /// Request Flow: WishlistService -> WishlistRepository.AddAsync() -> Donor.usp_Wishlist_Manage.
        /// Validation Details: None; WishlistAddDTOValidator ran before the action.
        /// Business Logic: Passes the caller and the event; the procedure checks the event, restores a removed row or answers AlreadyAdded.
        /// Repository Interaction: Donor.usp_Wishlist_Manage ActionId 1 (DefaultNumber.One).
        /// Response Details: The outcome row (Outcome, WishlistId, EventId).
        /// </remarks>
        /// <param name="input">The event.</param>
        /// <returns>The outcome row.</returns>
        public async Task<WishlistSaveResult> AddAsync(WishlistAddDTO input)
        {
            ArgumentNullException.ThrowIfNull(input);
            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.ActionId, (int)DefaultNumber.One, DbType.Int32);
            parameters.Add(Params.Common.UserId, userContext.UserId, DbType.Int32);
            parameters.Add(Params.Common.EventId, input.EventId, DbType.Int32);
            var outcome = await dapperHandler.QuerySingleAsync<WishlistSaveResult>(StoredProcedure.WishlistManage, parameters, CommandType.StoredProcedure);
            return outcome;
        }

        #endregion POST Methods

        #region DELETE Methods

        /// <summary>
        /// Removes a listed row of the caller.
        /// </summary>
        /// <remarks>
        /// Purpose: Remove on My Wishlist (legacy remove-donor-wishlist: inline SQL by concatenation and no owner check, defect 17).
        /// Request Flow: WishlistService -> WishlistRepository.RemoveAsync() -> Donor.usp_Wishlist_Manage.
        /// Validation Details: None; WishlistKeyDTOValidator ran before the action.
        /// Business Logic: Passes the caller and the row; only a listed row of the caller is marked removed.
        /// Repository Interaction: Donor.usp_Wishlist_Manage ActionId 2 (DefaultNumber.Two).
        /// Response Details: The outcome row (Outcome, WishlistId, EventId).
        /// </remarks>
        /// <param name="key">The wishlist row.</param>
        /// <returns>The outcome row.</returns>
        public async Task<WishlistSaveResult> RemoveAsync(WishlistKeyDTO key)
        {
            ArgumentNullException.ThrowIfNull(key);
            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.ActionId, (int)DefaultNumber.Two, DbType.Int32);
            parameters.Add(Params.Common.UserId, userContext.UserId, DbType.Int32);
            parameters.Add(Params.Wishlist.WishlistId, key.WishlistId, DbType.Int32);
            var outcome = await dapperHandler.QuerySingleAsync<WishlistSaveResult>(StoredProcedure.WishlistManage, parameters, CommandType.StoredProcedure);
            return outcome;
        }

        #endregion DELETE Methods
    }
}
