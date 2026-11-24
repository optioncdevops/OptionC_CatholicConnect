namespace CatholicConnect.DPCommon.Infrastructure.Repositories.ChurchEvent
{
    /// <summary>
    /// Dapper (SQL Server) implementation of IChurchEventRepository for the DPCommon library (the Events feature shared by the Diocese and Parish portals).
    /// Infrastructure Responsibility:
    /// - Calls dbo.usp_ChurchEvent_Manage through IDapperHandler for the diocese of UserContextData, narrowed to its parish for a Parish portal user (a diocese user has no
    ///   parish), with the signed-in user as @CallerId; reads the menu right through the portal's usp_ModuleRight_GetAccess; only Result DTOs leave this layer.
    /// </summary>
    public class ChurchEventRepository(IDapperHandler dapperHandler, UserContextData userContext): IChurchEventRepository
    {
        #region GET Methods

        /// <summary>
        /// Reads the right of the signed-in user to the Events feature of the calling portal.
        /// </summary>
        /// <remarks>
        /// Purpose: Let the service compute @CanManage from the menu right, read fresh from the database (never from the request).
        /// Request Flow: IChurchEventService -> IChurchEventRepository.GetAccessRightAsync() -> SQL Server.
        /// Validation Details: None; the service has already refused a token that does not belong to the portal.
        /// Business Logic: The portal (fixed by the controller, never inferred from the token) picks the procedure and the feature: the Parish portal is checked by
        /// Parish.usp_ModuleRight_GetAccess on the user's parish and feature ChurchEventLimits.ParishEventsFeatureId, the Diocese portal by Diocese.usp_ModuleRight_GetAccess on
        /// the user's diocese and feature ChurchEventLimits.DioceseEventsFeatureId; both with the user and the role of the token. A Diocese Calendar user (feature 40 only)
        /// answers Deny here, so is never a manager.
        /// Repository Interaction: Runs StoredProcedure.ParishModuleRightGetAccess or StoredProcedure.DioceseModuleRightGetAccess through IDapperHandler.ExecuteScalarAsync.
        /// Response Details: 1 Read/Write, 2 Read Only, 0 Deny.
        /// </remarks>
        /// <param name="portal">The calling portal.</param>
        /// <returns>The access right value.</returns>
        public async Task<int> GetAccessRightAsync(ChurchEventPortal portal)
        {
            var parameters = new DynamicParameters();
            bool parishPortal = portal == ChurchEventPortal.Parish;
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
        /// Reads one page of the events the caller may see, and the total count.
        /// </summary>
        /// <remarks>
        /// Purpose: Fill the grid of the Events page (server-side paging, search, sort and filters).
        /// Request Flow: IChurchEventService.GetListAsync() -> IChurchEventRepository.GetListAsync() -> SQL Server.
        /// Validation Details: None; the query DTO was validated before the action ran.
        /// Business Logic: Passes the scope, the right, the filters and the paging as given; the procedure applies the visibility rule of the portal.
        /// Repository Interaction: Runs StoredProcedure.ChurchEventManage with ActionId DefaultNumber.Five (list) through IDapperHandler.QueryMultipleAsync.
        /// Response Details: A PagedResult of ChurchEventListResult.
        /// </remarks>
        /// <param name="canManage">True when the caller holds Read/Write on the Events feature.</param>
        /// <param name="query">The paging, search, sort and filters.</param>
        /// <returns>The page and the total count.</returns>
        public async Task<PagedResult<ChurchEventListResult>> GetListAsync(bool canManage, ChurchEventQueryDTO query)
        {
            ArgumentNullException.ThrowIfNull(query);
            var parameters = Scope(DefaultNumber.Five, canManage);
            parameters.Add(Params.Common.CategoryId, query.CategoryId, DbType.Int32);
            parameters.Add(Params.Common.Status, query.Status, DbType.Byte);
            parameters.Add(Params.Common.IsFeatured, query.IsFeatured, DbType.Boolean);
            parameters.Add(Params.Common.Source, query.Source, DbType.Byte);
            parameters.Add(Params.ChurchEvent.When, query.When, DbType.Byte);
            parameters.Add(Params.Common.PageNumber, query.PageNumber, DbType.Int32);
            parameters.Add(Params.Common.PageSize, query.PageSize, DbType.Int32);
            parameters.Add(Params.Common.Search, query.Search, DbType.String, size: Constant.Paging.MaxSearchLength);
            parameters.Add(Params.Common.SortBy, query.SortBy, DbType.String, size: Constant.Paging.MaxSortByLength);
            parameters.Add(Params.Common.SortDescending, query.SortDescending, DbType.Boolean);
            var page = await dapperHandler.QueryMultipleAsync(StoredProcedure.ChurchEventManage, parameters, async grid => new PagedResult<ChurchEventListResult>
            {
                Items = [.. await grid.ReadAsync<ChurchEventListResult>()],
                TotalCount = await grid.ReadSingleAsync<int>(),
                PageNumber = query.PageNumber,
                PageSize = query.PageSize
            }, CommandType.StoredProcedure);
            return page;
        }

        /// <summary>
        /// Reads one event the caller may see with its parishes, roles, files and related events.
        /// </summary>
        /// <remarks>
        /// Purpose: Fill the edit form and the view page.
        /// Request Flow: IChurchEventService.GetByIdAsync() -> IChurchEventRepository.GetByIdAsync() -> SQL Server.
        /// Validation Details: None.
        /// Business Logic: An event the caller may not see answers five empty result sets, read as null.
        /// Repository Interaction: Runs StoredProcedure.ChurchEventManage with ActionId DefaultNumber.Four (get by id) through IDapperHandler.QueryMultipleAsync.
        /// Response Details: The event with its lists, or null.
        /// </remarks>
        /// <param name="canManage">True when the caller holds Read/Write on the Events feature.</param>
        /// <param name="id">The identifier.</param>
        /// <returns>The event, or null when it is not visible.</returns>
        public async Task<ChurchEventDetailResult?> GetByIdAsync(bool canManage, int id)
        {
            var parameters = Scope(DefaultNumber.Four, canManage);
            parameters.Add(Params.Common.Id, id, DbType.Int32);
            var detail = await dapperHandler.QueryMultipleAsync(StoredProcedure.ChurchEventManage, parameters, async grid =>
            {
                var item = await grid.ReadFirstOrDefaultAsync<ChurchEventResult>();
                var parishes = await grid.ReadAsync<ChurchEventLookupResult>();
                var roles = await grid.ReadAsync<ChurchEventLookupResult>();
                var files = await grid.ReadAsync<ChurchEventFileResult>();
                var related = await grid.ReadAsync<ChurchEventSummaryResult>();
                return item is null ? null : new ChurchEventDetailResult { Item = item, Parishes = [.. parishes], Roles = [.. roles], Files = [.. files], Related = [.. related] };
            }, CommandType.StoredProcedure);
            return detail;
        }

        /// <summary>
        /// Reads the categories, the roles and (Diocese portal) the parishes the form offers.
        /// </summary>
        /// <remarks>
        /// Purpose: Fill the selects of the form and the filters of the list and the calendar.
        /// Request Flow: IChurchEventService.GetOptionsAsync() -> IChurchEventRepository.GetOptionsAsync() -> SQL Server.
        /// Validation Details: None.
        /// Business Logic: Three result sets read in one round trip; the parishes are empty for a Parish portal user.
        /// Repository Interaction: Runs StoredProcedure.ChurchEventManage with ActionId DefaultNumber.Six (options) through IDapperHandler.QueryMultipleAsync.
        /// Response Details: The options.
        /// </remarks>
        /// <returns>The options.</returns>
        public async Task<ChurchEventOptionsResult> GetOptionsAsync()
        {
            var parameters = Scope(DefaultNumber.Six, false);
            var options = await dapperHandler.QueryMultipleAsync(StoredProcedure.ChurchEventManage, parameters, async grid => new ChurchEventOptionsResult
            {
                Categories = [.. await grid.ReadAsync<ChurchEventCategoryOptionResult>()],
                Roles = [.. await grid.ReadAsync<ChurchEventLookupResult>()],
                Parishes = [.. await grid.ReadAsync<ChurchEventLookupResult>()]
            }, CommandType.StoredProcedure);
            return options;
        }

        /// <summary>
        /// Reads the occurrences of the visible published events inside a date range.
        /// </summary>
        /// <remarks>
        /// Purpose: Fill the Month view of the Events page and the Diocese Calendar page.
        /// Request Flow: IChurchEventService.GetCalendarAsync() -> IChurchEventRepository.GetCalendarAsync() -> SQL Server.
        /// Validation Details: Parameter mapping only; the two days are converted with ConversionHelper from the validated wire format.
        /// Business Logic: Passes the scope, the right, the range and the category; the procedure expands the repetitions of a recurring event set-based.
        /// Repository Interaction: Runs StoredProcedure.ChurchEventManage with ActionId DefaultNumber.Eleven (calendar) through IDapperHandler.QueryAsync.
        /// Response Details: The occurrences ordered by start day, start time, title and event.
        /// </remarks>
        /// <param name="canManage">True when the caller holds Read/Write on the Events feature.</param>
        /// <param name="query">The range and the category.</param>
        /// <returns>The occurrences.</returns>
        public async Task<List<ChurchEventOccurrenceResult>> GetCalendarAsync(bool canManage, ChurchEventCalendarQueryDTO query)
        {
            ArgumentNullException.ThrowIfNull(query);
            var parameters = Scope(DefaultNumber.Eleven, canManage);
            parameters.Add(Params.ChurchEvent.FromDate, ConversionHelper.ToDateOnlyNull(query.FromDate, NewsLimits.DateFormat)?.ToDateTime(TimeOnly.MinValue), DbType.Date);
            parameters.Add(Params.ChurchEvent.ToDate, ConversionHelper.ToDateOnlyNull(query.ToDate, NewsLimits.DateFormat)?.ToDateTime(TimeOnly.MinValue), DbType.Date);
            parameters.Add(Params.Common.CategoryId, query.CategoryId, DbType.Int32);
            var occurrences = await dapperHandler.QueryAsync<ChurchEventOccurrenceResult>(StoredProcedure.ChurchEventManage, parameters, CommandType.StoredProcedure);
            return [.. occurrences];
        }

        /// <summary>
        /// Reads a stored file (or, with no file, the banner) of an event the caller may see.
        /// </summary>
        /// <remarks>
        /// Purpose: Serve a banner, gallery image or flyer only after the event's visibility is checked.
        /// Request Flow: IChurchEventService.GetBannerAsync() / GetFileAsync() -> IChurchEventRepository.GetStoredFileAsync() -> SQL Server.
        /// Validation Details: None.
        /// Business Logic: The procedure applies the visibility rule of actions 4 and 5; no row for an event the caller may not see, a missing file or no banner.
        /// Repository Interaction: Runs StoredProcedure.ChurchEventManage with ActionId DefaultNumber.Nine (file info) through IDapperHandler.QueryFirstOrDefaultAsync.
        /// Response Details: The stored file, or null.
        /// </remarks>
        /// <param name="canManage">True when the caller holds Read/Write on the Events feature.</param>
        /// <param name="eventId">The event.</param>
        /// <param name="fileId">The file, or null for the banner.</param>
        /// <returns>The stored file, or null.</returns>
        public async Task<ChurchEventStoredFileResult?> GetStoredFileAsync(bool canManage, int eventId, int? fileId)
        {
            var parameters = Scope(DefaultNumber.Nine, canManage);
            parameters.Add(Params.ChurchEvent.EventId, eventId, DbType.Int32);
            parameters.Add(Params.Common.FileId, fileId, DbType.Int32);
            return await dapperHandler.QueryFirstOrDefaultAsync<ChurchEventStoredFileResult>(StoredProcedure.ChurchEventManage, parameters, CommandType.StoredProcedure);
        }

        #endregion GET Methods

        #region POST Methods

        /// <summary>
        /// Adds an event in the caller's scope with its parishes and roles.
        /// </summary>
        /// <remarks>
        /// Purpose: Save the add form.
        /// Request Flow: IChurchEventService.AddAsync() -> IChurchEventRepository.AddAsync() -> SQL Server.
        /// Validation Details: Parameter mapping only; the days and times are converted with ConversionHelper from the validated wire formats.
        /// Business Logic: Passes the scope, the right and the caller (the creator); the procedure checks the category, the roles and the parishes and inserts in one transaction.
        /// Repository Interaction: Runs StoredProcedure.ChurchEventManage with ActionId DefaultNumber.One (insert) through IDapperHandler.QuerySingleAsync.
        /// Response Details: The outcome row: the new identifier, or a ChurchEventSaveStatus.
        /// </remarks>
        /// <param name="canManage">True when the caller holds Read/Write on the Events feature.</param>
        /// <param name="input">The form (the description already sanitized).</param>
        /// <returns>The outcome.</returns>
        public async Task<ChurchEventSaveResult> AddAsync(bool canManage, ChurchEventDTO input)
        {
            ArgumentNullException.ThrowIfNull(input);
            using var parishes = NewsRepository.CreateIdTable(input.ParishIds);
            using var roles = NewsRepository.CreateIdTable(input.RoleIds);
            var parameters = Scope(DefaultNumber.One, canManage);
            AddItemParameters(parameters, input);
            parameters.Add(Params.Common.ParishIds, parishes.AsTableValuedParameter(StoredProcedure.NewsIdListType));
            parameters.Add(Params.Common.RoleIds, roles.AsTableValuedParameter(StoredProcedure.NewsIdListType));
            return await dapperHandler.QuerySingleAsync<ChurchEventSaveResult>(StoredProcedure.ChurchEventManage, parameters, CommandType.StoredProcedure);
        }

        /// <summary>
        /// Records a stored gallery image or flyer of an editable event; a flyer replaces the previous one.
        /// </summary>
        /// <remarks>
        /// Purpose: Save an uploaded file after the service stored its bytes.
        /// Request Flow: IChurchEventService.UploadFileAsync() -> IChurchEventRepository.AddFileAsync() -> SQL Server.
        /// Validation Details: Parameter mapping only.
        /// Business Logic: Passes the scope, the right and the caller (the creator); the procedure refuses an event the caller may not change and a full gallery, and removes
        /// the previous flyer in the same transaction.
        /// Repository Interaction: Runs StoredProcedure.ChurchEventManage with ActionId DefaultNumber.Seven (add file) through IDapperHandler.QuerySingleAsync.
        /// Response Details: The outcome row: the new file identifier or a ChurchEventSaveStatus, and the replaced flyer.
        /// </remarks>
        /// <param name="canManage">True when the caller holds Read/Write on the Events feature.</param>
        /// <param name="input">The stored file.</param>
        /// <returns>The outcome.</returns>
        public async Task<ChurchEventFileReplaceResult> AddFileAsync(bool canManage, ChurchEventFileStoreDTO input)
        {
            ArgumentNullException.ThrowIfNull(input);
            var parameters = Scope(DefaultNumber.Seven, canManage);
            parameters.Add(Params.ChurchEvent.EventId, input.EventId, DbType.Int32);
            parameters.Add(Params.Common.Kind, input.Kind, DbType.Byte);
            parameters.Add(Params.Common.OriginalName, input.OriginalName, DbType.String, size: NewsLimits.OriginalNameMaxLength);
            parameters.Add(Params.Common.StoredName, input.StoredName, DbType.String, size: NewsLimits.StoredNameMaxLength);
            parameters.Add(Params.Common.ContentType, input.ContentType, DbType.String, size: NewsLimits.ContentTypeMaxLength);
            parameters.Add(Params.Common.SizeBytes, input.SizeBytes, DbType.Int32);
            return await dapperHandler.QuerySingleAsync<ChurchEventFileReplaceResult>(StoredProcedure.ChurchEventManage, parameters, CommandType.StoredProcedure);
        }

        #endregion POST Methods

        #region PUT Methods

        /// <summary>
        /// Updates an event of the caller's scope and replaces its parishes and roles.
        /// </summary>
        /// <remarks>
        /// Purpose: Save the edit form.
        /// Request Flow: IChurchEventService.UpdateAsync() -> IChurchEventRepository.UpdateAsync() -> SQL Server.
        /// Validation Details: Parameter mapping only.
        /// Business Logic: Passes the scope, the right and the caller (the updater); the procedure checks the scope and the same rules as an insert and saves in one transaction.
        /// Repository Interaction: Runs StoredProcedure.ChurchEventManage with ActionId DefaultNumber.Two (update) through IDapperHandler.QuerySingleAsync.
        /// Response Details: The outcome row: a ChurchEventSaveStatus.
        /// </remarks>
        /// <param name="canManage">True when the caller holds Read/Write on the Events feature.</param>
        /// <param name="input">The form with the identifier (the description already sanitized).</param>
        /// <returns>The outcome.</returns>
        public async Task<ChurchEventSaveResult> UpdateAsync(bool canManage, ChurchEventUpdateDTO input)
        {
            ArgumentNullException.ThrowIfNull(input);
            using var parishes = NewsRepository.CreateIdTable(input.ParishIds);
            using var roles = NewsRepository.CreateIdTable(input.RoleIds);
            var parameters = Scope(DefaultNumber.Two, canManage);
            parameters.Add(Params.Common.Id, input.Id, DbType.Int32);
            AddItemParameters(parameters, input);
            parameters.Add(Params.Common.ParishIds, parishes.AsTableValuedParameter(StoredProcedure.NewsIdListType));
            parameters.Add(Params.Common.RoleIds, roles.AsTableValuedParameter(StoredProcedure.NewsIdListType));
            return await dapperHandler.QuerySingleAsync<ChurchEventSaveResult>(StoredProcedure.ChurchEventManage, parameters, CommandType.StoredProcedure);
        }

        /// <summary>
        /// Sets or removes the banner of an editable event.
        /// </summary>
        /// <remarks>
        /// Purpose: Save an uploaded banner, or remove the banner.
        /// Request Flow: IChurchEventService.UploadBannerAsync() / RemoveBannerAsync() -> IChurchEventRepository.SetBannerAsync() -> SQL Server.
        /// Validation Details: Parameter mapping only.
        /// Business Logic: Passes the scope, the right and the caller (the updater); null names remove the banner; the procedure answers the replaced file.
        /// Repository Interaction: Runs StoredProcedure.ChurchEventManage with ActionId DefaultNumber.Ten (set banner) through IDapperHandler.QuerySingleAsync.
        /// Response Details: The outcome row with the previous stored banner.
        /// </remarks>
        /// <param name="canManage">True when the caller holds Read/Write on the Events feature.</param>
        /// <param name="input">The event and the stored banner; null names remove it.</param>
        /// <returns>The outcome.</returns>
        public async Task<ChurchEventFileReplaceResult> SetBannerAsync(bool canManage, ChurchEventFileStoreDTO input)
        {
            ArgumentNullException.ThrowIfNull(input);
            var parameters = Scope(DefaultNumber.Ten, canManage);
            parameters.Add(Params.ChurchEvent.EventId, input.EventId, DbType.Int32);
            parameters.Add(Params.Common.OriginalName, string.IsNullOrEmpty(input.StoredName) ? null : input.OriginalName, DbType.String, size: NewsLimits.OriginalNameMaxLength);
            parameters.Add(Params.Common.StoredName, string.IsNullOrEmpty(input.StoredName) ? null : input.StoredName, DbType.String, size: NewsLimits.StoredNameMaxLength);
            return await dapperHandler.QuerySingleAsync<ChurchEventFileReplaceResult>(StoredProcedure.ChurchEventManage, parameters, CommandType.StoredProcedure);
        }

        #endregion PUT Methods

        #region DELETE Methods

        /// <summary>
        /// Deletes (soft delete) an event of the caller's scope; its files stay.
        /// </summary>
        /// <remarks>
        /// Purpose: The delete action of the grid.
        /// Request Flow: IChurchEventService.DeleteAsync() -> IChurchEventRepository.DeleteAsync() -> SQL Server.
        /// Validation Details: Parameter mapping only.
        /// Business Logic: Passes the scope, the right and the caller (the updater).
        /// Repository Interaction: Runs StoredProcedure.ChurchEventManage with ActionId DefaultNumber.Three (delete) through IDapperHandler.QuerySingleAsync.
        /// Response Details: The outcome row: 1 or 0.
        /// </remarks>
        /// <param name="canManage">True when the caller holds Read/Write on the Events feature.</param>
        /// <param name="id">The identifier.</param>
        /// <returns>The outcome.</returns>
        public async Task<ChurchEventSaveResult> DeleteAsync(bool canManage, int id)
        {
            var parameters = Scope(DefaultNumber.Three, canManage);
            parameters.Add(Params.Common.Id, id, DbType.Int32);
            return await dapperHandler.QuerySingleAsync<ChurchEventSaveResult>(StoredProcedure.ChurchEventManage, parameters, CommandType.StoredProcedure);
        }

        /// <summary>
        /// Removes a gallery image or the flyer of an editable event.
        /// </summary>
        /// <remarks>
        /// Purpose: The remove action of a file on the edit form.
        /// Request Flow: IChurchEventService.DeleteFileAsync() -> IChurchEventRepository.RemoveFileAsync() -> SQL Server.
        /// Validation Details: Parameter mapping only.
        /// Business Logic: Passes the scope and the right; the procedure deletes the row and answers its stored name.
        /// Repository Interaction: Runs StoredProcedure.ChurchEventManage with ActionId DefaultNumber.Eight (remove file) through IDapperHandler.QuerySingleAsync.
        /// Response Details: The outcome row with the stored file name.
        /// </remarks>
        /// <param name="canManage">True when the caller holds Read/Write on the Events feature.</param>
        /// <param name="eventId">The event.</param>
        /// <param name="fileId">The file.</param>
        /// <returns>The outcome.</returns>
        public async Task<ChurchEventFileRemoveResult> RemoveFileAsync(bool canManage, int eventId, int fileId)
        {
            var parameters = Scope(DefaultNumber.Eight, canManage);
            parameters.Add(Params.ChurchEvent.EventId, eventId, DbType.Int32);
            parameters.Add(Params.Common.FileId, fileId, DbType.Int32);
            return await dapperHandler.QuerySingleAsync<ChurchEventFileRemoveResult>(StoredProcedure.ChurchEventManage, parameters, CommandType.StoredProcedure);
        }

        #endregion DELETE Methods

        #region Helpers

        /// <summary>
        /// Starts the parameter set of a call: the action, the diocese of the signed-in user, the parish of a Parish portal user (NULL for a diocese user), the caller and
        /// the right. The service has already checked that the token belongs to the calling portal, so the token's parish is the portal's scope.
        /// </summary>
        /// <param name="action">The action.</param>
        /// <param name="canManage">True when the caller holds Read/Write on the Events feature.</param>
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
        /// Adds the event columns an insert and an update share; the days and times are converted from their validated wire formats and the instants to UTC; an empty
        /// optional text is sent as NULL.
        /// </summary>
        /// <param name="parameters">The parameter set of the call.</param>
        /// <param name="input">The form.</param>
        public static void AddItemParameters(DynamicParameters parameters, ChurchEventDTO input)
        {
            ArgumentNullException.ThrowIfNull(parameters);
            ArgumentNullException.ThrowIfNull(input);
            parameters.Add(Params.Common.CategoryId, input.CategoryId, DbType.Int32);
            parameters.Add(Params.Common.Title, input.Title, DbType.String, size: NewsLimits.TitleMaxLength);
            parameters.Add(Params.ChurchEvent.StartDate, ConversionHelper.ToDateOnlyNull(input.StartDate, NewsLimits.DateFormat)?.ToDateTime(TimeOnly.MinValue), DbType.Date);
            parameters.Add(Params.ChurchEvent.EndDate, ConversionHelper.ToDateOnlyNull(input.EndDate, NewsLimits.DateFormat)?.ToDateTime(TimeOnly.MinValue), DbType.Date);
            parameters.Add(Params.ChurchEvent.IsAllDay, input.IsAllDay, DbType.Boolean);
            parameters.Add(Params.ChurchEvent.TimeFrom, ConversionHelper.ToTimeOnlyNull(input.TimeFrom, NewsLimits.TimeFormat)?.ToTimeSpan(), DbType.Time);
            parameters.Add(Params.ChurchEvent.TimeTo, ConversionHelper.ToTimeOnlyNull(input.TimeTo, NewsLimits.TimeFormat)?.ToTimeSpan(), DbType.Time);
            parameters.Add(Params.ChurchEvent.ScheduleNote, string.IsNullOrWhiteSpace(input.ScheduleNote) ? null : input.ScheduleNote, DbType.String, size: ChurchEventLimits.ScheduleNoteMaxLength);
            parameters.Add(Params.ChurchEvent.VenueName, string.IsNullOrWhiteSpace(input.VenueName) ? null : input.VenueName, DbType.String, size: ChurchEventLimits.VenueNameMaxLength);
            parameters.Add(Params.ChurchEvent.Address, string.IsNullOrWhiteSpace(input.Address) ? null : input.Address, DbType.String, size: ChurchEventLimits.AddressMaxLength);
            parameters.Add(Params.ChurchEvent.MapUrl, string.IsNullOrWhiteSpace(input.MapUrl) ? null : input.MapUrl, DbType.String, size: NewsLimits.UrlMaxLength);
            parameters.Add(Params.ChurchEvent.OnlineMeetingUrl, string.IsNullOrWhiteSpace(input.OnlineMeetingUrl) ? null : input.OnlineMeetingUrl, DbType.String, size: NewsLimits.UrlMaxLength);
            parameters.Add(Params.ChurchEvent.Recurrence, input.Recurrence, DbType.Byte);
            parameters.Add(Params.ChurchEvent.RecurrenceUntil, ConversionHelper.ToDateOnlyNull(input.RecurrenceUntil, NewsLimits.DateFormat)?.ToDateTime(TimeOnly.MinValue), DbType.Date);
            parameters.Add(Params.Common.ShortDescription, input.ShortDescription, DbType.String, size: NewsLimits.ShortDescriptionMaxLength);
            parameters.Add(Params.Common.Description, input.Description, DbType.String, size: -1);
            parameters.Add(Params.ChurchEvent.IsRegistrationRequired, input.IsRegistrationRequired, DbType.Boolean);
            parameters.Add(Params.ChurchEvent.RegistrationUrl, string.IsNullOrWhiteSpace(input.RegistrationUrl) ? null : input.RegistrationUrl, DbType.String, size: NewsLimits.UrlMaxLength);
            parameters.Add(Params.ChurchEvent.RegistrationDeadline, ConversionHelper.ToDateOnlyNull(input.RegistrationDeadline, NewsLimits.DateFormat)?.ToDateTime(TimeOnly.MinValue), DbType.Date);
            parameters.Add(Params.ChurchEvent.CostInfo, string.IsNullOrWhiteSpace(input.CostInfo) ? null : input.CostInfo, DbType.String, size: ChurchEventLimits.CostInfoMaxLength);
            parameters.Add(Params.ChurchEvent.ContactName, string.IsNullOrWhiteSpace(input.ContactName) ? null : input.ContactName, DbType.String, size: ChurchEventLimits.ContactNameMaxLength);
            parameters.Add(Params.ChurchEvent.ContactEmail, string.IsNullOrWhiteSpace(input.ContactEmail) ? null : input.ContactEmail, DbType.String, size: ChurchEventLimits.ContactEmailMaxLength);
            parameters.Add(Params.ChurchEvent.ContactPhone, string.IsNullOrWhiteSpace(input.ContactPhone) ? null : input.ContactPhone, DbType.String, size: ChurchEventLimits.ContactPhoneMaxLength);
            parameters.Add(Params.Common.Status, input.Status, DbType.Byte);
            parameters.Add(Params.Common.PublishAt, input.PublishAt?.UtcDateTime, DbType.DateTime2);
            parameters.Add(Params.Common.ExpiresAt, input.ExpiresAt?.UtcDateTime, DbType.DateTime2);
            parameters.Add(Params.Common.IsFeatured, input.IsFeatured, DbType.Boolean);
            parameters.Add(Params.Common.AllParishes, input.AllParishes, DbType.Boolean);
        }

        #endregion Helpers
    }
}
