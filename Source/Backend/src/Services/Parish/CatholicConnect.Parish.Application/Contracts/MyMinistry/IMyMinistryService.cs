namespace CatholicConnect.Parish.Application.Contracts.MyMinistry
{
    /// <summary>
    /// Business operations of the Groups page: the signed-in user's ministries and their read-only details, and the edit of a ministry and its members by an
    /// active office bearer of it (P64).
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

        /// <summary>Returns one of the signed-in office bearer's ministries for the edit form of Groups.</summary>
        /// <param name="id">The ministry identifier.</param>
        /// <returns>ResultArgs containing the ministry.</returns>
        Task<ResultArgs> GetMinistryForEditAsync(int id);

        /// <summary>Returns the lists of the member dialog of Groups.</summary>
        /// <returns>ResultArgs containing the roles and the kinds of person.</returns>
        Task<ResultArgs> GetOptionsAsync();

        /// <summary>Returns one page of the members of one of the signed-in office bearer's ministries.</summary>
        /// <param name="query">The ministry, the paging, search and sort values.</param>
        /// <returns>ResultArgs containing the page.</returns>
        Task<ResultArgs> GetMembersAsync(MinistryMemberQueryDTO query);

        /// <summary>Returns one member row of one of the signed-in office bearer's ministries.</summary>
        /// <param name="id">The member row identifier.</param>
        /// <returns>ResultArgs containing the member.</returns>
        Task<ResultArgs> GetMemberAsync(int id);

        /// <summary>Returns one page of the people of one kind an office bearer may add to the ministry.</summary>
        /// <param name="query">The ministry, the kind of person, the paging and the search.</param>
        /// <returns>ResultArgs containing the page.</returns>
        Task<ResultArgs> SearchPeopleAsync(MyMinistryPeopleQueryDTO query);

        /// <summary>Updates one of the signed-in office bearer's ministries.</summary>
        /// <param name="input">The form with the identifier.</param>
        /// <returns>ResultArgs with the outcome.</returns>
        Task<ResultArgs> UpdateMinistryAsync(MinistryUpdateDTO input);

        /// <summary>Adds a member to one of the signed-in office bearer's ministries.</summary>
        /// <param name="input">The dialog values with the ministry.</param>
        /// <returns>ResultArgs with the outcome and the new identifier.</returns>
        Task<ResultArgs> AddMemberAsync(MinistryMemberDTO input);

        /// <summary>Updates a member row of one of the signed-in office bearer's ministries.</summary>
        /// <param name="input">The dialog values with the member row identifier.</param>
        /// <returns>ResultArgs with the outcome.</returns>
        Task<ResultArgs> UpdateMemberAsync(MinistryMemberUpdateDTO input);

        /// <summary>Removes a member row of one of the signed-in office bearer's ministries.</summary>
        /// <param name="id">The member row identifier.</param>
        /// <returns>ResultArgs with the outcome.</returns>
        Task<ResultArgs> DeleteMemberAsync(int id);
    }
}
