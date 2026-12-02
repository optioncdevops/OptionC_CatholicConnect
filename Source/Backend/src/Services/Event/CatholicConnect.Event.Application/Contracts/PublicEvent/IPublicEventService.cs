namespace CatholicConnect.Event.Application.Contracts.PublicEvent
{
    /// <summary>
    /// Service contract of the anonymous reads of the public event portal in the Event microservice: find events, the event page with its images, the ticket picker,
    /// the price preview, the registration form, and the countries and states of the sign-up form. Only public events answer data (decision P5-6).
    /// </summary>
    public interface IPublicEventService
    {
        #region GET Methods

        /// <summary>
        /// Returns one page of the public events that have not ended and are not Completed.
        /// </summary>
        /// <remarks>
        /// Purpose: The find-events page.
        /// Request Flow: PublicEventController.GetEvents() -> IPublicEventService.GetEventListAsync() -> IPublicEventRepository.GetEventListAsync().
        /// Validation Details: PublicEventQueryDTOValidator ran before the action.
        /// Business Logic: An empty page is a normal answer.
        /// Repository Interaction: Calls IPublicEventRepository.GetEventListAsync().
        /// Response Details: Success with the page; InternalServerError (logged).
        /// </remarks>
        /// <param name="query">The paging and the search.</param>
        /// <returns>ResultArgs containing the page.</returns>
        Task<ResultArgs> GetEventListAsync(PublicEventQueryDTO query);

        /// <summary>
        /// Returns the public page of an event.
        /// </summary>
        /// <remarks>
        /// Purpose: The registration and sharing landing pages.
        /// Request Flow: PublicEventController.GetEvent() -> IPublicEventService.GetEventAsync() -> IPublicEventRepository.GetEventAsync().
        /// Validation Details: None.
        /// Business Logic: A non-public event answers NotFound.
        /// Repository Interaction: Calls IPublicEventRepository.GetEventAsync().
        /// Response Details: Success with a PublicEventResult; NotFound; InternalServerError (logged).
        /// </remarks>
        /// <param name="eventId">The event identifier.</param>
        /// <returns>ResultArgs containing the event.</returns>
        Task<ResultArgs> GetEventAsync(int eventId);

        /// <summary>
        /// Returns the ticket picker of a public event.
        /// </summary>
        /// <remarks>
        /// Purpose: The tickets with what is left and their offers of today.
        /// Request Flow: PublicEventController.GetTickets() -> IPublicEventService.GetTicketsAsync() -> IPublicEventRepository.GetTicketsAsync().
        /// Validation Details: None.
        /// Business Logic: A non-public event answers NotFound.
        /// Repository Interaction: Calls IPublicEventRepository.GetTicketsAsync().
        /// Response Details: Success with a PublicTicketPage; NotFound; InternalServerError (logged).
        /// </remarks>
        /// <param name="eventId">The event identifier.</param>
        /// <returns>ResultArgs containing the tickets.</returns>
        Task<ResultArgs> GetTicketsAsync(int eventId);

        /// <summary>
        /// Prices one order of a ticket of a public event.
        /// </summary>
        /// <remarks>
        /// Purpose: The running total of the ticket picker.
        /// Request Flow: PublicEventController.GetPricePreview() -> IPublicEventService.GetPricePreviewAsync() -> IPublicEventRepository.GetPricePreviewAsync().
        /// Validation Details: PricePreviewQueryDTOValidator ran before the action.
        /// Business Logic: Result 0 answers NotFound, -14 UnprocessableEntity with the tickets-per-order message.
        /// Repository Interaction: Calls IPublicEventRepository.GetPricePreviewAsync().
        /// Response Details: Success with a PricePreviewResult; NotFound; UnprocessableEntity; InternalServerError (logged).
        /// </remarks>
        /// <param name="query">The event, the ticket and the quantity.</param>
        /// <returns>ResultArgs containing the preview.</returns>
        Task<ResultArgs> GetPricePreviewAsync(PricePreviewQueryDTO query);

        /// <summary>
        /// Returns the registration form of a public event.
        /// </summary>
        /// <remarks>
        /// Purpose: The attendee questions of the checkout.
        /// Request Flow: PublicEventController.GetRegistrationForm() -> IPublicEventService.GetRegistrationFormAsync() -> IPublicEventRepository.GetRegistrationFormAsync().
        /// Validation Details: None.
        /// Business Logic: A non-public event answers NotFound.
        /// Repository Interaction: Calls IPublicEventRepository.GetRegistrationFormAsync().
        /// Response Details: Success with a PublicRegistrationFormResult; NotFound; InternalServerError (logged).
        /// </remarks>
        /// <param name="eventId">The event identifier.</param>
        /// <returns>ResultArgs containing the form.</returns>
        Task<ResultArgs> GetRegistrationFormAsync(int eventId);

        /// <summary>
        /// Returns a public image of an event.
        /// </summary>
        /// <remarks>
        /// Purpose: The images of the landing page (event images, organizer logo, speaker and sponsor logos, photos).
        /// Request Flow: PublicEventController.GetEventFile() -> IPublicEventService.GetEventFileAsync() -> IPublicEventRepository.GetFileNameAsync(), IFileHandlerService.
        /// Validation Details: None.
        /// Business Logic: Only an image of a public event is served, from the folder of its kind under ApplicationFilePath:Doc_BasePath.
        /// Repository Interaction: Calls IPublicEventRepository.GetFileNameAsync().
        /// Response Details: Success with a FileDownloadResult; NotFound; InternalServerError (logged).
        /// </remarks>
        /// <param name="eventId">The event identifier.</param>
        /// <param name="kind">The kind of image.</param>
        /// <param name="id">The image, speaker, sponsor or photo identifier.</param>
        /// <returns>ResultArgs containing the file.</returns>
        Task<ResultArgs> GetEventFileAsync(int eventId, PublicFileKind kind, int id);

        /// <summary>
        /// Returns one page of the countries for the sign-up form.
        /// </summary>
        /// <remarks>
        /// Purpose: The Country select of the sign-up form.
        /// Request Flow: PublicEventController.GetCountries() -> IPublicEventService.GetCountryListAsync() -> ISupportDataRepository.GetCountryListAsync().
        /// Validation Details: CountryQueryDTOValidator ran before the action.
        /// Business Logic: The list is global (dbo.Country).
        /// Repository Interaction: Calls ISupportDataRepository.GetCountryListAsync().
        /// Response Details: Success with the page; InternalServerError (logged).
        /// </remarks>
        /// <param name="query">The paging and the search.</param>
        /// <returns>ResultArgs containing the page.</returns>
        Task<ResultArgs> GetCountryListAsync(CountryQueryDTO query);

        /// <summary>
        /// Returns one page of the states of a country for the sign-up form.
        /// </summary>
        /// <remarks>
        /// Purpose: The State select of the sign-up form.
        /// Request Flow: PublicEventController.GetStates() -> IPublicEventService.GetStateListAsync() -> ISupportDataRepository.GetStateListAsync().
        /// Validation Details: StateQueryDTOValidator ran before the action.
        /// Business Logic: The list is global (dbo.State).
        /// Repository Interaction: Calls ISupportDataRepository.GetStateListAsync().
        /// Response Details: Success with the page; InternalServerError (logged).
        /// </remarks>
        /// <param name="query">The country, the paging and the search.</param>
        /// <returns>ResultArgs containing the page.</returns>
        Task<ResultArgs> GetStateListAsync(StateQueryDTO query);

        /// <summary>
        /// Returns the people in charge of a public event.
        /// </summary>
        /// <remarks>
        /// Purpose: The contacts block of the landing page.
        /// Request Flow: PublicEventController.GetEventContacts() -> IPublicEventService.GetEventContactsAsync() -> IPublicEventRepository.GetEventContactsAsync().
        /// Validation Details: None.
        /// Business Logic: An event that is not public answers NotFound; a public event without contacts answers an empty list.
        /// Repository Interaction: Calls IPublicEventRepository.GetEventContactsAsync().
        /// Response Details: Success with the contacts; NotFound; InternalServerError.
        /// </remarks>
        /// <param name="eventId">The event identifier.</param>
        /// <returns>ResultArgs containing the contacts.</returns>
        Task<ResultArgs> GetEventContactsAsync(int eventId);

        /// <summary>
        /// Turns the encrypted link of a public event back into its event identifier.
        /// </summary>
        /// <remarks>
        /// Purpose: The registration and sharing landing pages open from an address that carries an encrypted token, not the identifier.
        /// Request Flow: PublicEventController.ResolveLink() -> IPublicEventService.ResolveLinkAsync() -> IPublicLinkProtector.Unprotect().
        /// Validation Details: None.
        /// Business Logic: An invalid token answers NotFound.
        /// Response Details: Success with a PublicLinkResult; NotFound.
        /// </remarks>
        /// <param name="token">The encrypted token of the link.</param>
        /// <returns>ResultArgs containing the event identifier.</returns>
        Task<ResultArgs> ResolveLinkAsync(string token);
        #endregion GET Methods

        #region POST Methods

        /// <summary>
        /// Records a pledge a visitor made on the public event page (Donate Now).
        /// </summary>
        /// <remarks>
        /// Purpose: The Donate Now page of the portal; nothing is charged, the organiser sees the pledge in the Pledges tab of the Donations page.
        /// Request Flow: PublicEventController.Donate() -> IPublicEventService.DonateAsync() -> IPublicEventRepository.AddPledgeAsync().
        /// Validation Details: PledgeDTOValidator ran before the action.
        /// Business Logic: Maps the procedure outcome to a status code and a catalog message: not found, Completed, module off, not fund-raising, a repeat and a full hour.
        /// Repository Interaction: Calls IPublicEventRepository.AddPledgeAsync().
        /// Response Details: Created with "Thank You. Your Pledge Has Been Recorded." and the new id; NotFound; Conflict (Completed, module off, not fund-raising, a repeat or a full hour); InternalServerError (logged without personal data).
        /// </remarks>
        /// <param name="input">The pledge.</param>
        /// <returns>ResultArgs with the outcome.</returns>
        Task<ResultArgs> DonateAsync(PledgeDTO input);

        #endregion POST Methods
    }
}
