namespace CatholicConnect.Parish.Infrastructure.Interfaces.StorePayment
{
    /// <summary>
    /// Data-access contract of the online card payment of the Virtual Store for the Parish microservice (Parish.usp_StorePayment_Manage, Phase D): the settings and the merchant
    /// account, the member's attempt and its status, the callback event, the payments queue, detail and report, the refunds and the payment job step. Only Result DTOs leave it.
    /// </summary>
    public interface IStorePaymentRepository
    {
        #region GET Methods

        /// <summary>
        /// Reads the payment settings and the account status of the parish.
        /// </summary>
        /// <remarks>
        /// Purpose: Fill the Settings and Account sub-tabs.
        /// Request Flow: IStorePaymentOfficeService.GetPaymentSettingsAsync() -> IStorePaymentRepository.GetSettingsAsync() -> SQL Server.
        /// Validation Details: None.
        /// Business Logic: The defaults (off) when the parish has no row; the merchant key is never read.
        /// Repository Interaction: Runs StoredProcedure.StorePaymentManage with ActionId DefaultNumber.One.
        /// Response Details: The settings.
        /// </remarks>
        /// <returns>The settings and the account status.</returns>
        Task<StorePaymentSettingResult> GetSettingsAsync();

        /// <summary>
        /// Reads the payment status of an order of the signed-in member.
        /// </summary>
        /// <remarks>
        /// Purpose: The poll of the return page and My Orders.
        /// Request Flow: IStorePaymentService.GetPaymentStatusAsync() -> IStorePaymentRepository.GetPaymentStatusAsync() -> SQL Server.
        /// Validation Details: None.
        /// Business Logic: Only the member's own order; the optional attempt must belong to the order.
        /// Repository Interaction: Runs StoredProcedure.StorePaymentManage with ActionId DefaultNumber.Seven.
        /// Response Details: The status, or null when the order is not the member's.
        /// </remarks>
        /// <param name="input">The order and the optional attempt.</param>
        /// <returns>The status, or null.</returns>
        Task<StorePaymentStatusResult?> GetPaymentStatusAsync(StorePaymentStatusDTO input);

        /// <summary>
        /// Reads one page of the payments queue with its cards.
        /// </summary>
        /// <remarks>
        /// Purpose: The Payments sub-tab.
        /// Request Flow: IStorePaymentOfficeService.GetPaymentsAsync() -> IStorePaymentRepository.GetPaymentsAsync() -> SQL Server.
        /// Validation Details: None.
        /// Business Logic: Paging, search and sort happen in SQL.
        /// Repository Interaction: Runs StoredProcedure.StorePaymentManage with ActionId DefaultNumber.Eight.
        /// Response Details: The page, the total and the cards.
        /// </remarks>
        /// <param name="query">The paging, search, sort values and the filters.</param>
        /// <returns>The queue.</returns>
        Task<StorePaymentQueueResult> GetPaymentsAsync(StorePaymentQueryDTO query);

        /// <summary>
        /// Reads one payment with its events, refunds and history.
        /// </summary>
        /// <remarks>
        /// Purpose: The payment detail.
        /// Request Flow: IStorePaymentOfficeService.GetPaymentAsync() -> IStorePaymentRepository.GetPaymentAsync() -> SQL Server.
        /// Validation Details: None.
        /// Business Logic: Only a payment of the signed-in parish.
        /// Repository Interaction: Runs StoredProcedure.StorePaymentManage with ActionId DefaultNumber.Nine.
        /// Response Details: The payment, or null.
        /// </remarks>
        /// <param name="input">The attempt.</param>
        /// <returns>The payment, or null.</returns>
        Task<StorePaymentDetailResult?> GetPaymentAsync(StorePaymentIdDTO input);

        /// <summary>
        /// Reads the payments report by day.
        /// </summary>
        /// <remarks>
        /// Purpose: The Report sub-tab.
        /// Request Flow: IStorePaymentOfficeService.GetPaymentReportAsync() -> IStorePaymentRepository.GetReportAsync() -> SQL Server.
        /// Validation Details: None.
        /// Business Logic: The procedure defaults and limits the days.
        /// Repository Interaction: Runs StoredProcedure.StorePaymentManage with ActionId DefaultNumber.Thirteen.
        /// Response Details: The days and the totals.
        /// </remarks>
        /// <param name="query">The days.</param>
        /// <returns>The report.</returns>
        Task<StorePaymentReportResult> GetReportAsync(StorePaymentReportQueryDTO query);

