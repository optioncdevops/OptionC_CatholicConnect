namespace CatholicConnect.Parish.Application.Contracts.StorePayment
{
    /// <summary>
    /// Business-logic contract of the payment job of the Virtual Store: expires the abandoned payment attempts and sends the refunds that are due again.
    /// </summary>
    public interface IStorePaymentJobService
    {
        /// <summary>
        /// Runs one round of the payment job.
        /// </summary>
        /// <remarks>
        /// Purpose: Close payment attempts nobody finished and retry the refunds the provider did not answer.
        /// Request Flow: StorePaymentWorker -> IStorePaymentJobService.RunAsync() -> IStorePaymentRepository.ExpireAsync(), IStoreRefundService.SendRefundAsync().
        /// Validation Details: None; the job is not a request and carries no user.
        /// Business Logic: Expires at most the batch of attempts of every parish, logs how many, and sends each refund that is due; one refund failing never stops the others.
        /// Repository Interaction: Calls IStorePaymentRepository.ExpireAsync().
        /// Response Details: Success with a StorePaymentJobResult; InternalServerError (logged); the job never throws.
        /// </remarks>
        /// <param name="batch">The most rows to take in this round.</param>
        /// <returns>ResultArgs containing the round.</returns>
        Task<ResultArgs> RunAsync(int batch);
    }
}
