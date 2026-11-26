namespace CatholicConnect.Parish.Infrastructure.Repositories.StoreCatalog
{
    /// <summary>
    /// Dapper (SQL Server) implementation of IStoreCatalogRepository for the Parish microservice.
    /// Infrastructure Responsibility:
    /// - Calls Parish.usp_StoreCatalog_Manage through IDapperHandler with the parish of UserContextData on every action; the procedure returns only the published items of
    ///   the categories in use while the store is enabled, with the quantity and the price only as the store setting allows; only Result DTOs leave this layer.
    /// </summary>
    public class StoreCatalogRepository(IDapperHandler dapperHandler, UserContextData userContext): IStoreCatalogRepository
    {
        #region GET Methods

        /// <summary>
        /// Reads the store banner: the store, its contact, the notice inside its days and the hours.
        /// </summary>
        /// <remarks>
        /// Purpose: The banner of the member page (store name, hours, contact, notice, the "buy in person" note is the page's).
        /// Request Flow: IStoreCatalogService.GetCatalogBannerAsync() -> IStoreCatalogRepository.GetBannerAsync() -> SQL Server.
        /// Validation Details: None.
        /// Business Logic: Answered while the store is not enabled too (IsEnabled false); the location and the contact default to the parish's own.
        /// Repository Interaction: Runs StoredProcedure.StoreCatalogManage with ActionId DefaultNumber.One (banner) through IDapperHandler.QueryMultipleAsync (the store, the hours).
        /// Response Details: The banner with the seven hours, or null when the parish is gone.
        /// </remarks>
        /// <returns>The banner, or null.</returns>
        public async Task<StoreCatalogBannerResult?> GetBannerAsync()
        {
            var banner = await dapperHandler.QueryMultipleAsync(StoredProcedure.StoreCatalogManage, Scope(DefaultNumber.One), async grid =>
            {
                var row = await grid.ReadFirstOrDefaultAsync<StoreCatalogBannerResult>();
                var hours = await grid.ReadAsync<StoreHourResult>();
                row?.Hours = [.. hours];
                return row;
            }, CommandType.StoredProcedure);
            return banner;
        }

        /// <summary>
        /// Reads one page of the published items of the categories in use.
        /// </summary>
        /// <remarks>
        /// Purpose: Fill the member catalogue cards.
        /// Request Flow: IStoreCatalogService.GetCatalogItemsAsync() -> IStoreCatalogRepository.GetListAsync() -> SQL Server.
        /// Validation Details: None; the query DTO was validated before the action ran.
        /// Business Logic: Only published items of a category in use of an enabled store; the category and availability filters, the search, the paging and the sort are
        /// passed as given; the page and the total count come in one round trip.
        /// Repository Interaction: Runs StoredProcedure.StoreCatalogManage with ActionId DefaultNumber.Two (list) through IDapperHandler.QueryMultipleAsync.
        /// Response Details: A PagedResult of StoreCatalogItemResult.
        /// </remarks>
        /// <param name="query">The paging, search, sort values and the filters.</param>
        /// <returns>The page and the total count.</returns>
        public async Task<PagedResult<StoreCatalogItemResult>> GetListAsync(StoreCatalogQueryDTO query)
        {
            ArgumentNullException.ThrowIfNull(query);
            var parameters = Scope(DefaultNumber.Two);
            parameters.Add(Params.Common.CategoryId, query.CategoryId, DbType.Int32);
            parameters.Add(Params.Common.AvailabilityId, query.AvailabilityId, DbType.Byte);
            parameters.Add(Params.Common.PageNumber, query.PageNumber, DbType.Int32);
            parameters.Add(Params.Common.PageSize, query.PageSize, DbType.Int32);
            parameters.Add(Params.Common.Search, query.Search, DbType.String, size: Constant.Paging.MaxSearchLength);
            parameters.Add(Params.Common.SortBy, query.SortBy, DbType.String, size: Constant.Paging.MaxSortByLength);
            parameters.Add(Params.Common.SortDescending, query.SortDescending, DbType.Boolean);
            var page = await dapperHandler.QueryMultipleAsync(StoredProcedure.StoreCatalogManage, parameters, async grid => new PagedResult<StoreCatalogItemResult>
            {
                Items = [.. await grid.ReadAsync<StoreCatalogItemResult>()],
                TotalCount = await grid.ReadSingleAsync<int>(),
                PageNumber = query.PageNumber,
                PageSize = query.PageSize
            }, CommandType.StoredProcedure);
            return page;
        }

        /// <summary>
        /// Reads one published item with its photos.
        /// </summary>
        /// <remarks>
        /// Purpose: The Item Details page.
        /// Request Flow: IStoreCatalogService.GetCatalogItemAsync() -> IStoreCatalogRepository.GetByIdAsync() -> SQL Server.
        /// Validation Details: None.
        /// Business Logic: An item that is not published, is in a category not in use, or belongs to another parish (or a store that is not enabled) has no row.
        /// Repository Interaction: Runs StoredProcedure.StoreCatalogManage with ActionId DefaultNumber.Three (item) through IDapperHandler.QueryMultipleAsync (the item, its photos).
        /// Response Details: The item with its photos, or null.
        /// </remarks>
        /// <param name="id">The item identifier.</param>
        /// <returns>The item, or null.</returns>
        public async Task<StoreCatalogItemDetailResult?> GetByIdAsync(int id)
        {
            var parameters = Scope(DefaultNumber.Three);
            parameters.Add(Params.Common.Id, id, DbType.Int32);
            var item = await dapperHandler.QueryMultipleAsync(StoredProcedure.StoreCatalogManage, parameters, async grid =>
            {
                var row = await grid.ReadFirstOrDefaultAsync<StoreCatalogItemDetailResult>();
                var images = await grid.ReadAsync<StoreCatalogImageResult>();
                row?.Images = [.. images];
                return row;
            }, CommandType.StoredProcedure);
            return item;
        }

        /// <summary>
        /// Reads the featured items and the new arrivals.
        /// </summary>
        /// <remarks>
        /// Purpose: The Featured and New Arrivals rows above the catalogue (the page hides an empty row).
        /// Request Flow: IStoreCatalogService.GetCatalogHighlightsAsync() -> IStoreCatalogRepository.GetHighlightsAsync() -> SQL Server.
        /// Validation Details: None.
        /// Business Logic: At most twelve published items of each kind (two bounded lists).
        /// Repository Interaction: Runs StoredProcedure.StoreCatalogManage with ActionId DefaultNumber.Four (highlights) through IDapperHandler.QueryMultipleAsync.
        /// Response Details: The two lists.
        /// </remarks>
        /// <returns>The two lists.</returns>
        public async Task<StoreCatalogHighlightsResult> GetHighlightsAsync()
        {
            var highlights = await dapperHandler.QueryMultipleAsync(StoredProcedure.StoreCatalogManage, Scope(DefaultNumber.Four), async grid => new StoreCatalogHighlightsResult
            {
                Featured = [.. await grid.ReadAsync<StoreCatalogItemResult>()],
                NewArrivals = [.. await grid.ReadAsync<StoreCatalogItemResult>()]
            }, CommandType.StoredProcedure);
            return highlights;
        }

        /// <summary>
        /// Reads the categories in use that hold a published item, with the counts.
        /// </summary>
        /// <remarks>
        /// Purpose: The category chips of the member catalogue (a short list, unpaged).
        /// Request Flow: IStoreCatalogService.GetCatalogOptionsAsync() -> IStoreCatalogRepository.GetOptionsAsync() -> SQL Server.
        /// Validation Details: None.
        /// Business Logic: Only the categories in use with at least one published item, in display order then by name.
        /// Repository Interaction: Runs StoredProcedure.StoreCatalogManage with ActionId DefaultNumber.Five (options) through IDapperHandler.QueryAsync.
        /// Response Details: The categories.
        /// </remarks>
        /// <returns>The categories.</returns>
        public async Task<List<StoreCatalogCategoryResult>> GetOptionsAsync()
        {
            var rows = await dapperHandler.QueryAsync<StoreCatalogCategoryResult>(StoredProcedure.StoreCatalogManage, Scope(DefaultNumber.Five), CommandType.StoredProcedure);
            return [.. rows];
        }

        /// <summary>
        /// Reads the file names of one photo of a published item.
        /// </summary>
        /// <remarks>
        /// Purpose: Serve a photo to the members; the browser never receives the stored name or a path.
        /// Request Flow: IStoreCatalogService.GetCatalogImageAsync() -> IStoreCatalogRepository.GetImageFileAsync() -> SQL Server.
        /// Validation Details: None.
        /// Business Logic: A photo of an item that is not published, of a category not in use, or of another parish has no row.
        /// Repository Interaction: Runs StoredProcedure.StoreCatalogManage with ActionId DefaultNumber.Six (image file) through IDapperHandler.QueryFirstOrDefaultAsync.
        /// Response Details: The file names, or null.
        /// </remarks>
        /// <param name="itemId">The item.</param>
        /// <param name="imageId">The photo.</param>
        /// <returns>The file names, or null.</returns>
        public async Task<StoreItemFileResult?> GetImageFileAsync(int itemId, int imageId)
        {
            var parameters = Scope(DefaultNumber.Six);
            parameters.Add(Params.Common.Id, itemId, DbType.Int32);
            parameters.Add(Params.Common.ImageId, imageId, DbType.Int32);
            var file = await dapperHandler.QueryFirstOrDefaultAsync<StoreItemFileResult>(StoredProcedure.StoreCatalogManage, parameters, CommandType.StoredProcedure);
            return file;
        }

        #endregion GET Methods

        #region Helpers

        /// <summary>
        /// Starts the parameter set of a call: the action and the parish of the token.
        /// </summary>
        /// <param name="action">The ActionId.</param>
        /// <returns>The parameter set.</returns>
        public DynamicParameters Scope(DefaultNumber action)
        {
            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.ActionId, (int)action, DbType.Int32);
            parameters.Add(Params.Common.ParishId, userContext.ParishId, DbType.Int32);
            return parameters;
        }

        #endregion Helpers
    }
}
