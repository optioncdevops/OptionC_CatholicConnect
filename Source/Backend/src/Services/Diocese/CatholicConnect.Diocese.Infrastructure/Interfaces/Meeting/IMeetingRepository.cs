namespace CatholicConnect.Diocese.Infrastructure.Interfaces.Meeting
{
    /// <summary>
    /// Repository interface for the minutes of meeting of the Diocese microservice (the Minutes of Meeting tab of every ministry).
    /// Repository Responsibility:
    /// - Declares the Diocese.usp_Meeting_Manage calls used by MeetingService; the ministry kind is the controller's, the diocese and the user come from UserContextData.
    /// </summary>
    public interface IMeetingRepository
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
        Task<PagedResult<MeetingSummaryResult>> GetMeetingListAsync(MinistryKind kind, MeetingQueryDTO query);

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
        Task<MeetingResult?> GetMeetingByIdAsync(MinistryKind kind, int id);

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
        Task<MeetingOptionsResult> GetMeetingOptionsAsync(MinistryKind kind, MeetingPersonQueryDTO query);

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
        Task<MeetingAttachmentFileResult?> GetAttachmentFileAsync(MinistryKind kind, MeetingAttachmentKeyDTO key);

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
        Task<List<string>> GetFileNamesAsync(MinistryKind kind, int meetingId);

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
        Task<int> AddMeetingAsync(MinistryKind kind, MeetingDTO input);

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
        Task<int> AddAttachmentAsync(MinistryKind kind, MeetingAttachmentRecordDTO record);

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
        Task<MeetingSaveStatus> UpdateMeetingAsync(MinistryKind kind, MeetingUpdateDTO input);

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
        Task<MeetingSaveStatus> DeleteMeetingAsync(MinistryKind kind, int id);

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
        Task<MeetingAttachmentRemoveResult> RemoveAttachmentAsync(MinistryKind kind, MeetingAttachmentKeyDTO key);

        #endregion DELETE Methods
    }
}
