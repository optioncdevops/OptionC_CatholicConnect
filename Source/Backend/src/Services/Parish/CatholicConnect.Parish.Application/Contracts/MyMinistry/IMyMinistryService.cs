namespace CatholicConnect.Parish.Application.Contracts.MyMinistry
{
    /// <summary>
    /// Business operations of the Groups page: the signed-in user's ministries and their read-only details (reads only).
    /// </summary>
    public interface IMyMinistryService
    {
        /// <summary>Returns the cards of the signed-in user's ministries.</summary>
        /// <returns>ResultArgs containing the cards.</returns>
        Task<ResultArgs> GetMyMinistriesAsync();

        /// <summary>Returns one of the signed-in user's ministries with its member rows.</summary>
        /// <param name="id">The ministry identifier.</param>
        /// <returns>ResultArgs containing the ministry.</returns>
        Task<ResultArgs> GetMyMinistryAsync(int id);

        /// <summary>Returns one page of the activities of one of the signed-in user's ministries.</summary>
        /// <param name="query">The ministry, the paging, search and sort values.</param>
        /// <returns>ResultArgs containing the page.</returns>
        Task<ResultArgs> GetActivitiesAsync(MyMinistryQueryDTO query);

        /// <summary>Returns one page of the meetings of one of the signed-in user's ministries.</summary>
        /// <param name="query">The ministry, the paging, search and sort values.</param>
        /// <returns>ResultArgs containing the page.</returns>
        Task<ResultArgs> GetMeetingsAsync(MyMinistryQueryDTO query);

        /// <summary>Returns one meeting of one of the signed-in user's ministries.</summary>
        /// <param name="ministryId">The ministry.</param>
        /// <param name="meetingId">The meeting.</param>
        /// <returns>ResultArgs containing the meeting.</returns>
        Task<ResultArgs> GetMeetingAsync(int ministryId, int meetingId);

        /// <summary>Returns one attachment of a meeting of one of the signed-in user's ministries as a PDF file.</summary>
        /// <param name="ministryId">The ministry.</param>
        /// <param name="meetingId">The meeting.</param>
        /// <param name="attachmentId">The attachment.</param>
        /// <returns>ResultArgs containing the file.</returns>
        Task<ResultArgs> GetAttachmentAsync(int ministryId, int meetingId, int attachmentId);
    }
}
