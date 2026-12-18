namespace CatholicConnect.DPCommon.Infrastructure.Repositories.News
{
    /// <summary>
    /// Dapper (SQL Server) implementation of INewsRepository for the DPCommon library (the News feature shared by the Diocese and Parish portals).
    /// Infrastructure Responsibility:
    /// - Calls dbo.usp_News_Manage through IDapperHandler for the diocese of UserContextData, narrowed to its parish for a Parish portal user (a diocese user has no parish),
    ///   with the signed-in user as @CallerId; reads the menu right through the portal's usp_ModuleRight_GetAccess; only Result DTOs leave this layer.
    /// </summary>
    public class NewsRepository(IDapperHandler dapperHandler, UserContextData userContext): INewsRepository
    {
        #region GET Methods

        /// <summary>
        /// Reads the right of the signed-in user to the News feature of the calling portal.
        /// </summary>
        /// <remarks>
        /// Purpose: Let the service compute @CanManage from the menu right, read fresh from the database (never from the request).
        /// Request Flow: INewsService -> INewsRepository.GetAccessRightAsync() -> SQL Server.
        /// Validation Details: None; the service has already refused a token that does not belong to the portal.
        /// Business Logic: The portal (fixed by the controller, never inferred from the token) picks the procedure and the feature: the Parish portal is checked by
        /// Parish.usp_ModuleRight_GetAccess on the user's parish and feature NewsLimits.ParishNewsFeatureId, the Diocese portal by Diocese.usp_ModuleRight_GetAccess on the
        /// user's diocese and feature NewsLimits.DioceseNewsFeatureId; both with the user and the role of the token.
        /// Repository Interaction: Runs StoredProcedure.ParishModuleRightGetAccess or StoredProcedure.DioceseModuleRightGetAccess through IDapperHandler.ExecuteScalarAsync.
        /// Response Details: 1 Read/Write, 2 Read Only, 0 Deny.
        /// </remarks>
        /// <param name="portal">The calling portal.</param>
        /// <returns>The access right value.</returns>
        public async Task<int> GetAccessRightAsync(NewsPortal portal)
        {
            var parameters = new DynamicParameters();
            bool parishPortal = portal == NewsPortal.Parish;
            if (parishPortal)
            {
                parameters.Add(Params.Common.ParishId, userContext.ParishId, DbType.Int32);
            }
            else
            {
                parameters.Add(Params.Common.DioceseId, userContext.DioceseId, DbType.Int32);
            }

            parameters.Add(Params.Common.UserId, userContext.UserId, DbType.Int32);
            parameters.Add(Params.Common.RoleId, userContext.RoleId, DbType.Int32);
            parameters.Add(Params.Common.FeatureId, parishPortal ? NewsLimits.ParishNewsFeatureId : NewsLimits.DioceseNewsFeatureId, DbType.Int32);
            int accessRight = await dapperHandler.ExecuteScalarAsync<int>(parishPortal ? StoredProcedure.ParishModuleRightGetAccess : StoredProcedure.DioceseModuleRightGetAccess, parameters, CommandType.StoredProcedure);
            return accessRight;
        }

        /// <summary>
        /// Reads one page of the items the caller may see, and the total count.
        /// </summary>
        /// <remarks>
        /// Purpose: Fill the grid of the News page (server-side paging, search, sort and filters).
        /// Request Flow: INewsService.GetListAsync() -> INewsRepository.GetListAsync() -> SQL Server.
        /// Validation Details: None; the query DTO was validated before the action ran.
        /// Business Logic: Passes the scope, the right, the filters and the paging as given; the procedure applies the visibility rule of the portal.
        /// Repository Interaction: Runs StoredProcedure.NewsManage with ActionId DefaultNumber.Five (list) through IDapperHandler.QueryMultipleAsync.
        /// Response Details: A PagedResult of NewsListResult.
        /// </remarks>
        /// <param name="canManage">True when the caller holds Read/Write on the News feature.</param>
        /// <param name="query">The paging, search, sort and filters.</param>
        /// <returns>The page and the total count.</returns>
        public async Task<PagedResult<NewsListResult>> GetListAsync(bool canManage, NewsQueryDTO query)
        {
            ArgumentNullException.ThrowIfNull(query);
            var parameters = Scope(DefaultNumber.Five, canManage);
            parameters.Add(Params.Common.CategoryId, query.CategoryId, DbType.Int32);
            parameters.Add(Params.Common.Status, query.Status, DbType.Byte);
            parameters.Add(Params.News.NewsType, query.NewsType, DbType.Byte);
            parameters.Add(Params.Common.IsFeatured, query.IsFeatured, DbType.Boolean);
            parameters.Add(Params.Common.Source, query.Source, DbType.Byte);
            parameters.Add(Params.Common.PageNumber, query.PageNumber, DbType.Int32);
            parameters.Add(Params.Common.PageSize, query.PageSize, DbType.Int32);
            parameters.Add(Params.Common.Search, query.Search, DbType.String, size: Constant.Paging.MaxSearchLength);
            parameters.Add(Params.Common.SortBy, query.SortBy, DbType.String, size: Constant.Paging.MaxSortByLength);
            parameters.Add(Params.Common.SortDescending, query.SortDescending, DbType.Boolean);
            var page = await dapperHandler.QueryMultipleAsync(StoredProcedure.NewsManage, parameters, async grid => new PagedResult<NewsListResult>
            {
                Items = [.. await grid.ReadAsync<NewsListResult>()],
                TotalCount = await grid.ReadSingleAsync<int>(),
                PageNumber = query.PageNumber,
                PageSize = query.PageSize
            }, CommandType.StoredProcedure);
            if (userContext.ParishId <= 0 && page.Items.Exists(item => item.IsDiocese))
            {
                using var ids = CreateIdTable([.. page.Items.Where(item => item.IsDiocese).Select(item => item.Id)]);
                var reachParameters = new DynamicParameters();
                reachParameters.Add(Params.Common.ActionId, (int)DefaultNumber.Two, DbType.Int32);
                reachParameters.Add(Params.Common.DioceseId, userContext.DioceseId, DbType.Int32);
                reachParameters.Add(Params.News.NewsIds, ids.AsTableValuedParameter(StoredProcedure.NewsIdListType));
                var reach = (await dapperHandler.QueryAsync<NewsReachResult>(StoredProcedure.NewsViewManage, reachParameters, CommandType.StoredProcedure)).ToDictionary(row => row.NewsId);
                foreach (var item in page.Items)
                {
                    if (reach.TryGetValue(item.Id, out var row))
                    {
                        item.AudienceCount = row.AudienceCount;
                        item.ViewedCount = row.ViewedCount;
                    }
                }
            }

            return page;
        }

        /// <summary>
        /// Reads one item the caller may see with its parishes, roles, tags and files.
        /// </summary>
        /// <remarks>
        /// Purpose: Fill the edit form and the view page.
        /// Request Flow: INewsService.GetByIdAsync() -> INewsRepository.GetByIdAsync() -> SQL Server.
        /// Validation Details: None.
        /// Business Logic: An item the caller may not see answers five empty result sets, read as null.
        /// Repository Interaction: Runs StoredProcedure.NewsManage with ActionId DefaultNumber.Four (get by id) through IDapperHandler.QueryMultipleAsync.
        /// Response Details: The item with its lists, or null.
        /// </remarks>
        /// <param name="canManage">True when the caller holds Read/Write on the News feature.</param>
        /// <param name="id">The identifier.</param>
        /// <returns>The item, or null when it is not visible.</returns>
        public async Task<NewsDetailResult?> GetByIdAsync(bool canManage, int id)
        {
            var parameters = Scope(DefaultNumber.Four, canManage);
            parameters.Add(Params.Common.Id, id, DbType.Int32);
            var detail = await dapperHandler.QueryMultipleAsync(StoredProcedure.NewsManage, parameters, async grid =>
            {
                var item = await grid.ReadFirstOrDefaultAsync<NewsResult>();
                var parishes = await grid.ReadAsync<NewsLookupResult>();
                var roles = await grid.ReadAsync<NewsLookupResult>();
                var tags = await grid.ReadAsync<string>();
                var files = await grid.ReadAsync<NewsFileResult>();
                return item is null ? null : new NewsDetailResult { Item = item, Parishes = [.. parishes], Roles = [.. roles], Tags = [.. tags], Files = [.. files] };
            }, CommandType.StoredProcedure);
            if (detail is not null && detail.Item.IsDiocese)
            {
                bool parishCaller = userContext.ParishId > 0;
                using var ids = CreateIdTable(parishCaller ? [] : [detail.Item.Id]);
                var viewParameters = new DynamicParameters();
                viewParameters.Add(Params.Common.ActionId, (int)(parishCaller ? DefaultNumber.One : DefaultNumber.Two), DbType.Int32);
                viewParameters.Add(Params.Common.DioceseId, userContext.DioceseId, DbType.Int32);
                viewParameters.Add(Params.Common.CallerId, userContext.UserId, DbType.Int32);
                viewParameters.Add(Params.News.NewsId, detail.Item.Id, DbType.Int32);
                viewParameters.Add(Params.News.NewsIds, ids.AsTableValuedParameter(StoredProcedure.NewsIdListType));
                if (parishCaller)
                {
                    await dapperHandler.ExecuteScalarAsync<int>(StoredProcedure.NewsViewManage, viewParameters, CommandType.StoredProcedure);
                }
                else
                {
                    var reach = await dapperHandler.QueryFirstOrDefaultAsync<NewsReachResult>(StoredProcedure.NewsViewManage, viewParameters, CommandType.StoredProcedure);
                    detail.Item.AudienceCount = reach?.AudienceCount;
                    detail.Item.ViewedCount = reach?.ViewedCount;
                }
            }

            return detail;
        }

        /// <summary>
        /// Reads the categories, the roles and (Diocese portal) the parishes the form offers.
        /// </summary>
        /// <remarks>
        /// Purpose: Fill the selects of the form and the filters of the list.
        /// Request Flow: INewsService.GetOptionsAsync() -> INewsRepository.GetOptionsAsync() -> SQL Server.
        /// Validation Details: None.
        /// Business Logic: Three result sets read in one round trip; the parishes are empty for a Parish portal user.
        /// Repository Interaction: Runs StoredProcedure.NewsManage with ActionId DefaultNumber.Six (options) through IDapperHandler.QueryMultipleAsync.
        /// Response Details: The options.
        /// </remarks>
        /// <returns>The options.</returns>
        public async Task<NewsOptionsResult> GetOptionsAsync()
        {
            var parameters = Scope(DefaultNumber.Six, false);
            var options = await dapperHandler.QueryMultipleAsync(StoredProcedure.NewsManage, parameters, async grid => new NewsOptionsResult
            {
                Categories = [.. await grid.ReadAsync<NewsCategoryOptionResult>()],
                Roles = [.. await grid.ReadAsync<NewsLookupResult>()],
                Parishes = [.. await grid.ReadAsync<NewsLookupResult>()]
            }, CommandType.StoredProcedure);
            return options;
        }

        /// <summary>
        /// Reads a stored file (or, with no file, the banner) of an item the caller may see.
        /// </summary>
        /// <remarks>
        /// Purpose: Serve a banner, gallery image or attachment only after the item's visibility is checked.
        /// Request Flow: INewsService.GetBannerAsync() / GetFileAsync() -> INewsRepository.GetStoredFileAsync() -> SQL Server.
        /// Validation Details: None.
        /// Business Logic: The procedure applies the visibility rule of actions 4 and 5; no row for an item the caller may not see, a missing file or no banner.
        /// Repository Interaction: Runs StoredProcedure.NewsManage with ActionId DefaultNumber.Nine (file info) through IDapperHandler.QueryFirstOrDefaultAsync.
        /// Response Details: The stored file, or null.
        /// </remarks>
        /// <param name="canManage">True when the caller holds Read/Write on the News feature.</param>
        /// <param name="newsId">The item.</param>
        /// <param name="fileId">The file, or null for the banner.</param>
        /// <returns>The stored file, or null.</returns>
        public async Task<NewsStoredFileResult?> GetStoredFileAsync(bool canManage, int newsId, int? fileId)
        {
            var parameters = Scope(DefaultNumber.Nine, canManage);
            parameters.Add(Params.News.NewsId, newsId, DbType.Int32);
            parameters.Add(Params.Common.FileId, fileId, DbType.Int32);
            return await dapperHandler.QueryFirstOrDefaultAsync<NewsStoredFileResult>(StoredProcedure.NewsManage, parameters, CommandType.StoredProcedure);
        }

        /// <summary>
        /// Reads the right of the signed-in user to the Events feature of the calling portal.
        /// </summary>
        /// <remarks>
        /// Purpose: Let the service check, fresh from the database, that the caller may manage the events before an event is converted into a news item.
        /// Request Flow: INewsService.ConvertEventAsync() -> INewsRepository.GetEventAccessRightAsync() -> SQL Server.
        /// Validation Details: None; the service has already refused a token that does not belong to the portal.
        /// Business Logic: The portal (fixed by the controller) picks the procedure and the feature: Parish.usp_ModuleRight_GetAccess on the user's parish and feature
        /// ChurchEventLimits.ParishEventsFeatureId, or Diocese.usp_ModuleRight_GetAccess on the user's diocese and feature ChurchEventLimits.DioceseEventsFeatureId; both with
        /// the user and the role of the token.
        /// Repository Interaction: Runs StoredProcedure.ParishModuleRightGetAccess or StoredProcedure.DioceseModuleRightGetAccess through IDapperHandler.ExecuteScalarAsync.
        /// Response Details: 1 Read/Write, 2 Read Only, 0 Deny.
        /// </remarks>
        /// <param name="portal">The calling portal.</param>
        /// <returns>The access right value.</returns>
        public async Task<int> GetEventAccessRightAsync(NewsPortal portal)
        {
            var parameters = new DynamicParameters();
            bool parishPortal = portal == NewsPortal.Parish;
            if (parishPortal)
            {
                parameters.Add(Params.Common.ParishId, userContext.ParishId, DbType.Int32);
            }
            else
            {
                parameters.Add(Params.Common.DioceseId, userContext.DioceseId, DbType.Int32);
            }

            parameters.Add(Params.Common.UserId, userContext.UserId, DbType.Int32);
            parameters.Add(Params.Common.RoleId, userContext.RoleId, DbType.Int32);
            parameters.Add(Params.Common.FeatureId, parishPortal ? ChurchEventLimits.ParishEventsFeatureId : ChurchEventLimits.DioceseEventsFeatureId, DbType.Int32);
            int accessRight = await dapperHandler.ExecuteScalarAsync<int>(parishPortal ? StoredProcedure.ParishModuleRightGetAccess : StoredProcedure.DioceseModuleRightGetAccess, parameters, CommandType.StoredProcedure);
            return accessRight;
        }

        /// <summary>
        /// Reads the banner and the files of the event a converted news item of the caller's scope came from.
        /// </summary>
        /// <remarks>
        /// Purpose: Give the service the stored names to copy from the Events folder into the News folder after a conversion.
        /// Request Flow: INewsService.ConvertEventAsync() -> INewsRepository.GetSourceFilesAsync() -> SQL Server.
        /// Validation Details: None.
        /// Business Logic: Passes the scope and the right; the procedure answers no row unless the item is a live converted item of the scope and the caller may manage.
        /// Repository Interaction: Runs StoredProcedure.NewsConversionManage with ActionId DefaultNumber.Two (source files) through IDapperHandler.QueryAsync.
        /// Response Details: The banner (kind 0) and the gallery images and flyer of the event, in order.
        /// </remarks>
        /// <param name="canManage">True when the caller holds Read/Write on the News feature.</param>
        /// <param name="newsId">The converted news item.</param>
        /// <returns>The files.</returns>
        public async Task<List<NewsSourceFileResult>> GetSourceFilesAsync(bool canManage, int newsId)
        {
            var parameters = Scope(DefaultNumber.Two, canManage);
            parameters.Add(Params.News.NewsId, newsId, DbType.Int32);
            var files = await dapperHandler.QueryAsync<NewsSourceFileResult>(StoredProcedure.NewsConversionManage, parameters, CommandType.StoredProcedure);
            return [.. files];
        }

        #endregion GET Methods

        #region POST Methods

        /// <summary>
        /// Adds an item in the caller's scope with its parishes, roles and tags.
        /// </summary>
        /// <remarks>
        /// Purpose: Save the add form.
        /// Request Flow: INewsService.AddAsync() -> INewsRepository.AddAsync() -> SQL Server.
        /// Validation Details: Parameter mapping only; the date and time are converted with ConversionHelper from the validated wire formats.
        /// Business Logic: Passes the scope, the right and the caller (the creator); the procedure checks the category, the type, the roles and the parishes and inserts in
        /// one transaction.
        /// Repository Interaction: Runs StoredProcedure.NewsManage with ActionId DefaultNumber.One (insert) through IDapperHandler.QuerySingleAsync.
        /// Response Details: The outcome row: the new identifier, or a NewsSaveStatus.
        /// </remarks>
        /// <param name="canManage">True when the caller holds Read/Write on the News feature.</param>
        /// <param name="input">The form (the description already sanitized).</param>
        /// <returns>The outcome.</returns>
        public async Task<NewsSaveResult> AddAsync(bool canManage, NewsDTO input)
        {
            ArgumentNullException.ThrowIfNull(input);
            using var parishes = CreateIdTable(input.ParishIds);
            using var roles = CreateIdTable(input.RoleIds);
            using var tags = CreateTagTable(input.Tags);
            var parameters = Scope(DefaultNumber.One, canManage);
            AddItemParameters(parameters, input);
            parameters.Add(Params.Common.ParishIds, parishes.AsTableValuedParameter(StoredProcedure.NewsIdListType));
            parameters.Add(Params.Common.RoleIds, roles.AsTableValuedParameter(StoredProcedure.NewsIdListType));
            parameters.Add(Params.News.Tags, tags.AsTableValuedParameter(StoredProcedure.NewsTagType));
            return await dapperHandler.QuerySingleAsync<NewsSaveResult>(StoredProcedure.NewsManage, parameters, CommandType.StoredProcedure);
        }

        /// <summary>
        /// Records a stored gallery image or attachment of an editable item.
        /// </summary>
        /// <remarks>
        /// Purpose: Save an uploaded file after the service stored its bytes.
        /// Request Flow: INewsService.UploadFileAsync() -> INewsRepository.AddFileAsync() -> SQL Server.
        /// Validation Details: Parameter mapping only.
        /// Business Logic: Passes the scope, the right and the caller (the creator); the procedure refuses an item the caller may not change and a full kind.
        /// Repository Interaction: Runs StoredProcedure.NewsManage with ActionId DefaultNumber.Seven (add file) through IDapperHandler.QuerySingleAsync.
        /// Response Details: The outcome row: the new file identifier, or a NewsSaveStatus.
        /// </remarks>
        /// <param name="canManage">True when the caller holds Read/Write on the News feature.</param>
        /// <param name="input">The stored file.</param>
        /// <returns>The outcome.</returns>
        public async Task<NewsSaveResult> AddFileAsync(bool canManage, NewsFileStoreDTO input)
        {
            ArgumentNullException.ThrowIfNull(input);
            var parameters = Scope(DefaultNumber.Seven, canManage);
            parameters.Add(Params.News.NewsId, input.NewsId, DbType.Int32);
            parameters.Add(Params.Common.Kind, input.Kind, DbType.Byte);
            parameters.Add(Params.Common.OriginalName, input.OriginalName, DbType.String, size: NewsLimits.OriginalNameMaxLength);
            parameters.Add(Params.Common.StoredName, input.StoredName, DbType.String, size: NewsLimits.StoredNameMaxLength);
            parameters.Add(Params.Common.ContentType, input.ContentType, DbType.String, size: NewsLimits.ContentTypeMaxLength);
            parameters.Add(Params.Common.SizeBytes, input.SizeBytes, DbType.Int32);
            return await dapperHandler.QuerySingleAsync<NewsSaveResult>(StoredProcedure.NewsManage, parameters, CommandType.StoredProcedure);
        }

        /// <summary>
        /// Converts a finished, published event of the caller's scope into a draft news item of the scope.
        /// </summary>
        /// <remarks>
        /// Purpose: The Convert button of the Convert To News dialog (events list and view page).
        /// Request Flow: INewsService.ConvertEventAsync() -> INewsRepository.ConvertEventAsync() -> SQL Server.
        /// Validation Details: Parameter mapping only; NewsConvertEventDTOValidator ran before the action.
        /// Business Logic: Passes the scope, the right and the caller (the creator); the procedure checks the event (scope, not deleted, Published, finished), the category
        /// and an earlier conversion, and copies the event's columns, targets and roles into a draft news item in one transaction.
        /// Repository Interaction: Runs StoredProcedure.NewsConversionManage with ActionId DefaultNumber.One (convert) through IDapperHandler.QuerySingleAsync.
        /// Response Details: The outcome row: Result 1 with the new item, -9 with the existing item, or another NewsSaveStatus.
        /// </remarks>
        /// <param name="canManage">True when the caller holds Read/Write on the News feature.</param>
        /// <param name="input">The event and the news category.</param>
        /// <returns>The outcome.</returns>
        public async Task<NewsConversionResult> ConvertEventAsync(bool canManage, NewsConvertEventDTO input)
        {
            ArgumentNullException.ThrowIfNull(input);
            var parameters = Scope(DefaultNumber.One, canManage);
            parameters.Add(Params.Common.EventId, input.EventId, DbType.Int32);
            parameters.Add(Params.Common.CategoryId, input.CategoryId, DbType.Int32);
            return await dapperHandler.QuerySingleAsync<NewsConversionResult>(StoredProcedure.NewsConversionManage, parameters, CommandType.StoredProcedure);
        }

        /// <summary>
        /// Sends the category alert of a news item: adds the in-app notifications and returns the users to mail.
        /// </summary>
        /// <remarks>
        /// Purpose: Tell the users who follow the item's category (Communication Center, SMS, Email And Notifications tab) that it was published.
        /// Request Flow: INewsService.AddAsync() -> INewsRepository.SendCategoryAlertAsync() -> SQL Server.
        /// Validation Details: None; the item was just saved.
        /// Business Logic: The procedure acts only on a published, live item and respects its parishes and roles; it inserts the Parish.Notification rows itself.
        /// Repository Interaction: Runs StoredProcedure.NewsCategoryAlertSend through IDapperHandler.QueryAsync.
        /// Response Details: The users whose Email switches are on; empty for a draft.
        /// </remarks>
        /// <param name="newsId">The news item.</param>
        /// <returns>The users to mail.</returns>
        public async Task<List<NewsAlertRecipientResult>> SendCategoryAlertAsync(int newsId)
        {
            var parameters = new DynamicParameters();
            parameters.Add(Params.News.NewsId, newsId, DbType.Int32);
            var recipients = await dapperHandler.QueryAsync<NewsAlertRecipientResult>(StoredProcedure.NewsCategoryAlertSend, parameters, CommandType.StoredProcedure);
            return [.. recipients];
        }

        #endregion POST Methods

        #region PUT Methods

        /// <summary>
        /// Updates an item of the caller's scope and replaces its parishes, roles and tags.
        /// </summary>
        /// <remarks>
        /// Purpose: Save the edit form.
        /// Request Flow: INewsService.UpdateAsync() -> INewsRepository.UpdateAsync() -> SQL Server.
        /// Validation Details: Parameter mapping only.
        /// Business Logic: Passes the scope, the right and the caller (the updater); the procedure checks the scope and the same rules as an insert and saves in one transaction.
        /// Repository Interaction: Runs StoredProcedure.NewsManage with ActionId DefaultNumber.Two (update) through IDapperHandler.QuerySingleAsync.
        /// Response Details: The outcome row: a NewsSaveStatus.
        /// </remarks>
        /// <param name="canManage">True when the caller holds Read/Write on the News feature.</param>
        /// <param name="input">The form with the identifier (the description already sanitized).</param>
        /// <returns>The outcome.</returns>
        public async Task<NewsSaveResult> UpdateAsync(bool canManage, NewsUpdateDTO input)
        {
            ArgumentNullException.ThrowIfNull(input);
            using var parishes = CreateIdTable(input.ParishIds);
            using var roles = CreateIdTable(input.RoleIds);
            using var tags = CreateTagTable(input.Tags);
            var parameters = Scope(DefaultNumber.Two, canManage);
            parameters.Add(Params.Common.Id, input.Id, DbType.Int32);
            AddItemParameters(parameters, input);
            parameters.Add(Params.Common.ParishIds, parishes.AsTableValuedParameter(StoredProcedure.NewsIdListType));
            parameters.Add(Params.Common.RoleIds, roles.AsTableValuedParameter(StoredProcedure.NewsIdListType));
            parameters.Add(Params.News.Tags, tags.AsTableValuedParameter(StoredProcedure.NewsTagType));
            return await dapperHandler.QuerySingleAsync<NewsSaveResult>(StoredProcedure.NewsManage, parameters, CommandType.StoredProcedure);
        }

        /// <summary>
        /// Sets or removes the banner of an editable item.
        /// </summary>
        /// <remarks>
        /// Purpose: Save an uploaded banner, or remove the banner.
        /// Request Flow: INewsService.UploadBannerAsync() / RemoveBannerAsync() -> INewsRepository.SetBannerAsync() -> SQL Server.
        /// Validation Details: Parameter mapping only.
        /// Business Logic: Passes the scope, the right and the caller (the updater); null names remove the banner; the procedure answers the replaced file.
        /// Repository Interaction: Runs StoredProcedure.NewsManage with ActionId DefaultNumber.Ten (set banner) through IDapperHandler.QuerySingleAsync.
        /// Response Details: The outcome row with the previous stored banner.
        /// </remarks>
        /// <param name="canManage">True when the caller holds Read/Write on the News feature.</param>
        /// <param name="input">The item and the stored banner; null names remove it.</param>
        /// <returns>The outcome.</returns>
        public async Task<NewsBannerChangeResult> SetBannerAsync(bool canManage, NewsFileStoreDTO input)
        {
            ArgumentNullException.ThrowIfNull(input);
            var parameters = Scope(DefaultNumber.Ten, canManage);
            parameters.Add(Params.News.NewsId, input.NewsId, DbType.Int32);
            parameters.Add(Params.Common.OriginalName, string.IsNullOrEmpty(input.StoredName) ? null : input.OriginalName, DbType.String, size: NewsLimits.OriginalNameMaxLength);
            parameters.Add(Params.Common.StoredName, string.IsNullOrEmpty(input.StoredName) ? null : input.StoredName, DbType.String, size: NewsLimits.StoredNameMaxLength);
            return await dapperHandler.QuerySingleAsync<NewsBannerChangeResult>(StoredProcedure.NewsManage, parameters, CommandType.StoredProcedure);
        }

        #endregion PUT Methods

        #region DELETE Methods

        /// <summary>
        /// Deletes (soft delete) an item of the caller's scope; its files stay.
        /// </summary>
        /// <remarks>
        /// Purpose: The delete action of the grid.
        /// Request Flow: INewsService.DeleteAsync() -> INewsRepository.DeleteAsync() -> SQL Server.
        /// Validation Details: Parameter mapping only.
        /// Business Logic: Passes the scope, the right and the caller (the updater).
        /// Repository Interaction: Runs StoredProcedure.NewsManage with ActionId DefaultNumber.Three (delete) through IDapperHandler.QuerySingleAsync.
        /// Response Details: The outcome row: 1 or 0.
        /// </remarks>
        /// <param name="canManage">True when the caller holds Read/Write on the News feature.</param>
        /// <param name="id">The identifier.</param>
        /// <returns>The outcome.</returns>
        public async Task<NewsSaveResult> DeleteAsync(bool canManage, int id)
        {
            var parameters = Scope(DefaultNumber.Three, canManage);
            parameters.Add(Params.Common.Id, id, DbType.Int32);
            return await dapperHandler.QuerySingleAsync<NewsSaveResult>(StoredProcedure.NewsManage, parameters, CommandType.StoredProcedure);
        }

        /// <summary>
        /// Removes a gallery image or attachment of an editable item.
        /// </summary>
        /// <remarks>
        /// Purpose: The remove action of a file on the edit form.
        /// Request Flow: INewsService.DeleteFileAsync() -> INewsRepository.RemoveFileAsync() -> SQL Server.
        /// Validation Details: Parameter mapping only.
        /// Business Logic: Passes the scope and the right; the procedure deletes the row and answers its stored name.
        /// Repository Interaction: Runs StoredProcedure.NewsManage with ActionId DefaultNumber.Eight (remove file) through IDapperHandler.QuerySingleAsync.
        /// Response Details: The outcome row with the stored file name.
        /// </remarks>
        /// <param name="canManage">True when the caller holds Read/Write on the News feature.</param>
        /// <param name="newsId">The item.</param>
        /// <param name="fileId">The file.</param>
        /// <returns>The outcome.</returns>
        public async Task<NewsFileRemoveResult> RemoveFileAsync(bool canManage, int newsId, int fileId)
        {
            var parameters = Scope(DefaultNumber.Eight, canManage);
            parameters.Add(Params.News.NewsId, newsId, DbType.Int32);
            parameters.Add(Params.Common.FileId, fileId, DbType.Int32);
            return await dapperHandler.QuerySingleAsync<NewsFileRemoveResult>(StoredProcedure.NewsManage, parameters, CommandType.StoredProcedure);
        }

        #endregion DELETE Methods

        #region Helpers

        /// <summary>
        /// Starts the parameter set of a call: the action, the diocese of the signed-in user, the parish of a Parish portal user (NULL for a diocese user), the caller and
        /// the right. The service has already checked that the token belongs to the calling portal, so the token's parish is the portal's scope.
        /// </summary>
        /// <param name="action">The action.</param>
        /// <param name="canManage">True when the caller holds Read/Write on the News feature.</param>
        /// <returns>The parameter set.</returns>
        public DynamicParameters Scope(DefaultNumber action, bool canManage)
        {
            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.ActionId, (int)action, DbType.Int32);
            parameters.Add(Params.Common.DioceseId, userContext.DioceseId, DbType.Int32);
            parameters.Add(Params.Common.ParishId, userContext.ParishId > 0 ? userContext.ParishId : null, DbType.Int32);
            parameters.Add(Params.Common.CallerId, userContext.UserId, DbType.Int32);
            parameters.Add(Params.Common.CanManage, canManage, DbType.Boolean);
            return parameters;
        }

        /// <summary>
        /// Adds the item columns an insert and an update share; the date and time are converted from their validated wire formats and the instants to UTC.
        /// </summary>
        /// <param name="parameters">The parameter set of the call.</param>
        /// <param name="input">The form.</param>
        public static void AddItemParameters(DynamicParameters parameters, NewsDTO input)
        {
            ArgumentNullException.ThrowIfNull(parameters);
            ArgumentNullException.ThrowIfNull(input);
            parameters.Add(Params.Common.CategoryId, input.CategoryId, DbType.Int32);
            parameters.Add(Params.News.NewsType, input.NewsType, DbType.Byte);
            parameters.Add(Params.Common.Title, input.Title, DbType.String, size: NewsLimits.TitleMaxLength);
            parameters.Add(Params.News.NewsDate, ConversionHelper.ToDateOnlyNull(input.NewsDate, NewsLimits.DateFormat)?.ToDateTime(TimeOnly.MinValue), DbType.Date);
            parameters.Add(Params.News.NewsTime, ConversionHelper.ToTimeOnlyNull(input.NewsTime, NewsLimits.TimeFormat)?.ToTimeSpan(), DbType.Time);
            parameters.Add(Params.News.Author, string.IsNullOrWhiteSpace(input.Author) ? null : input.Author, DbType.String, size: NewsLimits.AuthorMaxLength);
            parameters.Add(Params.Common.ShortDescription, input.ShortDescription, DbType.String, size: NewsLimits.ShortDescriptionMaxLength);
            parameters.Add(Params.Common.Description, input.Description, DbType.String, size: -1);
            parameters.Add(Params.News.VideoUrl, string.IsNullOrWhiteSpace(input.VideoUrl) ? null : input.VideoUrl, DbType.String, size: NewsLimits.UrlMaxLength);
            parameters.Add(Params.News.SourceUrl, string.IsNullOrWhiteSpace(input.SourceUrl) ? null : input.SourceUrl, DbType.String, size: NewsLimits.UrlMaxLength);
            parameters.Add(Params.Common.Status, input.Status, DbType.Byte);
            parameters.Add(Params.Common.PublishAt, input.PublishAt?.UtcDateTime, DbType.DateTime2);
            parameters.Add(Params.Common.ExpiresAt, input.ExpiresAt?.UtcDateTime, DbType.DateTime2);
            parameters.Add(Params.Common.IsFeatured, input.IsFeatured, DbType.Boolean);
            parameters.Add(Params.Common.AllParishes, input.AllParishes, DbType.Boolean);
        }

        /// <summary>
        /// Builds a table-valued parameter of the table type StoredProcedure.NewsIdListType (the parishes or the roles of a save).
        /// </summary>
        /// <param name="ids">The identifiers (distinct, validated).</param>
        /// <returns>The table; the caller disposes it after the query ran.</returns>
        public static DataTable CreateIdTable(IReadOnlyList<int> ids)
        {
            ArgumentNullException.ThrowIfNull(ids);
            var table = new DataTable();
            table.Columns.Add("Id", typeof(int));
            foreach (int id in ids)
            {
                table.Rows.Add(id);
            }

            return table;
        }

        /// <summary>
        /// Builds a table-valued parameter of the table type StoredProcedure.NewsTagType (the tags of a save, trimmed).
        /// </summary>
        /// <param name="tags">The tags (distinct, validated).</param>
        /// <returns>The table; the caller disposes it after the query ran.</returns>
        public static DataTable CreateTagTable(IReadOnlyList<string> tags)
        {
            ArgumentNullException.ThrowIfNull(tags);
            var table = new DataTable();
            table.Columns.Add("Tag", typeof(string));
            foreach (string tag in tags)
            {
                table.Rows.Add(tag.Trim());
            }

            return table;
        }

        #endregion Helpers
    }
}
