namespace CatholicConnect.Diocese.Infrastructure.Repositories.Meeting
{
    /// <summary>
    /// Dapper (SQL Server) implementation of IMeetingRepository for the Diocese microservice.
    /// Infrastructure Responsibility:
    /// - Calls Diocese.usp_Meeting_Manage through IDapperHandler, limited to UserContextData.DioceseId; only Result DTOs leave this layer.
    /// </summary>
    public class MeetingRepository(IDapperHandler dapperHandler, UserContextData userContext): IMeetingRepository
    {
        #region GET Methods

        /// <summary>
        /// Reads one page of the meetings of one ministry.
        /// </summary>
        /// <remarks>
        /// Purpose: Fill the Minutes of Meeting tab.
        /// Request Flow: IMeetingService.GetMeetingListAsync() -> IMeetingRepository.GetMeetingListAsync() -> SQL Server.
        /// Validation Details: None; the query DTO was validated before the action ran.
        /// Business Logic: Passes the ministry kind, the ministry and the paging, search and sort values; the page and the total count come in one round trip.
        /// Repository Interaction: Runs StoredProcedure.MeetingManage with ActionId DefaultNumber.Five (get list) through IDapperHandler.QueryMultipleAsync.
        /// Response Details: A PagedResult of MeetingSummaryResult (empty when the ministry is not a live one of the diocese and kind).
        /// </remarks>
        /// <param name="kind">The kind of ministry.</param>
        /// <param name="query">The ministry and the paging, search and sort values.</param>
        /// <returns>The page and the total count.</returns>
        public async Task<PagedResult<MeetingSummaryResult>> GetMeetingListAsync(MinistryKind kind, MeetingQueryDTO query)
        {
            ArgumentNullException.ThrowIfNull(query);
            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.ActionId, (int)DefaultNumber.Five, DbType.Int32);
            parameters.Add(Params.Common.DioceseId, userContext.DioceseId, DbType.Int32);
            parameters.Add(Params.Common.OwnerKind, (byte)kind, DbType.Byte);
            parameters.Add(Params.Common.OwnerId, query.OwnerId, DbType.Int32);
            parameters.Add(Params.Common.PageNumber, query.PageNumber, DbType.Int32);
            parameters.Add(Params.Common.PageSize, query.PageSize, DbType.Int32);
            parameters.Add(Params.Common.Search, query.Search, DbType.String, size: Constant.Paging.MaxSearchLength);
            parameters.Add(Params.Common.SortBy, query.SortBy, DbType.String, size: Constant.Paging.MaxSortByLength);
            parameters.Add(Params.Common.SortDescending, query.SortDescending, DbType.Boolean);
            var page = await dapperHandler.QueryMultipleAsync(StoredProcedure.MeetingManage, parameters, async grid => new PagedResult<MeetingSummaryResult>
            {
                Items = [.. await grid.ReadAsync<MeetingSummaryResult>()],
                TotalCount = await grid.ReadSingleAsync<int>(),
                PageNumber = query.PageNumber,
                PageSize = query.PageSize
            }, CommandType.StoredProcedure);
            return page;
        }

