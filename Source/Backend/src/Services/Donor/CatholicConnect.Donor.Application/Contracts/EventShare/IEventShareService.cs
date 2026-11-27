namespace CatholicConnect.Donor.Application.Contracts.EventShare
{
    /// <summary>
    /// Service contract of event sharing in the Donor microservice (D-A.12, D-A.36, D-B.4, D-B.7, PHASE.md 1.1 Q1 to Q5, Q11, Q14).
    /// Acts as the business-logic layer between EventShareController and IEventShareRepository.
    /// Responsibility:
    /// - Declares the social link, the e-mail share, the group picker and share, the Shared Events list, the anonymous resolve and the accept,
    ///   and wraps every outcome in ResultArgs.
    /// </summary>
    public interface IEventShareService
    {
        #region GET Methods

        /// <summary>
        /// Returns the caller's joined groups of the event's organisation where the event is not shared yet.
        /// </summary>
        /// <remarks>
        /// Purpose: The group picker of Share Via Group.
        /// Request Flow: EventShareController.GetGroups() -> IEventShareService.GetGroupsAsync() -> IEventShareRepository.GetGroupsAsync().
        /// Validation Details: EventShareKeyDTOValidator ran before the action.
        /// Business Logic: An event the caller may not share is NotFound.
        /// Repository Interaction: Calls IEventShareRepository.GetGroupsAsync().
        /// Response Details: Success with the picker, NotFound, or InternalServerError.
        /// </remarks>
        /// <param name="key">The event.</param>
        /// <returns>ResultArgs with the picker.</returns>
        Task<ResultArgs> GetGroupsAsync(EventShareKeyDTO key);

        /// <summary>
        /// Returns one page of the shares in the caller's joined, subscribed groups.
        /// </summary>
        /// <remarks>
        /// Purpose: The Shared Events tab of Group Details.
        /// Request Flow: EventShareController.GetGroupSharedEvents() -> IEventShareService.GetGroupSharedEventsAsync() -> IEventShareRepository.GetGroupSharedEventsAsync().
        /// Validation Details: GroupSharedEventQueryDTOValidator ran before the action.
        /// Business Logic: None beyond the read.
        /// Repository Interaction: Calls IEventShareRepository.GetGroupSharedEventsAsync().
        /// Response Details: Success with the page, or InternalServerError.
        /// </remarks>
        /// <param name="query">Paging, search, sort and the optional group.</param>
        /// <returns>ResultArgs with the page.</returns>
        Task<ResultArgs> GetGroupSharedEventsAsync(GroupSharedEventQueryDTO query);

        #endregion GET Methods

        #region POST Methods

        /// <summary>
        /// Creates a share link of an event for Facebook or Twitter.
        /// </summary>
        /// <remarks>
        /// Purpose: The Facebook and Twitter rows of the share panel.
        /// Request Flow: EventShareController.CreateLink() -> IEventShareService.CreateLinkAsync() -> IEventShareRepository.CreateLinksAsync().
        /// Validation Details: ShareLinkDTOValidator ran before the action.
        /// Business Logic: A new random token, stored only as its hash; Done -> Created with the token; NotFound; NotGlobal -> UnprocessableEntity.
        /// Repository Interaction: Calls IEventShareRepository.CreateLinksAsync().
        /// Response Details: ResultArgs with the link.
        /// </remarks>
        /// <param name="input">The event and the channel.</param>
        /// <returns>ResultArgs with the link.</returns>
        Task<ResultArgs> CreateLinkAsync(ShareLinkDTO input);

        /// <summary>
        /// Shares an event by e-mail: one link per address; mail is off.
        /// </summary>
        /// <remarks>
        /// Purpose: Share Via Email of a donor and Invite Donors of an Admin.
        /// Request Flow: EventShareController.ShareByEmail() -> IEventShareService.ShareByEmailAsync() -> IEventShareRepository.CreateLinksAsync().
        /// Validation Details: ShareEmailDTOValidator ran before the action.
        /// Business Logic: One token per address; Done -> Created "Share Saved. Mail Is Off, So No Email Was Sent." (logged as would send).
        /// Repository Interaction: Calls IEventShareRepository.CreateLinksAsync().
        /// Response Details: ResultArgs with the outcome row.
        /// </remarks>
        /// <param name="input">The event, the addresses and the content.</param>
        /// <returns>ResultArgs with the outcome.</returns>
        Task<ResultArgs> ShareByEmailAsync(ShareEmailDTO input);

        /// <summary>
        /// Shares an event in groups of the caller.
        /// </summary>
        /// <remarks>
        /// Purpose: Share Via Group.
        /// Request Flow: EventShareController.ShareToGroups() -> IEventShareService.ShareToGroupsAsync() -> IEventShareRepository.ShareToGroupsAsync().
        /// Validation Details: ShareGroupsDTOValidator ran before the action.
        /// Business Logic: Done with a new group -> Created; Done with every group shared already -> Success; NotFound -> NotFound.
        /// Repository Interaction: Calls IEventShareRepository.ShareToGroupsAsync().
        /// Response Details: ResultArgs with the rows.
        /// </remarks>
        /// <param name="input">The event, the groups and the description.</param>
        /// <returns>ResultArgs with the rows.</returns>
        Task<ResultArgs> ShareToGroupsAsync(ShareGroupsDTO input);

        /// <summary>
        /// Resolves a link to the event and organisation names (anonymous).
        /// </summary>
        /// <remarks>
        /// Purpose: The share landing before sign-in.
        /// Request Flow: EventShareController.Resolve() -> IEventShareService.ResolveAsync() -> IEventShareRepository.ResolveAsync().
        /// Validation Details: ShareTokenDTOValidator ran before the action.
        /// Business Logic: Any link that is not valid is NotFound with one generic message.
        /// Repository Interaction: Calls IEventShareRepository.ResolveAsync().
        /// Response Details: ResultArgs with the two names.
        /// </remarks>
        /// <param name="input">The token.</param>
        /// <returns>ResultArgs with the names.</returns>
        Task<ResultArgs> ResolveAsync(ShareTokenDTO input);

        /// <summary>
        /// Accepts a link: records the referral and joins the event's organisation.
        /// </summary>
        /// <remarks>
        /// Purpose: The share landing after sign-in.
        /// Request Flow: EventShareController.Accept() -> IEventShareService.AcceptAsync() -> IEventShareRepository.AcceptAsync().
        /// Validation Details: ShareTokenDTOValidator ran before the action.
        /// Business Logic: Done -> Success; NotFound -> NotFound (generic); MembershipRemoved -> Forbidden.
        /// Repository Interaction: Calls IEventShareRepository.AcceptAsync().
        /// Response Details: ResultArgs with the outcome row.
        /// </remarks>
        /// <param name="input">The token.</param>
        /// <returns>ResultArgs with the outcome.</returns>
        Task<ResultArgs> AcceptAsync(ShareTokenDTO input);

        #endregion POST Methods
    }
}
