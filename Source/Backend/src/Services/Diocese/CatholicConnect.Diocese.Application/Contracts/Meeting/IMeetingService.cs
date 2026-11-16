namespace CatholicConnect.Diocese.Application.Contracts.Meeting
{
    /// <summary>
    /// Service contract for the minutes of meeting of the ministries of the signed-in user's diocese.
    /// Acts as the business-logic layer between the meeting controllers (one per ministry kind, each guarded by the ministry's own feature) and IMeetingRepository.
    /// </summary>
    public interface IMeetingService
    {
        #region GET Methods

        /// <summary>
        /// Returns one page of the meetings of one ministry.
        /// </summary>
        /// <remarks>
        /// Purpose: The Minutes of Meeting tab list (paged, sorted and searched on the server).
        /// Request Flow: Meeting controller GetMeetings() -> IMeetingService.GetMeetingListAsync() -> IMeetingRepository.GetMeetingListAsync().
        /// Validation Details: MeetingQueryDTOValidator ran before the action; the request must carry a user.
        /// Business Logic: A ministry of another diocese or kind gives an empty page.
        /// Repository Interaction: Calls IMeetingRepository.GetMeetingListAsync().
        /// Response Details: ResultArgs with a PagedResult of MeetingSummaryResult, UnAuthorized or InternalServerError.
        /// </remarks>
        /// <param name="kind">The kind of ministry (the controller's).</param>
        /// <param name="query">The ministry and the paging, search and sort values.</param>
        /// <returns>ResultArgs containing the page.</returns>
        Task<ResultArgs> GetMeetingListAsync(MinistryKind kind, MeetingQueryDTO query);

        /// <summary>
        /// Returns one meeting with its action items and attachments.
        /// </summary>
        /// <remarks>
        /// Purpose: Fill the meeting form and the view page.
        /// Request Flow: Meeting controller GetMeeting() -> IMeetingService.GetMeetingByIdAsync() -> IMeetingRepository.GetMeetingByIdAsync().
        /// Validation Details: The request must carry a user.
        /// Business Logic: A meeting of another diocese or ministry kind answers NotFound.
        /// Repository Interaction: Calls IMeetingRepository.GetMeetingByIdAsync().
        /// Response Details: ResultArgs with a MeetingResult, UnAuthorized, NotFound or InternalServerError.
        /// </remarks>
        /// <param name="kind">The kind of ministry (the controller's).</param>
        /// <param name="id">The meeting identifier.</param>
        /// <returns>ResultArgs containing the meeting.</returns>
        Task<ResultArgs> GetMeetingByIdAsync(MinistryKind kind, int id);

        /// <summary>
        /// Returns the ministry and the people that may be responsible for an action item.
        /// </summary>
        /// <remarks>
        /// Purpose: Fill the Responsible Person list and the date limits of the meeting form.
        /// Request Flow: Meeting controller GetMeetingOptions() -> IMeetingService.GetMeetingOptionsAsync() -> IMeetingRepository.GetMeetingOptionsAsync().
        /// Validation Details: MeetingPersonQueryDTOValidator ran before the action; the request must carry a user.
        /// Business Logic: A ministry that is not a live one of the diocese and kind answers NotFound.
        /// Repository Interaction: Calls IMeetingRepository.GetMeetingOptionsAsync().
        /// Response Details: ResultArgs with a MeetingOptionsResult, UnAuthorized, NotFound or InternalServerError.
        /// </remarks>
        /// <param name="kind">The kind of ministry (the controller's).</param>
        /// <param name="query">The ministry, the search prefix and the number of rows.</param>
        /// <returns>ResultArgs containing the lists.</returns>
        Task<ResultArgs> GetMeetingOptionsAsync(MinistryKind kind, MeetingPersonQueryDTO query);

        /// <summary>
        /// Returns the PDF file of one attachment of one meeting.
        /// </summary>
        /// <remarks>
        /// Purpose: Download an attachment (never a public path: the file is read by the service from its own folder).
        /// Request Flow: Meeting controller GetMeetingAttachment() -> IMeetingService.GetAttachmentAsync() -> IMeetingRepository.GetAttachmentFileAsync() and IFileHandlerService.GetFileAsync().
        /// Validation Details: MeetingAttachmentKeyDTOValidator ran before the action; the request must carry a user.
        /// Business Logic: The attachment is looked up by its identifier, the meeting and the diocese; a missing row or file answers NotFound.
        /// Repository Interaction: Calls IMeetingRepository.GetAttachmentFileAsync().
        /// Response Details: ResultArgs with a FileDownloadResult (application/pdf, the client's file name), UnAuthorized, NotFound or InternalServerError.
        /// </remarks>
        /// <param name="kind">The kind of ministry (the controller's).</param>
        /// <param name="key">The meeting and the attachment.</param>
        /// <returns>ResultArgs containing the file.</returns>
        Task<ResultArgs> GetAttachmentAsync(MinistryKind kind, MeetingAttachmentKeyDTO key);

        #endregion GET Methods

        #region POST Methods

        /// <summary>
        /// Adds a meeting with its action items.
        /// </summary>
        /// <remarks>
        /// Purpose: Save the add form.
        /// Request Flow: Meeting controller SaveMeeting() -> IMeetingService.AddMeetingAsync() -> IMeetingRepository.AddMeetingAsync().
        /// Validation Details: MeetingDTOValidator ran before the action; the request must carry a user.
        /// Business Logic: A positive result is the new id (Created); a refusal is mapped by MeetingStatusMap.
        /// Repository Interaction: Calls IMeetingRepository.AddMeetingAsync().
        /// Response Details: Created with the new id; UnAuthorized; NotFound; Conflict; UnprocessableEntity; InternalServerError.
        /// </remarks>
        /// <param name="kind">The kind of ministry (the controller's).</param>
        /// <param name="input">The values of the new meeting.</param>
        /// <returns>ResultArgs with the outcome.</returns>
        Task<ResultArgs> AddMeetingAsync(MinistryKind kind, MeetingDTO input);

        /// <summary>
        /// Adds one PDF attachment to a meeting.
        /// </summary>
        /// <remarks>
        /// Purpose: The attachment upload.
        /// Request Flow: Meeting controller SaveMeetingAttachment() -> IMeetingService.SaveAttachmentAsync() -> IFileHandlerService.SaveFileAsAsync() and IMeetingRepository.AddAttachmentAsync().
        /// Validation Details: MeetingAttachmentDTOValidator ran before the action (PDF by extension and signature, under 3 MB); the request must carry a user.
        /// Business Logic: The stored name is generated by the server (never the client's); a refused row (not found, inactive, five already) removes the file again.
        /// Repository Interaction: Calls IMeetingRepository.AddAttachmentAsync().
        /// Response Details: Created with the attachment; UnAuthorized; BadRequest; NotFound; UnprocessableEntity; InternalServerError.
        /// </remarks>
        /// <param name="kind">The kind of ministry (the controller's).</param>
        /// <param name="input">The meeting and the uploaded file.</param>
        /// <returns>ResultArgs with the outcome.</returns>
        Task<ResultArgs> SaveAttachmentAsync(MinistryKind kind, MeetingAttachmentDTO input);

        #endregion POST Methods

        #region PUT Methods

        /// <summary>
        /// Updates a meeting and, when given, replaces its action items.
        /// </summary>
        /// <remarks>
        /// Purpose: Save the edit form.
        /// Request Flow: Meeting controller UpdateMeeting() -> IMeetingService.UpdateMeetingAsync() -> IMeetingRepository.UpdateMeetingAsync().
        /// Validation Details: MeetingUpdateDTOValidator ran before the action; the request must carry a user.
        /// Business Logic: Done is "Updated Successfully."; a refusal is mapped by MeetingStatusMap.
        /// Repository Interaction: Calls IMeetingRepository.UpdateMeetingAsync().
        /// Response Details: Success; UnAuthorized; NotFound; Conflict; UnprocessableEntity; InternalServerError.
        /// </remarks>
        /// <param name="kind">The kind of ministry (the controller's).</param>
        /// <param name="input">The identifier and the new values.</param>
        /// <returns>ResultArgs with the outcome.</returns>
        Task<ResultArgs> UpdateMeetingAsync(MinistryKind kind, MeetingUpdateDTO input);

        #endregion PUT Methods

        #region DELETE Methods

        /// <summary>
        /// Deletes a meeting (soft delete) and removes the files of its attachments.
        /// </summary>
        /// <remarks>
        /// Purpose: The delete action of the Minutes of Meeting tab.
        /// Request Flow: Meeting controller DeleteMeeting() -> IMeetingService.DeleteMeetingAsync() -> IMeetingRepository.GetFileNamesAsync(), DeleteMeetingAsync() and IFileHandlerService.DeleteFile().
        /// Validation Details: The request must carry a user.
        /// Business Logic: Done is "Deleted Successfully."; the stored files are removed after the delete, a file that cannot be removed is logged and does not fail the call.
        /// Repository Interaction: Calls IMeetingRepository.GetFileNamesAsync() and IMeetingRepository.DeleteMeetingAsync().
        /// Response Details: Success; UnAuthorized; NotFound; UnprocessableEntity; InternalServerError.
        /// </remarks>
        /// <param name="kind">The kind of ministry (the controller's).</param>
        /// <param name="id">The meeting identifier.</param>
        /// <returns>ResultArgs with the outcome.</returns>
        Task<ResultArgs> DeleteMeetingAsync(MinistryKind kind, int id);

        /// <summary>
        /// Removes one attachment of one meeting and its file.
        /// </summary>
        /// <remarks>
        /// Purpose: The attachment removal.
        /// Request Flow: Meeting controller DeleteMeetingAttachment() -> IMeetingService.DeleteAttachmentAsync() -> IMeetingRepository.RemoveAttachmentAsync() and IFileHandlerService.DeleteFile().
        /// Validation Details: MeetingAttachmentKeyDTOValidator ran before the action; the request must carry a user.
        /// Business Logic: The row is removed only when it belongs to the named meeting of the diocese; the stored name comes from the database, never from the request.
        /// Repository Interaction: Calls IMeetingRepository.RemoveAttachmentAsync().
        /// Response Details: Success; UnAuthorized; NotFound; UnprocessableEntity; InternalServerError.
        /// </remarks>
        /// <param name="kind">The kind of ministry (the controller's).</param>
        /// <param name="key">The meeting and the attachment.</param>
        /// <returns>ResultArgs with the outcome.</returns>
        Task<ResultArgs> DeleteAttachmentAsync(MinistryKind kind, MeetingAttachmentKeyDTO key);

        #endregion DELETE Methods
    }
}
