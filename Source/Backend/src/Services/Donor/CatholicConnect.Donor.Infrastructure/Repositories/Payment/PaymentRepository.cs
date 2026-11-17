namespace CatholicConnect.Donor.Infrastructure.Repositories.Payment
{
    /// <summary>
    /// Dapper (SQL Server) implementation of IPaymentRepository for the Donor microservice.
    /// Infrastructure Responsibility:
    /// - Runs Donor.usp_Payment_Manage through IDapperHandler with the names of Params; the procedure applies forward transitions only and keeps
    ///   the callbacks idempotent per reference and status (script 018).
    /// </summary>
    public class PaymentRepository(IDapperHandler dapperHandler): IPaymentRepository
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
        /// Business Logic: Passes the reference, the status and the reason; the donation is found by its reference.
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
            parameters.Add(Params.Common.PaymentStatusId, input.PaymentStatusId, DbType.Int32);
            parameters.Add(Params.Common.FailedReason, input.FailedReason, DbType.String, size: PaymentLimits.FailedReasonMaxLength);
            var outcome = await dapperHandler.QuerySingleAsync<PaymentApplyResult>(StoredProcedure.PaymentManage, parameters, CommandType.StoredProcedure);
            return outcome;
        }

        #endregion POST Methods
    }
}