        /// <summary>
        /// Reads the refunds waiting to be sent after a cancel, a return or a callback.
        /// </summary>
        /// <remarks>
        /// Purpose: Find what to send to the gateway after the commit.
        /// Request Flow: IStoreRefundService.SendRefundsAsync() -> IStorePaymentRepository.GetPendingRefundsAsync() -> SQL Server.
        /// Validation Details: None.
        /// Business Logic: Requested or Sent refunds of the order or the return, in the signed-in parish or the parish of the lookup.
        /// Repository Interaction: Runs StoredProcedure.StorePaymentManage with ActionId DefaultNumber.Fifteen.
        /// Response Details: The refunds.
        /// </remarks>
        /// <param name="lookup">The order or the return and the optional parish.</param>
        /// <returns>The refunds to send.</returns>
        Task<List<StorePaymentRefundPendingResult>> GetPendingRefundsAsync(StorePaymentRefundLookupDTO lookup);

        /// <summary>
        /// Reads the MattMoney settings of the signed-in Admin's parish (never a key).
        /// </summary>
        /// <remarks>
        /// Purpose: Fill the Payment Settings page.
        /// Request Flow: IStorePaymentOfficeService.GetPaymentAccountAsync() -> IStorePaymentRepository.GetAccountAsync() -> SQL Server.
        /// Validation Details: None; the parish is UserContextData.ParishId.
        /// Business Logic: The procedure answers flags only (HasOrgKey, HasAppKey), never a key.
        /// Repository Interaction: Runs StoredProcedure.StorePaymentAccountManage with ActionId DefaultNumber.Two.
        /// Response Details: The settings, or null for an unknown parish.
        /// </remarks>
        /// <returns>The settings, or null.</returns>
        Task<StorePaymentAccountResult?> GetAccountAsync();

        /// <summary>
        /// Reads the keys of the signed-in member's parish for a provider call.
        /// </summary>
        /// <remarks>
        /// Purpose: Give the gateway the Organization Key and the Application Key of the parish before a charge.
        /// Request Flow: IStorePaymentService.PayOrderAsync() -> IStorePaymentRepository.GetProviderKeysAsync() -> SQL Server.
        /// Validation Details: None; the parish is UserContextData.ParishId.
        /// Business Logic: The keys are decrypted by the procedure with the passphrase of the settings; they never leave the server.
        /// Repository Interaction: Runs StoredProcedure.StorePaymentAccountManage with ActionId DefaultNumber.One.
        /// Response Details: The keys and the flags, or null when no Organization Key is saved.
        /// </remarks>
        /// <param name="input">The passphrase.</param>
        /// <returns>The keys, or null.</returns>
        Task<StorePaymentProviderKeyResult?> GetProviderKeysAsync(StorePaymentKeyQueryDTO input);

        /// <summary>
        /// Finds the payment attempts that carry a MattMoney transaction reference.
        /// </summary>
        /// <remarks>
        /// Purpose: The webhook names only MattMoney's reference; the store finds its attempt by it.
        /// Request Flow: IStorePaymentWebhookService.ApplyWebhookAsync() -> IStorePaymentRepository.FindByReferenceAsync() -> SQL Server.
        /// Validation Details: None; the service checked the length.
        /// Business Logic: The procedure reads one index; no parish scope (no user is signed in).
        /// Repository Interaction: Runs StoredProcedure.StorePaymentFindByReference through IDapperHandler.QueryAsync.
        /// Response Details: The attempts, empty when the reference is unknown.
        /// </remarks>
        /// <param name="input">The reference.</param>
        /// <returns>The attempts.</returns>
        Task<List<StorePaymentReferenceResult>> FindByReferenceAsync(StorePaymentReferenceDTO input);

        #endregion GET Methods

        #region POST Methods

        /// <summary>
        /// Saves the payment settings of the parish.
        /// </summary>
        /// <remarks>
        /// Purpose: Save the Settings sub-tab.
        /// Request Flow: IStorePaymentOfficeService.SavePaymentSettingsAsync() -> IStorePaymentRepository.SaveSettingsAsync() -> SQL Server.
        /// Validation Details: Parameter mapping only.
        /// Business Logic: Turning online payment on needs a ready merchant account (-47).
        /// Repository Interaction: Runs StoredProcedure.StorePaymentManage with ActionId DefaultNumber.Two.
        /// Response Details: The outcome row.
        /// </remarks>
        /// <param name="input">The settings.</param>
        /// <returns>The outcome.</returns>
        Task<StoreOutcomeResult> SaveSettingsAsync(StorePaymentSettingDTO input);

