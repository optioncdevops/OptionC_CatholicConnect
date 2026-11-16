namespace CatholicConnect.Event.Infrastructure.Interfaces.Invitation
{
    /// <summary>
    /// Repository interface for the e-mail invitations of an event and the header of its share page in the Event microservice.
    /// Repository Responsibility:
    /// - Declares the stored procedure calls of Event.usp_Invitation_Manage used by InvitationService; the parish and the user come from UserContextData, never from the request.
    /// </summary>
    public interface IInvitationRepository
    {
        #region GET Methods

        /// <summary>
        /// Reads one page of the recipients of the invitations of an event with the event header.
        /// </summary>
        /// <remarks>
        /// Purpose: Fill the invitation history of the Send Invitations page.
        /// Request Flow: IInvitationService.GetInvitationListAsync() -> IInvitationRepository.GetInvitationListAsync() -> SQL Server.
        /// Validation Details: None; the query DTO was validated before the action ran.
        /// Business Logic: An event of another parish has no header row: the method answers null.
        /// Repository Interaction: Runs ActionId DefaultNumber.Three (list) of Event.usp_Invitation_Manage (three result sets).
        /// Response Details: The page with the event header, or null.
        /// </remarks>
        /// <param name="query">The event, paging, search and sort values.</param>
        /// <returns>The page, or null when the event is not of the parish.</returns>
        Task<EventContentPage<InvitationResult>?> GetInvitationListAsync(EventContentQueryDTO query);

        /// <summary>
        /// Reads the event header of the share page.
        /// </summary>
        /// <remarks>
        /// Purpose: Name the event on the Marketing page and check it is of the parish before the links are built.
        /// Request Flow: IInvitationService.GetShareLinksAsync() -> IInvitationRepository.GetShareHeaderAsync() -> SQL Server.
        /// Validation Details: None.
        /// Business Logic: An event of another parish has no row.
        /// Repository Interaction: Runs ActionId DefaultNumber.Four (share header) of Event.usp_Invitation_Manage.
        /// Response Details: The header, or null.
        /// </remarks>
        /// <param name="eventId">The event identifier.</param>
        /// <returns>The header, or null when the event is not of the parish.</returns>
        Task<EventHeaderResult?> GetShareHeaderAsync(int eventId);

        #endregion GET Methods

        #region POST Methods

        /// <summary>
        /// Stores an invitation of an event with its recipients, all Not Sent.
        /// </summary>
        /// <remarks>
        /// Purpose: Record the invitation before any mail is sent.
        /// Request Flow: IInvitationService.SendInvitationAsync() -> IInvitationRepository.AddInvitationAsync() -> SQL Server.
        /// Validation Details: Parameter mapping only.
        /// Business Logic: The recipients are passed comma separated; the procedure checks the event, the Completed lock and that no recipient is already invited.
        /// Repository Interaction: Runs ActionId DefaultNumber.One (insert) of Event.usp_Invitation_Manage.
        /// Response Details: The outcome row: the new invitation identifier, or a TicketingSaveStatus.
        /// </remarks>
        /// <param name="eventId">The event identifier.</param>
        /// <param name="input">The invitation.</param>
        /// <returns>The outcome of the insert.</returns>
        Task<TicketingSaveResult> AddInvitationAsync(int eventId, InvitationDTO input);

        #endregion POST Methods

        #region PUT Methods

        /// <summary>
        /// Marks the recipients of an invitation the mail service sent.
        /// </summary>
        /// <remarks>
        /// Purpose: Record which mails went out.
        /// Request Flow: IInvitationService.SendInvitationAsync() -> IInvitationRepository.MarkInvitationSentAsync() -> SQL Server.
        /// Validation Details: None.
        /// Business Logic: Only recipients of this invitation of the event of the parish are marked.
        /// Repository Interaction: Runs ActionId DefaultNumber.Two (mark sent) of Event.usp_Invitation_Manage.
        /// Response Details: The outcome row: the number of recipients marked.
        /// </remarks>
        /// <param name="eventId">The event identifier.</param>
        /// <param name="invitationId">The invitation identifier.</param>
        /// <param name="emails">The e-mail addresses that were sent.</param>
        /// <returns>The outcome row.</returns>
        Task<TicketingSaveResult> MarkInvitationSentAsync(int eventId, int invitationId, List<string> emails);

        #endregion PUT Methods
    }
}
