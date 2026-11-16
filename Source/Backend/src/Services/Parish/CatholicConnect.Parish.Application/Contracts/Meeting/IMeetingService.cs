namespace CatholicConnect.Parish.Application.Contracts.Meeting
{
    /// <summary>
    /// Business operations of the minutes of meeting of the councils, associations and communities; every call names the ministry kind the controller fixes.
    /// </summary>
    public interface IMeetingService
    {
        /// <summary>Returns one page of the meetings of one ministry.</summary>
        /// <param name="kind">The ministry kind.</param>
        /// <param name="query">The ministry, the paging, search and sort values.</param>
        /// <returns>ResultArgs containing the page.</returns>
        Task<ResultArgs> GetMeetingsAsync(MinistryKind kind, MeetingQueryDTO query);

        /// <summary>Returns one meeting with its action items and attachments.</summary>
        /// <param name="kind">The ministry kind.</param>
        /// <param name="id">The meeting identifier.</param>
        /// <returns>ResultArgs containing the meeting.</returns>
        Task<ResultArgs> GetMeetingAsync(MinistryKind kind, int id);

        /// <summary>Returns the ministry and the responsible person choices of the meeting form.</summary>
        /// <param name="kind">The ministry kind.</param>
        /// <param name="ministryId">The ministry.</param>
        /// <returns>ResultArgs containing the ministry and the choices.</returns>
        Task<ResultArgs> GetOptionsAsync(MinistryKind kind, int ministryId);

        /// <summary>Returns one attachment of a meeting as a PDF file.</summary>
        /// <param name="kind">The ministry kind.</param>
        /// <param name="meetingId">The meeting.</param>
        /// <param name="attachmentId">The attachment.</param>
        /// <returns>ResultArgs containing the file.</returns>
        Task<ResultArgs> GetAttachmentAsync(MinistryKind kind, int meetingId, int attachmentId);

        /// <summary>Adds a meeting with its action items.</summary>
        /// <param name="kind">The ministry kind.</param>
        /// <param name="input">The form with the ministry.</param>
        /// <returns>ResultArgs with the outcome and the new identifier.</returns>
        Task<ResultArgs> AddMeetingAsync(MinistryKind kind, MeetingDTO input);

        /// <summary>Stores an uploaded PDF file and records it as an attachment of a meeting.</summary>
        /// <param name="kind">The ministry kind.</param>
        /// <param name="input">The meeting and the file.</param>
        /// <returns>ResultArgs with the outcome and the new attachment identifier.</returns>
        Task<ResultArgs> AddAttachmentAsync(MinistryKind kind, MeetingAttachmentDTO input);

        /// <summary>Updates a meeting and replaces its action items.</summary>
        /// <param name="kind">The ministry kind.</param>
        /// <param name="input">The form with the identifier.</param>
        /// <returns>ResultArgs with the outcome.</returns>
        Task<ResultArgs> UpdateMeetingAsync(MinistryKind kind, MeetingUpdateDTO input);

        /// <summary>Deletes a meeting.</summary>
        /// <param name="kind">The ministry kind.</param>
        /// <param name="id">The meeting identifier.</param>
        /// <returns>ResultArgs with the outcome.</returns>
        Task<ResultArgs> DeleteMeetingAsync(MinistryKind kind, int id);

        /// <summary>Removes an attachment of a meeting and its file.</summary>
        /// <param name="kind">The ministry kind.</param>
        /// <param name="meetingId">The meeting.</param>
        /// <param name="attachmentId">The attachment.</param>
        /// <returns>ResultArgs with the outcome.</returns>
        Task<ResultArgs> RemoveAttachmentAsync(MinistryKind kind, int meetingId, int attachmentId);
    }
}
