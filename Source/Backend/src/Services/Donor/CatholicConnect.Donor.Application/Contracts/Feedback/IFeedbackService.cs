namespace CatholicConnect.Donor.Application.Contracts.Feedback
{
    /// <summary>
    /// Business logic of donor feedback (Add Feedback) and the Admin's replies (Feedback), PHASE.md 1.1 "Feedback (G7)", items D-B.10 and D-B.11.
    /// </summary>
    public interface IFeedbackService
    {
        #region GET Methods

        /// <summary>
        /// Returns the caller's organisations with the "Responded/Total" counts of his feedback.
        /// </summary>
        /// <remarks>
        /// Purpose: The Organization's select and the sections of the Feedback List.
        /// Request Flow: FeedbackController.GetMyOrganizations() -> IFeedbackService.GetMyOrganizationsAsync() -> IFeedbackRepository.GetMyOrganizationsAsync().
        /// Validation Details: None.
        /// Business Logic: 0 / 0 organisations included.
        /// Repository Interaction: Calls IFeedbackRepository.GetMyOrganizationsAsync().
        /// Response Details: Success with the list; InternalServerError.
        /// </remarks>
        /// <returns>ResultArgs with the organisations.</returns>
        Task<ResultArgs> GetMyOrganizationsAsync();

        /// <summary>
        /// Returns the fund-raising, not-deleted events of an organisation of the caller (a donor) or of the token's organisation (an Admin).
        /// </summary>
        /// <remarks>
        /// Purpose: The Events selects.
        /// Request Flow: FeedbackController.GetEvents() -> IFeedbackService.GetEventsAsync() -> IFeedbackRepository.GetEventsAsync().
        /// Validation Details: FeedbackOrganizationKeyDTOValidator ran before the action.
        /// Business Logic: An organisation that is not the donor's is NotFound.
        /// Repository Interaction: Calls IFeedbackRepository.GetEventsAsync().
        /// Response Details: Success with the events; NotFound; InternalServerError.
        /// </remarks>
        /// <param name="key">The organisation.</param>
        /// <returns>ResultArgs with the events.</returns>
        Task<ResultArgs> GetEventsAsync(FeedbackOrganizationKeyDTO key);

        /// <summary>
        /// Returns one page of the caller's own feedback.
        /// </summary>
        /// <remarks>
        /// Purpose: The Feedback List of Add Feedback.
        /// Request Flow: FeedbackController.GetMine() -> IFeedbackService.GetMineAsync() -> IFeedbackRepository.GetMineAsync().
        /// Validation Details: MyFeedbackQueryDTOValidator ran before the action.
        /// Business Logic: Passes the query as given.
        /// Repository Interaction: Calls IFeedbackRepository.GetMineAsync().
        /// Response Details: Success with the page; InternalServerError.
        /// </remarks>
        /// <param name="query">Paging, search, sort and the organisation.</param>
        /// <returns>ResultArgs with the page.</returns>
        Task<ResultArgs> GetMineAsync(MyFeedbackQueryDTO query);

        /// <summary>
        /// Returns one page of the donors with feedback to the Admin's organisation in the filter.
        /// </summary>
        /// <remarks>
        /// Purpose: The donor cards of the Admin's Feedback page.
        /// Request Flow: FeedbackController.GetDonorSummary() -> IFeedbackService.GetDonorSummaryAsync() -> IFeedbackRepository.GetDonorSummaryAsync().
        /// Validation Details: FeedbackFilterQueryDTOValidator ran before the action.
        /// Business Logic: Passes the query as given.
        /// Repository Interaction: Calls IFeedbackRepository.GetDonorSummaryAsync().
        /// Response Details: Success with the page; InternalServerError.
        /// </remarks>
        /// <param name="query">Paging, search, sort and the filters.</param>
        /// <returns>ResultArgs with the page.</returns>
        Task<ResultArgs> GetDonorSummaryAsync(FeedbackFilterQueryDTO query);

        /// <summary>
        /// Returns one page of the feedback of the Admin's organisation in the filter.
        /// </summary>
        /// <remarks>
        /// Purpose: The feedback rows of a donor card.
        /// Request Flow: FeedbackController.GetList() -> IFeedbackService.GetListAsync() -> IFeedbackRepository.GetListAsync().
        /// Validation Details: FeedbackFilterQueryDTOValidator ran before the action.
        /// Business Logic: Passes the query as given.
        /// Repository Interaction: Calls IFeedbackRepository.GetListAsync().
        /// Response Details: Success with the page; InternalServerError.
        /// </remarks>
        /// <param name="query">Paging, search, sort and the filters.</param>
        /// <returns>ResultArgs with the page.</returns>
        Task<ResultArgs> GetListAsync(FeedbackFilterQueryDTO query);

        /// <summary>
        /// Returns the donors who posted feedback to the Admin's organisation.
        /// </summary>
        /// <remarks>
        /// Purpose: The Donor List filter.
        /// Request Flow: FeedbackController.GetDonors() -> IFeedbackService.GetDonorsAsync() -> IFeedbackRepository.GetDonorsAsync().
        /// Validation Details: None.
        /// Business Logic: None beyond the read.
        /// Repository Interaction: Calls IFeedbackRepository.GetDonorsAsync().
        /// Response Details: Success with the donors; InternalServerError.
        /// </remarks>
        /// <returns>ResultArgs with the donors.</returns>
        Task<ResultArgs> GetDonorsAsync();

        #endregion GET Methods

        #region POST Methods

        /// <summary>
        /// Saves a feedback of the caller.
        /// </summary>
        /// <remarks>
        /// Purpose: Save of Add Feedback.
        /// Request Flow: FeedbackController.Save() -> IFeedbackService.SaveAsync() -> IFeedbackRepository.SaveAsync().
        /// Validation Details: FeedbackDTOValidator ran before the action.
        /// Business Logic: An organisation or event that is not the caller's is NotFound.
        /// Repository Interaction: Calls IFeedbackRepository.SaveAsync().
        /// Response Details: Created "Saved Successfully." with the new id; NotFound; InternalServerError.
        /// </remarks>
        /// <param name="input">The feedback.</param>
        /// <returns>ResultArgs with the outcome.</returns>
        Task<ResultArgs> SaveAsync(FeedbackDTO input);

        /// <summary>
        /// Saves the Admin's reply to a feedback of his organisation.
        /// </summary>
        /// <remarks>
        /// Purpose: Reply of the Admin's Feedback page.
        /// Request Flow: FeedbackController.Reply() -> IFeedbackService.ReplyAsync() -> IFeedbackRepository.ReplyAsync().
        /// Validation Details: FeedbackReplyDTOValidator ran before the action.
        /// Business Logic: One reply per feedback.
        /// Repository Interaction: Calls IFeedbackRepository.ReplyAsync().
        /// Response Details: Success "Replied Successfully."; NotFound; Conflict; InternalServerError.
        /// </remarks>
        /// <param name="input">The feedback and the reply.</param>
        /// <returns>ResultArgs with the outcome.</returns>
        Task<ResultArgs> ReplyAsync(FeedbackReplyDTO input);

        #endregion POST Methods
    }
}
