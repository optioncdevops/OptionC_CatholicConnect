namespace CatholicConnect.DPCommon.Infrastructure.Repositories.Newsletter
{
    /// <summary>
    /// Dapper (SQL Server) implementation of INewsletterRepository for the DPCommon library (the Newsletter feature shared by the Diocese and Parish portals).
    /// Infrastructure Responsibility:
    /// - Calls dbo.usp_Newsletter_Manage through IDapperHandler for the diocese of UserContextData, narrowed to its parish for a Parish portal user (a diocese user has no parish),
    ///   with the signed-in user as @CallerId; reads the menu right through the portal's usp_ModuleRight_GetAccess; only Result DTOs leave this layer. The id table of the
    ///   parishes and roles is built by the shared NewsRepository.CreateIdTable (dbo.NewsIdListType).
    /// </summary>
    public class NewsletterRepository(IDapperHandler dapperHandler, UserContextData userContext): INewsletterRepository
    {
        #region GET Methods

        /// <summary>
        /// Reads the right of the signed-in user to the Newsletter feature of the calling portal.
        /// </summary>
        /// <remarks>
        /// Purpose: Let the service compute @CanManage from the menu right, read fresh from the database (never from the request).
        /// Request Flow: INewsletterService -> INewsletterRepository.GetAccessRightAsync() -> SQL Server.
        /// Validation Details: None; the service has already refused a token that does not belong to the portal.
        /// Business Logic: The portal (fixed by the controller, never inferred from the token) picks the procedure and the feature: the Parish portal is checked by
        /// Parish.usp_ModuleRight_GetAccess on the user's parish and feature NewsletterLimits.ParishNewsletterFeatureId, the Diocese portal by Diocese.usp_ModuleRight_GetAccess on
        /// the user's diocese and feature NewsletterLimits.DioceseNewsletterFeatureId; both with the user and the role of the token.
        /// Repository Interaction: Runs StoredProcedure.ParishModuleRightGetAccess or StoredProcedure.DioceseModuleRightGetAccess through IDapperHandler.ExecuteScalarAsync.
        /// Response Details: 1 Read/Write, 2 Read Only, 0 Deny.
        /// </remarks>
        /// <param name="portal">The calling portal.</param>
        /// <returns>The access right value.</returns>
        public async Task<int> GetAccessRightAsync(NewsletterPortal portal)
        {
            var parameters = new DynamicParameters();
            bool parishPortal = portal == NewsletterPortal.Parish;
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
            parameters.Add(Params.Common.FeatureId, parishPortal ? NewsletterLimits.ParishNewsletterFeatureId : NewsletterLimits.DioceseNewsletterFeatureId, DbType.Int32);
            int accessRight = await dapperHandler.ExecuteScalarAsync<int>(parishPortal ? StoredProcedure.ParishModuleRightGetAccess : StoredProcedure.DioceseModuleRightGetAccess, parameters, CommandType.StoredProcedure);
            return accessRight;
        }

        /// <summary>
        /// Reads one page of the newsletters the caller may see, and the total count.
        /// </summary>
        /// <remarks>
        /// Purpose: Fill the archive grid and the Current Issues strip of the Newsletter page (server-side paging, search, sort and filters).
        /// Request Flow: INewsletterService.GetListAsync() -> INewsletterRepository.GetListAsync() -> SQL Server.
        /// Validation Details: None; the query DTO was validated before the action ran.
        /// Business Logic: Passes the scope, the right, the filters and the paging as given; the procedure applies the visibility rule of the portal.
        /// Repository Interaction: Runs StoredProcedure.NewsletterManage with ActionId DefaultNumber.Five (list) through IDapperHandler.QueryMultipleAsync.
        /// Response Details: A PagedResult of NewsletterListResult.
        /// </remarks>
        /// <param name="canManage">True when the caller holds Read/Write on the Newsletter feature.</param>
        /// <param name="query">The paging, search, sort and filters.</param>
        /// <returns>The page and the total count.</returns>
        public async Task<PagedResult<NewsletterListResult>> GetListAsync(bool canManage, NewsletterQueryDTO query)
        {
            ArgumentNullException.ThrowIfNull(query);
            var parameters = Scope(DefaultNumber.Five, canManage);
            parameters.Add(Params.Newsletter.PublicationId, query.PublicationId, DbType.Int32);
            parameters.Add(Params.Common.Status, query.Status, DbType.Byte);
            parameters.Add(Params.Common.IsFeatured, query.IsFeatured, DbType.Boolean);
            parameters.Add(Params.Newsletter.IsCurrent, query.IsCurrent, DbType.Boolean);
            parameters.Add(Params.Common.Year, query.Year, DbType.Int32);
            parameters.Add(Params.Common.Source, query.Source, DbType.Byte);
            parameters.Add(Params.Common.PageNumber, query.PageNumber, DbType.Int32);
            parameters.Add(Params.Common.PageSize, query.PageSize, DbType.Int32);
            parameters.Add(Params.Common.Search, query.Search, DbType.String, size: Constant.Paging.MaxSearchLength);
            parameters.Add(Params.Common.SortBy, query.SortBy, DbType.String, size: Constant.Paging.MaxSortByLength);
            parameters.Add(Params.Common.SortDescending, query.SortDescending, DbType.Boolean);
            var page = await dapperHandler.QueryMultipleAsync(StoredProcedure.NewsletterManage, parameters, async grid => new PagedResult<NewsletterListResult>
            {
                Items = [.. await grid.ReadAsync<NewsletterListResult>()],
                TotalCount = await grid.ReadSingleAsync<int>(),
                PageNumber = query.PageNumber,
                PageSize = query.PageSize
            }, CommandType.StoredProcedure);
            return page;
        }

        /// <summary>
        /// Reads one newsletter the caller may see with its parishes, roles and issue file.
        /// </summary>
        /// <remarks>
        /// Purpose: Fill the edit form and the view page.
        /// Request Flow: INewsletterService.GetByIdAsync() -> INewsletterRepository.GetByIdAsync() -> SQL Server.
        /// Validation Details: None.
        /// Business Logic: A newsletter the caller may not see answers four empty result sets, read as null.
        /// Repository Interaction: Runs StoredProcedure.NewsletterManage with ActionId DefaultNumber.Four (get by id) through IDapperHandler.QueryMultipleAsync.
        /// Response Details: The newsletter with its lists, or null.
        /// </remarks>
        /// <param name="canManage">True when the caller holds Read/Write on the Newsletter feature.</param>
        /// <param name="id">The identifier.</param>
        /// <returns>The newsletter, or null when it is not visible.</returns>
        public async Task<NewsletterDetailResult?> GetByIdAsync(bool canManage, int id)
        {
            var parameters = Scope(DefaultNumber.Four, canManage);
            parameters.Add(Params.Common.Id, id, DbType.Int32);
            var detail = await dapperHandler.QueryMultipleAsync(StoredProcedure.NewsletterManage, parameters, async grid =>
            {
                var item = await grid.ReadFirstOrDefaultAsync<NewsletterResult>();
                var parishes = await grid.ReadAsync<NewsletterLookupResult>();
                var roles = await grid.ReadAsync<NewsletterLookupResult>();
                var files = await grid.ReadAsync<NewsletterFileResult>();
                return item is null ? null : new NewsletterDetailResult { Item = item, Parishes = [.. parishes], Roles = [.. roles], Files = [.. files] };
            }, CommandType.StoredProcedure);
            return detail;
        }

        /// <summary>
        /// Reads the publications, the roles and (Diocese portal) the parishes the form offers.
        /// </summary>
        /// <remarks>
        /// Purpose: Fill the selects of the form and the Publication filter of the list.
        /// Request Flow: INewsletterService.GetOptionsAsync() -> INewsletterRepository.GetOptionsAsync() -> SQL Server.
        /// Validation Details: None.
        /// Business Logic: Three result sets read in one round trip; the parishes are empty for a Parish portal user.
        /// Repository Interaction: Runs StoredProcedure.NewsletterManage with ActionId DefaultNumber.Six (options) through IDapperHandler.QueryMultipleAsync.
        /// Response Details: The options.
        /// </remarks>
        /// <returns>The options.</returns>
        public async Task<NewsletterOptionsResult> GetOptionsAsync()
        {
            var parameters = Scope(DefaultNumber.Six, false);
            var options = await dapperHandler.QueryMultipleAsync(StoredProcedure.NewsletterManage, parameters, async grid => new NewsletterOptionsResult
            {
                Publications = [.. await grid.ReadAsync<NewsletterPublicationOptionResult>()],
                Roles = [.. await grid.ReadAsync<NewsletterLookupResult>()],
                Parishes = [.. await grid.ReadAsync<NewsletterLookupResult>()]
            }, CommandType.StoredProcedure);
            return options;
        }

        /// <summary>
        /// Reads the stored cover (no kind) or issue file (kind 2) of a newsletter the caller may see.
        /// </summary>
        /// <remarks>
        /// Purpose: Serve a cover or an issue file only after the newsletter's visibility is checked.
        /// Request Flow: INewsletterService.GetCoverAsync() / GetIssueFileAsync() -> INewsletterRepository.GetStoredFileAsync() -> SQL Server.
        /// Validation Details: None.
        /// Business Logic: The procedure applies the visibility rule of actions 4 and 5; no row for a newsletter the caller may not see, no cover or no issue file.
        /// Repository Interaction: Runs StoredProcedure.NewsletterManage with ActionId DefaultNumber.Nine (file info) through IDapperHandler.QueryFirstOrDefaultAsync.
        /// Response Details: The stored file, or null.
        /// </remarks>
        /// <param name="canManage">True when the caller holds Read/Write on the Newsletter feature.</param>
        /// <param name="newsletterId">The newsletter.</param>
        /// <param name="kind">NewsletterFileKind.IssueFile for the issue file, or null for the cover.</param>
        /// <returns>The stored file, or null.</returns>
        public async Task<NewsletterStoredFileResult?> GetStoredFileAsync(bool canManage, int newsletterId, NewsletterFileKind? kind)
        {
            var parameters = Scope(DefaultNumber.Nine, canManage);
            parameters.Add(Params.Newsletter.NewsletterId, newsletterId, DbType.Int32);
            parameters.Add(Params.Common.Kind, kind is null ? null : (byte)kind.Value, DbType.Byte);
            return await dapperHandler.QueryFirstOrDefaultAsync<NewsletterStoredFileResult>(StoredProcedure.NewsletterManage, parameters, CommandType.StoredProcedure);
        }

        #endregion GET Methods

        #region POST Methods

        /// <summary>
        /// Adds a newsletter in the caller's scope with its parishes and roles.
        /// </summary>
        /// <remarks>
        /// Purpose: Save the add form.
        /// Request Flow: INewsletterService.AddAsync() -> INewsletterRepository.AddAsync() -> SQL Server.
        /// Validation Details: Parameter mapping only; the issue date is converted with ConversionHelper from the validated wire format.
        /// Business Logic: Passes the scope, the right and the caller (the creator); the procedure checks the publication, the roles, the parishes and the file of a Published File
        /// newsletter, clears the other current issue and inserts in one transaction.
        /// Repository Interaction: Runs StoredProcedure.NewsletterManage with ActionId DefaultNumber.One (insert) through IDapperHandler.QuerySingleAsync.
        /// Response Details: The outcome row: the new identifier, or a NewsletterSaveStatus.
        /// </remarks>
        /// <param name="canManage">True when the caller holds Read/Write on the Newsletter feature.</param>
        /// <param name="input">The form.</param>
        /// <returns>The outcome.</returns>
        public async Task<NewsletterSaveResult> AddAsync(bool canManage, NewsletterDTO input)
        {
            ArgumentNullException.ThrowIfNull(input);
            using var parishes = NewsRepository.CreateIdTable(input.ParishIds);
            using var roles = NewsRepository.CreateIdTable(input.RoleIds);
            var parameters = Scope(DefaultNumber.One, canManage);
            AddItemParameters(parameters, input);
            parameters.Add(Params.Common.ParishIds, parishes.AsTableValuedParameter(StoredProcedure.NewsIdListType));
            parameters.Add(Params.Common.RoleIds, roles.AsTableValuedParameter(StoredProcedure.NewsIdListType));
            return await dapperHandler.QuerySingleAsync<NewsletterSaveResult>(StoredProcedure.NewsletterManage, parameters, CommandType.StoredProcedure);
        }

        /// <summary>
        /// Records the stored issue file of an editable newsletter; it replaces the previous one.
        /// </summary>
        /// <remarks>
        /// Purpose: Save an uploaded issue file after the service stored its bytes.
        /// Request Flow: INewsletterService.UploadIssueFileAsync() -> INewsletterRepository.AddFileAsync() -> SQL Server.
        /// Validation Details: Parameter mapping only.
        /// Business Logic: Passes the scope, the right and the caller (the creator); the procedure refuses a newsletter the caller may not change and removes the previous issue file
        /// in the same transaction.
        /// Repository Interaction: Runs StoredProcedure.NewsletterManage with ActionId DefaultNumber.Seven (add file) through IDapperHandler.QuerySingleAsync.
        /// Response Details: The outcome row: the new file identifier or a NewsletterSaveStatus, and the replaced file.
        /// </remarks>
        /// <param name="canManage">True when the caller holds Read/Write on the Newsletter feature.</param>
        /// <param name="input">The stored file.</param>
        /// <returns>The outcome.</returns>
        public async Task<NewsletterFileReplaceResult> AddFileAsync(bool canManage, NewsletterFileStoreDTO input)
        {
            ArgumentNullException.ThrowIfNull(input);
            var parameters = Scope(DefaultNumber.Seven, canManage);
            parameters.Add(Params.Newsletter.NewsletterId, input.NewsletterId, DbType.Int32);
            parameters.Add(Params.Common.OriginalName, input.OriginalName, DbType.String, size: NewsLimits.OriginalNameMaxLength);
            parameters.Add(Params.Common.StoredName, input.StoredName, DbType.String, size: NewsLimits.StoredNameMaxLength);
            parameters.Add(Params.Common.ContentType, input.ContentType, DbType.String, size: NewsLimits.ContentTypeMaxLength);
            parameters.Add(Params.Common.SizeBytes, input.SizeBytes, DbType.Int32);
            return await dapperHandler.QuerySingleAsync<NewsletterFileReplaceResult>(StoredProcedure.NewsletterManage, parameters, CommandType.StoredProcedure);
        }

        #endregion POST Methods

        #region PUT Methods

        /// <summary>
        /// Updates a newsletter of the caller's scope and replaces its parishes and roles.
        /// </summary>
        /// <remarks>
        /// Purpose: Save the edit form.
        /// Request Flow: INewsletterService.UpdateAsync() -> INewsletterRepository.UpdateAsync() -> SQL Server.
        /// Validation Details: Parameter mapping only.
        /// Business Logic: Passes the scope, the right and the caller (the updater); the procedure checks the scope and the same rules as an insert and saves in one transaction.
        /// Repository Interaction: Runs StoredProcedure.NewsletterManage with ActionId DefaultNumber.Two (update) through IDapperHandler.QuerySingleAsync.
        /// Response Details: The outcome row: a NewsletterSaveStatus.
        /// </remarks>
        /// <param name="canManage">True when the caller holds Read/Write on the Newsletter feature.</param>
        /// <param name="input">The form with the identifier.</param>
        /// <returns>The outcome.</returns>
        public async Task<NewsletterSaveResult> UpdateAsync(bool canManage, NewsletterUpdateDTO input)
        {
            ArgumentNullException.ThrowIfNull(input);
            using var parishes = NewsRepository.CreateIdTable(input.ParishIds);
            using var roles = NewsRepository.CreateIdTable(input.RoleIds);
            var parameters = Scope(DefaultNumber.Two, canManage);
            parameters.Add(Params.Common.Id, input.Id, DbType.Int32);
            AddItemParameters(parameters, input);
            parameters.Add(Params.Common.ParishIds, parishes.AsTableValuedParameter(StoredProcedure.NewsIdListType));
            parameters.Add(Params.Common.RoleIds, roles.AsTableValuedParameter(StoredProcedure.NewsIdListType));
            return await dapperHandler.QuerySingleAsync<NewsletterSaveResult>(StoredProcedure.NewsletterManage, parameters, CommandType.StoredProcedure);
        }

        /// <summary>
        /// Sets or removes the cover of an editable newsletter.
        /// </summary>
        /// <remarks>
        /// Purpose: Save an uploaded cover, or remove the cover.
        /// Request Flow: INewsletterService.UploadCoverAsync() / RemoveCoverAsync() -> INewsletterRepository.SetCoverAsync() -> SQL Server.
        /// Validation Details: Parameter mapping only.
        /// Business Logic: Passes the scope, the right and the caller (the updater); null names remove the cover; the procedure answers the replaced file.
        /// Repository Interaction: Runs StoredProcedure.NewsletterManage with ActionId DefaultNumber.Ten (set cover) through IDapperHandler.QuerySingleAsync.
        /// Response Details: The outcome row with the previous stored cover.
        /// </remarks>
        /// <param name="canManage">True when the caller holds Read/Write on the Newsletter feature.</param>
        /// <param name="input">The newsletter and the stored cover; null names remove it.</param>
        /// <returns>The outcome.</returns>
        public async Task<NewsletterFileReplaceResult> SetCoverAsync(bool canManage, NewsletterFileStoreDTO input)
        {
            ArgumentNullException.ThrowIfNull(input);
            var parameters = Scope(DefaultNumber.Ten, canManage);
            parameters.Add(Params.Newsletter.NewsletterId, input.NewsletterId, DbType.Int32);
            parameters.Add(Params.Common.OriginalName, string.IsNullOrEmpty(input.StoredName) ? null : input.OriginalName, DbType.String, size: NewsLimits.OriginalNameMaxLength);
            parameters.Add(Params.Common.StoredName, string.IsNullOrEmpty(input.StoredName) ? null : input.StoredName, DbType.String, size: NewsLimits.StoredNameMaxLength);
            return await dapperHandler.QuerySingleAsync<NewsletterFileReplaceResult>(StoredProcedure.NewsletterManage, parameters, CommandType.StoredProcedure);
        }

        /// <summary>
        /// Makes a newsletter of the caller's scope the current issue of its publication (clearing the other one), or not current.
        /// </summary>
        /// <remarks>
        /// Purpose: The Current Issue switch of the list and the view.
        /// Request Flow: INewsletterService.SetCurrentAsync() -> INewsletterRepository.SetCurrentAsync() -> SQL Server.
        /// Validation Details: Parameter mapping only.
        /// Business Logic: Passes the scope, the right and the caller (the updater); the procedure checks the scope as an update and clears the other current issue of the same
        /// publication and owner in the same transaction.
        /// Repository Interaction: Runs StoredProcedure.NewsletterManage with ActionId DefaultNumber.Eleven (set current) through IDapperHandler.QuerySingleAsync.
        /// Response Details: The outcome row: 1 or 0.
        /// </remarks>
        /// <param name="canManage">True when the caller holds Read/Write on the Newsletter feature.</param>
        /// <param name="input">The newsletter and the flag.</param>
        /// <returns>The outcome.</returns>
        public async Task<NewsletterSaveResult> SetCurrentAsync(bool canManage, NewsletterCurrentDTO input)
        {
            ArgumentNullException.ThrowIfNull(input);
            var parameters = Scope(DefaultNumber.Eleven, canManage);
            parameters.Add(Params.Common.Id, input.Id, DbType.Int32);
            parameters.Add(Params.Newsletter.IsCurrent, input.IsCurrent, DbType.Boolean);
            return await dapperHandler.QuerySingleAsync<NewsletterSaveResult>(StoredProcedure.NewsletterManage, parameters, CommandType.StoredProcedure);
        }

        #endregion PUT Methods

        #region DELETE Methods

        /// <summary>
        /// Deletes (soft delete) a newsletter of the caller's scope; its files stay.
        /// </summary>
        /// <remarks>
        /// Purpose: The delete action of the grid.
        /// Request Flow: INewsletterService.DeleteAsync() -> INewsletterRepository.DeleteAsync() -> SQL Server.
        /// Validation Details: Parameter mapping only.
        /// Business Logic: Passes the scope, the right and the caller (the updater).
        /// Repository Interaction: Runs StoredProcedure.NewsletterManage with ActionId DefaultNumber.Three (delete) through IDapperHandler.QuerySingleAsync.
        /// Response Details: The outcome row: 1 or 0.
        /// </remarks>
        /// <param name="canManage">True when the caller holds Read/Write on the Newsletter feature.</param>
        /// <param name="id">The identifier.</param>
        /// <returns>The outcome.</returns>
        public async Task<NewsletterSaveResult> DeleteAsync(bool canManage, int id)
        {
            var parameters = Scope(DefaultNumber.Three, canManage);
            parameters.Add(Params.Common.Id, id, DbType.Int32);
            return await dapperHandler.QuerySingleAsync<NewsletterSaveResult>(StoredProcedure.NewsletterManage, parameters, CommandType.StoredProcedure);
        }

        /// <summary>
        /// Removes the issue file of an editable newsletter that is not a Published File newsletter.
        /// </summary>
        /// <remarks>
        /// Purpose: The remove action of the issue file on the edit form.
        /// Request Flow: INewsletterService.DeleteIssueFileAsync() -> INewsletterRepository.RemoveFileAsync() -> SQL Server.
        /// Validation Details: Parameter mapping only.
        /// Business Logic: Passes the scope and the right; the procedure refuses the file of a Published File newsletter (-9), deletes the row and answers its stored name.
        /// Repository Interaction: Runs StoredProcedure.NewsletterManage with ActionId DefaultNumber.Eight (remove file) through IDapperHandler.QuerySingleAsync.
        /// Response Details: The outcome row with the stored file name.
        /// </remarks>
        /// <param name="canManage">True when the caller holds Read/Write on the Newsletter feature.</param>
        /// <param name="newsletterId">The newsletter.</param>
        /// <returns>The outcome.</returns>
        public async Task<NewsletterFileRemoveResult> RemoveFileAsync(bool canManage, int newsletterId)
        {
            var parameters = Scope(DefaultNumber.Eight, canManage);
            parameters.Add(Params.Newsletter.NewsletterId, newsletterId, DbType.Int32);
            return await dapperHandler.QuerySingleAsync<NewsletterFileRemoveResult>(StoredProcedure.NewsletterManage, parameters, CommandType.StoredProcedure);
        }

        #endregion DELETE Methods

        #region Helpers

        /// <summary>
        /// Starts the parameter set of a call: the action, the diocese of the signed-in user, the parish of a Parish portal user (NULL for a diocese user), the caller and the
        /// right. The service has already checked that the token belongs to the calling portal, so the token's parish is the portal's scope.
        /// </summary>
        /// <param name="action">The action.</param>
        /// <param name="canManage">True when the caller holds Read/Write on the Newsletter feature.</param>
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
        /// Adds the newsletter columns an insert and an update share; the issue date is converted from its validated wire format and the instants to UTC; an empty optional text
        /// is sent as NULL.
        /// </summary>
        /// <param name="parameters">The parameter set of the call.</param>
        /// <param name="input">The form.</param>
        public static void AddItemParameters(DynamicParameters parameters, NewsletterDTO input)
        {
            ArgumentNullException.ThrowIfNull(parameters);
            ArgumentNullException.ThrowIfNull(input);
            parameters.Add(Params.Newsletter.PublicationId, input.PublicationId, DbType.Int32);
            parameters.Add(Params.Common.Title, input.Title, DbType.String, size: NewsLimits.TitleMaxLength);
            parameters.Add(Params.Newsletter.IssuePeriod, string.IsNullOrWhiteSpace(input.IssuePeriod) ? null : input.IssuePeriod, DbType.String, size: NewsletterLimits.IssuePeriodMaxLength);
            parameters.Add(Params.Common.IssueDate, ConversionHelper.ToDateOnlyNull(input.IssueDate, NewsLimits.DateFormat)?.ToDateTime(TimeOnly.MinValue), DbType.Date);
            parameters.Add(Params.Common.ShortDescription, string.IsNullOrWhiteSpace(input.ShortDescription) ? null : input.ShortDescription, DbType.String, size: NewsLimits.ShortDescriptionMaxLength);
            parameters.Add(Params.Newsletter.SourceType, input.SourceType, DbType.Byte);
            parameters.Add(Params.Newsletter.ExternalUrl, string.IsNullOrWhiteSpace(input.ExternalUrl) ? null : input.ExternalUrl, DbType.String, size: NewsLimits.UrlMaxLength);
            parameters.Add(Params.Newsletter.IsCurrent, input.IsCurrent, DbType.Boolean);
            parameters.Add(Params.Common.Status, input.Status, DbType.Byte);
            parameters.Add(Params.Common.PublishAt, input.PublishAt?.UtcDateTime, DbType.DateTime2);
            parameters.Add(Params.Common.ExpiresAt, input.ExpiresAt?.UtcDateTime, DbType.DateTime2);
            parameters.Add(Params.Common.IsFeatured, input.IsFeatured, DbType.Boolean);
            parameters.Add(Params.Common.AllParishes, input.AllParishes, DbType.Boolean);
        }

        #endregion Helpers
    }
}
