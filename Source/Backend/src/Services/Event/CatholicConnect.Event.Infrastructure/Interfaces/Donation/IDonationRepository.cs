namespace CatholicConnect.Event.Infrastructure.Interfaces.Donation
{
    /// <summary>
    /// Repository interface of the donations of an event (Event.usp_Donation_Manage, script 117; the Event service's own tables, decision P8-1).
    /// Repository Responsibility:
    /// - Declares the procedure calls used by DonationService; the parish and the user come from UserContextData, never from the caller.
    /// </summary>
    public interface IDonationRepository
    {
        #region GET Methods

        /// <summary>
        /// Reads one page of the donations of an event with the header and the total amount.
        /// </summary>
        /// <remarks>
        /// Purpose: The Donations page. Request Flow: IDonationService -> IDonationRepository.GetDonationListAsync() -> SQL Server. Validation Details: None.
        /// Business Logic: Paged, sorted and searched in SQL. Repository Interaction: StoredProcedure.DonationManage, ActionId DefaultNumber.Five.
        /// Response Details: The page, or null when the event is not of the parish.
        /// </remarks>
        /// <param name="query">The event, paging, search and sort values.</param>
        /// <returns>The page, or null.</returns>
        Task<DonationPage?> GetDonationListAsync(EventContentQueryDTO query);

        /// <summary>
        /// Reads one donation with the form options, or the blank form for id 0.
        /// </summary>
        /// <remarks>
        /// Purpose: The add and edit forms. Request Flow: IDonationService -> IDonationRepository.GetDonationByIdAsync() -> SQL Server. Validation Details: None.
        /// Business Logic: A donation of another event or parish is not returned. Repository Interaction: StoredProcedure.DonationManage, ActionId DefaultNumber.Four.
        /// Response Details: The form, or null when the event is not of the parish.
        /// </remarks>
        /// <param name="eventId">The event identifier.</param>
        /// <param name="id">The donation identifier, or 0 for the blank form.</param>
        /// <returns>The form, or null.</returns>
        Task<DonationFormResult?> GetDonationByIdAsync(int eventId, int id);

        #endregion GET Methods

        #region POST Methods

        /// <summary>
        /// Inserts a donation.
        /// </summary>
        /// <remarks>
        /// Purpose: Save the add form. Request Flow: IDonationService -> IDonationRepository.AddDonationAsync() -> SQL Server. Validation Details: Parameter mapping only.
        /// Business Logic: The procedure checks the event, the Completed lock, the switch, the payment type and the date. Repository Interaction: DonationManage, ActionId One.
        /// Response Details: The outcome row: the new id, or a DonationSaveStatus.
        /// </remarks>
        /// <param name="eventId">The event identifier.</param>
        /// <param name="input">The donation.</param>
        /// <returns>The outcome row.</returns>
        Task<ContentSaveResult> AddDonationAsync(int eventId, DonationDTO input);

        #endregion POST Methods

        #region PUT Methods

        /// <summary>
        /// Updates a donation.
        /// </summary>
        /// <remarks>
        /// Purpose: Save the edit form. Request Flow: IDonationService -> IDonationRepository.UpdateDonationAsync() -> SQL Server. Validation Details: Parameter mapping only.
        /// Business Logic: As the insert. Repository Interaction: DonationManage, ActionId Two. Response Details: The outcome row: 1, or a DonationSaveStatus.
        /// </remarks>
        /// <param name="eventId">The event identifier.</param>
        /// <param name="id">The donation identifier.</param>
        /// <param name="input">The donation.</param>
        /// <returns>The outcome row.</returns>
        Task<ContentSaveResult> UpdateDonationAsync(int eventId, int id, DonationDTO input);

        #endregion PUT Methods

        #region DELETE Methods

        /// <summary>
        /// Deletes a donation.
        /// </summary>
        /// <remarks>
        /// Purpose: The delete button of a donation. Request Flow: IDonationService -> IDonationRepository.DeleteDonationAsync() -> SQL Server. Validation Details: None.
        /// Business Logic: Hard delete after the event and lock checks. Repository Interaction: DonationManage, ActionId Three. Response Details: 1, or a DonationSaveStatus.
        /// </remarks>
        /// <param name="eventId">The event identifier.</param>
        /// <param name="id">The donation identifier.</param>
        /// <returns>The outcome row.</returns>
        Task<ContentSaveResult> DeleteDonationAsync(int eventId, int id);

        #endregion DELETE Methods
    }
}
