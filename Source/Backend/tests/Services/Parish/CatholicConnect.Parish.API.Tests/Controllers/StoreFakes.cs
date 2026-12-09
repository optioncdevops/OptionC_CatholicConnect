namespace CatholicConnect.Parish.API.Tests.Controllers
{
    /// <summary>
    /// Hand-written fake of IStoreCategoryService: every method answers with the same configured ResultArgs and records its name and its argument.
    /// </summary>
    public sealed class FakeStoreCategoryService: IStoreCategoryService
    {
        /// <summary>Gets or sets the answer of every method.</summary>
        public ResultArgs Answer { get; set; } = new() { StatusCode = ErrorCodes.Success, StatusMessage = ErrorMessages.Success };

        /// <summary>Gets the names of the methods called, in order.</summary>
        public List<string> Calls { get; } = [];

        /// <summary>Gets the last argument received, or null for the read that takes none.</summary>
        public object? LastArgument { get; private set; }

        /// <summary>Records a call and returns the configured answer.</summary>
        /// <param name="name">The method name.</param>
        /// <param name="argument">The argument received.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> Record(string name, object? argument)
        {
            Calls.Add(name);
            LastArgument = argument;
            return Task.FromResult(Answer);
        }

        /// <summary>Records GetStoreCategoriesAsync.</summary>
        /// <param name="query">The argument.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> GetStoreCategoriesAsync(StoreCategoryQueryDTO query)
        {
            return Record(nameof(GetStoreCategoriesAsync), query);
        }

        /// <summary>Records GetStoreCategoryAsync.</summary>
        /// <param name="id">The argument.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> GetStoreCategoryAsync(int id)
        {
            return Record(nameof(GetStoreCategoryAsync), id);
        }

        /// <summary>Records GetStoreCategoryOptionsAsync.</summary>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> GetStoreCategoryOptionsAsync()
        {
            return Record(nameof(GetStoreCategoryOptionsAsync), null);
        }

        /// <summary>Records AddStoreCategoryAsync.</summary>
        /// <param name="input">The argument.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> AddStoreCategoryAsync(StoreCategoryDTO input)
        {
            return Record(nameof(AddStoreCategoryAsync), input);
        }

        /// <summary>Records UpdateStoreCategoryAsync.</summary>
        /// <param name="input">The argument.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> UpdateStoreCategoryAsync(StoreCategoryUpdateDTO input)
        {
            return Record(nameof(UpdateStoreCategoryAsync), input);
        }

        /// <summary>Records DeleteStoreCategoryAsync.</summary>
        /// <param name="id">The argument.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> DeleteStoreCategoryAsync(int id)
        {
            return Record(nameof(DeleteStoreCategoryAsync), id);
        }
    }

    /// <summary>
    /// Hand-written fake of IStoreItemService: every method answers with the same configured ResultArgs and records its name, its argument and, for the photo read and
    /// removal, the item.
    /// </summary>
    public sealed class FakeStoreItemService: IStoreItemService
    {
        /// <summary>Gets or sets the answer of every method.</summary>
        public ResultArgs Answer { get; set; } = new() { StatusCode = ErrorCodes.Success, StatusMessage = ErrorMessages.Success };

        /// <summary>Gets the names of the methods called, in order.</summary>
        public List<string> Calls { get; } = [];

        /// <summary>Gets the last argument received (the photo identifier for the photo read and removal), or null for the read that takes none.</summary>
        public object? LastArgument { get; private set; }

        /// <summary>Gets the item received by the last photo read or removal, or null for the other methods.</summary>
        public int? LastItemId { get; private set; }

        /// <summary>Records a call and returns the configured answer.</summary>
        /// <param name="name">The method name.</param>
        /// <param name="argument">The argument received.</param>
        /// <param name="itemId">The item of a photo read or removal, or null.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> Record(string name, object? argument, int? itemId = null)
        {
            Calls.Add(name);
            LastArgument = argument;
            LastItemId = itemId;
            return Task.FromResult(Answer);
        }

        /// <summary>Records GetStoreItemsAsync.</summary>
        /// <param name="query">The argument.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> GetStoreItemsAsync(StoreItemQueryDTO query)
        {
            return Record(nameof(GetStoreItemsAsync), query);
        }

        /// <summary>Records GetStoreItemAsync.</summary>
        /// <param name="id">The argument.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> GetStoreItemAsync(int id)
        {
            return Record(nameof(GetStoreItemAsync), id);
        }

        /// <summary>Records GetStoreItemOptionsAsync.</summary>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> GetStoreItemOptionsAsync()
        {
            return Record(nameof(GetStoreItemOptionsAsync), null);
        }

        /// <summary>Records GetStoreItemOverviewAsync.</summary>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> GetStoreItemOverviewAsync()
        {
            return Record(nameof(GetStoreItemOverviewAsync), null);
        }

        /// <summary>Records GetStoreItemImageAsync.</summary>
        /// <param name="itemId">The item.</param>
        /// <param name="imageId">The argument.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> GetStoreItemImageAsync(int itemId, int imageId)
        {
            return Record(nameof(GetStoreItemImageAsync), imageId, itemId);
        }

        /// <summary>Records GetStoreItemHistoryAsync.</summary>
        /// <param name="itemId">The argument.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> GetStoreItemHistoryAsync(int itemId)
        {
            return Record(nameof(GetStoreItemHistoryAsync), itemId);
        }

        /// <summary>Records GetStoreItemAnnouncementAsync.</summary>
        /// <param name="id">The argument.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> GetStoreItemAnnouncementAsync(int id)
        {
            return Record(nameof(GetStoreItemAnnouncementAsync), id);
        }

        /// <summary>Records PrintStoreItemsAsync.</summary>
        /// <param name="query">The argument.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> PrintStoreItemsAsync(StoreItemQueryDTO query)
        {
            return Record(nameof(PrintStoreItemsAsync), query);
        }

        /// <summary>Records ExportStoreItemsAsync.</summary>
        /// <param name="query">The argument.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> ExportStoreItemsAsync(StoreItemQueryDTO query)
        {
            return Record(nameof(ExportStoreItemsAsync), query);
        }

        /// <summary>Records AddStoreItemAsync.</summary>
        /// <param name="input">The argument.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> AddStoreItemAsync(StoreItemDTO input)
        {
            return Record(nameof(AddStoreItemAsync), input);
        }

        /// <summary>Records AddStoreItemImageAsync.</summary>
        /// <param name="input">The argument.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> AddStoreItemImageAsync(StoreItemImageDTO input)
        {
            return Record(nameof(AddStoreItemImageAsync), input);
        }

        /// <summary>Records UpdateStoreItemAsync.</summary>
        /// <param name="input">The argument.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> UpdateStoreItemAsync(StoreItemUpdateDTO input)
        {
            return Record(nameof(UpdateStoreItemAsync), input);
        }

        /// <summary>Records UpdateStoreItemStatusAsync.</summary>
        /// <param name="input">The argument.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> UpdateStoreItemStatusAsync(StoreItemStatusDTO input)
        {
            return Record(nameof(UpdateStoreItemStatusAsync), input);
        }

        /// <summary>Records UpdateStoreItemQuantityAsync.</summary>
        /// <param name="input">The argument.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> UpdateStoreItemQuantityAsync(StoreItemQuantityDTO input)
        {
            return Record(nameof(UpdateStoreItemQuantityAsync), input);
        }

        /// <summary>Records UpdateStoreItemQuantitiesAsync.</summary>
        /// <param name="input">The argument.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> UpdateStoreItemQuantitiesAsync(StoreItemQuantitiesDTO input)
        {
            return Record(nameof(UpdateStoreItemQuantitiesAsync), input);
        }

        /// <summary>Records UpdateStoreItemMainImageAsync.</summary>
        /// <param name="input">The argument.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> UpdateStoreItemMainImageAsync(StoreItemMainImageDTO input)
        {
            return Record(nameof(UpdateStoreItemMainImageAsync), input);
        }

        /// <summary>Records DeleteStoreItemAsync.</summary>
        /// <param name="id">The argument.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> DeleteStoreItemAsync(int id)
        {
            return Record(nameof(DeleteStoreItemAsync), id);
        }

        /// <summary>Records RemoveStoreItemImageAsync.</summary>
        /// <param name="itemId">The item.</param>
        /// <param name="imageId">The argument.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> RemoveStoreItemImageAsync(int itemId, int imageId)
        {
            return Record(nameof(RemoveStoreItemImageAsync), imageId, itemId);
        }
    }

    /// <summary>
    /// Hand-written fake of IStoreCatalogService: every method answers with the same configured ResultArgs and records its name, its argument and, for the photo read, the item.
    /// </summary>
    public sealed class FakeStoreCatalogService: IStoreCatalogService
    {
        /// <summary>Gets or sets the answer of every method.</summary>
        public ResultArgs Answer { get; set; } = new() { StatusCode = ErrorCodes.Success, StatusMessage = ErrorMessages.Success };

        /// <summary>Gets the names of the methods called, in order.</summary>
        public List<string> Calls { get; } = [];

        /// <summary>Gets the last argument received (the photo identifier for the photo read), or null for the reads that take none.</summary>
        public object? LastArgument { get; private set; }

        /// <summary>Gets the item received by the last photo read, or null for the other methods.</summary>
        public int? LastItemId { get; private set; }

        /// <summary>Records a call and returns the configured answer.</summary>
        /// <param name="name">The method name.</param>
        /// <param name="argument">The argument received.</param>
        /// <param name="itemId">The item of a photo read, or null.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> Record(string name, object? argument, int? itemId = null)
        {
            Calls.Add(name);
            LastArgument = argument;
            LastItemId = itemId;
            return Task.FromResult(Answer);
        }

        /// <summary>Records GetCatalogBannerAsync.</summary>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> GetCatalogBannerAsync()
        {
            return Record(nameof(GetCatalogBannerAsync), null);
        }

        /// <summary>Records GetCatalogItemsAsync.</summary>
        /// <param name="query">The argument.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> GetCatalogItemsAsync(StoreCatalogQueryDTO query)
        {
            return Record(nameof(GetCatalogItemsAsync), query);
        }

        /// <summary>Records GetCatalogItemAsync.</summary>
        /// <param name="id">The argument.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> GetCatalogItemAsync(int id)
        {
            return Record(nameof(GetCatalogItemAsync), id);
        }

        /// <summary>Records GetCatalogHighlightsAsync.</summary>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> GetCatalogHighlightsAsync()
        {
            return Record(nameof(GetCatalogHighlightsAsync), null);
        }

        /// <summary>Records GetCatalogOptionsAsync.</summary>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> GetCatalogOptionsAsync()
        {
            return Record(nameof(GetCatalogOptionsAsync), null);
        }

        /// <summary>Records GetCatalogImageAsync.</summary>
        /// <param name="itemId">The item.</param>
        /// <param name="imageId">The argument.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> GetCatalogImageAsync(int itemId, int imageId)
        {
            return Record(nameof(GetCatalogImageAsync), imageId, itemId);
        }
    }

    /// <summary>
    /// Hand-written fake of IStoreSettingService: every method answers with the same configured ResultArgs and records its name and its argument.
    /// </summary>
    public sealed class FakeStoreSettingService: IStoreSettingService
    {
        /// <summary>Gets or sets the answer of every method.</summary>
        public ResultArgs Answer { get; set; } = new() { StatusCode = ErrorCodes.Success, StatusMessage = ErrorMessages.Success };

        /// <summary>Gets the names of the methods called, in order.</summary>
        public List<string> Calls { get; } = [];

        /// <summary>Gets the last argument received, or null for the read that takes none.</summary>
        public object? LastArgument { get; private set; }

        /// <summary>Records a call and returns the configured answer.</summary>
        /// <param name="name">The method name.</param>
        /// <param name="argument">The argument received.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> Record(string name, object? argument)
        {
            Calls.Add(name);
            LastArgument = argument;
            return Task.FromResult(Answer);
        }

        /// <summary>Records GetStoreSettingAsync.</summary>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> GetStoreSettingAsync()
        {
            return Record(nameof(GetStoreSettingAsync), null);
        }

        /// <summary>Records SaveStoreSettingAsync.</summary>
        /// <param name="input">The argument.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> SaveStoreSettingAsync(StoreSettingDTO input)
        {
            return Record(nameof(SaveStoreSettingAsync), input);
        }
    }

    /// <summary>
    /// Hand-written fake of IStoreUnitService: every method answers with the same configured ResultArgs and records its name and its argument.
    /// </summary>
    public sealed class FakeStoreUnitService: IStoreUnitService
    {
        /// <summary>Gets or sets the answer of every method.</summary>
        public ResultArgs Answer { get; set; } = new() { StatusCode = ErrorCodes.Success, StatusMessage = ErrorMessages.Success };

        /// <summary>Gets the names of the methods called, in order.</summary>
        public List<string> Calls { get; } = [];

        /// <summary>Gets the last argument received.</summary>
        public object? LastArgument { get; private set; }

        /// <summary>Records a call and returns the configured answer.</summary>
        /// <param name="name">The method name.</param>
        /// <param name="argument">The argument received.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> Record(string name, object? argument)
        {
            Calls.Add(name);
            LastArgument = argument;
            return Task.FromResult(Answer);
        }

        /// <summary>Records GetStoreUnitsAsync.</summary>
        /// <param name="query">The argument.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> GetStoreUnitsAsync(StoreUnitQueryDTO query)
        {
            return Record(nameof(GetStoreUnitsAsync), query);
        }

        /// <summary>Records GetStoreUnitAsync.</summary>
        /// <param name="id">The argument.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> GetStoreUnitAsync(int id)
        {
            return Record(nameof(GetStoreUnitAsync), id);
        }

        /// <summary>Records AddStoreUnitAsync.</summary>
        /// <param name="input">The argument.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> AddStoreUnitAsync(StoreUnitDTO input)
        {
            return Record(nameof(AddStoreUnitAsync), input);
        }

        /// <summary>Records UpdateStoreUnitAsync.</summary>
        /// <param name="input">The argument.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> UpdateStoreUnitAsync(StoreUnitUpdateDTO input)
        {
            return Record(nameof(UpdateStoreUnitAsync), input);
        }

        /// <summary>Records DeleteStoreUnitAsync.</summary>
        /// <param name="id">The argument.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> DeleteStoreUnitAsync(int id)
        {
            return Record(nameof(DeleteStoreUnitAsync), id);
        }
    }
}
