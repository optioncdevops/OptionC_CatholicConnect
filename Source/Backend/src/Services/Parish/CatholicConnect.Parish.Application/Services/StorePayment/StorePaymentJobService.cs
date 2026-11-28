namespace CatholicConnect.Parish.Application.Services.StorePayment
{
    /// <summary>
    /// Business-logic implementation of IStorePaymentJobService for the Parish microservice.
    /// Service Responsibility:
    /// - Runs one round of the payment job: expires the abandoned payment attempts through the payment procedure (ActionId 10) and sends the refunds that are due again through
    ///   IStoreRefundService. It never throws, so a failing round never stops the host. Order expiry is the job of StoreOrderService.ExpireOrdersAsync.
    /// </summary>
    public class StorePaymentJobService(IStorePaymentRepository repository, IStoreRefundService refunds, ILogger<StorePaymentJobService> logger): IStorePaymentJobService
    {
        #region POST Methods

        /// <summary>
        /// Runs one round of the payment job.
        /// </summary>
        /// <remarks>
        /// Purpose: Close payment attempts nobody finished and retry the refunds the provider did not answer.
        /// Request Flow: StorePaymentWorker -> StorePaymentJobService.RunAsync() -> IStorePaymentRepository.ExpireAsync(), IStoreRefundService.SendRefundAsync().
        /// Validation Details: None; the job is not a request and carries no user.
        /// Business Logic: Expires at most the batch of attempts of every parish, logs how many, and sends each refund that is due; one refund failing never stops the others.
        /// Repository Interaction: Calls IStorePaymentRepository.ExpireAsync().
        /// Response Details: Success with a StorePaymentJobResult; InternalServerError (logged); the job never throws.
        /// </remarks>
        /// <param name="batch">The most rows to take in this round.</param>
        /// <returns>ResultArgs containing the round.</returns>
        public async Task<ResultArgs> RunAsync(int batch)
        {
            var result = new ResultArgs();
            try
            {
                var step = await repository.ExpireAsync(batch);
                result.ResultData = step;
                result.StatusCode = ErrorCodes.Success;
                result.StatusMessage = ErrorMessages.UpdatedSuccessfully;
                if (step.Expired > 0)
                {
                    AppLogger.LogInformation(logger, null, StorePaymentLogMessages.PaymentAttemptsExpired, step.Expired);
                }

                foreach (var refund in step.Refunds)
                {
                    _ = await refunds.SendRefundAsync(refund);
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, StorePaymentLogMessages.PaymentJobFailed);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        #endregion POST Methods
    }
}
