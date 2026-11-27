namespace CatholicConnect.DPCommon.Infrastructure.Repositories.Circular
{
    /// <summary>
    /// Dapper (SQL Server) implementation of ICircularRepository for the DPCommon library (the Circulars feature shared by the Diocese and Parish portals).
    /// Infrastructure Responsibility:
    /// - Calls dbo.usp_Circular_Manage through IDapperHandler for the diocese of UserContextData, narrowed to its parish for a Parish portal user (a diocese user has no parish),
    ///   with the signed-in user as @CallerId; reads the menu right through the portal's usp_ModuleRight_GetAccess; only Result DTOs leave this layer. The id table of the
    ///   parishes and roles is built by the shared NewsRepository.CreateIdTable (dbo.NewsIdListType).
    /// </summary>
    public class CircularRepository(IDapperHandler dapperHandler, UserContextData userContext): ICircularRepository
    {
        #region GET Methods

        /// <summary>
        /// Reads the right of the signed-in user to the Circulars feature of the calling portal.
        /// </summary>
        /// <remarks>
        /// Purpose: Let the service compute @CanManage from the menu right, read fresh from the database (never from the request).
        /// Request Flow: ICircularService -> ICircularRepository.GetAccessRightAsync() -> SQL Server.
        /// Validation Details: None; the service has already refused a token that does not belong to the portal.
        /// Business Logic: The portal (fixed by the controller, never inferred from the token) picks the procedure and the feature: the Parish portal is checked by
        /// Parish.usp_ModuleRight_GetAccess on the user's parish and feature CircularLimits.ParishCircularFeatureId, the Diocese portal by Diocese.usp_ModuleRight_GetAccess on the
        /// user's diocese and feature CircularLimits.DioceseCircularFeatureId; both with the user and the role of the token.
        /// Repository Interaction: Runs StoredProcedure.ParishModuleRightGetAccess or StoredProcedure.DioceseModuleRightGetAccess through IDapperHandler.ExecuteScalarAsync.
        /// Response Details: 1 Read/Write, 2 Read Only, 0 Deny.
        /// </remarks>
        /// <param name="portal">The calling portal.</param>
        /// <returns>The access right value.</returns>
        public async Task<int> GetAccessRightAsync(CircularPortal portal)
        {
            var parameters = new DynamicParameters();
            bool parishPortal = portal == CircularPortal.Parish;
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
            parameters.Add(Params.Common.FeatureId, parishPortal ? CircularLimits.ParishCircularFeatureId : CircularLimits.DioceseCircularFeatureId, DbType.Int32);
            int accessRight = await dapperHandler.ExecuteScalarAsync<int>(parishPortal ? StoredProcedure.ParishModuleRightGetAccess : StoredProcedure.DioceseModuleRightGetAccess, parameters, CommandType.StoredProcedure);
            return accessRight;
        }

        /// <summary>
        /// Reads one page of the circulars the caller may see, and the total count.
        /// </summary>
        /// <remarks>
        /// Purpose: Fill the grid of the Circulars page (server-side paging, search, sort and filters).
        /// Request Flow: ICircularService.GetListAsync() -> ICircularRepository.GetListAsync() -> SQL Server.
        /// Validation Details: None; the query DTO was validated before the action ran.
        /// Business Logic: Passes the scope, the right, the filters and the paging as given; the procedure applies the visibility rule of the portal.
        /// Repository Interaction: Runs StoredProcedure.CircularManage with ActionId DefaultNumber.Five (list) through IDapperHandler.QueryMultipleAsync.
        /// Response Details: A PagedResult of CircularListResult.
        /// </remarks>
        /// <param name="canManage">True when the caller holds Read/Write on the Circulars feature.</param>
        /// <param name="query">The paging, search, sort and filters.</param>
        /// <returns>The page and the total count.</returns>
        public async Task<PagedResult<CircularListResult>> GetListAsync(bool canManage, CircularQueryDTO query)
        {
            ArgumentNullException.ThrowIfNull(query);
            var parameters = Scope(DefaultNumber.Five, canManage);
            parameters.Add(Params.Common.CategoryId, query.CategoryId, DbType.Int32);
            parameters.Add(Params.Circular.IssuedById, query.IssuedById, DbType.Int32);
            parameters.Add(Params.Common.Year, query.Year, DbType.Int32);
            parameters.Add(Params.Common.Status, query.Status, DbType.Byte);
            parameters.Add(Params.Circular.LanguageId, query.LanguageId, DbType.Int32);
            parameters.Add(Params.Common.IsFeatured, query.IsFeatured, DbType.Boolean);
            parameters.Add(Params.Common.Source, query.Source, DbType.Byte);
            parameters.Add(Params.Circular.PendingAcknowledgment, query.PendingAcknowledgment, DbType.Boolean);
            parameters.Add(Params.Common.PageNumber, query.PageNumber, DbType.Int32);
            parameters.Add(Params.Common.PageSize, query.PageSize, DbType.Int32);
            parameters.Add(Params.Common.Search, query.Search, DbType.String, size: Constant.Paging.MaxSearchLength);
            parameters.Add(Params.Common.SortBy, query.SortBy, DbType.String, size: Constant.Paging.MaxSortByLength);
            parameters.Add(Params.Common.SortDescending, query.SortDescending, DbType.Boolean);
            var page = await dapperHandler.QueryMultipleAsync(StoredProcedure.CircularManage, parameters, async grid => new PagedResult<CircularListResult>
            {
                Items = [.. await grid.ReadAsync<CircularListResult>()],
                TotalCount = await grid.ReadSingleAsync<int>(),
                PageNumber = query.PageNumber,
                PageSize = query.PageSize
            }, CommandType.StoredProcedure);
            return page;
        }

        /// <summary>
        /// Reads one circular the caller may see with its parishes, roles, files and the acknowledgment.
        /// </summary>
        /// <remarks>
        /// Purpose: Fill the edit form and the view page.
        /// Request Flow: ICircularService.GetByIdAsync() -> ICircularRepository.GetByIdAsync() -> SQL Server.
        /// Validation Details: None.
        /// Business Logic: A circular the caller may not see answers six empty result sets, read as null. The fifth result set is the acknowledgment of the caller's parish
        /// (Parish portal), the sixth the summary counts (Diocese portal manager, acknowledgment required); the one the portal answers becomes Acknowledgment.
        /// Repository Interaction: Runs StoredProcedure.CircularManage with ActionId DefaultNumber.Four (get by id) through IDapperHandler.QueryMultipleAsync.
        /// Response Details: The circular with its lists, or null.
        /// </remarks>
        /// <param name="canManage">True when the caller holds Read/Write on the Circulars feature.</param>
        /// <param name="id">The identifier.</param>
        /// <returns>The circular, or null when it is not visible.</returns>
        public async Task<CircularDetailResult?> GetByIdAsync(bool canManage, int id)
        {
            var parameters = Scope(DefaultNumber.Four, canManage);
            parameters.Add(Params.Common.Id, id, DbType.Int32);
            var detail = await dapperHandler.QueryMultipleAsync(StoredProcedure.CircularManage, parameters, async grid =>
            {
                var item = await grid.ReadFirstOrDefaultAsync<CircularResult>();
                var parishes = await grid.ReadAsync<CircularLookupResult>();
                var roles = await grid.ReadAsync<CircularLookupResult>();
                var files = await grid.ReadAsync<CircularFileResult>();
                var parishAcknowledgment = await grid.ReadFirstOrDefaultAsync<CircularParishAcknowledgmentResult>();
                var summary = await grid.ReadFirstOrDefaultAsync<CircularAcknowledgmentSummaryResult>();
                return item is null ? null : new CircularDetailResult { Item = item, Parishes = [.. parishes], Roles = [.. roles], Files = [.. files], Acknowledgment = (object?)parishAcknowledgment ?? summary };
            }, CommandType.StoredProcedure);
            return detail;
        }

        /// <summary>
        /// Reads the categories, the issuers, the languages, the roles and (Diocese portal) the parishes the form offers.
        /// </summary>
        /// <remarks>
        /// Purpose: Fill the selects of the form and the filters of the list.
        /// Request Flow: ICircularService.GetOptionsAsync() -> ICircularRepository.GetOptionsAsync() -> SQL Server.
        /// Validation Details: None.
        /// Business Logic: Five result sets read in one round trip; the parishes are empty for a Parish portal user.
        /// Repository Interaction: Runs StoredProcedure.CircularManage with ActionId DefaultNumber.Six (options) through IDapperHandler.QueryMultipleAsync.
        /// Response Details: The options.
        /// </remarks>
        /// <returns>The options.</returns>
        public async Task<CircularOptionsResult> GetOptionsAsync()
        {
            var parameters = Scope(DefaultNumber.Six, false);
            var options = await dapperHandler.QueryMultipleAsync(StoredProcedure.CircularManage, parameters, async grid => new CircularOptionsResult
            {
                Categories = [.. await grid.ReadAsync<CircularOptionResult>()],
                Issuers = [.. await grid.ReadAsync<CircularOptionResult>()],
                Languages = [.. await grid.ReadAsync<CircularLookupResult>()],
                Roles = [.. await grid.ReadAsync<CircularLookupResult>()],
                Parishes = [.. await grid.ReadAsync<CircularLookupResult>()]
            }, CommandType.StoredProcedure);
            return options;
        }

        /// <summary>
        /// Reads at most 20 circulars of the caller's owner that can be superseded.
        /// </summary>
        /// <remarks>
        /// Purpose: Fill the searchable Supersedes select of the form.
        /// Request Flow: ICircularService.GetSupersedeOptionsAsync() -> ICircularRepository.GetSupersedeOptionsAsync() -> SQL Server.
        /// Validation Details: None; the query DTO was validated before the action ran.
        /// Business Logic: Passes the scope, the right, the search and the circular being edited; the procedure leaves out the circulars already superseded and those that
        /// supersede the edited one (no cycle).
        /// Repository Interaction: Runs StoredProcedure.CircularManage with ActionId DefaultNumber.Thirteen (supersede options) through IDapperHandler.QueryAsync.
        /// Response Details: The circulars, latest issue first.
        /// </remarks>
        /// <param name="canManage">True when the caller holds Read/Write on the Circulars feature (no rows otherwise).</param>
        /// <param name="query">The search and the circular being edited.</param>
        /// <returns>The circulars.</returns>
        public async Task<List<CircularSupersedeOptionResult>> GetSupersedeOptionsAsync(bool canManage, CircularSupersedeQueryDTO query)
        {
            ArgumentNullException.ThrowIfNull(query);
            var parameters = Scope(DefaultNumber.Thirteen, canManage);
            parameters.Add(Params.Common.Search, string.IsNullOrWhiteSpace(query.Search) ? null : query.Search.Trim(), DbType.String, size: Constant.Paging.MaxSearchLength);
            parameters.Add(Params.Circular.ExcludeId, query.ExcludeId, DbType.Int32);
            return [.. await dapperHandler.QueryAsync<CircularSupersedeOptionResult>(StoredProcedure.CircularManage, parameters, CommandType.StoredProcedure)];
        }

        /// <summary>
        /// Reads the stored circular file or an attachment of a circular the caller may see.
        /// </summary>
        /// <remarks>
        /// Purpose: Serve a file only after the circular's visibility is checked.
        /// Request Flow: ICircularService.GetCircularFileAsync() / GetAttachmentAsync() -> ICircularRepository.GetStoredFileAsync() -> SQL Server.
        /// Validation Details: None.
        /// Business Logic: The procedure applies the visibility rule of actions 4 and 5; no row for a circular the caller may not see or a file it does not hold.
        /// Repository Interaction: Runs StoredProcedure.CircularManage with ActionId DefaultNumber.Nine (file info) through IDapperHandler.QueryFirstOrDefaultAsync.
        /// Response Details: The stored file, or null.
        /// </remarks>
        /// <param name="canManage">True when the caller holds Read/Write on the Circulars feature.</param>
        /// <param name="key">The circular, the kind and the attachment.</param>
        /// <returns>The stored file, or null.</returns>
        public async Task<CircularStoredFileResult?> GetStoredFileAsync(bool canManage, CircularFileKeyDTO key)
        {
            ArgumentNullException.ThrowIfNull(key);
            var parameters = Scope(DefaultNumber.Nine, canManage);
            parameters.Add(Params.Circular.CircularId, key.CircularId, DbType.Int32);
            parameters.Add(Params.Common.Kind, (byte)key.Kind, DbType.Byte);
            parameters.Add(Params.Common.FileId, key.FileId, DbType.Int32);
            return await dapperHandler.QueryFirstOrDefaultAsync<CircularStoredFileResult>(StoredProcedure.CircularManage, parameters, CommandType.StoredProcedure);
        }

        /// <summary>
        /// Reads the acknowledgment report of a diocese circular: the summary and one page of the target parishes.
        /// </summary>
        /// <remarks>
        /// Purpose: Fill the summary tiles and the grid of the acknowledgment report page (Diocese portal).
        /// Request Flow: ICircularService.GetAcknowledgmentReportAsync() -> ICircularRepository.GetReportAsync() -> SQL Server.
        /// Validation Details: None; the query DTO was validated before the action ran.
        /// Business Logic: The procedure answers no summary row unless the circular is a live diocese circular of the caller's diocese that requires acknowledgment and the
        /// caller manages the feature in the Diocese portal; that is read as null.
        /// Repository Interaction: Runs StoredProcedure.CircularManage with ActionId DefaultNumber.Twelve (report) through IDapperHandler.QueryMultipleAsync.
        /// Response Details: The report, or null.
        /// </remarks>
        /// <param name="canManage">True when the caller holds Read/Write on the Circulars feature.</param>
        /// <param name="query">The circular, the paging, search, sort and status filter.</param>
        /// <returns>The report, or null.</returns>
        public async Task<CircularAcknowledgmentReportResult?> GetReportAsync(bool canManage, CircularAcknowledgmentQueryDTO query)
        {
            ArgumentNullException.ThrowIfNull(query);
            var parameters = Scope(DefaultNumber.Twelve, canManage);
            parameters.Add(Params.Circular.CircularId, query.CircularId, DbType.Int32);
            parameters.Add(Params.Common.Status, query.Status, DbType.Byte);
            parameters.Add(Params.Common.PageNumber, query.PageNumber, DbType.Int32);
            parameters.Add(Params.Common.PageSize, query.PageSize, DbType.Int32);
            parameters.Add(Params.Common.Search, query.Search, DbType.String, size: Constant.Paging.MaxSearchLength);
            parameters.Add(Params.Common.SortBy, query.SortBy, DbType.String, size: Constant.Paging.MaxSortByLength);
            parameters.Add(Params.Common.SortDescending, query.SortDescending, DbType.Boolean);
            var report = await dapperHandler.QueryMultipleAsync(StoredProcedure.CircularManage, parameters, async grid =>
            {
                var summary = await grid.ReadFirstOrDefaultAsync<CircularAcknowledgmentSummaryResult>();
                var rows = await grid.ReadAsync<CircularAcknowledgmentRowResult>();
                int total = await grid.ReadSingleAsync<int>();
                return summary is null ? null : new CircularAcknowledgmentReportResult
                {
                    Summary = summary,
                    Page = new PagedResult<CircularAcknowledgmentRowResult> { Items = [.. rows], TotalCount = total, PageNumber = query.PageNumber, PageSize = query.PageSize }
                };
            }, CommandType.StoredProcedure);
            return report;
        }

        #endregion GET Methods

        #region POST Methods

        /// <summary>
        /// Adds a circular in the caller's scope with its parishes and roles; an empty number is assigned.
        /// </summary>
        /// <remarks>
        /// Purpose: Save the add form.
        /// Request Flow: ICircularService.AddAsync() -> ICircularRepository.AddAsync() -> SQL Server.
        /// Validation Details: Parameter mapping only; the dates are converted with ConversionHelper from the validated wire format.
        /// Business Logic: Passes the scope, the right and the caller (the creator); the procedure checks the issuer, the language, the category, the roles, the parishes, the
        /// circular to supersede, the file of a Published circular and the number, assigns an empty number and inserts in one transaction.
        /// Repository Interaction: Runs StoredProcedure.CircularManage with ActionId DefaultNumber.One (insert) through IDapperHandler.QuerySingleAsync.
        /// Response Details: The outcome row: the new identifier, or a CircularSaveStatus.
        /// </remarks>
        /// <param name="canManage">True when the caller holds Read/Write on the Circulars feature.</param>
        /// <param name="input">The form.</param>
        /// <returns>The outcome.</returns>
        public async Task<CircularSaveResult> AddAsync(bool canManage, CircularDTO input)
        {
            ArgumentNullException.ThrowIfNull(input);
            using var parishes = NewsRepository.CreateIdTable(input.ParishIds);
            using var roles = NewsRepository.CreateIdTable(input.RoleIds);
            var parameters = Scope(DefaultNumber.One, canManage);
            AddItemParameters(parameters, input);
            parameters.Add(Params.Common.ParishIds, parishes.AsTableValuedParameter(StoredProcedure.NewsIdListType));
            parameters.Add(Params.Common.RoleIds, roles.AsTableValuedParameter(StoredProcedure.NewsIdListType));
            return await dapperHandler.QuerySingleAsync<CircularSaveResult>(StoredProcedure.CircularManage, parameters, CommandType.StoredProcedure);
        }

        /// <summary>
        /// Records a stored file of an editable circular; the circular file replaces the previous one.
        /// </summary>
        /// <remarks>
        /// Purpose: Save an uploaded circular file or attachment after the service stored its bytes.
        /// Request Flow: ICircularService.UploadCircularFileAsync() / UploadAttachmentAsync() -> ICircularRepository.AddFileAsync() -> SQL Server.
        /// Validation Details: Parameter mapping only.
        /// Business Logic: Passes the scope, the right and the caller (the creator); the procedure refuses a circular the caller may not change, an eleventh attachment (-8), and
        /// removes the previous circular file in the same transaction.
        /// Repository Interaction: Runs StoredProcedure.CircularManage with ActionId DefaultNumber.Seven (add file) through IDapperHandler.QuerySingleAsync.
        /// Response Details: The outcome row: the new file identifier or a CircularSaveStatus, and the replaced file.
        /// </remarks>
        /// <param name="canManage">True when the caller holds Read/Write on the Circulars feature.</param>
        /// <param name="input">The stored file.</param>
        /// <returns>The outcome.</returns>
        public async Task<CircularFileReplaceResult> AddFileAsync(bool canManage, CircularFileStoreDTO input)
        {
            ArgumentNullException.ThrowIfNull(input);
            var parameters = Scope(DefaultNumber.Seven, canManage);
            parameters.Add(Params.Circular.CircularId, input.CircularId, DbType.Int32);
            parameters.Add(Params.Common.Kind, (byte)input.Kind, DbType.Byte);
            parameters.Add(Params.Common.OriginalName, input.OriginalName, DbType.String, size: NewsLimits.OriginalNameMaxLength);
            parameters.Add(Params.Common.StoredName, input.StoredName, DbType.String, size: NewsLimits.StoredNameMaxLength);
            parameters.Add(Params.Common.ContentType, input.ContentType, DbType.String, size: NewsLimits.ContentTypeMaxLength);
            parameters.Add(Params.Common.SizeBytes, input.SizeBytes, DbType.Int32);
            return await dapperHandler.QuerySingleAsync<CircularFileReplaceResult>(StoredProcedure.CircularManage, parameters, CommandType.StoredProcedure);
        }

        /// <summary>
        /// Records the acknowledgment of a visible diocese circular by the caller's parish.
        /// </summary>
        /// <remarks>
        /// Purpose: The Acknowledge button of the view page (Parish portal).
        /// Request Flow: ICircularService.AcknowledgeAsync() -> ICircularRepository.AcknowledgeAsync() -> SQL Server.
        /// Validation Details: Parameter mapping only.
        /// Business Logic: Passes the scope, the right and the caller (the acknowledging user); the procedure applies the visibility rule and accepts a Published diocese circular
        /// that requires acknowledgment once per parish (an acknowledgment after the due date is accepted and reported late).
        /// Repository Interaction: Runs StoredProcedure.CircularManage with ActionId DefaultNumber.Eleven (acknowledge) through IDapperHandler.QuerySingleAsync.
        /// Response Details: The outcome row: 1, 0, -11 or -12.
        /// </remarks>
        /// <param name="canManage">True when the caller holds Read/Write on the Circulars feature.</param>
        /// <param name="id">The circular.</param>
        /// <returns>The outcome.</returns>
        public async Task<CircularSaveResult> AcknowledgeAsync(bool canManage, int id)
        {
            var parameters = Scope(DefaultNumber.Eleven, canManage);
            parameters.Add(Params.Circular.CircularId, id, DbType.Int32);
            return await dapperHandler.QuerySingleAsync<CircularSaveResult>(StoredProcedure.CircularManage, parameters, CommandType.StoredProcedure);
        }

        #endregion POST Methods

        #region PUT Methods

        /// <summary>
        /// Updates a circular of the caller's scope and replaces its parishes and roles; an empty number keeps the number.
        /// </summary>
        /// <remarks>
        /// Purpose: Save the edit form.
        /// Request Flow: ICircularService.UpdateAsync() -> ICircularRepository.UpdateAsync() -> SQL Server.
        /// Validation Details: Parameter mapping only.
        /// Business Logic: Passes the scope, the right and the caller (the updater); the procedure checks the scope and the same rules as an insert (the supersede chain for a
        /// cycle among them) and saves in one transaction.
        /// Repository Interaction: Runs StoredProcedure.CircularManage with ActionId DefaultNumber.Two (update) through IDapperHandler.QuerySingleAsync.
        /// Response Details: The outcome row: a CircularSaveStatus.
        /// </remarks>
        /// <param name="canManage">True when the caller holds Read/Write on the Circulars feature.</param>
        /// <param name="input">The form with the identifier.</param>
        /// <returns>The outcome.</returns>
        public async Task<CircularSaveResult> UpdateAsync(bool canManage, CircularUpdateDTO input)
        {
            ArgumentNullException.ThrowIfNull(input);
            using var parishes = NewsRepository.CreateIdTable(input.ParishIds);
            using var roles = NewsRepository.CreateIdTable(input.RoleIds);
            var parameters = Scope(DefaultNumber.Two, canManage);
            parameters.Add(Params.Common.Id, input.Id, DbType.Int32);
            AddItemParameters(parameters, input);
            parameters.Add(Params.Common.ParishIds, parishes.AsTableValuedParameter(StoredProcedure.NewsIdListType));
            parameters.Add(Params.Common.RoleIds, roles.AsTableValuedParameter(StoredProcedure.NewsIdListType));
            return await dapperHandler.QuerySingleAsync<CircularSaveResult>(StoredProcedure.CircularManage, parameters, CommandType.StoredProcedure);
        }

        /// <summary>
        /// Withdraws a Published circular or republishes a Withdrawn one of the caller's scope.
        /// </summary>
        /// <remarks>
        /// Purpose: The Withdraw and Republish actions of the list and the view.
        /// Request Flow: ICircularService.SetStatusAsync() -> ICircularRepository.SetStatusAsync() -> SQL Server.
        /// Validation Details: Parameter mapping only.
        /// Business Logic: Passes the scope, the right and the caller (the updater); the procedure checks the scope as an update, accepts only Published to Withdrawn and
        /// Withdrawn to Published, and a republish needs the circular file.
        /// Repository Interaction: Runs StoredProcedure.CircularManage with ActionId DefaultNumber.Ten (set status) through IDapperHandler.QuerySingleAsync.
        /// Response Details: The outcome row: 1, 0, -9 or -13.
        /// </remarks>
        /// <param name="canManage">True when the caller holds Read/Write on the Circulars feature.</param>
        /// <param name="input">The circular and the new status.</param>
        /// <returns>The outcome.</returns>
        public async Task<CircularSaveResult> SetStatusAsync(bool canManage, CircularStatusDTO input)
        {
            ArgumentNullException.ThrowIfNull(input);
            var parameters = Scope(DefaultNumber.Ten, canManage);
            parameters.Add(Params.Common.Id, input.Id, DbType.Int32);
            parameters.Add(Params.Common.Status, input.Status, DbType.Byte);
            return await dapperHandler.QuerySingleAsync<CircularSaveResult>(StoredProcedure.CircularManage, parameters, CommandType.StoredProcedure);
        }

        #endregion PUT Methods

        #region DELETE Methods

        /// <summary>
        /// Deletes (soft delete) a circular of the caller's scope; its files and acknowledgments stay.
        /// </summary>
        /// <remarks>
        /// Purpose: The delete action of the grid.
        /// Request Flow: ICircularService.DeleteAsync() -> ICircularRepository.DeleteAsync() -> SQL Server.
        /// Validation Details: Parameter mapping only.
        /// Business Logic: Passes the scope, the right and the caller (the updater).
        /// Repository Interaction: Runs StoredProcedure.CircularManage with ActionId DefaultNumber.Three (delete) through IDapperHandler.QuerySingleAsync.
        /// Response Details: The outcome row: 1 or 0.
        /// </remarks>
        /// <param name="canManage">True when the caller holds Read/Write on the Circulars feature.</param>
        /// <param name="id">The identifier.</param>
        /// <returns>The outcome.</returns>
        public async Task<CircularSaveResult> DeleteAsync(bool canManage, int id)
        {
            var parameters = Scope(DefaultNumber.Three, canManage);
            parameters.Add(Params.Common.Id, id, DbType.Int32);
            return await dapperHandler.QuerySingleAsync<CircularSaveResult>(StoredProcedure.CircularManage, parameters, CommandType.StoredProcedure);
        }

        /// <summary>
        /// Removes the circular file (not of a Published or Withdrawn circular) or an attachment of an editable circular.
        /// </summary>
        /// <remarks>
        /// Purpose: The remove actions of the circular file card and the attachments card on the edit form.
        /// Request Flow: ICircularService.DeleteCircularFileAsync() / DeleteAttachmentAsync() -> ICircularRepository.RemoveFileAsync() -> SQL Server.
        /// Validation Details: Parameter mapping only.
        /// Business Logic: Passes the scope and the right; the procedure refuses the circular file of a Published or Withdrawn circular (-9), deletes the row and answers its
        /// stored name.
        /// Repository Interaction: Runs StoredProcedure.CircularManage with ActionId DefaultNumber.Eight (remove file) through IDapperHandler.QuerySingleAsync.
        /// Response Details: The outcome row with the stored file name.
        /// </remarks>
        /// <param name="canManage">True when the caller holds Read/Write on the Circulars feature.</param>
        /// <param name="key">The circular, the kind and the attachment.</param>
        /// <returns>The outcome.</returns>
        public async Task<CircularFileRemoveResult> RemoveFileAsync(bool canManage, CircularFileKeyDTO key)
        {
            ArgumentNullException.ThrowIfNull(key);
            var parameters = Scope(DefaultNumber.Eight, canManage);
            parameters.Add(Params.Circular.CircularId, key.CircularId, DbType.Int32);
            parameters.Add(Params.Common.Kind, (byte)key.Kind, DbType.Byte);
            parameters.Add(Params.Common.FileId, key.FileId, DbType.Int32);
            return await dapperHandler.QuerySingleAsync<CircularFileRemoveResult>(StoredProcedure.CircularManage, parameters, CommandType.StoredProcedure);
        }

        #endregion DELETE Methods

        #region Helpers

        /// <summary>
        /// Starts the parameter set of a call: the action, the diocese of the signed-in user, the parish of a Parish portal user (NULL for a diocese user), the caller and the
        /// right. The service has already checked that the token belongs to the calling portal, so the token's parish is the portal's scope.
        /// </summary>
        /// <param name="action">The action.</param>
        /// <param name="canManage">True when the caller holds Read/Write on the Circulars feature.</param>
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
        /// Adds the circular columns an insert and an update share; the days are converted from their validated wire format and the instants to UTC; an empty optional text is
        /// sent as NULL.
        /// </summary>
        /// <param name="parameters">The parameter set of the call.</param>
        /// <param name="input">The form.</param>
        public static void AddItemParameters(DynamicParameters parameters, CircularDTO input)
        {
            ArgumentNullException.ThrowIfNull(parameters);
            ArgumentNullException.ThrowIfNull(input);
            parameters.Add(Params.Circular.CircularNumber, string.IsNullOrWhiteSpace(input.CircularNumber) ? null : input.CircularNumber.Trim(), DbType.String, size: CircularLimits.CircularNumberMaxLength);
            parameters.Add(Params.Common.Title, input.Title, DbType.String, size: NewsLimits.TitleMaxLength);
            parameters.Add(Params.Common.IssueDate, ConversionHelper.ToDateOnlyNull(input.IssueDate, NewsLimits.DateFormat)?.ToDateTime(TimeOnly.MinValue), DbType.Date);
            parameters.Add(Params.Circular.IssuedById, input.IssuedById, DbType.Int32);
            parameters.Add(Params.Common.CategoryId, input.CategoryId, DbType.Int32);
            parameters.Add(Params.Circular.LanguageId, input.LanguageId, DbType.Int32);
            parameters.Add(Params.Common.ShortDescription, input.ShortDescription, DbType.String, size: NewsLimits.ShortDescriptionMaxLength);
            parameters.Add(Params.Circular.Content, string.IsNullOrWhiteSpace(input.Content) ? null : input.Content, DbType.String, size: -1);
            parameters.Add(Params.Circular.EffectiveDate, ConversionHelper.ToDateOnlyNull(input.EffectiveDate, NewsLimits.DateFormat)?.ToDateTime(TimeOnly.MinValue), DbType.Date);
            parameters.Add(Params.Circular.ReadOutInstruction, string.IsNullOrWhiteSpace(input.ReadOutInstruction) ? null : input.ReadOutInstruction, DbType.String, size: CircularLimits.ReadOutInstructionMaxLength);
            parameters.Add(Params.Circular.IsAcknowledgmentRequired, input.IsAcknowledgmentRequired, DbType.Boolean);
            parameters.Add(Params.Circular.AcknowledgmentDueDate, ConversionHelper.ToDateOnlyNull(input.AcknowledgmentDueDate, NewsLimits.DateFormat)?.ToDateTime(TimeOnly.MinValue), DbType.Date);
            parameters.Add(Params.Circular.SupersedesId, input.SupersedesId, DbType.Int32);
            parameters.Add(Params.Common.Status, input.Status, DbType.Byte);
            parameters.Add(Params.Common.PublishAt, input.PublishAt?.UtcDateTime, DbType.DateTime2);
            parameters.Add(Params.Common.ExpiresAt, input.ExpiresAt?.UtcDateTime, DbType.DateTime2);
            parameters.Add(Params.Common.IsFeatured, input.IsFeatured, DbType.Boolean);
            parameters.Add(Params.Common.AllParishes, input.AllParishes, DbType.Boolean);
        }

        #endregion Helpers
    }
}
