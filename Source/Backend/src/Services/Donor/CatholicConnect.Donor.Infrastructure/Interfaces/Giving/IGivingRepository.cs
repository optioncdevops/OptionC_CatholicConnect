namespace CatholicConnect.Donor.Infrastructure.Interfaces.Giving
{
    /// <summary>
    /// Repository interface of Make Donation (Donor.usp_Giving_Manage, script 020) in the Donor microservice.
    /// Repository Responsibility:
    /// - Declares the form read and the create of a one-time donation or a schedule; the caller is always UserContextData.UserId.
    /// </summary>
    public interface IGivingRepository
    {
        #region GET Methods

        /// <summary>
        /// Returns the Make Donation form of an event or an organisation of the caller.
        /// </summary>
        /// <remarks>
        /// Purpose: The header, the payment set-up, the joined groups and the categories of the form, and the check of a save.
        /// Request Flow: GivingService -> IGivingRepository.GetFormAsync() -> SQL Server.
        /// Validation Details: None; DonationTargetDTOValidator ran before the action.
        /// Business Logic: Passes the caller and the event or the organisation; nothing is written (the legacy wrote IsDMSAccess, defect 19).
        /// Repository Interaction: Donor.usp_Giving_Manage ActionId 4 (DefaultNumber.Four) through IDapperHandler.QueryMultipleAsync.
        /// Response Details: The form, or null when the event or the organisation is not one of the caller's.
        /// </remarks>
        /// <param name="target">The event or the organisation.</param>
        /// <returns>The form, or null.</returns>
        Task<DonationFormResult?> GetFormAsync(DonationTargetDTO target);

        /// <summary>
        /// Returns a schedule or money pledge of the caller for edit, with the form of its event or organisation.
        /// </summary>
        /// <remarks>
        /// Purpose: Make Donation in edit mode (legacy get-donation-info and fetch-commitmentamount-details, with any id from the browser).
        /// Request Flow: GivingService -> IGivingRepository.GetScheduleAsync() -> SQL Server.
        /// Validation Details: None; ScheduleKeyDTOValidator ran before the action.
        /// Business Logic: Passes the caller and the schedule or the money pledge; nothing is written.
        /// Repository Interaction: Donor.usp_Giving_Manage ActionId 5 (DefaultNumber.Five) through IDapperHandler.QueryMultipleAsync.
        /// Response Details: The form with the values, or null when the record is not the caller's.
        /// </remarks>
        /// <param name="key">The schedule or the money pledge.</param>
        /// <returns>The form, or null.</returns>
        Task<ScheduleFormResult?> GetScheduleAsync(ScheduleKeyDTO key);

        /// <summary>
        /// Returns one page of My Giving, Single Transaction, with the total amount of the filter.
        /// </summary>
        /// <remarks>
        /// Purpose: The Single Transaction tab (legacy get-my-giving TransactionType 1, built in the browser).
        /// Request Flow: GivingService -> IGivingRepository.GetSingleGivingAsync() -> SQL Server.
        /// Validation Details: None; SingleGivingQueryDTOValidator ran before the action.
        /// Business Logic: Passes the caller, the donor type, the filters, paging and sort.
        /// Repository Interaction: Donor.usp_Giving_Manage ActionId 6 (DefaultNumber.Six) through IDapperHandler.QueryMultipleAsync.
        /// Response Details: A DonationPagedResult of SingleGivingResult.
        /// </remarks>
        /// <param name="query">Filters, paging and sort.</param>
        /// <returns>The page.</returns>
        Task<DonationPagedResult<SingleGivingResult>> GetSingleGivingAsync(SingleGivingQueryDTO query);

        /// <summary>
        /// Returns one page of the caller's active or inactive schedules, each with its instalments.
        /// </summary>
        /// <remarks>
        /// Purpose: The Recurring Transaction tab (legacy get-my-giving TransactionType 2).
        /// Request Flow: GivingService -> IGivingRepository.GetRecurringGivingAsync() -> SQL Server.
        /// Validation Details: None; RecurringGivingQueryDTOValidator ran before the action.
        /// Business Logic: Passes the caller, the donor type, active or inactive, paging and sort.
        /// Repository Interaction: Donor.usp_Giving_Manage ActionId 7 (DefaultNumber.Seven) through IDapperHandler.QueryMultipleAsync.
        /// Response Details: A PagedResult of RecurringGivingResult.
        /// </remarks>
        /// <param name="query">The tab, paging and sort.</param>
        /// <returns>The page.</returns>
        Task<PagedResult<RecurringGivingResult>> GetRecurringGivingAsync(RecurringGivingQueryDTO query);

        /// <summary>
        /// Returns one page of the caller's rejected online donations or rejected in-hand cheques.
        /// </summary>
        /// <remarks>
        /// Purpose: Failed Donations (legacy FetchAllFailedDonations, always empty for online rows, defect 16).
        /// Request Flow: GivingService -> IGivingRepository.GetFailedDonationsAsync() -> SQL Server.
        /// Validation Details: None; FailedDonationQueryDTOValidator ran before the action.
        /// Business Logic: Passes the caller, the tab, paging and sort.
        /// Repository Interaction: Donor.usp_Giving_Manage ActionId 8 (DefaultNumber.Eight) through IDapperHandler.QueryMultipleAsync.
        /// Response Details: A DonationPagedResult of FailedDonationResult.
        /// </remarks>
        /// <param name="query">The tab, paging and sort.</param>
        /// <returns>The page.</returns>
        Task<DonationPagedResult<FailedDonationResult>> GetFailedDonationsAsync(FailedDonationQueryDTO query);

        #endregion GET Methods

        #region POST Methods

        /// <summary>
        /// Creates a one-time donation, or a schedule with all its instalments, in one transaction.
        /// </summary>
        /// <remarks>
        /// Purpose: The save of Make Donation (legacy Donor.SaveDonationDetails, without a transaction).
        /// Request Flow: GivingService -> IGivingRepository.CreateAsync() -> SQL Server.
        /// Validation Details: None; DonationSaveDTOValidator ran before the action.
        /// Business Logic: Passes the caller, the target, Pay As, the amount, the frequency with its dates and the prayer intention.
        /// Repository Interaction: Donor.usp_Giving_Manage ActionId 1 (DefaultNumber.One).
        /// Response Details: The outcome row (Outcome, DonationId, ScheduleId, InstalmentCount, OrganizationId).
        /// </remarks>
        /// <param name="input">The donation.</param>
        /// <returns>The outcome.</returns>
        Task<GivingSaveResult> CreateAsync(DonationSaveDTO input);

        #endregion POST Methods

        #region PUT Methods

        /// <summary>
        /// Updates a schedule or a money pledge of the caller in place, in one transaction.
        /// </summary>
        /// <remarks>
        /// Purpose: Update on Make Donation in edit mode (legacy Update-donation-details: inline SQL, a new schedule, no transaction, defect 10).
        /// Request Flow: GivingService -> IGivingRepository.UpdateAsync() -> SQL Server.
        /// Validation Details: None; ScheduleKeyDTOValidator and DonationValuesDTOValidator ran before the action.
        /// Business Logic: Passes the caller, the record and the new values; only open instalments are replaced.
        /// Repository Interaction: Donor.usp_Giving_Manage ActionId 2 (DefaultNumber.Two).
        /// Response Details: The outcome row (Outcome, DonationId, ScheduleId, InstalmentCount, OrganizationId).
        /// </remarks>
        /// <param name="key">The schedule or the money pledge.</param>
        /// <param name="input">The new values.</param>
        /// <returns>The outcome.</returns>
        Task<GivingSaveResult> UpdateAsync(ScheduleKeyDTO key, DonationValuesDTO input);

        /// <summary>
        /// Stops a schedule of the caller: the open instalments dated on or after Stop On are cancelled.
        /// </summary>
        /// <remarks>
        /// Purpose: Stop Recurring (legacy stop-recurring, a GET that cancelled every unpaid instalment, defect 12).
        /// Request Flow: GivingService -> IGivingRepository.StopAsync() -> SQL Server.
        /// Validation Details: None; ScheduleStopDTOValidator ran before the action.
        /// Business Logic: Passes the caller, the schedule, Stop On and the comment.
        /// Repository Interaction: Donor.usp_Giving_Manage ActionId 3 (DefaultNumber.Three).
        /// Response Details: The outcome row (InstalmentCount = the instalments cancelled).
        /// </remarks>
        /// <param name="input">The schedule, Stop On and the comment.</param>
        /// <returns>The outcome.</returns>
        Task<GivingSaveResult> StopAsync(ScheduleStopDTO input);

        #endregion PUT Methods
    }
}
