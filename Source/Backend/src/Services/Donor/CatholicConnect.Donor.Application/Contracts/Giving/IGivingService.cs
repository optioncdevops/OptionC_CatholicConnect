namespace CatholicConnect.Donor.Application.Contracts.Giving
{
    /// <summary>
    /// Service contract of Make Donation in the Donor microservice (D-A.27, D-B.8).
    /// Acts as the business-logic layer between GivingController and IGivingRepository, IPaymentRepository and IPaymentGateway.
    /// Responsibility:
    /// - Declares the form read and the save of a one-time donation (with its payment) or a schedule, and wraps every outcome in ResultArgs.
    /// </summary>
    public interface IGivingService
    {
        #region GET Methods

        /// <summary>
        /// Returns the Make Donation form of an event or an organisation of the caller.
        /// </summary>
        /// <remarks>
        /// Purpose: The header, Pay enabled or not, the joined groups and the categories of the page.
        /// Request Flow: GivingController.GetDonationForm() -> IGivingService.GetDonationFormAsync() -> IGivingRepository.GetFormAsync().
        /// Validation Details: DonationTargetDTOValidator ran before the action.
        /// Business Logic: CanPay comes from IPaymentGateway.CanPay with the set-up of the organisation given to.
        /// Repository Interaction: Calls IGivingRepository.GetFormAsync().
        /// Response Details: Success with the form, NotFound, or InternalServerError.
        /// </remarks>
        /// <param name="target">The event or the organisation.</param>
        /// <returns>ResultArgs with the form.</returns>
        Task<ResultArgs> GetDonationFormAsync(DonationTargetDTO target);

        /// <summary>
        /// Returns a schedule or money pledge of the caller for edit, with the form of its event or organisation.
        /// </summary>
        /// <remarks>
        /// Purpose: Make Donation in edit mode.
        /// Request Flow: GivingController.GetSchedule() -> IGivingService.GetScheduleAsync() -> IGivingRepository.GetScheduleAsync().
        /// Validation Details: ScheduleKeyDTOValidator ran before the action.
        /// Business Logic: Only the caller's own records; CanPay from IPaymentGateway.CanPay.
        /// Repository Interaction: Calls IGivingRepository.GetScheduleAsync().
        /// Response Details: Success with the form and values, NotFound, or InternalServerError.
        /// </remarks>
        /// <param name="key">The schedule or the money pledge.</param>
        /// <returns>ResultArgs with the form.</returns>
        Task<ResultArgs> GetScheduleAsync(ScheduleKeyDTO key);

        /// <summary>
        /// Returns one page of My Giving, Single Transaction, with the total amount of the filter.
        /// </summary>
        /// <remarks>
        /// Purpose: The Single Transaction tab of My Giving.
        /// Request Flow: GivingController.GetSingleGiving() -> IGivingService.GetSingleGivingAsync() -> IGivingRepository.GetSingleGivingAsync().
        /// Validation Details: SingleGivingQueryDTOValidator ran before the action.
        /// Business Logic: The caller's own donations or those of his joined groups, filtered and paged in SQL.
        /// Repository Interaction: Calls IGivingRepository.GetSingleGivingAsync().
        /// Response Details: Success with the page, or InternalServerError.
        /// </remarks>
        /// <param name="query">Filters, paging and sort.</param>
        /// <returns>ResultArgs with the page.</returns>
        Task<ResultArgs> GetSingleGivingAsync(SingleGivingQueryDTO query);

        /// <summary>
        /// Returns one page of the caller's active or inactive schedules, each with its instalments.
        /// </summary>
        /// <remarks>
        /// Purpose: The Recurring Transaction tab of My Giving.
        /// Request Flow: GivingController.GetRecurringGiving() -> IGivingService.GetRecurringGivingAsync() -> IGivingRepository.GetRecurringGivingAsync().
        /// Validation Details: RecurringGivingQueryDTOValidator ran before the action.
        /// Business Logic: The caller's schedules, active or inactive, with every instalment.
        /// Repository Interaction: Calls IGivingRepository.GetRecurringGivingAsync().
        /// Response Details: Success with the page, or InternalServerError.
        /// </remarks>
        /// <param name="query">The tab, paging and sort.</param>
        /// <returns>ResultArgs with the page.</returns>
        Task<ResultArgs> GetRecurringGivingAsync(RecurringGivingQueryDTO query);

        /// <summary>
        /// Returns one page of the caller's rejected online donations or rejected in-hand cheques.
        /// </summary>
        /// <remarks>
        /// Purpose: Failed Donations.
        /// Request Flow: GivingController.GetFailedDonations() -> IGivingService.GetFailedDonationsAsync() -> IGivingRepository.GetFailedDonationsAsync().
        /// Validation Details: FailedDonationQueryDTOValidator ran before the action.
        /// Business Logic: The caller's own failed donations or rejected cheques.
        /// Repository Interaction: Calls IGivingRepository.GetFailedDonationsAsync().
        /// Response Details: Success with the page, or InternalServerError.
        /// </remarks>
        /// <param name="query">The tab, paging and sort.</param>
        /// <returns>ResultArgs with the page.</returns>
        Task<ResultArgs> GetFailedDonationsAsync(FailedDonationQueryDTO query);

        #endregion GET Methods

        #region POST Methods

        /// <summary>
        /// Saves a one-time donation and starts its payment, or saves a schedule with its instalments.
        /// </summary>
        /// <remarks>
        /// Purpose: Pay on Make Donation.
        /// Request Flow: GivingController.SaveDonation() -> IGivingService.SaveDonationAsync() -> IGivingRepository, IPaymentGateway, IPaymentRepository.
        /// Validation Details: DonationSaveDTOValidator ran before the action.
        /// Business Logic: The target must be the caller's and able to pay; a one-time donation is saved Pending, charged through the gateway and
        /// its result applied; the instalments of a schedule stay Pending (nothing charges them in this phase).
        /// Repository Interaction: Calls IGivingRepository.GetFormAsync(), CreateAsync() and IPaymentRepository.ApplyResultAsync().
        /// Response Details: Created, UnprocessableEntity (payment not available, invalid details or a rejected payment), NotFound, or
        /// InternalServerError.
        /// </remarks>
        /// <param name="input">The donation.</param>
        /// <returns>ResultArgs with the outcome.</returns>
        Task<ResultArgs> SaveDonationAsync(DonationSaveDTO input);

        #endregion POST Methods

        #region PUT Methods

        /// <summary>
        /// Updates a schedule or a money pledge of the caller in place; a money pledge changed to One Time (Immediate) is charged now.
        /// </summary>
        /// <remarks>
        /// Purpose: Update on Make Donation in edit mode.
        /// Request Flow: GivingController.UpdateSchedule() -> IGivingService.UpdateScheduleAsync() -> IGivingRepository, IPaymentGateway, IPaymentRepository.
        /// Validation Details: ScheduleKeyDTOValidator and DonationValuesDTOValidator ran before the action.
        /// Business Logic: Only the caller's editable record; only its open instalments are replaced; a pledge paid now is charged and its
        /// result applied.
        /// Repository Interaction: Calls IGivingRepository.GetScheduleAsync(), UpdateAsync() and IPaymentRepository.ApplyResultAsync().
        /// Response Details: Success, NotFound, UnprocessableEntity, or InternalServerError.
        /// </remarks>
        /// <param name="key">The schedule or the money pledge.</param>
        /// <param name="input">The new values.</param>
        /// <returns>ResultArgs with the outcome.</returns>
        Task<ResultArgs> UpdateScheduleAsync(ScheduleKeyDTO key, DonationValuesDTO input);

        /// <summary>
        /// Stops a schedule of the caller: its open instalments dated on or after Stop On are cancelled.
        /// </summary>
        /// <remarks>
        /// Purpose: Stop Recurring on My Giving.
        /// Request Flow: GivingController.StopSchedule() -> IGivingService.StopScheduleAsync() -> IGivingRepository.StopAsync().
        /// Validation Details: ScheduleStopDTOValidator ran before the action.
        /// Business Logic: Only the caller's schedule that is not stopped yet.
        /// Repository Interaction: Calls IGivingRepository.StopAsync().
        /// Response Details: Success, NotFound, UnprocessableEntity, or InternalServerError.
        /// </remarks>
        /// <param name="input">The schedule, Stop On and the comment.</param>
        /// <returns>ResultArgs with the outcome.</returns>
        Task<ResultArgs> StopScheduleAsync(ScheduleStopDTO input);

        #endregion PUT Methods
    }
}