        /// <summary>
        /// Reads one meeting with its action items and attachments.
        /// </summary>
        /// <remarks>
        /// Purpose: Fill the meeting form and the view page.
        /// Request Flow: IMeetingService.GetMeetingByIdAsync() -> IMeetingRepository.GetMeetingByIdAsync() -> SQL Server.
        /// Validation Details: None.
        /// Business Logic: Passes the ministry kind and UserContextData.DioceseId, so a meeting of another diocese or kind is not found.
        /// Repository Interaction: Runs StoredProcedure.MeetingManage with ActionId DefaultNumber.Four (get) through IDapperHandler.QueryMultipleAsync (the meeting, its items, its attachments).
        /// Response Details: The meeting with its items and attachments, or null.
        /// </remarks>
        /// <param name="kind">The kind of ministry.</param>
        /// <param name="id">The meeting identifier.</param>
        /// <returns>The meeting or null.</returns>
        public async Task<MeetingResult?> GetMeetingByIdAsync(MinistryKind kind, int id)
        {
            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.ActionId, (int)DefaultNumber.Four, DbType.Int32);
            parameters.Add(Params.Common.DioceseId, userContext.DioceseId, DbType.Int32);
            parameters.Add(Params.Common.OwnerKind, (byte)kind, DbType.Byte);
            parameters.Add(Params.Common.Id, id, DbType.Int32);
            var meeting = await dapperHandler.QueryMultipleAsync(StoredProcedure.MeetingManage, parameters, async grid =>
            {
                var row = await grid.ReadFirstOrDefaultAsync<MeetingResult>();
                var items = await grid.ReadAsync<MeetingActionItemResult>();
                var attachments = await grid.ReadAsync<MeetingAttachmentResult>();
                row?.ActionItems = [.. items];
                row?.Attachments = [.. attachments];
                return row;
            }, CommandType.StoredProcedure);
            return meeting;
        }

        /// <summary>
        /// Reads the ministry and the people that may be responsible for an action item.
        /// </summary>
        /// <remarks>
        /// Purpose: Fill the Responsible Person list and the date limits of the meeting form.
        /// Request Flow: IMeetingService.GetMeetingOptionsAsync() -> IMeetingRepository.GetMeetingOptionsAsync() -> SQL Server.
        /// Validation Details: None; the query DTO was validated before the action ran.
        /// Business Logic: Passes the ministry kind, the ministry, the search prefix and the number of rows.
        /// Repository Interaction: Runs StoredProcedure.MeetingManage with ActionId DefaultNumber.Six (options) through IDapperHandler.QueryMultipleAsync.
        /// Response Details: The ministry (null when not found) and the active members.
        /// </remarks>
        /// <param name="kind">The kind of ministry.</param>
        /// <param name="query">The ministry, the search prefix and the number of rows.</param>
        /// <returns>The ministry and the people.</returns>
        public async Task<MeetingOptionsResult> GetMeetingOptionsAsync(MinistryKind kind, MeetingPersonQueryDTO query)
        {
            ArgumentNullException.ThrowIfNull(query);
            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.ActionId, (int)DefaultNumber.Six, DbType.Int32);
            parameters.Add(Params.Common.DioceseId, userContext.DioceseId, DbType.Int32);
            parameters.Add(Params.Common.OwnerKind, (byte)kind, DbType.Byte);
            parameters.Add(Params.Common.OwnerId, query.OwnerId, DbType.Int32);
            parameters.Add(Params.Common.Search, query.Search, DbType.String, size: Constant.Paging.MaxSearchLength);
            parameters.Add(Params.Common.PageSize, query.PageSize, DbType.Int32);
            var options = await dapperHandler.QueryMultipleAsync(StoredProcedure.MeetingManage, parameters, async grid => new MeetingOptionsResult
            {
                Ministry = await grid.ReadFirstOrDefaultAsync<MeetingOwnerResult>(),
                People = [.. await grid.ReadAsync<MeetingPersonResult>()]
            }, CommandType.StoredProcedure);
            return options;
        }

        /// <summary>
        /// Reads the stored name and the original name of one attachment of one meeting.
        /// </summary>
        /// <remarks>
        /// Purpose: Download an attachment.
        /// Request Flow: IMeetingService.GetAttachmentAsync() -> IMeetingRepository.GetAttachmentFileAsync() -> SQL Server.
        /// Validation Details: None.
        /// Business Logic: The attachment is looked up by its identifier AND the meeting AND the diocese, so another meeting's file is never found.
        /// Repository Interaction: Runs StoredProcedure.MeetingManage with ActionId DefaultNumber.Nine (attachment file) through IDapperHandler.QueryFirstOrDefaultAsync.
        /// Response Details: The names, or null.
        /// </remarks>
        /// <param name="kind">The kind of ministry.</param>
        /// <param name="key">The meeting and the attachment.</param>
        /// <returns>The file names or null.</returns>
        public async Task<MeetingAttachmentFileResult?> GetAttachmentFileAsync(MinistryKind kind, MeetingAttachmentKeyDTO key)
        {
            ArgumentNullException.ThrowIfNull(key);
            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.ActionId, (int)DefaultNumber.Nine, DbType.Int32);
            parameters.Add(Params.Common.DioceseId, userContext.DioceseId, DbType.Int32);
            parameters.Add(Params.Common.OwnerKind, (byte)kind, DbType.Byte);
            parameters.Add(Params.Common.Id, key.MeetingId, DbType.Int32);
            parameters.Add(Params.Meeting.AttachmentId, key.AttachmentId, DbType.Int32);
            var file = await dapperHandler.QueryFirstOrDefaultAsync<MeetingAttachmentFileResult>(StoredProcedure.MeetingManage, parameters, CommandType.StoredProcedure);
            return file;
        }

        /// <summary>
        /// Reads the stored file names of every attachment of one meeting.
        /// </summary>
        /// <remarks>
        /// Purpose: Let the service remove the files of a meeting that is being deleted.
        /// Request Flow: IMeetingService.DeleteMeetingAsync() -> IMeetingRepository.GetFileNamesAsync() -> SQL Server.
        /// Validation Details: None.
        /// Business Logic: Looked up by the meeting, the kind and the diocese.
        /// Repository Interaction: Runs StoredProcedure.MeetingManage with ActionId DefaultNumber.Ten (file names) through IDapperHandler.QueryAsync.
        /// Response Details: The stored names (empty when none or not found).
        /// </remarks>
        /// <param name="kind">The kind of ministry.</param>
        /// <param name="meetingId">The meeting identifier.</param>
        /// <returns>The stored file names.</returns>
        public async Task<List<string>> GetFileNamesAsync(MinistryKind kind, int meetingId)
        {
            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.ActionId, (int)DefaultNumber.Ten, DbType.Int32);
            parameters.Add(Params.Common.DioceseId, userContext.DioceseId, DbType.Int32);
            parameters.Add(Params.Common.OwnerKind, (byte)kind, DbType.Byte);
            parameters.Add(Params.Common.Id, meetingId, DbType.Int32);
            var names = await dapperHandler.QueryAsync<MeetingFileNameResult>(StoredProcedure.MeetingManage, parameters, CommandType.StoredProcedure);
            return [.. names.Select(name => name.StoredFileName)];
        }

        #endregion GET Methods

        #region POST Methods

        /// <summary>
        /// Adds a meeting with its action items, in one transaction.
        /// </summary>
        /// <remarks>
        /// Purpose: Save the add form.
        /// Request Flow: IMeetingService.AddMeetingAsync() -> IMeetingRepository.AddMeetingAsync() -> SQL Server.
        /// Validation Details: None; the validators checked the shape, the procedure checks the data.
        /// Business Logic: Passes the action items as one JSON array, UserContextData.DioceseId and UserContextData.UserId as CreatedBy.
        /// Repository Interaction: Runs StoredProcedure.MeetingManage with ActionId DefaultNumber.One (insert) through IDapperHandler.ExecuteScalarAsync.
        /// Response Details: The new id when positive, or a negative code.
        /// </remarks>
        /// <param name="kind">The kind of ministry.</param>
        /// <param name="input">The values of the new meeting.</param>
        /// <returns>The new id or a negative code.</returns>
        public async Task<int> AddMeetingAsync(MinistryKind kind, MeetingDTO input)
        {
            ArgumentNullException.ThrowIfNull(input);
            var parameters = MeetingParameters.ForSave(kind, input, (int)DefaultNumber.One, userContext.DioceseId);
            parameters.Add(Params.Common.OwnerId, input.OwnerId, DbType.Int32);
            parameters.Add(Params.Common.CreatedBy, userContext.UserId, DbType.Int32);
            int result = await dapperHandler.ExecuteScalarAsync<int>(StoredProcedure.MeetingManage, parameters, CommandType.StoredProcedure);
            return result;
        }

        /// <summary>
        /// Records an attachment of a meeting once its file has been written.
        /// </summary>
        /// <remarks>
        /// Purpose: The attachment upload.
        /// Request Flow: IMeetingService.SaveAttachmentAsync() -> IMeetingRepository.AddAttachmentAsync() -> SQL Server.
        /// Validation Details: None; the upload validator checked the file.
        /// Business Logic: Passes UserContextData.DioceseId and UserContextData.UserId as CreatedBy; the procedure refuses a sixth attachment.
        /// Repository Interaction: Runs StoredProcedure.MeetingManage with ActionId DefaultNumber.Seven (add attachment) through IDapperHandler.ExecuteScalarAsync.
        /// Response Details: The new attachment id when positive, or a negative code.
        /// </remarks>
        /// <param name="kind">The kind of ministry.</param>
        /// <param name="record">The meeting, the names and the size.</param>
        /// <returns>The new attachment id or a negative code.</returns>
        public async Task<int> AddAttachmentAsync(MinistryKind kind, MeetingAttachmentRecordDTO record)
        {
            ArgumentNullException.ThrowIfNull(record);
            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.ActionId, (int)DefaultNumber.Seven, DbType.Int32);
            parameters.Add(Params.Common.DioceseId, userContext.DioceseId, DbType.Int32);
            parameters.Add(Params.Common.OwnerKind, (byte)kind, DbType.Byte);
            parameters.Add(Params.Common.Id, record.MeetingId, DbType.Int32);
            parameters.Add(Params.Common.OriginalFileName, record.OriginalFileName, DbType.String, size: MeetingLimits.FileNameMaxLength);
            parameters.Add(Params.Common.StoredFileName, record.StoredFileName, DbType.String, size: MeetingLimits.StoredFileNameMaxLength);
            parameters.Add(Params.Meeting.SizeBytes, record.SizeBytes, DbType.Int32);
            parameters.Add(Params.Common.CreatedBy, userContext.UserId, DbType.Int32);
            int result = await dapperHandler.ExecuteScalarAsync<int>(StoredProcedure.MeetingManage, parameters, CommandType.StoredProcedure);
            return result;
        }

        #endregion POST Methods

        #region PUT Methods

        /// <summary>
        /// Updates a meeting and, when given, replaces its action items, in one transaction.
        /// </summary>
        /// <remarks>
        /// Purpose: Save the edit form.
        /// Request Flow: IMeetingService.UpdateMeetingAsync() -> IMeetingRepository.UpdateMeetingAsync() -> SQL Server.
        /// Validation Details: None.
        /// Business Logic: Passes the ministry kind, UserContextData.DioceseId and UserContextData.UserId as UpdatedBy; the ministry is the row's own.
        /// Repository Interaction: Runs StoredProcedure.MeetingManage with ActionId DefaultNumber.Two (update) through IDapperHandler.ExecuteScalarAsync.
        /// Response Details: The outcome code.
        /// </remarks>
        /// <param name="kind">The kind of ministry.</param>
        /// <param name="input">The identifier and the new values.</param>
        /// <returns>The outcome.</returns>
        public async Task<MeetingSaveStatus> UpdateMeetingAsync(MinistryKind kind, MeetingUpdateDTO input)
        {
            ArgumentNullException.ThrowIfNull(input);
            var parameters = MeetingParameters.ForSave(kind, input, (int)DefaultNumber.Two, userContext.DioceseId);
            parameters.Add(Params.Common.Id, input.Id, DbType.Int32);
            parameters.Add(Params.Common.UpdatedBy, userContext.UserId, DbType.Int32);
            int status = await dapperHandler.ExecuteScalarAsync<int>(StoredProcedure.MeetingManage, parameters, CommandType.StoredProcedure);
            return (MeetingSaveStatus)status;
        }

        #endregion PUT Methods

        #region DELETE Methods

        /// <summary>
        /// Deletes a meeting (soft delete).
        /// </summary>
        /// <remarks>
        /// Purpose: The delete action of the Minutes of Meeting tab.
        /// Request Flow: IMeetingService.DeleteMeetingAsync() -> IMeetingRepository.DeleteMeetingAsync() -> SQL Server.
        /// Validation Details: None.
        /// Business Logic: Passes the ministry kind, UserContextData.DioceseId and UserContextData.UserId as UpdatedBy.
        /// Repository Interaction: Runs StoredProcedure.MeetingManage with ActionId DefaultNumber.Three (delete) through IDapperHandler.ExecuteScalarAsync.
        /// Response Details: Done, NotFound or MinistryInactive.
        /// </remarks>
        /// <param name="kind">The kind of ministry.</param>
        /// <param name="id">The meeting identifier.</param>
        /// <returns>The outcome.</returns>
        public async Task<MeetingSaveStatus> DeleteMeetingAsync(MinistryKind kind, int id)
        {
            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.ActionId, (int)DefaultNumber.Three, DbType.Int32);
            parameters.Add(Params.Common.DioceseId, userContext.DioceseId, DbType.Int32);
            parameters.Add(Params.Common.OwnerKind, (byte)kind, DbType.Byte);
            parameters.Add(Params.Common.Id, id, DbType.Int32);
            parameters.Add(Params.Common.UpdatedBy, userContext.UserId, DbType.Int32);
            int status = await dapperHandler.ExecuteScalarAsync<int>(StoredProcedure.MeetingManage, parameters, CommandType.StoredProcedure);
            return (MeetingSaveStatus)status;
        }

        /// <summary>
        /// Removes one attachment of one meeting.
        /// </summary>
        /// <remarks>
        /// Purpose: The attachment removal.
        /// Request Flow: IMeetingService.DeleteAttachmentAsync() -> IMeetingRepository.RemoveAttachmentAsync() -> SQL Server.
        /// Validation Details: None.
        /// Business Logic: The row is removed only when it belongs to the named meeting of the diocese (the legacy delete was not limited to the meeting).
        /// Repository Interaction: Runs StoredProcedure.MeetingManage with ActionId DefaultNumber.Eight (remove attachment) through IDapperHandler.QueryFirstOrDefaultAsync.
        /// Response Details: The code and the stored name the service deletes.
        /// </remarks>
        /// <param name="kind">The kind of ministry.</param>
        /// <param name="key">The meeting and the attachment.</param>
        /// <returns>The outcome and the stored name.</returns>
        public async Task<MeetingAttachmentRemoveResult> RemoveAttachmentAsync(MinistryKind kind, MeetingAttachmentKeyDTO key)
        {
            ArgumentNullException.ThrowIfNull(key);
            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.ActionId, (int)DefaultNumber.Eight, DbType.Int32);
            parameters.Add(Params.Common.DioceseId, userContext.DioceseId, DbType.Int32);
            parameters.Add(Params.Common.OwnerKind, (byte)kind, DbType.Byte);
            parameters.Add(Params.Common.Id, key.MeetingId, DbType.Int32);
            parameters.Add(Params.Meeting.AttachmentId, key.AttachmentId, DbType.Int32);
            var outcome = await dapperHandler.QueryFirstOrDefaultAsync<MeetingAttachmentRemoveResult>(StoredProcedure.MeetingManage, parameters, CommandType.StoredProcedure);
            return outcome ?? new MeetingAttachmentRemoveResult { Result = (int)MeetingSaveStatus.NotFound };
        }

        #endregion DELETE Methods
    }
}
