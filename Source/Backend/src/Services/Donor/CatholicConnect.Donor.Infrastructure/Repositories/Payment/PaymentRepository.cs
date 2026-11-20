namespace CatholicConnect.Donor.Infrastructure.Repositories.Payment
{
    /// <summary>
    /// Dapper (SQL Server) implementation of IPaymentRepository for the Donor microservice.
    /// Infrastructure Responsibility:
    /// - Runs Donor.usp_Payment_Manage through IDapperHandler with the names of Params; the procedure applies forward transitions and the later
    ///   moves of the provider only, keeps the callbacks idempotent per reference and status (scripts 019, 040), records the signed hosted-page
    ///   return of the caller (UserContextData) and claims the due automatic instalments of the daily job.
    /// </summary>
    public class PaymentRepository(IDapperHandler dapperHandler, UserContextData userContext): IPaymentRepository
    {
        #region POST Methods

        /// <summary>
        /// Applies a gateway result to one donation (forward transitions only).
        /// </summary>
        /// <remarks>
        /// Purpose: Record the answer of IPaymentGateway for a one-time donation the API has just saved (legacy Donor.UpdatePaymentInfo, called
        /// with the values of the browser's return address, defect 1).
        /// Request Flow: GivingService -> PaymentRepository.ApplyResultAsync() -> Donor.usp_Payment_Manage.
        /// Validation Details: None; the values come from the gateway.
        /// Business Logic: Passes the donation, the status, the reference and the reason (typed as the procedure declares them).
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
            parameters.Add(Params.Common.FailedReason, input.FailedReason, DbType.String, size: PaymentLimits.FailedReasonMaxLength);
            var outcome = await dapperHandler.QuerySingleAsync<PaymentApplyResult>(StoredProcedure.PaymentManage, parameters, CommandType.StoredProcedure);
            return outcome;
        }

        /// <summary>
        /// Records a signed provider callback and applies it once (idempotent per reference and status).
        /// </summary>
        /// <remarks>
        /// Purpose: The settlement callback (legacy dbo.UpdatePaymentStatus: anonymous, unsigned, any status, also the EMS payments, defect 2).
        /// Request Flow: PaymentService -> PaymentRepository.RecordCallbackAsync() -> Donor.usp_Payment_Manage.
        /// Validation Details: None; the signature was checked and PaymentCallbackDTOValidator ran before the action.
        /// Business Logic: Passes the reference, the status, the reason and MattMoney's echoes of our donation and payer (contract v2): the
        /// procedure finds the donation by the reference, else by the donation id (script 042) and stores the reference on it.
        /// Repository Interaction: Donor.usp_Payment_Manage ActionId 2 (DefaultNumber.Two).
        /// Response Details: The outcome row (Outcome, DonationId, PaymentStatusId, ProviderReference).
        /// </remarks>
        /// <param name="input">The callback.</param>
        /// <returns>The outcome.</returns>
        public async Task<PaymentApplyResult> RecordCallbackAsync(PaymentCallbackDTO input)
        {
            ArgumentNullException.ThrowIfNull(input);
            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.ActionId, (int)DefaultNumber.Two, DbType.Int32);
            parameters.Add(Params.Common.ProviderReference, input.ProviderReference, DbType.AnsiString, size: PaymentLimits.ProviderReferenceMaxLength);
            parameters.Add(Params.Common.DonationId, input.PaymentId, DbType.Int32);
            parameters.Add(Params.Common.UserId, input.PartnerUserId, DbType.Int32);
            parameters.Add(Params.Common.PaymentStatusId, input.PaymentStatusId, DbType.Int32);
            parameters.Add(Params.Common.FailedReason, input.FailedReason, DbType.String, size: PaymentLimits.FailedReasonMaxLength);
            var outcome = await dapperHandler.QuerySingleAsync<PaymentApplyResult>(StoredProcedure.PaymentManage, parameters, CommandType.StoredProcedure);
            return outcome;
        }

        /// <summary>
        /// Records a verified hosted-page return of the signed-in caller (contract 2).
        /// </summary>
        /// <remarks>
        /// Purpose: Store the payer's MattMoney id on the caller and the payment's reference on his donation (legacy Donor.UpdatePaymentInfo and
        /// dbo.UpdateMMUserId behind anonymous pages that took any user id).
        /// Request Flow: PaymentAccountService -> PaymentRepository.RecordReturnAsync() -> Donor.usp_Payment_Manage.
        /// Validation Details: None; the signature and its age were checked by the service.
        /// Business Logic: The caller is UserContextData.UserId, never a value of the request; only his own donation is touched.
        /// Repository Interaction: Donor.usp_Payment_Manage ActionId 3 (DefaultNumber.Three).
        /// Response Details: The outcome row (Outcome, DonationId, PaymentStatusId, ProviderReference).
        /// </remarks>
        /// <param name="input">The verified return.</param>
        /// <returns>The outcome.</returns>
        public async Task<PaymentApplyResult> RecordReturnAsync(PaymentReturnApplyDTO input)
        {
            ArgumentNullException.ThrowIfNull(input);
            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.ActionId, (int)DefaultNumber.Three, DbType.Int32);
            parameters.Add(Params.Common.UserId, userContext.UserId, DbType.Int32);
            parameters.Add(Params.Common.DonationId, input.DonationId, DbType.Int32);
            parameters.Add(Params.Common.ProviderUserId, input.ProviderUserId, DbType.Int32);
            parameters.Add(Params.Common.ProviderReference, string.IsNullOrWhiteSpace(input.ProviderReference) ? null : input.ProviderReference, DbType.AnsiString, size: PaymentLimits.ProviderReferenceMaxLength);
            parameters.Add(Params.Common.PaymentStatusId, input.PaymentStatusId, DbType.Int32);
            parameters.Add(Params.Common.FailedReason, input.FailedReason, DbType.String, size: PaymentLimits.FailedReasonMaxLength);
            var outcome = await dapperHandler.QuerySingleAsync<PaymentApplyResult>(StoredProcedure.PaymentManage, parameters, CommandType.StoredProcedure);
            return outcome;
        }

        /// <summary>
        /// Claims the due automatic instalments of one run of the daily job.
        /// </summary>
        /// <remarks>
        /// Purpose: Donor owns the recurring schedule and charges it itself (contract 3).
        /// Request Flow: RecurringChargeService -> PaymentRepository.ClaimDueInstalmentsAsync() -> Donor.usp_Payment_Manage.
        /// Validation Details: None; the values come from the RecurringCharge settings.
        /// Business Logic: Passes the day, the oldest date and the batch size (typed as the procedure declares them).
        /// Repository Interaction: Donor.usp_Payment_Manage ActionId 4 (DefaultNumber.Four).
        /// Response Details: The claimed instalments, oldest first.
        /// </remarks>
        /// <param name="query">The day, the oldest date and the batch size.</param>
        /// <returns>The claimed instalments.</returns>
        public async Task<List<DueInstalmentResult>> ClaimDueInstalmentsAsync(RecurringChargeQueryDTO query)
        {
            ArgumentNullException.ThrowIfNull(query);
            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.ActionId, (int)DefaultNumber.Four, DbType.Int32);
            parameters.Add(Params.Payment.Today, query.Today.Date, DbType.Date);
            parameters.Add(Params.Payment.EarliestDate, query.EarliestDate.Date, DbType.Date);
            parameters.Add(Params.Payment.BatchSize, query.BatchSize, DbType.Int32);
            var rows = await dapperHandler.QueryAsync<DueInstalmentResult>(StoredProcedure.PaymentManage, parameters, CommandType.StoredProcedure);
            return [.. rows];
        }

        #endregion POST Methods
    }
}
