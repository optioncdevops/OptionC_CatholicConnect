namespace CatholicConnect.Event.Application.Contracts.Donation
{
    /// <summary>
    /// Service interface for the donations of an event in the Event microservice (the service's own tables, decision P8-1).
    /// Service Responsibility:
    /// - Declares the business operations of the Donations page; every method answers a ResultArgs with an explicit status code and a catalog message; the parish and the
    ///   user are the ones of the token.
    /// </summary>
    public interface IDonationService
    {
        #region GET Methods

        /// <summary>
        /// Returns one page of the donations of an event with the header and the total amount.
        /// </summary>
        /// <remarks>
        /// Purpose: Fill the Donations page.
        /// Request Flow: DonationController.GetDonations() -> IDonationService.GetDonationListAsync() -> IDonationRepository.GetDonationListAsync().
        /// Validation Details: The request must carry a user.
        /// Business Logic: An event of another parish answers NotFound.
        /// Repository Interaction: Calls IDonationRepository.GetDonationListAsync().
        /// Response Details: Success with the page; UnAuthorized; NotFound; InternalServerError.
        /// </remarks>
        /// <param name="query">The event, paging, search and sort values.</param>
        /// <returns>ResultArgs containing the page.</returns>
        Task<ResultArgs> GetDonationListAsync(EventContentQueryDTO query);

        /// <summary>
        /// Returns one page of the pledges visitors made to an event with the header and the pledged total.
        /// </summary>
        /// <remarks>
        /// Purpose: Fill the Pledges tab of the Donations page.
        /// Request Flow: DonationController.GetPledges() -> IDonationService.GetPledgeListAsync() -> IDonationRepository.GetPledgeListAsync().
        /// Validation Details: EventContentQueryDTOValidator ran before the action; the request must carry a user.
        /// Business Logic: An event of another parish answers NotFound.
        /// Repository Interaction: Calls IDonationRepository.GetPledgeListAsync().
        /// Response Details: Success with the page; UnAuthorized; NotFound; InternalServerError (logged).
        /// </remarks>
        /// <param name="query">The event, paging, search and sort values.</param>
        /// <returns>ResultArgs containing the page.</returns>
        Task<ResultArgs> GetPledgeListAsync(EventContentQueryDTO query);

        /// <summary>
        /// Returns one donation with the form options, or the blank form for id 0.
        /// </summary>
        /// <remarks>
        /// Purpose: Fill the add and edit forms.
        /// Request Flow: DonationController.GetDonationById() -> IDonationService.GetDonationByIdAsync() -> IDonationRepository.GetDonationByIdAsync().
        /// Validation Details: The request must carry a user.
        /// Business Logic: An event of another parish, or a donation that is not of the event, answers NotFound.
        /// Repository Interaction: Calls IDonationRepository.GetDonationByIdAsync().
        /// Response Details: Success with the form; UnAuthorized; NotFound; InternalServerError.
        /// </remarks>
        /// <param name="eventId">The event identifier.</param>
        /// <param name="id">The donation identifier, or 0 for the blank form.</param>
        /// <returns>ResultArgs containing the form.</returns>
        Task<ResultArgs> GetDonationByIdAsync(int eventId, int id);

        #endregion GET Methods

        #region POST Methods

        /// <summary>
        /// Adds a donation to an event.
        /// </summary>
        /// <remarks>
        /// Purpose: Save the add form.
        /// Request Flow: DonationController.SaveDonation() -> IDonationService.AddDonationAsync() -> IDonationRepository.AddDonationAsync().
        /// Validation Details: DonationDTOValidator ran before the action.
        /// Business Logic: Maps the procedure outcome to a status code and catalog message.
        /// Repository Interaction: Calls IDonationRepository.AddDonationAsync().
        /// Response Details: Created; UnAuthorized; NotFound; Conflict; UnprocessableEntity; InternalServerError.
        /// </remarks>
        /// <param name="eventId">The event identifier.</param>
        /// <param name="input">The donation.</param>
        /// <returns>ResultArgs with the outcome.</returns>
        Task<ResultArgs> AddDonationAsync(int eventId, DonationDTO input);

        #endregion POST Methods

        #region PUT Methods

        /// <summary>
        /// Updates a donation.
        /// </summary>
        /// <remarks>
        /// Purpose: Save the edit form.
        /// Request Flow: DonationController.UpdateDonation() -> IDonationService.UpdateDonationAsync() -> IDonationRepository.UpdateDonationAsync().
        /// Validation Details: DonationDTOValidator ran before the action.
        /// Business Logic: Maps the procedure outcome to a status code and catalog message.
        /// Repository Interaction: Calls IDonationRepository.UpdateDonationAsync().
        /// Response Details: Success; UnAuthorized; NotFound; Conflict; UnprocessableEntity; InternalServerError.
        /// </remarks>
        /// <param name="eventId">The event identifier.</param>
        /// <param name="id">The donation identifier.</param>
        /// <param name="input">The donation.</param>
        /// <returns>ResultArgs with the outcome.</returns>
        Task<ResultArgs> UpdateDonationAsync(int eventId, int id, DonationDTO input);

        #endregion PUT Methods

        #region DELETE Methods

        /// <summary>
        /// Deletes a donation.
        /// </summary>
        /// <remarks>
        /// Purpose: The delete button of a donation.
        /// Request Flow: DonationController.DeleteDonation() -> IDonationService.DeleteDonationAsync() -> IDonationRepository.DeleteDonationAsync().
        /// Validation Details: The request must carry a user.
        /// Business Logic: Maps the procedure outcome to a status code and catalog message.
        /// Repository Interaction: Calls IDonationRepository.DeleteDonationAsync().
        /// Response Details: Success; UnAuthorized; NotFound; Conflict; InternalServerError.
        /// </remarks>
        /// <param name="eventId">The event identifier.</param>
        /// <param name="id">The donation identifier.</param>
        /// <returns>ResultArgs with the outcome.</returns>
        Task<ResultArgs> DeleteDonationAsync(int eventId, int id);

        /// <summary>
        /// Deletes a pledge a visitor made.
        /// </summary>
        /// <remarks>
        /// Purpose: The delete button of the Pledges tab.
        /// Request Flow: DonationController.DeletePledge() -> IDonationService.DeletePledgeAsync() -> IDonationRepository.DeletePledgeAsync().
        /// Validation Details: The request must carry a user.
        /// Business Logic: Maps the procedure outcome to a status code and catalog message.
        /// Repository Interaction: Calls IDonationRepository.DeletePledgeAsync().
        /// Response Details: Success; UnAuthorized; NotFound; Conflict; InternalServerError.
        /// </remarks>
        /// <param name="eventId">The event identifier.</param>
        /// <param name="id">The pledge identifier.</param>
        /// <returns>ResultArgs with the outcome.</returns>
        Task<ResultArgs> DeletePledgeAsync(int eventId, int id);

        #endregion DELETE Methods
    }
}
