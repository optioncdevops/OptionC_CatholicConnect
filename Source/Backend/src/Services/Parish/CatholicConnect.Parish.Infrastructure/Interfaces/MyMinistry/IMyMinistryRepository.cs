namespace CatholicConnect.Parish.Infrastructure.Interfaces.MyMinistry
{
    /// <summary>
    /// Data access of the signed-in user's ministries (Parish.usp_MyMinistry_Get) for the parish and the user of UserContextData; every read of one ministry
    /// answers as if it did not exist unless the user holds an active member row of it, and the edit right of Groups only for an active office bearer (P64).
    /// </summary>
    public interface IMyMinistryRepository
    {
        /// <summary>Reads the cards of the user's ministries.</summary>
        /// <returns>The cards, by kind and name.</returns>
        Task<List<MyMinistryCardResult>> GetListAsync();

        /// <summary>Reads one of the user's ministries with its member rows.</summary>
        /// <param name="id">The ministry identifier.</param>
        /// <returns>The ministry, or null.</returns>
        Task<MyMinistryResult?> GetByIdAsync(int id);

        /// <summary>Reads one page of the activities of one of the user's ministries.</summary>
        /// <param name="query">The ministry, the paging, search and sort values.</param>
        /// <returns>The page and the total count.</returns>
        Task<PagedResult<MyMinistryActivityResult>> GetActivitiesAsync(MyMinistryQueryDTO query);

        /// <summary>Reads one page of the meetings of one of the user's ministries.</summary>
        /// <param name="query">The ministry, the paging, search and sort values.</param>
        /// <returns>The page and the total count.</returns>
        Task<PagedResult<MeetingBaseResult>> GetMeetingsAsync(MyMinistryQueryDTO query);

        /// <summary>Reads one meeting of one of the user's ministries with its action items and attachments.</summary>
        /// <param name="ministryId">The ministry.</param>
        /// <param name="meetingId">The meeting.</param>
        /// <returns>The meeting, or null.</returns>
        Task<MeetingResult?> GetMeetingAsync(int ministryId, int meetingId);

        /// <summary>Reads the file names of one attachment of a meeting of one of the user's ministries.</summary>
        /// <param name="ministryId">The ministry.</param>
        /// <param name="meetingId">The meeting.</param>
        /// <param name="attachmentId">The attachment.</param>
        /// <returns>The file names, or null.</returns>
        Task<MeetingAttachmentFileResult?> GetAttachmentFileAsync(int ministryId, int meetingId, int attachmentId);

        /// <summary>Reads the edit right of Groups: the ministry and its kind when the user is an active office bearer of that live ministry of the parish.</summary>
        /// <param name="ministryId">The ministry, or null when the member row names it.</param>
        /// <param name="ministryMemberId">The member row whose ministry is meant, or null when the ministry is given.</param>
        /// <returns>The ministry and its kind, or null.</returns>
        Task<MyMinistryEditRightResult?> GetEditRightAsync(int? ministryId, int? ministryMemberId);
    }
}
