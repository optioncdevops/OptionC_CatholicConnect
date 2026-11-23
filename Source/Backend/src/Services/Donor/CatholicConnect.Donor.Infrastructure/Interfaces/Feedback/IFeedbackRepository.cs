namespace CatholicConnect.Donor.Infrastructure.Interfaces.Feedback
{
    /// <summary>
    /// Data access of donor feedback and the Admin's replies (Donor.usp_Feedback_Manage, script 028). The caller, his organisation and role come
    /// from UserContextData inside the implementation, never from an argument.
    /// </summary>
    public interface IFeedbackRepository
    {
        #region GET Methods

        /// <summary>
        /// Returns the caller's organisations with the counts of his feedback.
        /// </summary>
        /// <remarks>
        /// Purpose: The organisation select and the sections of Add Feedback.
        /// Request Flow: FeedbackService.GetMyOrganizationsAsync() -> IFeedbackRepository.GetMyOrganizationsAsync() -> SQL Server.
        /// Validation Details: None.
        /// Business Logic: Home and accepted, not-deleted memberships, by name, 0 / 0 included.
        /// Repository Interaction: Donor.usp_Feedback_Manage ActionId 2.
        /// Response Details: The organisations.
        /// </remarks>
        /// <returns>The organisations.</returns>
        Task<List<FeedbackOrganizationResult>> GetMyOrganizationsAsync();

        /// <summary>
        /// Returns the fund-raising, not-deleted events of an organisation, or null when the caller may not use the organisation.
        /// </summary>
        /// <remarks>
        /// Purpose: The Events select of Add Feedback (Donor) and of the Admin filter.
        /// Request Flow: FeedbackService.GetEventsAsync() -> IFeedbackRepository.GetEventsAsync() -> SQL Server.
        /// Validation Details: None; FeedbackOrganizationKeyDTOValidator ran before the action.
        /// Business Logic: A donor's organisation must be one of his; an Admin always gets the token's organisation.
        /// Repository Interaction: Donor.usp_Feedback_Manage ActionId 3.
        /// Response Details: The events, or null.
        /// </remarks>
        /// <param name="key">The organisation.</param>
        /// <returns>The events, or null.</returns>
        Task<List<FeedbackEventResult>?> GetEventsAsync(FeedbackOrganizationKeyDTO key);

        /// <summary>
        /// Returns one page of the caller's own feedback.
        /// </summary>
        /// <remarks>
        /// Purpose: The Feedback List of Add Feedback.
        /// Request Flow: FeedbackService.GetMineAsync() -> IFeedbackRepository.GetMineAsync() -> SQL Server.
        /// Validation Details: None; MyFeedbackQueryDTOValidator ran before the action.
        /// Business Logic: Newest first by default; optional organisation.
        /// Repository Interaction: Donor.usp_Feedback_Manage ActionId 4.
        /// Response Details: The page with the total.
        /// </remarks>
        /// <param name="query">Paging, search, sort and the organisation.</param>
        /// <returns>The page.</returns>
        Task<PagedResult<MyFeedbackResult>> GetMineAsync(MyFeedbackQueryDTO query);

        /// <summary>
        /// Returns one page of the donors with feedback to the token's organisation in the filter.
        /// </summary>
        /// <remarks>
        /// Purpose: The donor cards of the Admin's Feedback page.
        /// Request Flow: FeedbackService.GetDonorSummaryAsync() -> IFeedbackRepository.GetDonorSummaryAsync() -> SQL Server.
        /// Validation Details: None; FeedbackFilterQueryDTOValidator ran before the action.
        /// Business Logic: The dates apply to the counts as to the rows (legacy defect 18).
        /// Repository Interaction: Donor.usp_Feedback_Manage ActionId 5.
        /// Response Details: The page with the total.
        /// </remarks>
        /// <param name="query">Paging, search, sort and the filters.</param>
        /// <returns>The page.</returns>
        Task<PagedResult<FeedbackDonorSummaryResult>> GetDonorSummaryAsync(FeedbackFilterQueryDTO query);

        /// <summary>
        /// Returns one page of the feedback of the token's organisation in the filter.
        /// </summary>
        /// <remarks>
        /// Purpose: The feedback rows of a donor card of the Admin's Feedback page.
        /// Request Flow: FeedbackService.GetListAsync() -> IFeedbackRepository.GetListAsync() -> SQL Server.
        /// Validation Details: None; FeedbackFilterQueryDTOValidator ran before the action.
        /// Business Logic: Newest first by default.
        /// Repository Interaction: Donor.usp_Feedback_Manage ActionId 6.
        /// Response Details: The page with the total.
        /// </remarks>
        /// <param name="query">Paging, search, sort and the filters.</param>
        /// <returns>The page.</returns>
        Task<PagedResult<FeedbackListResult>> GetListAsync(FeedbackFilterQueryDTO query);

        /// <summary>
        /// Returns the donors who posted feedback to the token's organisation.
        /// </summary>
        /// <remarks>
        /// Purpose: The Donor List filter of the Admin's Feedback page.
        /// Request Flow: FeedbackService.GetDonorsAsync() -> IFeedbackRepository.GetDonorsAsync() -> SQL Server.
        /// Validation Details: None.
        /// Business Logic: By name.
        /// Repository Interaction: Donor.usp_Feedback_Manage ActionId 7.
        /// Response Details: The donors.
        /// </remarks>
        /// <returns>The donors.</returns>
        Task<List<FeedbackDonorResult>> GetDonorsAsync();

        #endregion GET Methods

        #region POST Methods

        /// <summary>
        /// Saves a feedback of the caller.
        /// </summary>
        /// <remarks>
        /// Purpose: Save of Add Feedback.
        /// Request Flow: FeedbackService.SaveAsync() -> IFeedbackRepository.SaveAsync() -> SQL Server.
        /// Validation Details: None; FeedbackDTOValidator ran before the action.
        /// Business Logic: The procedure checks the organisation and the event.
        /// Repository Interaction: Donor.usp_Feedback_Manage ActionId 1.
        /// Response Details: The outcome and the new id.
        /// </remarks>
        /// <param name="input">The feedback.</param>
        /// <returns>The outcome row.</returns>
        Task<FeedbackSaveResult> SaveAsync(FeedbackDTO input);

        /// <summary>
        /// Saves the reply of the caller (an Admin) to a feedback of his organisation.
        /// </summary>
        /// <remarks>
        /// Purpose: Reply of the Admin's Feedback page.
        /// Request Flow: FeedbackService.ReplyAsync() -> IFeedbackRepository.ReplyAsync() -> SQL Server.
        /// Validation Details: None; FeedbackReplyDTOValidator ran before the action.
        /// Business Logic: One reply per feedback, checked under a lock.
        /// Repository Interaction: Donor.usp_Feedback_Manage ActionId 8.
        /// Response Details: The outcome.
        /// </remarks>
        /// <param name="input">The feedback and the reply.</param>
        /// <returns>The outcome row.</returns>
        Task<OutcomeResult> ReplyAsync(FeedbackReplyDTO input);

        #endregion POST Methods
    }
}
