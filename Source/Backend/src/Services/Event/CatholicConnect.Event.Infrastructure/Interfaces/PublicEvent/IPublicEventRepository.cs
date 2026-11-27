namespace CatholicConnect.Event.Infrastructure.Interfaces.PublicEvent
{
    /// <summary>
    /// Repository interface for the anonymous reads of the public event portal in the Event microservice.
    /// Repository Responsibility:
    /// - Declares the calls of Event.usp_PublicEvent_Manage used by PublicEventService; only public events (registration enabled, not deleted) answer data.
    /// </summary>
    public interface IPublicEventRepository
    {
        #region GET Methods

        /// <summary>
        /// Reads one page of the public events that have not ended and are not Completed.
        /// </summary>
        /// <remarks>
        /// Purpose: The find-events page of the portal.
        /// Request Flow: IPublicEventService.GetEventListAsync() -> IPublicEventRepository.GetEventListAsync() -> SQL Server.
        /// Validation Details: None; the query DTO was validated before the action ran.
        /// Business Logic: Passes the paging and the search as given; the page and the total count are read in one round trip.
        /// Repository Interaction: Runs StoredProcedure.PublicEventManage with ActionId DefaultNumber.One (find events) through IDapperHandler.QueryMultipleAsync.
        /// Response Details: A PagedResult of PublicEventListResult.
        /// </remarks>
        /// <param name="query">The paging and the search.</param>
        /// <returns>The page and the total count.</returns>
        Task<PagedResult<PublicEventListResult>> GetEventListAsync(PublicEventQueryDTO query);

        /// <summary>
        /// Reads the public page of an event with its images, speakers, sponsors and photos.
        /// </summary>
        /// <remarks>
        /// Purpose: The landing page of an event (registration and sharing links).
        /// Request Flow: IPublicEventService.GetEventAsync() -> IPublicEventRepository.GetEventAsync() -> SQL Server.
        /// Validation Details: None.
        /// Business Logic: A non-public event has no row and answers null; the content lists are empty when their module is off.
        /// Repository Interaction: Runs StoredProcedure.PublicEventManage with ActionId DefaultNumber.Two (event) through IDapperHandler.QueryMultipleAsync.
        /// Response Details: A PublicEventResult, or null.
        /// </remarks>
        /// <param name="eventId">The event identifier.</param>
        /// <returns>The event, or null when it is not public.</returns>
        Task<PublicEventResult?> GetEventAsync(int eventId);

        /// <summary>
        /// Reads the live tickets of a public event with what is left and the offers of today.
        /// </summary>
        /// <remarks>
        /// Purpose: The ticket picker of the landing page.
        /// Request Flow: IPublicEventService.GetTicketsAsync() -> IPublicEventRepository.GetTicketsAsync() -> SQL Server.
        /// Validation Details: None.
        /// Business Logic: A non-public event has no header row and answers null; the offers are attached to their tickets.
        /// Repository Interaction: Runs StoredProcedure.PublicEventManage with ActionId DefaultNumber.Three (tickets) through IDapperHandler.QueryMultipleAsync.
        /// Response Details: A PublicTicketPage, or null.
        /// </remarks>
        /// <param name="eventId">The event identifier.</param>
        /// <returns>The ticket picker, or null when the event is not public.</returns>
        Task<PublicTicketPage?> GetTicketsAsync(int eventId);

        /// <summary>
        /// Prices one order of a ticket of a public event.
        /// </summary>
        /// <remarks>
        /// Purpose: The running total of the ticket picker.
        /// Request Flow: IPublicEventService.GetPricePreviewAsync() -> IPublicEventRepository.GetPricePreviewAsync() -> SQL Server.
        /// Validation Details: None; PricePreviewQueryDTOValidator ran before the action.
        /// Business Logic: The order's ticket numbers follow the tickets already sold (Event.fn_TicketOrderDiscount).
        /// Repository Interaction: Runs StoredProcedure.PublicEventManage with ActionId DefaultNumber.Four (price preview) through IDapperHandler.QuerySingleAsync.
        /// Response Details: The preview row (Result 1, 0 or -14).
        /// </remarks>
        /// <param name="query">The event, the ticket and the quantity.</param>
        /// <returns>The preview row.</returns>
        Task<PricePreviewResult> GetPricePreviewAsync(PricePreviewQueryDTO query);

        /// <summary>
        /// Reads the registration form of a public event.
        /// </summary>
        /// <remarks>
        /// Purpose: The attendee questions of the checkout.
        /// Request Flow: IPublicEventService.GetRegistrationFormAsync() -> IPublicEventRepository.GetRegistrationFormAsync() -> SQL Server.
        /// Validation Details: None.
        /// Business Logic: A non-public event has no header row and answers null.
        /// Repository Interaction: Runs StoredProcedure.PublicEventManage with ActionId DefaultNumber.Five (registration form) through IDapperHandler.QueryMultipleAsync.
        /// Response Details: A PublicRegistrationFormResult, or null.
        /// </remarks>
        /// <param name="eventId">The event identifier.</param>
        /// <returns>The form, or null when the event is not public.</returns>
        Task<PublicRegistrationFormResult?> GetRegistrationFormAsync(int eventId);

        /// <summary>
        /// Reads the file name of a public image of an event.
        /// </summary>
        /// <remarks>
        /// Purpose: Serve the images of the landing page without a token.
        /// Request Flow: IPublicEventService.GetEventFileAsync() -> IPublicEventRepository.GetFileNameAsync() -> SQL Server.
        /// Validation Details: None.
        /// Business Logic: Only a row of the public event of the given kind answers (the speakers, sponsors and photos only when their module is on).
        /// Repository Interaction: Runs StoredProcedure.PublicEventManage with ActionId DefaultNumber.Six (file name) through IDapperHandler.QueryFirstOrDefaultAsync.
        /// Response Details: The file name, or null.
        /// </remarks>
        /// <param name="eventId">The event identifier.</param>
        /// <param name="kind">The kind of image.</param>
        /// <param name="id">The image, speaker, sponsor or photo identifier (not read for the organizer logo).</param>
        /// <returns>The file name, or null.</returns>
        Task<string?> GetFileNameAsync(int eventId, PublicFileKind kind, int id);

        /// <summary>
        /// Reads the people in charge of a public event.
        /// </summary>
        /// <remarks>
        /// Purpose: The contacts block of the landing page.
        /// Request Flow: IPublicEventService.GetEventContactsAsync() -> IPublicEventRepository.GetEventContactsAsync() -> SQL Server.
        /// Validation Details: None.
        /// Business Logic: Reads the public check and the contacts in one round trip; no event row answers null.
        /// Repository Interaction: Runs StoredProcedure.ContactManage with ActionId DefaultNumber.Nine (public list) through IDapperHandler.QueryMultipleAsync.
        /// Response Details: The contacts (name, job title, company, phone, e-mail), or null.
        /// </remarks>
        /// <param name="eventId">The event identifier.</param>
        /// <returns>The contacts, or null when the event is not public.</returns>
        Task<List<PublicContactResult>?> GetEventContactsAsync(int eventId);

        #endregion GET Methods

        #region POST Methods

        /// <summary>
        /// Records a pledge a visitor made on the public event page.
        /// </summary>
        /// <remarks>
        /// Purpose: Donate Now on the landing page (nothing is charged).
        /// Request Flow: IPublicEventService.DonateAsync() -> IPublicEventRepository.AddPledgeAsync() -> SQL Server.
        /// Validation Details: None; PledgeDTOValidator ran before the action.
        /// Business Logic: The procedure checks that the event is public, not Completed, fund-raising and takes donations, and refuses a repeat from the same e-mail address and an hour that is full.
        /// Repository Interaction: Runs StoredProcedure.DonationPledgeManage with ActionId DefaultNumber.One through IDapperHandler.QuerySingleAsync.
        /// Response Details: The outcome row: the new id, or a DonationSaveStatus.
        /// </remarks>
        /// <param name="input">The pledge.</param>
        /// <returns>The outcome row.</returns>
        Task<ContentSaveResult> AddPledgeAsync(PledgeDTO input);

        #endregion POST Methods
    }
}