        /// <summary>
        /// Saves the MattMoney settings of the parish.
        /// </summary>
        /// <remarks>
        /// Purpose: Save the Payment Settings (a copy of Donor's).
        /// Request Flow: IStorePaymentOfficeService.SavePaymentAccountAsync() -> IStorePaymentRepository.SaveAccountAsync() -> SQL Server.
        /// Validation Details: Parameter mapping only.
        /// Business Logic: The keys are encrypted in SQL Server with the passphrase of the settings; a null key keeps the saved key; only booleans about the keys are answered; a MattMoney id of another parish is refused (-61).
        /// Repository Interaction: Runs StoredProcedure.StorePaymentAccountManage with ActionId DefaultNumber.Three.
        /// Response Details: The outcome row.
        /// </remarks>
        /// <param name="input">The account and the passphrase.</param>
        /// <returns>The outcome.</returns>
        Task<StorePaymentAccountOutcomeResult> SaveAccountAsync(StorePaymentAccountSaveDTO input);

        /// <summary>
        /// Starts a payment attempt for an order of the signed-in member.
        /// </summary>
        /// <remarks>
        /// Purpose: Create the attempt and read the amount and the merchant key before the gateway call.
        /// Request Flow: IStorePaymentService.StartPaymentAsync() -> IStorePaymentRepository.StartAttemptAsync() -> SQL Server.
        /// Validation Details: Parameter mapping only.
        /// Business Logic: The amount is the stored order total; the same key answers the same attempt; a new key closes the open one.
        /// Repository Interaction: Runs StoredProcedure.StorePaymentManage with ActionId DefaultNumber.Four.
        /// Response Details: The outcome row with the attempt and the decrypted key (for the gateway call only).
        /// </remarks>
        /// <param name="input">The order, the key and the passphrase.</param>
        /// <returns>The outcome.</returns>
        Task<StorePaymentAttemptResult> StartAttemptAsync(StorePaymentAttemptStartDTO input);

        /// <summary>
        /// Records the answer of the provider to a checkout start.
        /// </summary>
        /// <remarks>
        /// Purpose: Mark the attempt Redirected with the end of its page, or Failed with a fixed code.
        /// Request Flow: IStorePaymentService.StartPaymentAsync() -> IStorePaymentRepository.RecordStartAsync() -> SQL Server.
        /// Validation Details: Parameter mapping only.
        /// Business Logic: A failure code answers -53.
        /// Repository Interaction: Runs StoredProcedure.StorePaymentManage with ActionId DefaultNumber.Five.
        /// Response Details: The outcome row.
        /// </remarks>
        /// <param name="input">The attempt and the page expiry or the failure code.</param>
        /// <returns>The outcome.</returns>
        Task<StorePaymentRecordResult> RecordStartAsync(StorePaymentStartRecordDTO input);

        /// <summary>
        /// Applies a verified provider event, the callback.
        /// </summary>
        /// <remarks>
        /// Purpose: The authoritative confirmation of a payment.
        /// Request Flow: IStorePaymentCallbackService.ApplyCallbackAsync() -> IStorePaymentRepository.ApplyEventAsync() -> SQL Server.
        /// Validation Details: Parameter mapping only; the signature was checked before.
        /// Business Logic: The procedure is idempotent by reference, status and body hash, checks the amount against the stored one and moves the order in one transaction. No parish or user is passed.
        /// Repository Interaction: Runs StoredProcedure.StorePaymentManage with ActionId DefaultNumber.Six.
        /// Response Details: The outcome row.
        /// </remarks>
        /// <param name="input">The event and the hash of the raw body.</param>
        /// <returns>The outcome.</returns>
        Task<StorePaymentEventResult> ApplyEventAsync(StorePaymentEventDTO input);

