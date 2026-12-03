namespace CatholicConnect.Parish.Application.Services.StorePayment
{
    /// <summary>
    /// Business-logic implementation of IStorePaymentWebhookService for the Parish microservice.
    /// Service Responsibility:
    /// - Receives MattMoney's unsigned webhook (its controls are the secret path key and the Organization Key the webhook carries), finds the payment attempt by MattMoney's transaction
    ///   reference, maps the transaction type and the ACH status to a gateway status and applies it once through IStorePaymentCallbackService, which is idempotent, checks the amount against the
    ///   stored one, tells the member and sends the automatic refund a double or late payment creates. No key, reference body, decline text or bank detail is ever logged or answered.
    /// </summary>
    public class StorePaymentWebhookService(IStorePaymentRepository repository, IStorePaymentCallbackService callbacks, IOptions<StorePaymentWebhookSetting> webhook, IOptions<MattMoneyGatewaySetting> mattMoney, ILogger<StorePaymentWebhookService> logger): IStorePaymentWebhookService
    {
        #region POST Methods

        /// <summary>
        /// Applies a webhook of MattMoney.
        /// </summary>
        /// <remarks>
        /// Purpose: Settle a bank debit (and follow a void, a refund, a return or a dispute) of an online order payment.
        /// Request Flow: StorePaymentWebhookController.Webhook() -> StorePaymentWebhookService.ApplyWebhookAsync() -> IStorePaymentRepository.FindByReferenceAsync(), GetProviderKeysAsync(), IStorePaymentCallbackService.ApplyCallbackAsync().
        /// Validation Details: The path key is compared in fixed time; the body is read as a flat set of fields.
        /// Business Logic: A wrong or missing path key answers 404; the attempt is found by TransRefID and must belong to the parish whose Organization Key the webhook carries in Custom1; the transaction type and the ACH status are mapped to a gateway status and applied once through the callback service; an unknown reference answers 503 so MattMoney tries again; a status the store does not act on answers 200.
        /// Repository Interaction: Calls IStorePaymentRepository.FindByReferenceAsync() and GetProviderKeysAsync(), and IStorePaymentCallbackService.ApplyCallbackAsync().
        /// Response Details: Success; NotFound; Forbidden; UnprocessableEntity (no reference); 503 (not known yet, or a failure, logged).
        /// </remarks>
        /// <param name="pathKey">The key of the webhook URL.</param>
        /// <param name="body">The webhook body.</param>
        /// <returns>ResultArgs with the outcome.</returns>
        public async Task<ResultArgs> ApplyWebhookAsync(string? pathKey, JsonElement body)
        {
            var result = new ResultArgs();
            string expected = webhook.Value.WebhookPathKey;
            if (expected.Length < StorePaymentWebhookSetting.PathKeyMinLength || pathKey is null || !CryptographicOperations.FixedTimeEquals(Encoding.UTF8.GetBytes(pathKey), Encoding.UTF8.GetBytes(expected)))
            {
                result.StatusCode = ErrorCodes.NotFound;
                result.StatusMessage = ErrorMessages.NoRecordFound;
                return result;
            }

            var fields = body.ValueKind == JsonValueKind.Object ? body.EnumerateObject().GroupBy(field => field.Name, StringComparer.OrdinalIgnoreCase).ToDictionary(group => group.Key, group => group.First().Value.ValueKind is JsonValueKind.Null or JsonValueKind.Undefined ? string.Empty : group.First().Value.ToString().Trim(), StringComparer.OrdinalIgnoreCase) : new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
            string reference = fields.GetValueOrDefault("TransRefID") ?? string.Empty;
            if (reference.Length is 0 or > StorePaymentLimits.GatewayReferenceMaxLength)
            {
                result.StatusCode = ErrorCodes.UnprocessableEntity;
                result.StatusMessage = StorePaymentMessages.WebhookIgnored;
                return result;
            }

            try
            {
                var attempts = await repository.FindByReferenceAsync(new StorePaymentReferenceDTO { GatewayReference = reference });
                string custom1 = fields.GetValueOrDefault("Custom1") ?? string.Empty;
                StorePaymentReferenceResult? attempt = null;
                foreach (var candidate in attempts)
                {
                    var keys = await repository.GetProviderKeysAsync(new StorePaymentKeyQueryDTO { ParishId = candidate.ParishId, EncryptionKey = mattMoney.Value.OrgKeyEncryptionKey });
                    if (keys is not null && !string.IsNullOrEmpty(keys.OrgKey) && CryptographicOperations.FixedTimeEquals(Encoding.UTF8.GetBytes(custom1), Encoding.UTF8.GetBytes(keys.OrgKey)))
                    {
                        attempt = candidate;
                        break;
                    }
                }

                if (attempts.Count == 0)
                {
                    AppLogger.LogWarning(logger, null, StorePaymentLogMessages.WebhookUnknown, reference);
                    (result.StatusCode, result.StatusMessage) = (StatusCodes.Status503ServiceUnavailable, StorePaymentMessages.WebhookNotKnownYet);
                }
                else if (attempt is null)
                {
                    AppLogger.LogWarning(logger, null, StorePaymentLogMessages.WebhookKeyRefused, reference);
                    (result.StatusCode, result.StatusMessage) = (ErrorCodes.Forbidden, ErrorMessages.Forbidden);
                }
                else
                {
                    int transactionType = ConversionHelper.ToInt32(fields.GetValueOrDefault("Transaction_Type"));
                    bool isCard = ConversionHelper.ToInt32(fields.GetValueOrDefault("Transaction_Data_Type")) == 0;
                    string declined = fields.GetValueOrDefault("Decline_Reason") is { Length: > 0 } reason ? reason : fields.GetValueOrDefault("Decline_Code") ?? string.Empty;
                    string achStatus = fields.GetValueOrDefault("ACH_Transaction_Status") ?? string.Empty;
                    bool disputed = !string.IsNullOrEmpty(fields.GetValueOrDefault("ACH_Dispute_Code")) || !string.IsNullOrEmpty(fields.GetValueOrDefault("ACH_Dispute_Date"));
                    bool reversed = !string.IsNullOrEmpty(fields.GetValueOrDefault("ACH_Reversal_Date"));
                    int achValue = ConversionHelper.ToInt32(achStatus);
                    PaymentGatewayStatus? next = transactionType switch
                    {
                        (int)StoreWebhookTransactionType.Void => PaymentGatewayStatus.Cancelled,
                        (int)StoreWebhookTransactionType.Refund => PaymentGatewayStatus.Reversal,
                        (int)StoreWebhookTransactionType.Return => PaymentGatewayStatus.Rejected,
                        (int)StoreWebhookTransactionType.Sale when isCard => declined.Length > 0 ? PaymentGatewayStatus.Rejected : PaymentGatewayStatus.Funded,
                        (int)StoreWebhookTransactionType.Sale when disputed => PaymentGatewayStatus.Disputed,
                        (int)StoreWebhookTransactionType.Sale when reversed => PaymentGatewayStatus.Reversal,
                        (int)StoreWebhookTransactionType.Sale when achStatus.Length > 0 && achValue == (int)PaymentGatewayStatus.Pending => PaymentGatewayStatus.Processing,
                        (int)StoreWebhookTransactionType.Sale when achStatus.Length > 0 && achValue >= (int)PaymentGatewayStatus.New && achValue <= (int)PaymentGatewayStatus.Disputed => (PaymentGatewayStatus)achValue,
                        _ => null
                    };
                    if (next is null)
                    {
                        (result.StatusCode, result.StatusMessage) = (ErrorCodes.Success, StorePaymentMessages.WebhookIgnored);
                    }
                    else
                    {
                        result = await callbacks.ApplyCallbackAsync(new StorePaymentCallbackDTO
                        {
                            ProviderReference = reference,
                            PaymentId = attempt.AttemptId,
                            PaymentStatusId = (int)next.Value,
                            Amount = next == PaymentGatewayStatus.Funded ? attempt.Amount : null
                        });
                    }
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, StorePaymentLogMessages.WebhookFailed, reference);
                (result.StatusCode, result.StatusMessage) = (StatusCodes.Status503ServiceUnavailable, ErrorMessages.InternalServerError);
            }

            return result;
        }

        #endregion POST Methods
    }
}
