namespace CatholicConnect.Parish.Application.Services.StorePayment
{
    /// <summary>
    /// Carries the SHA-256 of the raw body of the callback being handled from the signature filter (which read the body) to the service (which applies the event). One instance per
    /// request (scoped); it holds a hash, never the body.
    /// </summary>
    public sealed class StorePaymentCallbackContext
    {
        /// <summary>Gets or sets the SHA-256 of the raw body of the current callback, or empty when none was read.</summary>
        public byte[] BodyHash { get; set; } = [];
    }

    /// <summary>
    /// Business-logic implementation of IStorePaymentCallbackService for the Parish microservice.
    /// Service Responsibility:
    /// - Checks the signature of the provider callback and applies a verified one through the payment procedure (ActionId 6, idempotent, amount checked against the stored amount), maps
    ///   the outcome to an HTTP status with a fixed text, tells the member when an order is paid and sends the automatic refund a double or late payment creates. It never trusts an
    ///   amount of the body over the stored one and never logs the body, the signature, a reference or the provider's failure text.
    /// </summary>
    public class StorePaymentCallbackService(IStorePaymentRepository repository, IStoreOrderRepository orderRepository, IStoreRefundService refunds, IPaymentSignatureVerifier verifier, StorePaymentCallbackContext context, ILogger<StorePaymentCallbackService> logger): IStorePaymentCallbackService
    {
        #region GET Methods

        /// <summary>
        /// Checks the signature of a callback over its raw body.
        /// </summary>
        /// <remarks>
        /// Purpose: Accept only callbacks signed by the provider, before the body is bound.
        /// Request Flow: StorePaymentSignatureFilter -> StorePaymentCallbackService.CheckSignature() -> IPaymentSignatureVerifier.VerifyCallback().
        /// Validation Details: None.
        /// Business Logic: HMAC-SHA256 of the raw body with the callback secret, compared in fixed time; neither the body nor the signature is logged.
        /// Repository Interaction: None.
        /// Response Details: Success, or Unauthorized with "The Signature Is Not Valid.".
        /// </remarks>
        /// <param name="signature">The X-Payment-Signature header, or null.</param>
        /// <param name="body">The raw body.</param>
        /// <returns>ResultArgs with the outcome.</returns>
        public ResultArgs CheckSignature(string? signature, string body)
        {
            ArgumentNullException.ThrowIfNull(body);
            if (verifier.VerifyCallback(signature, body))
            {
                return new ResultArgs { StatusCode = ErrorCodes.Success, StatusMessage = ErrorMessages.Success };
            }

            AppLogger.LogWarning(logger, null, StorePaymentLogMessages.CallbackSignatureRefused);
            return new ResultArgs { StatusCode = ErrorCodes.UnAuthorized, StatusMessage = StorePaymentMessages.SignatureInvalid };
        }

        #endregion GET Methods

        #region POST Methods

