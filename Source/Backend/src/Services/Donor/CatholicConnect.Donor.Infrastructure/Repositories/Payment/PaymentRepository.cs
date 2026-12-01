namespace CatholicConnect.Donor.Infrastructure.Repositories.Payment
{
    /// <summary>
    /// Dapper (SQL Server) implementation of IPaymentRepository for the Donor microservice.
    /// Infrastructure Responsibility:
    /// - Runs Donor.usp_Payment_Manage and Donor.usp_PaymentRefund_Manage through IDapperHandler with the names of Params; the procedures apply
    ///   forward transitions and the later moves of MattMoney only, keep the webhook updates idempotent per reference and status (scripts 019,
    ///   065) and scope a void or refund to the Admin's organisation (UserContextData).
    /// </summary>
    public class PaymentRepository(IDapperHandler dapperHandler, UserContextData userContext): IPaymentRepository
    {
        #region GET Methods

        /// <summary>
        /// Finds the payment a MattMoney reference belongs to.
        /// </summary>
        /// <remarks>
        /// Purpose: Route a webhook update to its donation and organisation before its OrgKey is checked.
        /// Request Flow: PaymentService.ApplyWebhookAsync() -> PaymentRepository.FindByReferenceAsync() -> Donor.usp_Payment_Manage.
        /// Validation Details: None; the reference comes from the webhook body.
        /// Business Logic: Passes the reference typed as the procedure declares it (varchar(100)).
        /// Repository Interaction: Donor.usp_Payment_Manage ActionId 4 (DefaultNumber.Four): the sale's donation first, else the donation of a void
        /// or refund with that reference.
        /// Response Details: The donation, its organisation and the kind of the reference, or null when unknown.
        /// </remarks>
        /// <param name="reference">MattMoney's transRefID as text.</param>
        /// <returns>The payment, or null.</returns>
        public async Task<PaymentReferenceResult?> FindByReferenceAsync(string reference)
        {
            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.ActionId, (int)DefaultNumber.Four, DbType.Int32);
            parameters.Add(Params.Common.ProviderReference, reference, DbType.AnsiString, size: PaymentLimits.ProviderReferenceMaxLength);
            return await dapperHandler.QueryFirstOrDefaultAsync<PaymentReferenceResult>(StoredProcedure.PaymentManage, parameters, CommandType.StoredProcedure);
        }

        /// <summary>
        /// Reads a donation of the signed-in Admin's organisation for a void or refund.
        /// </summary>
        /// <remarks>
        /// Purpose: The amount, the status, MattMoney's references and the stored method of the donation to cancel or refund.
        /// Request Flow: PaymentService.ReverseAsync() -> PaymentRepository.GetReversalSourceAsync() -> Donor.usp_PaymentRefund_Manage.
        /// Validation Details: PaymentReversalKeyDTOValidator ran before the action.
        /// Business Logic: The organisation is UserContextData.OrganizationId (the Admin's chosen organisation), never a value of the request.
        /// Repository Interaction: Donor.usp_PaymentRefund_Manage ActionId 1 (DefaultNumber.One).
        /// Response Details: The donation with the token (server only), or null when it is not of the organisation, deleted, or not paid through a
        /// saved method.
        /// </remarks>
        /// <param name="key">The donation.</param>
        /// <returns>The donation, or null.</returns>
        public async Task<PaymentReversalSourceResult?> GetReversalSourceAsync(PaymentReversalKeyDTO key)
        {
            ArgumentNullException.ThrowIfNull(key);
            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.ActionId, (int)DefaultNumber.One, DbType.Int32);
            parameters.Add(Params.Common.DonationId, key.DonationId, DbType.Int32);
            parameters.Add(Params.Common.OrganizationId, userContext.OrganizationId, DbType.Int32);
            return await dapperHandler.QueryFirstOrDefaultAsync<PaymentReversalSourceResult>(StoredProcedure.PaymentRefundManage, parameters, CommandType.StoredProcedure);
        }

        #endregion GET Methods

        #region POST Methods

        /// <summary>
        /// Applies a gateway result to one donation (forward transitions only).
        /// </summary>
        /// <remarks>
        /// Purpose: Record MattMoney's answer to a sale of a donation the API has just saved.
        /// Request Flow: GivingService / WishlistService / RecurringChargeService -> PaymentRepository.ApplyResultAsync() -> Donor.usp_Payment_Manage.
        /// Validation Details: None; the values come from the gateway.
        /// Business Logic: Passes the donation, the status, the reference, the fuze id, the method and the reason typed as the procedure declares them.
        /// Repository Interaction: Donor.usp_Payment_Manage ActionId 1 (DefaultNumber.One).
        /// Response Details: The outcome row (Outcome, DonationId, PaymentStatusId, ProviderReference).
        /// </remarks>
        /// <param name="input">The donation and the gateway result.</param>
        /// <returns>The outcome.</returns>
        public async Task<PaymentApplyResult> ApplyResultAsync(PaymentApplyDTO input)
        {
            ArgumentNullException.ThrowIfNull(input);
            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.ActionId, (int)DefaultNumber.One, DbType.Int32);
            parameters.Add(Params.Common.DonationId, input.DonationId, DbType.Int32);
            parameters.Add(Params.Common.PaymentStatusId, input.PaymentStatusId, DbType.Int32);
            parameters.Add(Params.Common.ProviderReference, string.IsNullOrWhiteSpace(input.ProviderReference) ? null : input.ProviderReference, DbType.AnsiString, size: PaymentLimits.ProviderReferenceMaxLength);
            parameters.Add(Params.Common.ProviderFuzeId, input.ProviderFuzeId, DbType.Int64);
            parameters.Add(Params.Common.PaymentMethodId, input.PaymentMethodId, DbType.Int32);
            parameters.Add(Params.Common.FailedReason, input.FailedReason, DbType.String, size: PaymentLimits.FailedReasonMaxLength);
            return await dapperHandler.QuerySingleAsync<PaymentApplyResult>(StoredProcedure.PaymentManage, parameters, CommandType.StoredProcedure);
        }

        /// <summary>
        /// Applies a webhook update once (idempotent per reference and status).
        /// </summary>
        /// <remarks>
        /// Purpose: The status updates MattMoney forwards (settlement, return, reversal, dispute, void, refund).
        /// Request Flow: PaymentService.ApplyWebhookAsync() -> PaymentRepository.ApplyWebhookAsync() -> Donor.usp_Payment_Manage.
        /// Validation Details: None; the path key and the OrgKey were checked by the service.
        /// Business Logic: Passes the reference, the status and the reason; the procedure logs it once per reference and status
        /// (Donor.PaymentCallback) and applies it to the donation of the sale, or of the void or refund with that reference.
        /// Repository Interaction: Donor.usp_Payment_Manage ActionId 2 (DefaultNumber.Two).
        /// Response Details: The outcome row (Outcome, DonationId, PaymentStatusId, ProviderReference).
        /// </remarks>
        /// <param name="input">The reference, the new status and the reason.</param>
        /// <returns>The outcome.</returns>
        public async Task<PaymentApplyResult> ApplyWebhookAsync(PaymentStatusDTO input)
        {
            ArgumentNullException.ThrowIfNull(input);
            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.ActionId, (int)DefaultNumber.Two, DbType.Int32);
            parameters.Add(Params.Common.ProviderReference, input.ProviderReference, DbType.AnsiString, size: PaymentLimits.ProviderReferenceMaxLength);
            parameters.Add(Params.Common.PaymentStatusId, input.PaymentStatusId, DbType.Int32);
            parameters.Add(Params.Common.FailedReason, input.FailedReason, DbType.String, size: PaymentLimits.FailedReasonMaxLength);
            return await dapperHandler.QuerySingleAsync<PaymentApplyResult>(StoredProcedure.PaymentManage, parameters, CommandType.StoredProcedure);
        }

        /// <summary>
        /// Claims the due automatic instalments of one run of the daily job.
        /// </summary>
        /// <remarks>
        /// Purpose: Donor owns the recurring schedule and charges each instalment to the donor's Primary method.
        /// Request Flow: RecurringChargeService -> PaymentRepository.ClaimDueInstalmentsAsync() -> Donor.usp_Payment_Manage.
        /// Validation Details: None; the values come from the RecurringCharge settings.
        /// Business Logic: Passes the day, the oldest date and the batch size (typed as the procedure declares them).
        /// Repository Interaction: Donor.usp_Payment_Manage ActionId 3 (DefaultNumber.Three).
        /// Response Details: The claimed instalments, oldest first.
        /// </remarks>
        /// <param name="query">The day, the oldest date and the batch size.</param>
        /// <returns>The claimed instalments.</returns>
        public async Task<List<DueInstalmentResult>> ClaimDueInstalmentsAsync(RecurringChargeQueryDTO query)
        {
            ArgumentNullException.ThrowIfNull(query);
            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.ActionId, (int)DefaultNumber.Three, DbType.Int32);
            parameters.Add(Params.Payment.Today, query.Today.Date, DbType.Date);
            parameters.Add(Params.Payment.EarliestDate, query.EarliestDate.Date, DbType.Date);
            parameters.Add(Params.Payment.BatchSize, query.BatchSize, DbType.Int32);
            var rows = await dapperHandler.QueryAsync<DueInstalmentResult>(StoredProcedure.PaymentManage, parameters, CommandType.StoredProcedure);
            return [.. rows];
        }

        /// <summary>
        /// Claims a donation of the signed-in Admin's organisation for one void or refund, before MattMoney is called.
        /// </summary>
        /// <remarks>
        /// Purpose: Only one void or refund of a donation may reach MattMoney: a double click, two tabs or two Admins get one claim.
        /// Request Flow: PaymentService.ReverseAsync() -> PaymentRepository.ClaimReversalAsync() -> Donor.usp_PaymentRefund_Manage.
        /// Validation Details: PaymentReversalKeyDTOValidator ran before the action; the kind is set by the controller action.
        /// Business Logic: The organisation is UserContextData.OrganizationId and the creator UserContextData.UserId; the procedure locks the
        /// donation, closes a claim older than PaymentLimits.ReversalClaimExpiryMinutes, re-checks the status and inserts one pending attempt.
        /// Repository Interaction: Donor.usp_PaymentRefund_Manage ActionId 3 (DefaultNumber.Three).
        /// Response Details: The outcome row (Outcome 1 claimed, 2 not found, 3 status not allowed, 4 reversed or in progress; RefundId,
        /// PaymentStatusId).
        /// </remarks>
        /// <param name="input">The donation and the kind.</param>
        /// <returns>The outcome.</returns>
        public async Task<PaymentReversalResult> ClaimReversalAsync(PaymentReversalClaimDTO input)
        {
            ArgumentNullException.ThrowIfNull(input);
            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.ActionId, (int)DefaultNumber.Three, DbType.Int32);
            parameters.Add(Params.Common.DonationId, input.DonationId, DbType.Int32);
            parameters.Add(Params.Common.OrganizationId, userContext.OrganizationId, DbType.Int32);
            parameters.Add(Params.Common.Kind, input.Kind, DbType.Byte);
            parameters.Add(Params.Common.UserId, userContext.UserId, DbType.Int32);
            parameters.Add(Params.Payment.ExpiryMinutes, PaymentLimits.ReversalClaimExpiryMinutes, DbType.Int32);
            return await dapperHandler.QuerySingleAsync<PaymentReversalResult>(StoredProcedure.PaymentRefundManage, parameters, CommandType.StoredProcedure);
        }

        /// <summary>
        /// Completes a claimed void or refund attempt with MattMoney's answer.
        /// </summary>
        /// <remarks>
        /// Purpose: Keep every attempt; a successful one moves the donation to Cancelled (void) or Reversal (refund) and releases the claim.
        /// Request Flow: PaymentService.ReverseAsync() -> PaymentRepository.RecordReversalAsync() -> Donor.usp_PaymentRefund_Manage.
        /// Validation Details: None; the values come from MattMoney's answer.
        /// Business Logic: MattMoney's message is cut to the column size; the attempt is the one ClaimReversalAsync inserted.
        /// Repository Interaction: Donor.usp_PaymentRefund_Manage ActionId 2 (DefaultNumber.Two).
        /// Response Details: The outcome row (Outcome, RefundId, PaymentStatusId).
        /// </remarks>
        /// <param name="input">The claimed attempt and MattMoney's answer.</param>
        /// <returns>The outcome.</returns>
        public async Task<PaymentReversalResult> RecordReversalAsync(PaymentReversalSaveDTO input)
        {
            ArgumentNullException.ThrowIfNull(input);
            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.ActionId, (int)DefaultNumber.Two, DbType.Int32);
            parameters.Add(Params.Payment.RefundId, input.RefundId, DbType.Int32);
            parameters.Add(Params.Common.ProviderReference, input.ProviderReference, DbType.AnsiString, size: PaymentLimits.ProviderReferenceMaxLength);
            parameters.Add(Params.Common.ProviderFuzeId, input.ProviderFuzeId, DbType.Int64);
            parameters.Add(Params.Payment.StatusCode, input.StatusCode, DbType.Int32);
            parameters.Add(Params.Payment.StatusMessage, input.StatusMessage is { Length: > PaymentLimits.StatusMessageMaxLength } ? input.StatusMessage[..PaymentLimits.StatusMessageMaxLength] : input.StatusMessage, DbType.String, size: PaymentLimits.StatusMessageMaxLength);
            return await dapperHandler.QuerySingleAsync<PaymentReversalResult>(StoredProcedure.PaymentRefundManage, parameters, CommandType.StoredProcedure);
        }

        #endregion POST Methods
    }
}
