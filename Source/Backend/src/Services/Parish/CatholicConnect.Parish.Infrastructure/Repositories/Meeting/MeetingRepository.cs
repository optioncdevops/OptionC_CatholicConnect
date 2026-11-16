namespace CatholicConnect.Parish.Infrastructure.Repositories.Meeting
{
    /// <summary>
    /// Dapper (SQL Server) implementation of IMeetingRepository for the Parish microservice.
    /// Infrastructure Responsibility:
    /// - Calls Parish.usp_Meeting_Manage through IDapperHandler for the parish of UserContextData and the ministry kind of the controller; the action items
    ///   travel as the table type Parish.MeetingActionItemType; only Result DTOs leave this layer.
    /// </summary>
    public class MeetingRepository(IDapperHandler dapperHandler, UserContextData userContext): IMeetingRepository
    {
        #region GET Methods

        /// <summary>
        /// Reads one page of the meetings of one ministry of the signed-in user's parish.
        /// </summary>
        /// <remarks>
        /// Purpose: Fill the meetings grid of a council, association or community.
        /// Request Flow: IMeetingService.GetMeetingsAsync() -> IMeetingRepository.GetListAsync() -> SQL Server.
        /// Validation Details: None; the query DTO was validated before the action ran.
        /// Business Logic: Passes the parish, the kind, the ministry, the paging, search and sort as given; the page and the total count come in one round trip.
        /// Repository Interaction: Runs StoredProcedure.MeetingManage with ActionId DefaultNumber.Five (list) through IDapperHandler.QueryMultipleAsync.
        /// Response Details: A PagedResult of MeetingListResult.
        /// </remarks>
        /// <param name="kind">The ministry kind.</param>
        /// <param name="query">The ministry, the paging, search and sort values.</param>
        /// <returns>The page and the total count.</returns>
        public async Task<PagedResult<MeetingListResult>> GetListAsync(MinistryKind kind, MeetingQueryDTO query)
        {
            ArgumentNullException.ThrowIfNull(query);
            var parameters = Scope(DefaultNumber.Five, kind);
            parameters.Add(Params.Ministry.MinistryId, query.MinistryId, DbType.Int32);
            parameters.Add(Params.Common.PageNumber, query.PageNumber, DbType.Int32);
            parameters.Add(Params.Common.PageSize, query.PageSize, DbType.Int32);
            parameters.Add(Params.Common.Search, query.Search, DbType.String, size: Constant.Paging.MaxSearchLength);
            parameters.Add(Params.Common.SortBy, query.SortBy, DbType.String, size: Constant.Paging.MaxSortByLength);
            parameters.Add(Params.Common.SortDescending, query.SortDescending, DbType.Boolean);
            var page = await dapperHandler.QueryMultipleAsync(StoredProcedure.MeetingManage, parameters, async grid => new PagedResult<MeetingListResult>
            {
                Items = [.. await grid.ReadAsync<MeetingListResult>()],
                TotalCount = await grid.ReadSingleAsync<int>(),
                PageNumber = query.PageNumber,
                PageSize = query.PageSize
            }, CommandType.StoredProcedure);
            return page;
        }

        /// <summary>
        /// Reads one meeting of the signed-in user's parish with its action items and attachments.
        /// </summary>
        /// <remarks>
        /// Purpose: Fill the edit form and the print page.
        /// Request Flow: IMeetingService.GetMeetingAsync() -> IMeetingRepository.GetByIdAsync() -> SQL Server.
        /// Validation Details: None.
        /// Business Logic: A meeting of another parish or kind is not found (no result set is returned).
        /// Repository Interaction: Runs StoredProcedure.MeetingManage with ActionId DefaultNumber.Four (get by id) through IDapperHandler.QueryMultipleAsync.
        /// Response Details: The meeting with its action items and attachments, or null.
        /// </remarks>
        /// <param name="kind">The ministry kind.</param>
        /// <param name="id">The meeting identifier.</param>
        /// <returns>The meeting, or null.</returns>
        public async Task<MeetingResult?> GetByIdAsync(MinistryKind kind, int id)
        {
            var parameters = Scope(DefaultNumber.Four, kind);
            parameters.Add(Params.Common.Id, id, DbType.Int32);
            var meeting = await dapperHandler.QueryMultipleAsync(StoredProcedure.MeetingManage, parameters, async grid =>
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
        /// Reads the ministry and the responsible person choices of the meeting form.
        /// </summary>
        /// <remarks>
        /// Purpose: Fill the ministry header (name, establishment date, status) and the Responsible Person select of the action items.
        /// Request Flow: IMeetingService.GetOptionsAsync() -> IMeetingRepository.GetOptionsAsync() -> SQL Server.
        /// Validation Details: None.
        /// Business Logic: Two result sets in one round trip; a ministry not of the parish and kind has no row and no choices.
        /// Repository Interaction: Runs StoredProcedure.MeetingManage with ActionId DefaultNumber.Six (options) through IDapperHandler.QueryMultipleAsync.
        /// Response Details: The ministry and the choices.
        /// </remarks>
        /// <param name="kind">The ministry kind.</param>
        /// <param name="ministryId">The ministry.</param>
        /// <returns>The ministry and the choices.</returns>
        public async Task<MeetingOptionsResult> GetOptionsAsync(MinistryKind kind, int ministryId)
        {
            var parameters = Scope(DefaultNumber.Six, kind);
            parameters.Add(Params.Ministry.MinistryId, ministryId, DbType.Int32);
            var options = await dapperHandler.QueryMultipleAsync(StoredProcedure.MeetingManage, parameters, async grid => new MeetingOptionsResult
            {
                Ministry = await grid.ReadFirstOrDefaultAsync<MeetingMinistryResult>(),
                Responsible = [.. await grid.ReadAsync<LookupResult>()]
            }, CommandType.StoredProcedure);
            return options;
        }

        /// <summary>
        /// Reads the file names of one attachment of a meeting of the signed-in user's parish.
        /// </summary>
        /// <remarks>
        /// Purpose: Serve an attachment; the browser never receives the stored name or a path.
        /// Request Flow: IMeetingService.GetAttachmentAsync() -> IMeetingRepository.GetAttachmentFileAsync() -> SQL Server.
        /// Validation Details: None.
        /// Business Logic: An attachment of another meeting, parish or kind is not found (no row, or no result set when the meeting is not found).
        /// Repository Interaction: Runs StoredProcedure.MeetingManage with ActionId DefaultNumber.Nine (attachment file) through IDapperHandler.QueryMultipleAsync.
        /// Response Details: The file names, or null.
        /// </remarks>
        /// <param name="kind">The ministry kind.</param>
        /// <param name="meetingId">The meeting.</param>
        /// <param name="attachmentId">The attachment.</param>
        /// <returns>The file names, or null.</returns>
        public async Task<MeetingAttachmentFileResult?> GetAttachmentFileAsync(MinistryKind kind, int meetingId, int attachmentId)
        {
            var parameters = Scope(DefaultNumber.Nine, kind);
            parameters.Add(Params.Common.Id, meetingId, DbType.Int32);
            parameters.Add(Params.Meeting.AttachmentId, attachmentId, DbType.Int32);
            var file = await dapperHandler.QueryMultipleAsync(StoredProcedure.MeetingManage, parameters, async grid => grid.IsConsumed ? null : await grid.ReadFirstOrDefaultAsync<MeetingAttachmentFileResult>(), CommandType.StoredProcedure);
            return file;
        }

        #endregion GET Methods

        #region POST Methods

        /// <summary>
        /// Adds a meeting to a ministry of the signed-in user's parish.
        /// </summary>
        /// <remarks>
        /// Purpose: Save the add form.
        /// Request Flow: IMeetingService.AddMeetingAsync() -> IMeetingRepository.AddAsync() -> SQL Server.
        /// Validation Details: Parameter mapping only.
        /// Business Logic: Passes UserContextData.ParishId and UserContextData.UserId as CreatedBy; the procedure checks the ministry, its status and date, the
        /// responsible persons and the name rule, and writes the meeting and its action items in one transaction.
        /// Repository Interaction: Runs StoredProcedure.MeetingManage with ActionId DefaultNumber.One (insert) through IDapperHandler.QuerySingleAsync.
        /// Response Details: The outcome row: the new identifier, or a MeetingSaveStatus.
        /// </remarks>
        /// <param name="kind">The ministry kind.</param>
        /// <param name="input">The form with the ministry.</param>
        /// <returns>The outcome.</returns>
        public async Task<MeetingSaveResult> AddAsync(MinistryKind kind, MeetingDTO input)
        {
            ArgumentNullException.ThrowIfNull(input);
            var parameters = Scope(DefaultNumber.One, kind);
            parameters.Add(Params.Ministry.MinistryId, input.MinistryId, DbType.Int32);
            using var items = ToActionItemTable(input.ActionItems);
            AddMeetingParameters(parameters, input, items);
            parameters.Add(Params.Common.CreatedBy, userContext.UserId, DbType.Int32);
            var outcome = await dapperHandler.QuerySingleAsync<MeetingSaveResult>(StoredProcedure.MeetingManage, parameters, CommandType.StoredProcedure);
            return outcome;
        }

        /// <summary>
        /// Records a stored attachment of a meeting of the signed-in user's parish.
        /// </summary>
        /// <remarks>
        /// Purpose: The attachment upload of the meeting form, after the service stored the file.
        /// Request Flow: IMeetingService.AddAttachmentAsync() -> IMeetingRepository.AddAttachmentAsync() -> SQL Server.
        /// Validation Details: Parameter mapping only.
        /// Business Logic: Passes UserContextData.ParishId and UserContextData.UserId as CreatedBy; the procedure checks the meeting, the ministry's status and the
        /// count of attachments under a lock.
        /// Repository Interaction: Runs StoredProcedure.MeetingManage with ActionId DefaultNumber.Seven (add attachment) through IDapperHandler.QuerySingleAsync.
        /// Response Details: The outcome row: the new attachment identifier, or a MeetingSaveStatus.
        /// </remarks>
        /// <param name="kind">The ministry kind.</param>
        /// <param name="input">The meeting and the file names and size.</param>
        /// <returns>The outcome.</returns>
        public async Task<MeetingSaveResult> AddAttachmentAsync(MinistryKind kind, MeetingAttachmentSaveDTO input)
        {
            ArgumentNullException.ThrowIfNull(input);
            var parameters = Scope(DefaultNumber.Seven, kind);
            parameters.Add(Params.Common.Id, input.MeetingId, DbType.Int32);
            parameters.Add(Params.Meeting.OriginalFileName, input.OriginalFileName, DbType.String, size: MeetingLimits.OriginalFileNameMaxLength);
            parameters.Add(Params.Meeting.StoredFileName, input.StoredFileName, DbType.String, size: MeetingLimits.StoredFileNameMaxLength);
            parameters.Add(Params.Meeting.SizeBytes, input.SizeBytes, DbType.Int64);
            parameters.Add(Params.Common.CreatedBy, userContext.UserId, DbType.Int32);
            var outcome = await dapperHandler.QuerySingleAsync<MeetingSaveResult>(StoredProcedure.MeetingManage, parameters, CommandType.StoredProcedure);
            return outcome;
        }

        #endregion POST Methods

        #region PUT Methods

        /// <summary>
        /// Updates a meeting of the signed-in user's parish.
        /// </summary>
        /// <remarks>
        /// Purpose: Save the edit form.
        /// Request Flow: IMeetingService.UpdateMeetingAsync() -> IMeetingRepository.UpdateAsync() -> SQL Server.
        /// Validation Details: Parameter mapping only.
        /// Business Logic: Passes UserContextData.ParishId and UserContextData.UserId as UpdatedBy; the ministry is the row's; the action items are replaced.
        /// Repository Interaction: Runs StoredProcedure.MeetingManage with ActionId DefaultNumber.Two (update) through IDapperHandler.QuerySingleAsync.
        /// Response Details: The outcome row: a MeetingSaveStatus.
        /// </remarks>
        /// <param name="kind">The ministry kind.</param>
        /// <param name="input">The form with the identifier.</param>
        /// <returns>The outcome.</returns>
        public async Task<MeetingSaveResult> UpdateAsync(MinistryKind kind, MeetingUpdateDTO input)
        {
            ArgumentNullException.ThrowIfNull(input);
            var parameters = Scope(DefaultNumber.Two, kind);
            parameters.Add(Params.Common.Id, input.Id, DbType.Int32);
            using var items = ToActionItemTable(input.ActionItems);
            AddMeetingParameters(parameters, input, items);
            parameters.Add(Params.Common.UpdatedBy, userContext.UserId, DbType.Int32);
            var outcome = await dapperHandler.QuerySingleAsync<MeetingSaveResult>(StoredProcedure.MeetingManage, parameters, CommandType.StoredProcedure);
            return outcome;
        }

        #endregion PUT Methods

        #region DELETE Methods

        /// <summary>
        /// Deletes (soft delete) a meeting of the signed-in user's parish.
        /// </summary>
        /// <remarks>
        /// Purpose: The delete action of the meetings grid.
        /// Request Flow: IMeetingService.DeleteMeetingAsync() -> IMeetingRepository.DeleteAsync() -> SQL Server.
        /// Validation Details: Parameter mapping only.
        /// Business Logic: Passes UserContextData.ParishId and UserContextData.UserId as UpdatedBy; refused while the ministry is inactive; scoped to the parish and
        /// the kind (the legacy delete took the parish from the request body).
        /// Repository Interaction: Runs StoredProcedure.MeetingManage with ActionId DefaultNumber.Three (delete) through IDapperHandler.QuerySingleAsync.
        /// Response Details: The outcome row: a MeetingSaveStatus.
        /// </remarks>
        /// <param name="kind">The ministry kind.</param>
        /// <param name="id">The meeting identifier.</param>
        /// <returns>The outcome.</returns>
        public async Task<MeetingSaveResult> DeleteAsync(MinistryKind kind, int id)
        {
            var parameters = Scope(DefaultNumber.Three, kind);
            parameters.Add(Params.Common.Id, id, DbType.Int32);
            parameters.Add(Params.Common.UpdatedBy, userContext.UserId, DbType.Int32);
            var outcome = await dapperHandler.QuerySingleAsync<MeetingSaveResult>(StoredProcedure.MeetingManage, parameters, CommandType.StoredProcedure);
            return outcome;
        }

        /// <summary>
        /// Removes an attachment of a meeting of the signed-in user's parish.
        /// </summary>
        /// <remarks>
        /// Purpose: The remove action of an attachment on the meeting form.
        /// Request Flow: IMeetingService.RemoveAttachmentAsync() -> IMeetingRepository.RemoveAttachmentAsync() -> SQL Server.
        /// Validation Details: Parameter mapping only.
        /// Business Logic: Refused while the ministry is inactive; the row is removed and its stored file name returned for the service to delete (the legacy
        /// deleted files named by the client).
        /// Repository Interaction: Runs StoredProcedure.MeetingManage with ActionId DefaultNumber.Eight (remove attachment) through IDapperHandler.QuerySingleAsync.
        /// Response Details: The outcome row with the stored file name.
        /// </remarks>
        /// <param name="kind">The ministry kind.</param>
        /// <param name="meetingId">The meeting.</param>
        /// <param name="attachmentId">The attachment.</param>
        /// <returns>The outcome and the stored file name.</returns>
        public async Task<MeetingAttachmentDeleteResult> RemoveAttachmentAsync(MinistryKind kind, int meetingId, int attachmentId)
        {
            var parameters = Scope(DefaultNumber.Eight, kind);
            parameters.Add(Params.Common.Id, meetingId, DbType.Int32);
            parameters.Add(Params.Meeting.AttachmentId, attachmentId, DbType.Int32);
            var outcome = await dapperHandler.QuerySingleAsync<MeetingAttachmentDeleteResult>(StoredProcedure.MeetingManage, parameters, CommandType.StoredProcedure);
            return outcome;
        }

        #endregion DELETE Methods

        #region Helpers

        /// <summary>
        /// Starts the parameter set of a call: the action, the parish of the token and the ministry kind.
        /// </summary>
        /// <param name="action">The ActionId.</param>
        /// <param name="kind">The ministry kind.</param>
        /// <returns>The parameter set.</returns>
        public DynamicParameters Scope(DefaultNumber action, MinistryKind kind)
        {
            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.ActionId, (int)action, DbType.Int32);
            parameters.Add(Params.Common.ParishId, userContext.ParishId, DbType.Int32);
            parameters.Add(Params.Ministry.Kind, (byte)kind, DbType.Byte);
            return parameters;
        }

        /// <summary>
        /// Builds the table-valued parameter of the action items (the table type Parish.MeetingActionItemType, numbered in the order given).
        /// </summary>
        /// <param name="items">The action items.</param>
        /// <returns>The table to pass as StoredProcedure.MeetingActionItemType.</returns>
        public static DataTable ToActionItemTable(IEnumerable<MeetingActionItemDTO> items)
        {
            ArgumentNullException.ThrowIfNull(items);
            var table = new DataTable();
            table.Columns.Add(nameof(MeetingActionItemResult.RowNo), typeof(int));
            table.Columns.Add(nameof(MeetingActionItemResult.Item), typeof(string));
            table.Columns.Add(nameof(MeetingActionItemResult.ResponsibleMinistryMemberId), typeof(int));
            table.Columns.Add(nameof(MeetingActionItemResult.Deadline), typeof(DateTime));
            int rowNo = 0;
            foreach (var item in items)
            {
                table.Rows.Add(++rowNo, item.Item, item.ResponsibleMinistryMemberId, item.Deadline?.Date);
            }

            return table;
        }

        /// <summary>
        /// Adds the columns an add and an update share, with the action items.
        /// </summary>
        /// <param name="parameters">The parameter set of the call.</param>
        /// <param name="input">The form.</param>
        /// <param name="items">The action items as Parish.MeetingActionItemType rows.</param>
        public static void AddMeetingParameters(DynamicParameters parameters, MeetingBaseDTO input, DataTable items)
        {
            ArgumentNullException.ThrowIfNull(parameters);
            ArgumentNullException.ThrowIfNull(input);
            ArgumentNullException.ThrowIfNull(items);
            parameters.Add(Params.Common.Name, input.Name, DbType.String, size: MeetingLimits.NameMaxLength);
            parameters.Add(Params.Meeting.Venue, input.Venue, DbType.String, size: MeetingLimits.VenueMaxLength);
            parameters.Add(Params.Meeting.Attendees, input.Attendees, DbType.Int16);
            parameters.Add(Params.Meeting.StartsAt, input.StartsAt, DbType.DateTime2);
            parameters.Add(Params.Meeting.EndsAt, input.EndsAt, DbType.DateTime2);
            parameters.Add(Params.Meeting.Agenda, input.Agenda, DbType.String, size: MeetingLimits.UnboundedTextSize);
            parameters.Add(Params.Meeting.Proceedings, input.Proceedings, DbType.String, size: MeetingLimits.UnboundedTextSize);
            parameters.Add(Params.Meeting.Remarks, input.Remarks, DbType.String, size: MeetingLimits.UnboundedTextSize);
            parameters.Add(Params.Meeting.ActionItems, items.AsTableValuedParameter(StoredProcedure.MeetingActionItemType));
        }

        #endregion Helpers
    }
}
