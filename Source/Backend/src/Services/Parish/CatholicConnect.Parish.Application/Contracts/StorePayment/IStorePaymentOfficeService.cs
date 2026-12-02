namespace CatholicConnect.Parish.Application.Contracts.StorePayment
{
    /// <summary>
    /// Business-logic contract of the office side of the online payment of the Virtual Store (feature 126): the payment settings and the merchant account, the payments queue, detail
    /// and report, and the refunds (request, retry, mark done), which also need the right on the returns feature (121).
    /// </summary>
    public interface IStorePaymentOfficeService
    {
        #region GET Methods

        /// <summary>
        /// Returns the payment settings and the account status.
        /// </summary>
        /// <remarks>
        /// Purpose: Fill the Settings and Account sub-tabs.
        /// Request Flow: StorePaymentOfficeController.GetPaymentSettings() -> IStorePaymentOfficeService.GetPaymentSettingsAsync() -> IStorePaymentRepository.GetSettingsAsync().
        /// Validation Details: The request must carry a user.
        /// Business Logic: The merchant key is never answered, only whether one is saved.
        /// Repository Interaction: Calls IStorePaymentRepository.GetSettingsAsync().
        /// Response Details: Success with the settings; UnAuthorized; InternalServerError (logged).
        /// </remarks>
        /// <returns>ResultArgs containing the settings.</returns>
        Task<ResultArgs> GetPaymentSettingsAsync();

        /// <summary>
        /// Returns one page of the payments queue with its cards.
        /// </summary>
        /// <remarks>
        /// Purpose: The Payments sub-tab.
        /// Request Flow: StorePaymentOfficeController.GetPayments() -> IStorePaymentOfficeService.GetPaymentsAsync() -> IStorePaymentRepository.GetPaymentsAsync().
        /// Validation Details: StorePaymentQueryDTOValidator ran before the action; the request must carry a user.
        /// Business Logic: Passes the query on as given.
        /// Repository Interaction: Calls IStorePaymentRepository.GetPaymentsAsync().
        /// Response Details: Success with the page and the cards; UnAuthorized; InternalServerError (logged).
        /// </remarks>
        /// <param name="query">The paging, search, sort values and the filters.</param>
        /// <returns>ResultArgs containing the queue.</returns>
        Task<ResultArgs> GetPaymentsAsync(StorePaymentQueryDTO query);

        /// <summary>
        /// Returns one payment with its events, refunds and history.
        /// </summary>
        /// <remarks>
        /// Purpose: The payment detail.
        /// Request Flow: StorePaymentOfficeController.GetPayment() -> IStorePaymentOfficeService.GetPaymentAsync() -> IStorePaymentRepository.GetPaymentAsync().
        /// Validation Details: StorePaymentIdDTOValidator ran before the action; the request must carry a user.
        /// Business Logic: A payment of another parish is not found; no body of a provider event is answered.
        /// Repository Interaction: Calls IStorePaymentRepository.GetPaymentAsync().
        /// Response Details: Success with the payment; UnAuthorized; NotFound; InternalServerError (logged).
        /// </remarks>
        /// <param name="input">The attempt.</param>
        /// <returns>ResultArgs containing the payment.</returns>
        Task<ResultArgs> GetPaymentAsync(StorePaymentIdDTO input);

        /// <summary>
        /// Returns the payments report by day.
        /// </summary>
        /// <remarks>
        /// Purpose: The Report sub-tab.
        /// Request Flow: StorePaymentOfficeController.GetPaymentReport() -> IStorePaymentOfficeService.GetPaymentReportAsync() -> IStorePaymentRepository.GetReportAsync().
        /// Validation Details: StorePaymentReportQueryDTOValidator ran before the action; the request must carry a user.
        /// Business Logic: The procedure defaults and limits the days.
        /// Repository Interaction: Calls IStorePaymentRepository.GetReportAsync().
        /// Response Details: Success with the days and the totals; UnAuthorized; InternalServerError (logged).
        /// </remarks>
        /// <param name="query">The days.</param>
        /// <returns>ResultArgs containing the report.</returns>
        Task<ResultArgs> GetPaymentReportAsync(StorePaymentReportQueryDTO query);

        /// <summary>
        /// Exports the payments that match the filters to Excel.
        /// </summary>
        /// <remarks>
        /// Purpose: The Export To Excel button of the Payment Queue sub-tab.
        /// Request Flow: StorePaymentOfficeController.ExportPayments() -> IStorePaymentOfficeService.ExportPaymentsAsync() -> IStorePaymentRepository.GetPaymentsAsync(), IReportRepository.GetHeaderAsync().
        /// Validation Details: StorePaymentQueryDTOValidator ran before the action; the request must carry a user.
        /// Business Logic: Reads the first rows up to the export limit (the paging of the request is ignored); more matching rows are refused.
        /// Repository Interaction: Calls IStorePaymentRepository.GetPaymentsAsync() and IReportRepository.GetHeaderAsync().
        /// Response Details: Success with a FileDownloadResult (.xlsx); UnAuthorized; UnprocessableEntity (too many rows); NotFound (the parish is gone); InternalServerError (logged).
        /// </remarks>
        /// <param name="query">The search, sort values and the filters.</param>
        /// <returns>ResultArgs containing the file.</returns>
        Task<ResultArgs> ExportPaymentsAsync(StorePaymentQueryDTO query);

        #endregion GET Methods

        #region POST Methods

        /// <summary>
        /// Saves the payment settings.
        /// </summary>
        /// <remarks>
        /// Purpose: Save the Settings sub-tab.
        /// Request Flow: StorePaymentOfficeController.SavePaymentSettings() -> IStorePaymentOfficeService.SavePaymentSettingsAsync() -> IStorePaymentRepository.SaveSettingsAsync().
        /// Validation Details: StorePaymentSettingDTOValidator ran before the action; the request must carry a user.
        /// Business Logic: Turning online payment on needs a ready merchant account.
        /// Repository Interaction: Calls IStorePaymentRepository.SaveSettingsAsync().
        /// Response Details: Success with "Updated Successfully."; UnAuthorized; NotFound; UnprocessableEntity; InternalServerError (logged).
        /// </remarks>
        /// <param name="input">The settings.</param>
        /// <returns>ResultArgs with the outcome.</returns>
        Task<ResultArgs> SavePaymentSettingsAsync(StorePaymentSettingDTO input);

        /// <summary>
        /// Saves the MattMoney settings of the parish.
        /// </summary>
        /// <remarks>
        /// Purpose: Save the Payment Settings (a copy of Donor's).
        /// Request Flow: StorePaymentOfficeController.SavePaymentAccount() -> IStorePaymentOfficeService.SavePaymentAccountAsync() -> IStorePaymentGateway.CheckOrganizationKeyAsync() -> IStorePaymentRepository.SaveAccountAsync().
        /// Validation Details: StorePaymentAccountDTOValidator ran before the action; the request must carry a user.
        /// Business Logic: The keys are written once and never answered; a new Organization Key is checked with MattMoney; a MattMoney id of another parish is refused; a server without the passphrase answers 503.
        /// Repository Interaction: Calls IStorePaymentRepository.SaveAccountAsync().
        /// Response Details: Success with "Updated Successfully." and whether the parish can take payments; UnAuthorized; Conflict; UnprocessableEntity; 503; InternalServerError (logged).
        /// </remarks>
        /// <param name="input">The settings.</param>
        /// <returns>ResultArgs with the outcome.</returns>
        Task<ResultArgs> SavePaymentAccountAsync(StorePaymentAccountDTO input);

        /// <summary>
        /// Returns the MattMoney settings of the parish (never a key).
        /// </summary>
        /// <remarks>
        /// Purpose: Fill the Payment Settings page (a copy of Donor's).
        /// Request Flow: StorePaymentOfficeController.GetPaymentAccount() -> IStorePaymentOfficeService.GetPaymentAccountAsync() -> IStorePaymentRepository.GetAccountAsync().
        /// Validation Details: The request must carry a user.
        /// Business Logic: Only whether each key is saved is answered, never a key.
        /// Repository Interaction: Calls IStorePaymentRepository.GetAccountAsync().
        /// Response Details: Success with the settings; UnAuthorized; NotFound; InternalServerError (logged).
        /// </remarks>
        /// <returns>ResultArgs containing the settings.</returns>
        Task<ResultArgs> GetPaymentAccountAsync();

        /// <summary>
        /// Requests a refund of a cancelled paid order or of a return and sends it to the gateway.
        /// </summary>
        /// <remarks>
        /// Purpose: The Refund button.
        /// Request Flow: StorePaymentOfficeController.RequestRefund() -> IStorePaymentOfficeService.RequestRefundAsync() -> IStorePaymentRepository.RequestRefundAsync(), IStoreRefundService.SendRefundAsync().
        /// Validation Details: StorePaymentRefundRequestDTOValidator ran before the action; the request must carry a user; the user also needs Read/Write on the returns feature (121).
        /// Business Logic: A gateway without a refund call creates the refund Manual Pending; otherwise the refund is sent after the commit and a failure never undoes the request.
        /// Repository Interaction: Calls IStorePaymentRepository.RequestRefundAsync() and IStoreRefundService.SendRefundAsync().
        /// Response Details: Created with "Refund Requested Successfully."; UnAuthorized; Forbidden; NotFound; Conflict; UnprocessableEntity; InternalServerError (logged).
        /// </remarks>
        /// <param name="input">The request.</param>
        /// <returns>ResultArgs with the outcome.</returns>
        Task<ResultArgs> RequestRefundAsync(StorePaymentRefundRequestDTO input);

        /// <summary>
        /// Sends a Failed or Manual Pending refund to the gateway again.
        /// </summary>
        /// <remarks>
        /// Purpose: The Retry Refund button.
        /// Request Flow: StorePaymentOfficeController.RetryRefund() -> IStorePaymentOfficeService.RetryRefundAsync() -> IStorePaymentRepository.GetPaymentAsync(), IStoreRefundService.SendRefundAsync().
        /// Validation Details: StorePaymentRefundIdDTOValidator ran before the action; the request must carry a user; the user also needs Read/Write on the returns feature (121).
        /// Business Logic: Only a Failed or Manual Pending refund of the parish; a refund the gateway cannot make stays Manual Pending.
        /// Repository Interaction: Calls IStorePaymentRepository.GetPaymentAsync() and IStoreRefundService.SendRefundAsync().
        /// Response Details: Success with "Refund Sent Successfully."; UnAuthorized; Forbidden; NotFound; Conflict; UnprocessableEntity; 503; InternalServerError (logged).
        /// </remarks>
        /// <param name="input">The refund and its payment.</param>
        /// <returns>ResultArgs with the outcome.</returns>
        Task<ResultArgs> RetryRefundAsync(StorePaymentRefundIdDTO input);

        /// <summary>
        /// Closes a refund the office made by hand in the provider's admin.
        /// </summary>
        /// <remarks>
        /// Purpose: The Mark Refund Done button.
        /// Request Flow: StorePaymentOfficeController.MarkRefundDone() -> IStorePaymentOfficeService.MarkRefundDoneAsync() -> IStorePaymentRepository.MarkRefundDoneAsync().
        /// Validation Details: StorePaymentRefundDoneDTOValidator ran before the action; the request must carry a user; the user also needs Read/Write on the returns feature (121).
        /// Business Logic: Only a Failed or Manual Pending refund is closed; a reference that looks like a card number is refused.
        /// Repository Interaction: Calls IStorePaymentRepository.MarkRefundDoneAsync().
        /// Response Details: Success with "Refund Marked As Done Successfully."; UnAuthorized; Forbidden; NotFound; Conflict; UnprocessableEntity; InternalServerError (logged).
        /// </remarks>
        /// <param name="input">The refund and the reference.</param>
        /// <returns>ResultArgs with the outcome.</returns>
        Task<ResultArgs> MarkRefundDoneAsync(StorePaymentRefundDoneDTO input);

        #endregion POST Methods
    }
}