        /// <summary>
        /// Writes the payment method and MattMoney's fuzeID on a payment attempt of the signed-in member's parish.
        /// </summary>
        /// <remarks>
        /// Purpose: Keep what a void or a refund through MattMoney needs (TransRefID, FuzeID, Token, the amount), as Donor does.
        /// Request Flow: IStorePaymentService.PayOrderAsync() -> IStorePaymentRepository.RecordMethodAsync() -> SQL Server.
        /// Validation Details: Parameter mapping only; the procedure checks the ranges.
        /// Business Logic: A NULL value keeps the stored one; only the attempt of the signed-in parish is written.
        /// Repository Interaction: Runs StoredProcedure.StorePaymentMethodRecord through IDapperHandler.QuerySingleAsync.
        /// Response Details: The outcome row: 1 written, 0 unknown attempt, -11 a value out of range.
        /// </remarks>
        /// <param name="input">The attempt, the method and the fuzeID.</param>
        /// <returns>The outcome.</returns>
        Task<StoreOutcomeResult> RecordMethodAsync(StorePaymentMethodRecordDTO input);

        /// <summary>
        /// Runs one step of the payment job: expires the stale attempts and lists the refunds due.
        /// </summary>
        /// <remarks>
        /// Purpose: Close abandoned payments and find the refunds to send again.
        /// Request Flow: StorePaymentWorker -> IStorePaymentJobService.RunAsync() -> IStorePaymentRepository.ExpireAsync() -> SQL Server.
        /// Validation Details: None.
        /// Business Logic: Takes no order lock; two instances never take the same row.
        /// Repository Interaction: Runs StoredProcedure.StorePaymentManage with ActionId DefaultNumber.Ten.
        /// Response Details: The count, the attempts and the refunds due.
        /// </remarks>
        /// <param name="batch">The most rows to take.</param>
        /// <returns>The step answer.</returns>
        Task<StorePaymentJobResult> ExpireAsync(int batch);

        /// <summary>
        /// Requests a refund of a cancelled paid order or of a return.
        /// </summary>
        /// <remarks>
        /// Purpose: Create the refund row before it is sent.
        /// Request Flow: IStorePaymentOfficeService.RequestRefundAsync() -> IStorePaymentRepository.RequestRefundAsync() -> SQL Server.
        /// Validation Details: Parameter mapping only.
        /// Business Logic: The procedure caps the refunds at what was paid and keeps one refund per return.
        /// Repository Interaction: Runs StoredProcedure.StorePaymentManage with ActionId DefaultNumber.Eleven.
        /// Response Details: The outcome row.
        /// </remarks>
        /// <param name="input">The request and whether the gateway has no refund call.</param>
        /// <returns>The outcome.</returns>
        Task<StorePaymentRefundOutcomeResult> RequestRefundAsync(StorePaymentRefundCreateDTO input);

        /// <summary>
        /// Records the result of a refund call.
        /// </summary>
        /// <remarks>
        /// Purpose: Move the refund to Sent, Done, Failed or Manual Pending.
        /// Request Flow: IStoreRefundService.SendRefundAsync() -> IStorePaymentRepository.RecordRefundAsync() -> SQL Server.
        /// Validation Details: Parameter mapping only.
        /// Business Logic: The parish is the one of the refund; the user is the signed-in user, or none for the job and a callback.
        /// Repository Interaction: Runs StoredProcedure.StorePaymentManage with ActionId DefaultNumber.Twelve.
        /// Response Details: The outcome row.
        /// </remarks>
        /// <param name="input">The refund and its result.</param>
        /// <returns>The outcome.</returns>
        Task<StorePaymentRefundRecordResult> RecordRefundAsync(StorePaymentRefundResultDTO input);

        /// <summary>
        /// Closes a refund the office made by hand in the provider's admin.
        /// </summary>
        /// <remarks>
        /// Purpose: The Mark Refund Done button.
        /// Request Flow: IStorePaymentOfficeService.MarkRefundDoneAsync() -> IStorePaymentRepository.MarkRefundDoneAsync() -> SQL Server.
        /// Validation Details: Parameter mapping only.
        /// Business Logic: Only a Failed or Manual Pending refund is closed; a reference that looks like a card number is refused (-30).
        /// Repository Interaction: Runs StoredProcedure.StorePaymentManage with ActionId DefaultNumber.Fourteen.
        /// Response Details: The outcome row.
        /// </remarks>
        /// <param name="input">The refund and the reference.</param>
        /// <returns>The outcome.</returns>
        Task<StorePaymentRefundRecordResult> MarkRefundDoneAsync(StorePaymentRefundDoneDTO input);

        #endregion POST Methods
    }
}
