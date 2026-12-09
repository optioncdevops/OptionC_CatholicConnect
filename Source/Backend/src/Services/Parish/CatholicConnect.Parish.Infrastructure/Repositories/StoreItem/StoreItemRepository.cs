namespace CatholicConnect.Parish.Infrastructure.Repositories.StoreItem
{
    /// <summary>
    /// Dapper (SQL Server) implementation of IStoreItemRepository for the Parish microservice.
    /// Infrastructure Responsibility:
    /// - Calls Parish.usp_StoreItem_Manage through IDapperHandler with the parish and the user of UserContextData on every action (the procedure scopes every row
    ///   to the parish and writes the history); the photo file names come from the service, which stored the files; only Result DTOs leave this layer.
    /// </summary>
    public class StoreItemRepository(IDapperHandler dapperHandler, UserContextData userContext): IStoreItemRepository
    {
        #region GET Methods

        /// <summary>
        /// Reads one item of the parish with its photos.
        /// </summary>
        /// <remarks>
        /// Purpose: Fill the item form and the staff view.
        /// Request Flow: IStoreItemService.GetStoreItemAsync() -> IStoreItemRepository.GetByIdAsync() -> SQL Server.
        /// Validation Details: None.
        /// Business Logic: An item of another parish, or a deleted one, has no row.
        /// Repository Interaction: Runs StoredProcedure.StoreItemManage with ActionId DefaultNumber.Four (get by id) through IDapperHandler.QueryMultipleAsync (the item, its photos).
        /// Response Details: The item with its photos, or null.
        /// </remarks>
        /// <param name="id">The item identifier.</param>
        /// <returns>The item, or null.</returns>
        public async Task<StoreItemResult?> GetByIdAsync(int id)
        {
            var parameters = Scope(DefaultNumber.Four);
            parameters.Add(Params.Common.Id, id, DbType.Int32);
            var item = await dapperHandler.QueryMultipleAsync(StoredProcedure.StoreItemManage, parameters, async grid =>
            {
                var row = await grid.ReadFirstOrDefaultAsync<StoreItemResult>();
                var images = await grid.ReadAsync<StoreItemImageResult>();
                row?.Images = [.. images];
                return row;
            }, CommandType.StoredProcedure);
            return item;
        }

        /// <summary>
        /// Reads one page of the items of the parish.
        /// </summary>
        /// <remarks>
        /// Purpose: Fill the Items tab, the print and the export.
        /// Request Flow: IStoreItemService.GetStoreItemsAsync() -> IStoreItemRepository.GetListAsync() -> SQL Server.
        /// Validation Details: None; the query DTO was validated before the action ran.
        /// Business Logic: Every item but the archived ones unless a publish status is given; the category, availability, featured and stale filters, the search, the
        /// paging and the sort are passed as given; the page and the total count come in one round trip.
        /// Repository Interaction: Runs StoredProcedure.StoreItemManage with ActionId DefaultNumber.Five (list) through IDapperHandler.QueryMultipleAsync.
        /// Response Details: A PagedResult of StoreItemListResult.
        /// </remarks>
        /// <param name="query">The paging, search, sort values and the filters.</param>
        /// <returns>The page and the total count.</returns>
        public async Task<PagedResult<StoreItemListResult>> GetListAsync(StoreItemQueryDTO query)
        {
            ArgumentNullException.ThrowIfNull(query);
            var parameters = Scope(DefaultNumber.Five);
            parameters.Add(Params.Common.CategoryId, query.CategoryId, DbType.Int32);
            parameters.Add(Params.Common.AvailabilityId, query.AvailabilityId, DbType.Byte);
            parameters.Add(Params.StoreItem.PublishStatus, query.PublishStatus, DbType.Byte);
            parameters.Add(Params.StoreItem.FeaturedOnly, query.FeaturedOnly, DbType.Boolean);
            parameters.Add(Params.StoreItem.StaleOnly, query.StaleOnly, DbType.Boolean);
            parameters.Add(Params.Common.PageNumber, query.PageNumber, DbType.Int32);
            parameters.Add(Params.Common.PageSize, query.PageSize, DbType.Int32);
            parameters.Add(Params.Common.Search, query.Search, DbType.String, size: Constant.Paging.MaxSearchLength);
            parameters.Add(Params.Common.SortBy, query.SortBy, DbType.String, size: Constant.Paging.MaxSortByLength);
            parameters.Add(Params.Common.SortDescending, query.SortDescending, DbType.Boolean);
            var page = await dapperHandler.QueryMultipleAsync(StoredProcedure.StoreItemManage, parameters, async grid => new PagedResult<StoreItemListResult>
            {
                Items = [.. await grid.ReadAsync<StoreItemListResult>()],
                TotalCount = await grid.ReadSingleAsync<int>(),
                PageNumber = query.PageNumber,
                PageSize = query.PageSize
            }, CommandType.StoredProcedure);
            return page;
        }

        /// <summary>
        /// Reads the lists of the item form and the filters of the grid.
        /// </summary>
        /// <remarks>
        /// Purpose: Fill the Category, Unit, Publish Status and Availability selects (four short lists, unpaged).
        /// Request Flow: IStoreItemService.GetStoreItemOptionsAsync() -> IStoreItemRepository.GetOptionsAsync() -> SQL Server.
        /// Validation Details: None.
        /// Business Logic: The categories in use of the parish, the five units, the four publish statuses and the three availabilities.
        /// Repository Interaction: Runs StoredProcedure.StoreItemManage with ActionId DefaultNumber.Six (options) through IDapperHandler.QueryMultipleAsync.
        /// Response Details: The four lists.
        /// </remarks>
        /// <returns>The lists.</returns>
        public async Task<StoreItemOptionsResult> GetOptionsAsync()
        {
            var options = await dapperHandler.QueryMultipleAsync(StoredProcedure.StoreItemManage, Scope(DefaultNumber.Six), async grid => new StoreItemOptionsResult
            {
                Categories = [.. await grid.ReadAsync<LookupResult>()],
                Units = [.. await grid.ReadAsync<LookupResult>()],
                PublishStatuses = [.. await grid.ReadAsync<LookupResult>()],
                Availabilities = [.. await grid.ReadAsync<LookupResult>()]
            }, CommandType.StoredProcedure);
            return options;
        }

        /// <summary>
        /// Reads the figures of the Virtual Store dashboard of the parish.
        /// </summary>
        /// <remarks>
        /// Purpose: Fill the Virtual Store tab of the staff view: the six count cards, the availability chart, Items by Category and Recently Updated Items.
        /// Request Flow: IStoreItemService.GetStoreItemOverviewAsync() -> IStoreItemRepository.GetOverviewAsync() -> SQL Server.
        /// Validation Details: None.
        /// Business Logic: Only the parish of the token; the counts of the live items by publish status and, over the published items, by availability; the price flags
        /// of the store; the categories with the most items (at most 10); the ten items last changed.
        /// Repository Interaction: Runs StoredProcedure.StoreItemOverview (a single-purpose procedure, no ActionId) through IDapperHandler.QueryMultipleAsync (the counts, the
        /// price flags, the categories, the recent items).
        /// Response Details: The dashboard figures.
        /// </remarks>
        /// <returns>The dashboard figures.</returns>
        public async Task<StoreOverviewResult> GetOverviewAsync()
        {
            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.ParishId, userContext.ParishId, DbType.Int32);
            var overview = await dapperHandler.QueryMultipleAsync(StoredProcedure.StoreItemOverview, parameters, async grid =>
            {
                var row = await grid.ReadSingleAsync<StoreOverviewResult>();
                var flags = await grid.ReadFirstOrDefaultAsync<StoreOverviewFlagsResult>();
                row.ShowPrices = flags?.ShowPrices ?? false;
                row.Currency = flags?.Currency;
                row.Categories = [.. await grid.ReadAsync<StoreOverviewCategoryResult>()];
                row.RecentItems = [.. await grid.ReadAsync<StoreOverviewItemResult>()];
                return row;
            }, CommandType.StoredProcedure);
            return overview;
        }

        /// <summary>
        /// Reads the file names of one photo of an item of the parish.
        /// </summary>
        /// <remarks>
        /// Purpose: Serve a photo to the staff; the browser never receives the stored name or a path.
        /// Request Flow: IStoreItemService.GetStoreItemImageAsync() -> IStoreItemRepository.GetImageFileAsync() -> SQL Server.
        /// Validation Details: None.
        /// Business Logic: A photo of another item, of another parish or of a deleted item has no row; any publish status.
        /// Repository Interaction: Runs StoredProcedure.StoreItemManage with ActionId DefaultNumber.Thirteen (image file) through IDapperHandler.QueryFirstOrDefaultAsync.
        /// Response Details: The file names, or null.
        /// </remarks>
        /// <param name="itemId">The item.</param>
        /// <param name="imageId">The photo.</param>
        /// <returns>The file names, or null.</returns>
        public async Task<StoreItemFileResult?> GetImageFileAsync(int itemId, int imageId)
        {
            var parameters = Scope(DefaultNumber.Thirteen);
            parameters.Add(Params.Common.Id, itemId, DbType.Int32);
            parameters.Add(Params.Common.ImageId, imageId, DbType.Int32);
            var file = await dapperHandler.QueryFirstOrDefaultAsync<StoreItemFileResult>(StoredProcedure.StoreItemManage, parameters, CommandType.StoredProcedure);
            return file;
        }

        /// <summary>
        /// Reads the last 20 changes of an item of the parish.
        /// </summary>
        /// <remarks>
        /// Purpose: Fill the History panel of the item form.
        /// Request Flow: IStoreItemService.GetStoreItemHistoryAsync() -> IStoreItemRepository.GetHistoryAsync() -> SQL Server.
        /// Validation Details: None.
        /// Business Logic: The created, quantity and publish status changes with the user and the reason, the latest first (a bounded list of 20 rows).
        /// Repository Interaction: Runs StoredProcedure.StoreItemManage with ActionId DefaultNumber.Fourteen (history) through IDapperHandler.QueryAsync.
        /// Response Details: The changes.
        /// </remarks>
        /// <param name="itemId">The item.</param>
        /// <returns>The changes, the latest first.</returns>
        public async Task<List<StoreItemHistoryResult>> GetHistoryAsync(int itemId)
        {
            var parameters = Scope(DefaultNumber.Fourteen);
            parameters.Add(Params.Common.Id, itemId, DbType.Int32);
            var rows = await dapperHandler.QueryAsync<StoreItemHistoryResult>(StoredProcedure.StoreItemManage, parameters, CommandType.StoredProcedure);
            return [.. rows];
        }

        #endregion GET Methods

        #region POST Methods

        /// <summary>
        /// Adds an item to the signed-in user's parish.
        /// </summary>
        /// <remarks>
        /// Purpose: Save the add form ("Save" as a Draft, "Save And Publish" as Published).
        /// Request Flow: IStoreItemService.AddStoreItemAsync() -> IStoreItemRepository.AddAsync() -> SQL Server.
        /// Validation Details: Parameter mapping only.
        /// Business Logic: Passes the parish and UserContextData.UserId (CreatedBy); the procedure checks the category, the unit, the quantity, the name in the category
        /// and the code in the parish, and writes the item and its first history row in one transaction.
        /// Repository Interaction: Runs StoredProcedure.StoreItemManage with ActionId DefaultNumber.One (insert) through IDapperHandler.QuerySingleAsync.
        /// Response Details: The outcome row: the new identifier, or a StoreSaveStatus.
        /// </remarks>
        /// <param name="input">The form.</param>
        /// <returns>The outcome.</returns>
        public async Task<StoreOutcomeResult> AddAsync(StoreItemDTO input)
        {
            ArgumentNullException.ThrowIfNull(input);
            var parameters = Scope(DefaultNumber.One);
            AddItemParameters(parameters, input);
            parameters.Add(Params.StoreItem.PublishStatus, input.PublishAfterSave ? StoreLimits.PublishStatusPublished : StoreLimits.PublishStatusDraft, DbType.Byte);
            var outcome = await dapperHandler.QuerySingleAsync<StoreOutcomeResult>(StoredProcedure.StoreItemManage, parameters, CommandType.StoredProcedure);
            return outcome;
        }

        /// <summary>
        /// Records a stored photo of an item of the parish.
        /// </summary>
        /// <remarks>
        /// Purpose: The photo upload of an item, after the service stored the file.
        /// Request Flow: IStoreItemService.AddStoreItemImageAsync() -> IStoreItemRepository.AddImageAsync() -> SQL Server.
        /// Validation Details: Parameter mapping only.
        /// Business Logic: Passes the parish and UserContextData.UserId; the procedure checks the item and the count of photos under a lock; the first photo is the main one.
        /// Repository Interaction: Runs StoredProcedure.StoreItemManage with ActionId DefaultNumber.Ten (add image) through IDapperHandler.QuerySingleAsync.
        /// Response Details: The outcome row: the new photo identifier, or a StoreSaveStatus.
        /// </remarks>
        /// <param name="input">The item, the file names and the size.</param>
        /// <returns>The outcome.</returns>
        public async Task<StoreOutcomeResult> AddImageAsync(StoreItemImageSaveDTO input)
        {
            ArgumentNullException.ThrowIfNull(input);
            var parameters = Scope(DefaultNumber.Ten);
            parameters.Add(Params.Common.Id, input.ItemId, DbType.Int32);
            parameters.Add(Params.StoreItem.OriginalFileName, input.OriginalFileName, DbType.String, size: StoreLimits.OriginalFileNameMaxLength);
            parameters.Add(Params.StoreItem.StoredFileName, input.StoredFileName, DbType.String, size: StoreLimits.StoredFileNameMaxLength);
            parameters.Add(Params.StoreItem.SizeBytes, input.SizeBytes, DbType.Int32);
            var outcome = await dapperHandler.QuerySingleAsync<StoreOutcomeResult>(StoredProcedure.StoreItemManage, parameters, CommandType.StoredProcedure);
            return outcome;
        }

        #endregion POST Methods

        #region PUT Methods

        /// <summary>
        /// Updates an item of the signed-in user's parish.
        /// </summary>
        /// <remarks>
        /// Purpose: Save the edit form.
        /// Request Flow: IStoreItemService.UpdateStoreItemAsync() -> IStoreItemRepository.UpdateAsync() -> SQL Server.
        /// Validation Details: Parameter mapping only.
        /// Business Logic: Passes the parish, UserContextData.UserId (UpdatedBy, set only when a value changed) and the row version the form read; the procedure refuses an
        /// archived item and an item someone else changed, and writes a history row when the quantity changed.
        /// Repository Interaction: Runs StoredProcedure.StoreItemManage with ActionId DefaultNumber.Two (update) through IDapperHandler.QuerySingleAsync.
        /// Response Details: The outcome row: 1, or a StoreSaveStatus.
        /// </remarks>
        /// <param name="input">The form with the identifier and the row version.</param>
        /// <returns>The outcome.</returns>
        public async Task<StoreOutcomeResult> UpdateAsync(StoreItemUpdateDTO input)
        {
            ArgumentNullException.ThrowIfNull(input);
            var parameters = Scope(DefaultNumber.Two);
            parameters.Add(Params.Common.Id, input.Id, DbType.Int32);
            AddItemParameters(parameters, input);
            parameters.Add(Params.StoreItem.RowVersion, input.RowVersion, DbType.Int64);
            var outcome = await dapperHandler.QuerySingleAsync<StoreOutcomeResult>(StoredProcedure.StoreItemManage, parameters, CommandType.StoredProcedure);
            return outcome;
        }

        /// <summary>
        /// Changes the publish status or the Featured flag of one or many items.
        /// </summary>
        /// <remarks>
        /// Purpose: Publish, Unpublish, Archive, Restore, Feature and Unfeature, for one item or the ticked items.
        /// Request Flow: IStoreItemService.UpdateStoreItemStatusAsync() -> IStoreItemRepository.UpdateStatusAsync() -> SQL Server.
        /// Validation Details: Parameter mapping only.
        /// Business Logic: Passes the parish, UserContextData.UserId and the items as Parish.StoreIdType; the procedure changes only the items whose state fits the
        /// operation (Publish needs a category in use) and writes a history row for each publish status change.
        /// Repository Interaction: Runs StoredProcedure.StoreItemManage with ActionId DefaultNumber.Seven (status) through IDapperHandler.QuerySingleAsync.
        /// Response Details: The outcome row: the number of items changed, or (for one item that did not change) a StoreSaveStatus.
        /// </remarks>
        /// <param name="input">The items and the operation.</param>
        /// <returns>The outcome.</returns>
        public async Task<StoreOutcomeResult> UpdateStatusAsync(StoreItemStatusDTO input)
        {
            ArgumentNullException.ThrowIfNull(input);
            using var ids = ToIdTable(input.Ids);
            var parameters = Scope(DefaultNumber.Seven);
            parameters.Add(Params.StoreItem.Operation, input.Operation, DbType.Byte);
            parameters.Add(Params.StoreItem.Ids, ids.AsTableValuedParameter(StoredProcedure.StoreIdType));
            var outcome = await dapperHandler.QuerySingleAsync<StoreOutcomeResult>(StoredProcedure.StoreItemManage, parameters, CommandType.StoredProcedure);
            return outcome;
        }

        /// <summary>
        /// Sets or adjusts the quantity of one item.
        /// </summary>
        /// <remarks>
        /// Purpose: The Update Quantity box of the Items tab (a new number, or add or take away, with a reason).
        /// Request Flow: IStoreItemService.UpdateStoreItemQuantityAsync() -> IStoreItemRepository.UpdateQuantityAsync() -> SQL Server.
        /// Validation Details: Parameter mapping only.
        /// Business Logic: Passes the parish and UserContextData.UserId; the procedure refuses an archived item and a result outside 0 to 99,999, and writes the history
        /// row with the reason.
        /// Repository Interaction: Runs StoredProcedure.StoreItemManage with ActionId DefaultNumber.Eight (quantity) through IDapperHandler.QuerySingleAsync.
        /// Response Details: The outcome row: 1, or a StoreSaveStatus.
        /// </remarks>
        /// <param name="input">The item, the quantity and the reason.</param>
        /// <returns>The outcome.</returns>
        public async Task<StoreOutcomeResult> UpdateQuantityAsync(StoreItemQuantityDTO input)
        {
            ArgumentNullException.ThrowIfNull(input);
            var parameters = Scope(DefaultNumber.Eight);
            parameters.Add(Params.Common.Id, input.Id, DbType.Int32);
            parameters.Add(Params.StoreItem.Quantity, input.Quantity, DbType.Int32);
            parameters.Add(Params.StoreItem.IsAdjustment, input.IsAdjustment, DbType.Boolean);
            parameters.Add(Params.StoreItem.Reason, input.Reason, DbType.String, size: StoreLimits.ReasonMaxLength);
            var outcome = await dapperHandler.QuerySingleAsync<StoreOutcomeResult>(StoredProcedure.StoreItemManage, parameters, CommandType.StoredProcedure);
            return outcome;
        }

        /// <summary>
        /// Sets the quantity of many items in one transaction.
        /// </summary>
        /// <remarks>
        /// Purpose: Save the quantity grid.
        /// Request Flow: IStoreItemService.UpdateStoreItemQuantitiesAsync() -> IStoreItemRepository.UpdateQuantitiesAsync() -> SQL Server.
        /// Validation Details: Parameter mapping only.
        /// Business Logic: Passes the parish and UserContextData.UserId and the rows as Parish.StoreQuantityType; the procedure skips archived items and items that do not
        /// change, refuses a quantity outside 0 to 99,999 and writes one history row for each changed item.
        /// Repository Interaction: Runs StoredProcedure.StoreItemManage with ActionId DefaultNumber.Nine (quantity grid) through IDapperHandler.QuerySingleAsync.
        /// Response Details: The outcome row: the number of items changed, or a StoreSaveStatus.
        /// </remarks>
        /// <param name="input">The rows and the reason.</param>
        /// <returns>The outcome.</returns>
        public async Task<StoreOutcomeResult> UpdateQuantitiesAsync(StoreItemQuantitiesDTO input)
        {
            ArgumentNullException.ThrowIfNull(input);
            using var rows = ToQuantityTable(input.Rows);
            var parameters = Scope(DefaultNumber.Nine);
            parameters.Add(Params.StoreItem.Reason, input.Reason, DbType.String, size: StoreLimits.ReasonMaxLength);
            parameters.Add(Params.StoreItem.Quantities, rows.AsTableValuedParameter(StoredProcedure.StoreQuantityType));
            var outcome = await dapperHandler.QuerySingleAsync<StoreOutcomeResult>(StoredProcedure.StoreItemManage, parameters, CommandType.StoredProcedure);
            return outcome;
        }

        /// <summary>
        /// Makes a photo the main photo of its item.
        /// </summary>
        /// <remarks>
        /// Purpose: The "Make Main" action of the photos of an item.
        /// Request Flow: IStoreItemService.UpdateStoreItemMainImageAsync() -> IStoreItemRepository.UpdateMainImageAsync() -> SQL Server.
        /// Validation Details: Parameter mapping only.
        /// Business Logic: Passes the parish and UserContextData.UserId; a photo of another item is not found.
        /// Repository Interaction: Runs StoredProcedure.StoreItemManage with ActionId DefaultNumber.Twelve (main image) through IDapperHandler.QuerySingleAsync.
        /// Response Details: The outcome row: 1, or a StoreSaveStatus.
        /// </remarks>
        /// <param name="input">The item and the photo.</param>
        /// <returns>The outcome.</returns>
        public async Task<StoreOutcomeResult> UpdateMainImageAsync(StoreItemMainImageDTO input)
        {
            ArgumentNullException.ThrowIfNull(input);
            var parameters = Scope(DefaultNumber.Twelve);
            parameters.Add(Params.Common.Id, input.ItemId, DbType.Int32);
            parameters.Add(Params.Common.ImageId, input.ImageId, DbType.Int32);
            var outcome = await dapperHandler.QuerySingleAsync<StoreOutcomeResult>(StoredProcedure.StoreItemManage, parameters, CommandType.StoredProcedure);
            return outcome;
        }

        #endregion PUT Methods

        #region DELETE Methods

        /// <summary>
        /// Deletes (soft delete) a Draft of the parish that was never published.
        /// </summary>
        /// <remarks>
        /// Purpose: The delete action of the Items tab, for a Draft only.
        /// Request Flow: IStoreItemService.DeleteStoreItemAsync() -> IStoreItemRepository.DeleteAsync() -> SQL Server.
        /// Validation Details: Parameter mapping only.
        /// Business Logic: Passes the parish and UserContextData.UserId (UpdatedBy); the procedure refuses an item that is not a Draft or was published once (archive it
        /// instead); the photos are kept with the soft-deleted row.
        /// Repository Interaction: Runs StoredProcedure.StoreItemManage with ActionId DefaultNumber.Three (delete) through IDapperHandler.QuerySingleAsync.
        /// Response Details: The outcome row: 1, or a StoreSaveStatus.
        /// </remarks>
        /// <param name="id">The item identifier.</param>
        /// <returns>The outcome.</returns>
        public async Task<StoreOutcomeResult> DeleteAsync(int id)
        {
            var parameters = Scope(DefaultNumber.Three);
            parameters.Add(Params.Common.Id, id, DbType.Int32);
            var outcome = await dapperHandler.QuerySingleAsync<StoreOutcomeResult>(StoredProcedure.StoreItemManage, parameters, CommandType.StoredProcedure);
            return outcome;
        }

        /// <summary>
        /// Removes a photo of an item of the parish.
        /// </summary>
        /// <remarks>
        /// Purpose: The remove action of a photo.
        /// Request Flow: IStoreItemService.RemoveStoreItemImageAsync() -> IStoreItemRepository.RemoveImageAsync() -> SQL Server.
        /// Validation Details: Parameter mapping only.
        /// Business Logic: Passes the parish and UserContextData.UserId; the row is removed, the next photo becomes the main one when the main one was removed, and the stored
        /// file name is returned for the service to delete.
        /// Repository Interaction: Runs StoredProcedure.StoreItemManage with ActionId DefaultNumber.Eleven (remove image) through IDapperHandler.QuerySingleAsync.
        /// Response Details: The outcome row with the stored file name.
        /// </remarks>
        /// <param name="itemId">The item.</param>
        /// <param name="imageId">The photo.</param>
        /// <returns>The outcome and the stored file name.</returns>
        public async Task<StoreItemImageDeleteResult> RemoveImageAsync(int itemId, int imageId)
        {
            var parameters = Scope(DefaultNumber.Eleven);
            parameters.Add(Params.Common.Id, itemId, DbType.Int32);
            parameters.Add(Params.Common.ImageId, imageId, DbType.Int32);
            var outcome = await dapperHandler.QuerySingleAsync<StoreItemImageDeleteResult>(StoredProcedure.StoreItemManage, parameters, CommandType.StoredProcedure);
            return outcome;
        }

        #endregion DELETE Methods

        #region Helpers

        /// <summary>
        /// Starts the parameter set of a call: the action, the parish and the user of the token.
        /// </summary>
        /// <param name="action">The ActionId.</param>
        /// <returns>The parameter set.</returns>
        public DynamicParameters Scope(DefaultNumber action)
        {
            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.ActionId, (int)action, DbType.Int32);
            parameters.Add(Params.Common.ParishId, userContext.ParishId, DbType.Int32);
            parameters.Add(Params.Authentication.UserId, userContext.UserId, DbType.Int32);
            return parameters;
        }

        /// <summary>
        /// Builds the table-valued parameter of the items of a status change (Parish.StoreIdType; each item once).
        /// </summary>
        /// <param name="itemIds">The items.</param>
        /// <returns>The table to pass as StoredProcedure.StoreIdType.</returns>
        public static DataTable ToIdTable(IEnumerable<int> itemIds)
        {
            ArgumentNullException.ThrowIfNull(itemIds);
            var table = new DataTable();
            table.Columns.Add(nameof(StoreItemQuantityRowDTO.ItemId), typeof(int));
            foreach (int itemId in itemIds.Distinct())
            {
                table.Rows.Add(itemId);
            }

            return table;
        }

        /// <summary>
        /// Builds the table-valued parameter of the quantity grid (Parish.StoreQuantityType; each item once, the last row of an item wins).
        /// </summary>
        /// <param name="rows">The rows.</param>
        /// <returns>The table to pass as StoredProcedure.StoreQuantityType.</returns>
        public static DataTable ToQuantityTable(IEnumerable<StoreItemQuantityRowDTO> rows)
        {
            ArgumentNullException.ThrowIfNull(rows);
            var table = new DataTable();
            table.Columns.Add(nameof(StoreItemQuantityRowDTO.ItemId), typeof(int));
            table.Columns.Add(nameof(StoreItemQuantityRowDTO.Quantity), typeof(int));
            foreach (var row in rows.GroupBy(row => row.ItemId).Select(group => group.Last()))
            {
                table.Rows.Add(row.ItemId, row.Quantity);
            }

            return table;
        }

        /// <summary>
        /// Adds the columns an add and an update share: the category, the name, the code, the descriptions, the quantity, the unit, the low stock level, the price, the
        /// Featured flag, the New Until day and the note for the office.
        /// </summary>
        /// <param name="parameters">The parameter set of the call.</param>
        /// <param name="input">The form.</param>
        public static void AddItemParameters(DynamicParameters parameters, StoreItemBaseDTO input)
        {
            ArgumentNullException.ThrowIfNull(parameters);
            ArgumentNullException.ThrowIfNull(input);
            parameters.Add(Params.Common.CategoryId, input.CategoryId, DbType.Int32);
            parameters.Add(Params.Common.Name, input.Name, DbType.String, size: StoreLimits.ItemNameMaxLength);
            parameters.Add(Params.Common.Code, input.Code, DbType.String, size: StoreLimits.ItemCodeMaxLength);
            parameters.Add(Params.StoreItem.ShortDescription, input.ShortDescription, DbType.String, size: StoreLimits.ShortDescriptionMaxLength);
            parameters.Add(Params.StoreItem.FullDescription, input.FullDescription, DbType.String, size: StoreLimits.FullDescriptionMaxLength);
            parameters.Add(Params.StoreItem.Quantity, input.Quantity, DbType.Int32);
            parameters.Add(Params.StoreItem.UnitId, input.UnitId, DbType.Int32);
            parameters.Add(Params.StoreItem.LowStockLevel, input.LowStockLevel, DbType.Int32);
            parameters.Add(Params.StoreItem.Price, input.Price, DbType.Decimal, precision: 9, scale: 2);
            parameters.Add(Params.StoreItem.PriceNote, input.PriceNote, DbType.String, size: StoreLimits.PriceNoteMaxLength);
            parameters.Add(Params.StoreItem.IsFeatured, input.IsFeatured, DbType.Boolean);
            parameters.Add(Params.StoreItem.NewUntil, input.NewUntil, DbType.Date);
            parameters.Add(Params.StoreItem.NotesForOffice, input.NotesForOffice, DbType.String, size: StoreLimits.NotesForOfficeMaxLength);
        }

        #endregion Helpers
    }
}
