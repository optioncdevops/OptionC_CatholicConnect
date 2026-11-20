namespace CatholicConnect.Donor.Application.Contracts.Payment
{
    /// <summary>
    /// Service contract of one run of the daily job that charges the due automatic instalments (contract 3: Donor owns the recurring schedule).
    /// Responsibility:
    /// - Declares the run: claim the due instalments, charge each through IPaymentGateway.ChargeStoredMethodAsync, apply each answer.
    /// </summary>
    public interface IRecurringChargeService
    {
        #region POST Methods

        /// <summary>
        /// Charges the due automatic instalments once, one MattMoney call per instalment.
        /// </summary>
        /// <remarks>
        /// Purpose: The scheduled and recurring instalments (status 7, IsAutoPayment) are charged on their day (legacy: the MattMoney-side scheduler).
        /// Request Flow: RecurringChargeJob -> IRecurringChargeService.ChargeDueInstalmentsAsync() -> IPaymentRepository, IPaymentGateway.
        /// Validation Details: None; the settings bound the run.
        /// Business Logic: Idempotent: a claimed row is not claimed again the same day and MattMoney answers a repeated PaymentId with its first result.
        /// Repository Interaction: Calls IPaymentRepository.ClaimDueInstalmentsAsync() and ApplyResultAsync().
        /// Response Details: ResultArgs with the RecurringChargeResult.
        /// </remarks>
        /// <param name="cancellationToken">Stops the run between two instalments.</param>
        /// <returns>ResultArgs with the counts.</returns>
        Task<ResultArgs> ChargeDueInstalmentsAsync(CancellationToken cancellationToken = default);

        #endregion POST Methods
    }
}
