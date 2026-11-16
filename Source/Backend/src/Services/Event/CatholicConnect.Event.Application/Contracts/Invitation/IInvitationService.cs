namespace CatholicConnect.Event.Application.Contracts.Invitation
{
    /// <summary>
    /// Service interface for the marketing (share links) and the e-mail invitations of an event in the Event microservice.
    /// Service Responsibility:
    /// - Declares the business operations of the Marketing and Send Invitations pages; every method answers a ResultArgs with an explicit status code and a catalog
    ///   message; the parish and the user are the signed-in user's.
    /// </summary>
    public interface IInvitationService
    {
        #region GET Methods

        /// <summary>
        /// Returns one page of the invitation recipients of an event with the event header.
        /// </summary>
        /// <remarks>
        /// Purpose: Fill the invitation history of the Send Invitations page.
        /// Request Flow: InvitationController.GetInvitations() -> IInvitationService.GetInvitationListAsync() -> IInvitationRepository.GetInvitationListAsync().
        /// Validation Details: EventContentQueryDTOValidator ran before the action; the request must carry a user.
        /// Business Logic: An event of another parish answers NotFound.
        /// Repository Interaction: Calls IInvitationRepository.GetInvitationListAsync().
        /// Response Details: Success with the page; UnAuthorized; NotFound; InternalServerError.
        /// </remarks>
        /// <param name="query">The event, paging, search and sort values.</param>
        /// <returns>ResultArgs containing the page.</returns>
        Task<ResultArgs> GetInvitationListAsync(EventContentQueryDTO query);

        /// <summary>
        /// Returns the share links of an event.
        /// </summary>
        /// <remarks>
        /// Purpose: Fill the Marketing page (registration link, Facebook and Twitter share links).
        /// Request Flow: InvitationController.GetShareLinks() -> IInvitationService.GetShareLinksAsync() -> IInvitationRepository.GetShareHeaderAsync().
        /// Validation Details: The request must carry a user.
        /// Business Logic: The links are built from EventPortal:PublicBaseUrl; an event of another parish answers NotFound; an empty setting answers InternalServerError.
        /// Repository Interaction: Calls IInvitationRepository.GetShareHeaderAsync().
        /// Response Details: Success with the links; UnAuthorized; NotFound; InternalServerError.
        /// </remarks>
        /// <param name="eventId">The event identifier.</param>
        /// <returns>ResultArgs containing the links.</returns>
        Task<ResultArgs> GetShareLinksAsync(int eventId);

        #endregion GET Methods

        #region POST Methods

        /// <summary>
        /// Saves an invitation of an event and sends its mails through the shared mail service.
        /// </summary>
        /// <remarks>
        /// Purpose: The Send Invitation button.
        /// Request Flow: InvitationController.SendInvitation() -> IInvitationService.SendInvitationAsync() -> IInvitationRepository and ISmtpMailService.
        /// Validation Details: InvitationDTOValidator ran before the action; the request must carry a user.
        /// Business Logic: The invitation is stored first (every recipient Not Sent); each mail is then handed to the shared mail service (off while
        /// SMTPMailConfig:SendMailFlag is 0) and the recipients it sent are marked Sent.
        /// Repository Interaction: Calls IInvitationRepository.AddInvitationAsync() and MarkInvitationSentAsync().
        /// Response Details: Created with the counts; UnAuthorized; NotFound; Conflict; InternalServerError.
        /// </remarks>
        /// <param name="eventId">The event identifier.</param>
        /// <param name="input">The invitation.</param>
        /// <returns>ResultArgs with the outcome.</returns>
        Task<ResultArgs> SendInvitationAsync(int eventId, InvitationDTO input);

        #endregion POST Methods
    }
}
