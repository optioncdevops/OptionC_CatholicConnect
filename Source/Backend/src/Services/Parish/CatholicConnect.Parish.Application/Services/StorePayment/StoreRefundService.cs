namespace CatholicConnect.Parish.Application.Services.StorePayment
{
    /// <summary>
    /// Business-logic implementation of IStoreRefundService for the Parish microservice.
    /// Service Responsibility:
    /// - Sends refunds to the payment gateway after the commit of the cancel, the return or the callback that created them, and from the payment job, then records the result through
    ///   the payment procedure (Done, Sent for a retry with a back-off, Failed, Manual Pending). It never throws and never logs a reference, a key, an amount or a name.
    /// </summary>
    public class StoreRefundService(IStorePaymentRepository repository, IPaymentGateway gateway, ILogger<StoreRefundService> logger): IStoreRefundService
    {
        #region POST Methods

        /// <summary>
        /// Sends the refunds waiting for an order or a return.
        /// </summary>
        /// <remarks>
        /// Purpose: Make the refund the cancel, the return or the callback created.
        /// Request Flow: StoreOrderService, StoreShopService, StoreReturnService, StorePaymentCallbackService -> StoreRefundService.SendRefundsAsync() -> IStorePaymentRepository.GetPendingRefundsAsync(), SendRefundAsync().
        /// Validation Details: None.
        /// Business Logic: Reads the Requested and Sent refunds of the lookup and sends each one; it never throws, so the caller's answer never changes.
        /// Repository Interaction: Calls IStorePaymentRepository.GetPendingRefundsAsync().
        /// Response Details: Success with the number of refunds handled; InternalServerError (logged).
        /// </remarks>
        /// <param name="lookup">The order or the return and the optional parish.</param>
        /// <returns>ResultArgs with the number of refunds handled.</returns>
        public async Task<ResultArgs> SendRefundsAsync(StorePaymentRefundLookupDTO lookup)
        {
            ArgumentNullException.ThrowIfNull(lookup);
            var result = new ResultArgs();
            try
            {
                var pending = await repository.GetPendingRefundsAsync(lookup);
                foreach (var refund in pending)
                {
                    _ = await SendRefundAsync(refund);
                }

                result.ResultData = pending.Count;
                result.StatusCode = ErrorCodes.Success;
                result.StatusMessage = ErrorMessages.Success;
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, StorePaymentLogMessages.SendRefundFailed, 0);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        /// <summary>
        /// Sends one refund to the gateway and records the result.
        /// </summary>
        /// <remarks>
        /// Purpose: One refund call.
        /// Request Flow: StoreRefundService.SendRefundsAsync(), StorePaymentJobService, StorePaymentOfficeService.RetryRefundAsync() -> StoreRefundService.SendRefundAsync() -> IPaymentGateway.RefundAsync(), IStorePaymentRepository.RecordRefundAsync().
        /// Validation Details: None.
        /// Business Logic: Done records Done with the provider reference; a decline records Failed (it becomes Manual Pending); no answer (provider unavailable or an exception) records Sent, which the procedure retries with a back-off and ends in Manual Pending; a gateway without a refund call, or a payment without a reference, records Manual Pending.
        /// Repository Interaction: Calls IPaymentGateway.RefundAsync() and IStorePaymentRepository.RecordRefundAsync().
        /// Response Details: Success when done; UnprocessableEntity when declined or made by hand; 503 when the provider is unavailable; InternalServerError (logged); the ResultData is the PaymentRefundOutcome.
        /// </remarks>
        /// <param name="refund">The refund due.</param>
        /// <returns>ResultArgs with the outcome of the gateway call.</returns>
        public async Task<ResultArgs> SendRefundAsync(StorePaymentRefundDueResult refund)
        {
            ArgumentNullException.ThrowIfNull(refund);
            var result = new ResultArgs();
            try
            {
                var answer = new PaymentRefundResult { Outcome = PaymentRefundOutcome.Unsupported };
                if (gateway.SupportsRefund && !string.IsNullOrWhiteSpace(refund.GatewayReference))
                {
                    try
                    {
                        answer = await gateway.RefundAsync(new PaymentRefundRequest
                        {
                            RefundId = refund.RefundId,
                            PaymentId = refund.AttemptId,
                            GatewayReference = refund.GatewayReference,
                            Amount = refund.Amount,
                            Currency = refund.Currency,
                            IdempotencyKey = refund.IdempotencyKey
                        });
                    }
                    catch (Exception ex) when (ex is HttpRequestException or TaskCanceledException or InvalidOperationException)
                    {
                        AppLogger.LogWarning(logger, ex, StorePaymentLogMessages.RefundNotFinal, refund.RefundId, PaymentRefundOutcome.Unavailable);
                        answer = new PaymentRefundResult { Outcome = PaymentRefundOutcome.Unavailable };
                    }
                }

                var record = new StorePaymentRefundResultDTO { ParishId = refund.ParishId, RefundId = refund.RefundId };
                switch (answer.Outcome)
                {
                    case PaymentRefundOutcome.Done:
                        record.RefundStatus = StorePaymentLimits.RefundStatusDone;
                        record.GatewayRefundReference = answer.GatewayRefundReference;
                        break;
                    case PaymentRefundOutcome.Declined:
                        record.RefundStatus = StorePaymentLimits.RefundStatusFailed;
                        record.FailureCode = StorePaymentLimits.RefundFailureDeclined;
                        break;
                    case PaymentRefundOutcome.Unavailable:
                        record.RefundStatus = StorePaymentLimits.RefundStatusSent;
                        break;
                    case PaymentRefundOutcome.Unsupported:
                    default:
                        record.RefundStatus = StorePaymentLimits.RefundStatusManualPending;
                        record.FailureCode = StorePaymentLimits.RefundFailureManual;
                        break;
                }

                _ = await repository.RecordRefundAsync(record);
                if (answer.Outcome != PaymentRefundOutcome.Done)
                {
                    AppLogger.LogInformation(logger, null, StorePaymentLogMessages.RefundNotFinal, refund.RefundId, answer.Outcome);
                }

                result.ResultData = answer.Outcome;
                (result.StatusCode, result.StatusMessage) = answer.Outcome switch
                {
                    PaymentRefundOutcome.Done => (ErrorCodes.Success, StorePaymentMessages.RefundSent),
                    PaymentRefundOutcome.Unavailable => (StatusCodes.Status503ServiceUnavailable, StorePaymentMessages.ProviderUnavailable),
                    PaymentRefundOutcome.Declined => (ErrorCodes.UnprocessableEntity, StorePaymentMessages.RefundSendFailed),
                    PaymentRefundOutcome.Unsupported => (ErrorCodes.UnprocessableEntity, StorePaymentMessages.RefundSendFailed),
                    _ => (ErrorCodes.UnprocessableEntity, StorePaymentMessages.RefundSendFailed)
                };
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, StorePaymentLogMessages.SendRefundFailed, refund.RefundId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        #endregion POST Methods
    }
}
