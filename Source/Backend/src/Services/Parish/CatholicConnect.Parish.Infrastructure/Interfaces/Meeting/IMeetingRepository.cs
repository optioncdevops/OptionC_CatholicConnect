namespace CatholicConnect.Parish.Infrastructure.Interfaces.Meeting
{
    /// <summary>
    /// Data access of the minutes of meeting (Parish.usp_Meeting_Manage) for the signed-in user's parish; every call names the ministry kind the controller fixes.
    /// </summary>
    public interface IMeetingRepository
    {
        /// <summary>Reads one page of the meetings of one ministry.</summary>
        /// <param name="kind">The ministry kind.</param>
        /// <param name="query">The ministry, the paging, search and sort values.</param>
        /// <returns>The page and the total count.</returns>
        Task<PagedResult<MeetingListResult>> GetListAsync(MinistryKind kind, MeetingQueryDTO query);

        /// <summary>Reads one meeting with its action items and attachments.</summary>
        /// <param name="kind">The ministry kind.</param>
        /// <param name="id">The meeting identifier.</param>
        /// <returns>The meeting, or null.</returns>
        Task<MeetingResult?> GetByIdAsync(MinistryKind kind, int id);

        /// <summary>Reads the ministry and the responsible person choices of the form.</summary>
        /// <param name="kind">The ministry kind.</param>
        /// <param name="ministryId">The ministry.</param>
        /// <returns>The ministry and the choices.</returns>
        Task<MeetingOptionsResult> GetOptionsAsync(MinistryKind kind, int ministryId);

        /// <summary>Reads the file of one attachment of a meeting.</summary>
        /// <param name="kind">The ministry kind.</param>
        /// <param name="meetingId">The meeting.</param>
        /// <param name="attachmentId">The attachment.</param>
        /// <returns>The file names, or null.</returns>
        Task<MeetingAttachmentFileResult?> GetAttachmentFileAsync(MinistryKind kind, int meetingId, int attachmentId);

        /// <summary>Adds a meeting with its action items.</summary>
        /// <param name="kind">The ministry kind.</param>
        /// <param name="input">The form with the ministry.</param>
        /// <returns>The outcome.</returns>
        Task<MeetingSaveResult> AddAsync(MinistryKind kind, MeetingDTO input);

        /// <summary>Records a stored attachment of a meeting.</summary>
        /// <param name="kind">The ministry kind.</param>
        /// <param name="input">The meeting and the file names and size.</param>
        /// <returns>The outcome.</returns>
        Task<MeetingSaveResult> AddAttachmentAsync(MinistryKind kind, MeetingAttachmentSaveDTO input);

        /// <summary>Updates a meeting and replaces its action items.</summary>
        /// <param name="kind">The ministry kind.</param>
        /// <param name="input">The form with the identifier.</param>
        /// <returns>The outcome.</returns>
        Task<MeetingSaveResult> UpdateAsync(MinistryKind kind, MeetingUpdateDTO input);

        /// <summary>Deletes (soft delete) a meeting.</summary>
        /// <param name="kind">The ministry kind.</param>
        /// <param name="id">The meeting identifier.</param>
        /// <returns>The outcome.</returns>
        Task<MeetingSaveResult> DeleteAsync(MinistryKind kind, int id);

        /// <summary>Removes an attachment of a meeting.</summary>
        /// <param name="kind">The ministry kind.</param>
        /// <param name="meetingId">The meeting.</param>
        /// <param name="attachmentId">The attachment.</param>
        /// <returns>The outcome and the stored file name to delete.</returns>
        Task<MeetingAttachmentDeleteResult> RemoveAttachmentAsync(MinistryKind kind, int meetingId, int attachmentId);
    }
}