        /// <summary>
        /// Applies a verified callback.
        /// </summary>
        /// <remarks>
        /// Purpose: The authoritative confirmation of a payment.
        /// Request Flow: StorePaymentCallbackController.Callback() -> StorePaymentCallbackService.ApplyCallbackAsync() -> IStorePaymentRepository.ApplyEventAsync().
        /// Validation Details: StorePaymentCallbackDTOValidator ran before the action; the signature was checked before the body was bound.
        /// Business Logic: The SQL procedure is idempotent by reference, status and body hash and checks the amount against the stored one; a repeat answers 200 and applies nothing; an unknown payment answers 404; a refusal answers a fixed text; a paid order tells the member; a double or late payment creates a refund that is sent at once.
        /// Repository Interaction: Calls IStorePaymentRepository.ApplyEventAsync(), IStoreOrderRepository.NotifyAsync() and IStoreRefundService.SendRefundsAsync().
        /// Response Details: Success for an applied, repeated or ignored event; NotFound; Conflict; UnprocessableEntity; BadRequest; InternalServerError (logged, so the provider tries again).
        /// </remarks>
        /// <param name="input">The callback body.</param>
        /// <returns>ResultArgs with the outcome.</returns>
        public async Task<ResultArgs> ApplyCallbackAsync(StorePaymentCallbackDTO input)
        {
            ArgumentNullException.ThrowIfNull(input);
            var result = new ResultArgs();
            try
            {
                byte[] hash = context.BodyHash.Length == StorePaymentLimits.BodyHashLength
                    ? context.BodyHash
                    : SHA256.HashData(Encoding.UTF8.GetBytes(string.Create(CultureInfo.InvariantCulture, $"{input.ProviderReference}|{input.PaymentId}|{input.PaymentStatusId}|{input.EventKey}|{input.Amount}")));
                var outcome = await repository.ApplyEventAsync(new StorePaymentEventDTO
                {
                    AttemptId = input.PaymentId,
                    GatewayReference = input.ProviderReference,
                    GatewayStatus = input.PaymentStatusId,
                    BodyHash = hash,
                    EventKey = input.EventKey,
                    Amount = input.Amount,
                    FailureCode = input.PaymentStatusId == (int)PaymentGatewayStatus.Rejected ? StorePaymentLimits.FailureCardDeclined : null
                });
                switch (outcome.Result)
                {
                    case 1:
                        (result.StatusCode, result.StatusMessage) = (ErrorCodes.Success, StorePaymentMessages.CallbackApplied);
                        break;
                    case 2:
                        (result.StatusCode, result.StatusMessage) = (ErrorCodes.Success, StorePaymentMessages.CallbackAlreadyReceived);
                        break;
                    case 3:
                        (result.StatusCode, result.StatusMessage) = (ErrorCodes.Success, StorePaymentMessages.CallbackIgnored);
                        break;
                    case (int)StoreSaveStatus.NotFound:
                        AppLogger.LogWarning(logger, null, StorePaymentLogMessages.CallbackUnknownPayment, input.PaymentId);
                        (result.StatusCode, result.StatusMessage) = (ErrorCodes.NotFound, StorePaymentMessages.PaymentNotFound);
                        break;
                    case (int)StorePaymentRefusal.AmountMismatch:
                        AppLogger.LogWarning(logger, null, StorePaymentLogMessages.CallbackRefusedByRule, input.PaymentId, outcome.Result);
                        (result.StatusCode, result.StatusMessage) = (ErrorCodes.UnprocessableEntity, StorePaymentMessages.AmountMismatch);
                        break;
                    case (int)StoreSaleStatus.KeyConflict:
                        AppLogger.LogWarning(logger, null, StorePaymentLogMessages.CallbackRefusedByRule, input.PaymentId, outcome.Result);
                        (result.StatusCode, result.StatusMessage) = (ErrorCodes.Conflict, StorePaymentMessages.CallbackRefused);
                        break;
                    default:
                        (result.StatusCode, result.StatusMessage) = (ErrorCodes.BadRequest, StorePaymentMessages.CallbackInvalid);
                        break;
                }

                if (outcome.Result == 1)
                {
                    if (outcome.MemberUserId is not null && outcome.ParishId is not null && outcome.OrderNumber is not null && (outcome.MarkedPaid || outcome.RefundId is not null))
                    {
                        bool duplicate = outcome.RefundId is not null && !outcome.MarkedPaid && !outcome.Revived && outcome.PaymentStatus is 2 or 3;
                        try
                        {
                            _ = await orderRepository.NotifyAsync(
                            [
                                new StoreOrderNotificationDTO
                                {
                                    ParishId = outcome.ParishId.Value,
                                    ToUserId = outcome.MemberUserId.Value,
                                    Title = outcome.MarkedPaid ? StorePaymentNotificationContents.PaidTitle : duplicate ? StorePaymentNotificationContents.DoublePaidTitle : StorePaymentNotificationContents.LatePaidTitle,
                                    Content = string.Format(CultureInfo.InvariantCulture, outcome.MarkedPaid ? StorePaymentNotificationContents.PaidText : duplicate ? StorePaymentNotificationContents.DoublePaidText : StorePaymentNotificationContents.LatePaidText, outcome.OrderNumber),
                                    LinkPath = StoreLimits.OrderNotificationLink
                                }
                            ]);
                        }
                        catch (Exception ex)
                        {
                            AppLogger.LogWarning(logger, ex, StorePaymentLogMessages.PaymentNotifyFailed, input.PaymentId);
                        }
                    }

                    if (outcome.RefundId is not null)
                    {
                        AppLogger.LogInformation(logger, null, StorePaymentLogMessages.CallbackRefundCreated, input.PaymentId, outcome.RefundId.Value);
                        _ = await refunds.SendRefundsAsync(new StorePaymentRefundLookupDTO { OrderId = outcome.OrderId, ParishId = outcome.ParishId });
                    }
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, StorePaymentLogMessages.CallbackFailed, input.PaymentId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        #endregion POST Methods
    }
}
