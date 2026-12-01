namespace CatholicConnect.Donor.Application.Services.Payment
{
    /// <summary>
    /// Business-logic implementation of IPaymentService for the Donor microservice.
    /// Service Responsibility:
    /// - The void and the full refund of a Donor Admin (owner 2026-11-30: full amount only), scoped to the Admin's organisation, with every attempt
    ///   recorded; and the webhook of MattMoney (contract v3 section 4). MattMoney forwards the processor's update unchanged and unsigned, so a
    ///   webhook is accepted only with the secret key PaymentGateway:WebhookPathKey (query string key) and only when its Custom1 is the OrgKey of the payment's
    ///   organisation; both compared in fixed time. The body (payer details, OrgKey, processor key) is never stored or logged.
    /// </summary>
    public class PaymentService(IPaymentRepository repository, IPaymentProviderRepository providers, IPaymentGateway gateway, IOptions<PaymentGatewaySetting> gatewayOptions, IOptions<MattMoneySetting> mattMoney, ILogger<PaymentService> logger): IPaymentService
    {
        #region GET Methods

        /// <summary>
        /// Tells the Admin whether a donation of the organisation can be voided or refunded.
        /// </summary>
        /// <remarks>
        /// Purpose: The Void / Refund action of the Admin donation history reads it before it offers the buttons.
        /// Request Flow: PaymentController.GetReversal() -> PaymentService.GetReversalAsync() -> IPaymentRepository.GetReversalSourceAsync().
        /// Validation Details: PaymentReversalKeyDTOValidator ran before the action.
        /// Business Logic: Not a donation of the Admin's organisation paid through a saved method (cash, cheque, legacy) -> NotFound "No Record
        /// Found."; else Success with IsPending (a void or refund is in progress), CanVoid (not reversed, not in progress; New, Processing or
        /// Funded) and CanRefund (not reversed, not in progress; Funded), as ReverseAsync decides. The token and MattMoney's references are never answered. An exception is InternalServerError (logged).
        /// Repository Interaction: Donor.usp_PaymentRefund_Manage ActionId 1.
        /// Response Details: ResultArgs with the PaymentReversalStateResult.
        /// </remarks>
        /// <param name="key">The donation.</param>
        /// <returns>ResultArgs with the state.</returns>
        public async Task<ResultArgs> GetReversalAsync(PaymentReversalKeyDTO key)
        {
            ArgumentNullException.ThrowIfNull(key);
            var result = new ResultArgs();
            try
            {
                var source = await repository.GetReversalSourceAsync(key);
                if (source is null)
                {
                    result.StatusCode = ErrorCodes.NotFound;
                    result.StatusMessage = ErrorMessages.NoRecordFound;
                    return result;
                }

                var status = (PaymentStatus)source.PaymentStatusId;
                result.ResultData = new PaymentReversalStateResult { DonationId = source.DonationId, Amount = source.Amount, PaymentStatusId = source.PaymentStatusId, MethodType = source.MethodType, HasReversal = source.HasReversal, IsPending = source.IsPending, CanVoid = !source.HasReversal && !source.IsPending && status is PaymentStatus.New or PaymentStatus.Processing or PaymentStatus.Funded, CanRefund = !source.HasReversal && !source.IsPending && status == PaymentStatus.Funded };
                result.StatusCode = ErrorCodes.Success;
                result.StatusMessage = ErrorMessages.Success;
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, DonorLogMessages.PaymentReversalFailed, 0, key.DonationId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        #endregion GET Methods

        #region POST Methods

        /// <summary>
        /// Voids or refunds, in full, a donation of the signed-in Admin's organisation.
        /// </summary>
        /// <remarks>
        /// Purpose: Void (before settlement) and Refund (after settlement) on the Admin donation list (contract v3 section 3).
        /// Request Flow: PaymentController.Void() / Refund() -> PaymentService.ReverseAsync() -> IPaymentRepository.GetReversalSourceAsync() ->
        /// IPaymentRepository.ClaimReversalAsync() -> IPaymentGateway.ReverseAsync() -> IPaymentRepository.RecordReversalAsync().
        /// Validation Details: PaymentReversalKeyDTOValidator ran before the action.
        /// Business Logic: (1) Not a donation of the Admin's organisation paid through a saved method -> NotFound "No Record Found."; already voided
        /// or refunded -> Conflict "This Payment Has Already Been Voided Or Refunded."; a void or refund in progress -> Conflict "A Void Or Refund
        /// Of This Payment Is Already In Progress."; a void of a donation that is not New, Processing or Funded, or a refund of one that is not
        /// Funded -> UnprocessableEntity "This Payment Cannot Be Voided Or Refunded.". (2) The donation is claimed under a row lock (script 068),
        /// which repeats those checks atomically, so a double click, a second tab or a second Admin never reaches MattMoney twice: only the request
        /// holding the claim goes on, the others get the same answers as in (1). (3) MattMoney is asked for the full amount and its answer
        /// completes the claimed attempt whatever it said: done -> Success "The Payment Has Been Voided." / "The Payment Has Been Refunded." (the
        /// donation is Cancelled / Reversal); refused -> UnprocessableEntity "The Payment Provider Did Not Accept The Request." with MattMoney's
        /// message (for example "This transaction is eligible for Refund, not Void."). MattMoney unreachable, answering an HTTP error or
        /// rate-limiting (HttpRequestException) -> 503 "The Payment Provider Is Not Available. Please Try Again Later." (logged); another exception
        /// -> InternalServerError (logged). After an exception the claim stays until PaymentLimits.ReversalClaimExpiryMinutes, because MattMoney may
        /// have done the reversal (a timeout): its webhook settles the donation meanwhile, and a later retry is refused by MattMoney if it was done.
        /// Repository Interaction: Donor.usp_PaymentRefund_Manage ActionIds 1, 3 and 2.
        /// Response Details: ResultArgs with the PaymentReversalResult (status after the attempt and MattMoney's message).
        /// </remarks>
        /// <param name="key">The donation.</param>
        /// <param name="kind">PaymentLimits.ReversalVoid or PaymentLimits.ReversalRefund.</param>
        /// <returns>ResultArgs with the outcome.</returns>
        public async Task<ResultArgs> ReverseAsync(PaymentReversalKeyDTO key, int kind)
        {
            ArgumentNullException.ThrowIfNull(key);
            var result = new ResultArgs();
            try
            {
                var source = await repository.GetReversalSourceAsync(key);
                if (source is null)
                {
                    result.StatusCode = ErrorCodes.NotFound;
                    result.StatusMessage = ErrorMessages.NoRecordFound;
                    return result;
                }

                if (source.HasReversal)
                {
                    result.StatusCode = ErrorCodes.Conflict;
                    result.StatusMessage = DonorMessages.PaymentAlreadyReversed;
                    return result;
                }

                if (source.IsPending)
                {
                    result.StatusCode = ErrorCodes.Conflict;
                    result.StatusMessage = DonorMessages.PaymentReversalInProgress;
                    return result;
                }

                var status = (PaymentStatus)source.PaymentStatusId;
                bool allowed = kind == PaymentLimits.ReversalVoid ? status is PaymentStatus.New or PaymentStatus.Processing or PaymentStatus.Funded : status == PaymentStatus.Funded;
                if (!allowed)
                {
                    result.StatusCode = ErrorCodes.UnprocessableEntity;
                    result.StatusMessage = DonorMessages.PaymentNotReversible;
                    return result;
                }

                var claim = await repository.ClaimReversalAsync(new PaymentReversalClaimDTO { DonationId = source.DonationId, Kind = kind });
                switch ((GivingOutcome)claim.Outcome)
                {
                    case GivingOutcome.Done:
                        break;
                    case GivingOutcome.NotFound:
                        result.StatusCode = ErrorCodes.NotFound;
                        result.StatusMessage = ErrorMessages.NoRecordFound;
                        return result;
                    case GivingOutcome.Duplicate:
                        result.StatusCode = ErrorCodes.Conflict;
                        result.StatusMessage = DonorMessages.PaymentReversalInProgress;
                        return result;
                    case GivingOutcome.InvalidState:
                    case GivingOutcome.InvalidReference:
                    default:
                        result.StatusCode = ErrorCodes.UnprocessableEntity;
                        result.StatusMessage = DonorMessages.PaymentNotReversible;
                        return result;
                }

                var answer = await gateway.ReverseAsync(new PaymentReversalRequestDTO { Kind = kind, Source = source });
                var recorded = await repository.RecordReversalAsync(new PaymentReversalSaveDTO { RefundId = claim.RefundId, ProviderReference = answer.ProviderReference, ProviderFuzeId = answer.ProviderFuzeId, StatusCode = answer.StatusCode, StatusMessage = answer.StatusMessage });
                recorded.ProviderMessage = answer.StatusMessage;
                result.ResultData = recorded;
                if (answer.StatusCode != PaymentLimits.ResultCodeApproved)
                {
                    result.StatusCode = ErrorCodes.UnprocessableEntity;
                    result.StatusMessage = DonorMessages.PaymentReversalRefused;
                    return result;
                }

                result.StatusCode = ErrorCodes.Success;
                result.StatusMessage = kind == PaymentLimits.ReversalVoid ? DonorMessages.PaymentVoided : DonorMessages.PaymentRefunded;
            }
            catch (HttpRequestException ex)
            {
                AppLogger.LogError(logger, ex, DonorLogMessages.PaymentReversalFailed, kind, key.DonationId);
                result.StatusCode = DonorErrorCodes.ServiceUnavailable;
                result.StatusMessage = DonorMessages.PaymentProviderUnavailable;
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, DonorLogMessages.PaymentReversalFailed, kind, key.DonationId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        /// <summary>
        /// Applies one status update MattMoney forwarded to the webhook.
        /// </summary>
        /// <remarks>
        /// Purpose: Settlement, returns, reversals, disputes, voids and refunds of Donor's payments (contract v3 section 4).
        /// Request Flow: MattMoney POST -> PaymentController.Webhook() -> PaymentService.ApplyWebhookAsync() -> IPaymentRepository.FindByReferenceAsync() ->
        /// IPaymentProviderRepository.GetOrganizationKeyAsync() -> IPaymentRepository.ApplyWebhookAsync().
        /// Validation Details: (1) The key (query string) must equal PaymentGateway:WebhookPathKey (at least 32 characters, fixed-time) -> else NotFound
        /// "No Record Found." (not logged: an anonymous flood must not fill the logs). (2) TransRefID is required -> else UnprocessableEntity "Payment Status Ignored." (not sent again). (3) An unknown
        /// reference -> 503 "The Payment Is Not Known Yet." (MattMoney sends it again: the sale's answer may still be being stored). (4) Custom1 must
        /// equal the OrgKey of the payment's organisation (fixed-time) -> else Forbidden "You Do Not Have Permission To Perform This Action." (logged; never applied).
        /// Business Logic: The fields are read tolerantly (numbers or strings, missing or empty). The status: a reference of a void -> Cancelled (4), of a
        /// refund -> Reversal (5), unless the update reports it declined (Decline_Reason / Decline_Code, or ACH status Rejected): then ignored; for the sale: Transaction_Type 3 Void -> 4, 2 Refund -> 5, 5 Return -> Rejected (2), 1 Sale -> a card
        /// (Transaction_Data_Type 0) Rejected with Decline_Reason when declined, else Funded (3); a bank debit Disputed (6) with a dispute, Reversal
        /// (5) with a reversal date, else ACH_Transaction_Status 0 to 6 one to one and 7 (On reserve) as Processing (1). Anything else -> Success
        /// "Payment Status Ignored.". The procedure applies it once per reference and status: Done -> Success "Payment Status Updated.";
        /// Duplicate -> Success "Payment Status Already Received."; a move the transitions refuse -> Success "Payment Status Ignored."; NotFound ->
        /// 503. An exception -> 503 "Internal Server Error." (logged with the reference only), so MattMoney sends it again.
        /// Repository Interaction: Donor.usp_Payment_Manage ActionIds 4 and 2, Donor.usp_PaymentProvider_Manage ActionId 1.
        /// Response Details: ResultArgs with the PaymentApplyResult on Success.
        /// </remarks>
        /// <param name="pathKey">The secret key of the webhook URL (query string key).</param>
        /// <param name="body">The update as MattMoney forwarded it (Payroc's field names).</param>
        /// <returns>ResultArgs with the outcome.</returns>
        public async Task<ResultArgs> ApplyWebhookAsync(string? pathKey, JsonElement body)
        {
            var result = new ResultArgs();
            string expected = gatewayOptions.Value.WebhookPathKey;
            if (string.IsNullOrEmpty(expected) || expected.Length < PaymentLimits.WebhookPathKeyMinLength || pathKey is null || !CryptographicOperations.FixedTimeEquals(Encoding.UTF8.GetBytes(pathKey), Encoding.UTF8.GetBytes(expected)))
            {
                result.StatusCode = ErrorCodes.NotFound;
                result.StatusMessage = ErrorMessages.NoRecordFound;
                return result;
            }

            var fields = body.ValueKind == JsonValueKind.Object ? body.EnumerateObject().GroupBy(field => field.Name, StringComparer.OrdinalIgnoreCase).ToDictionary(group => group.Key, group => group.First().Value.ValueKind is JsonValueKind.Null or JsonValueKind.Undefined ? string.Empty : group.First().Value.ToString().Trim(), StringComparer.OrdinalIgnoreCase) : new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
            string reference = fields.GetValueOrDefault("TransRefID") ?? string.Empty;
            if (reference.Length is 0 or > PaymentLimits.ProviderReferenceMaxLength)
            {
                result.StatusCode = ErrorCodes.UnprocessableEntity;
                result.StatusMessage = DonorMessages.PaymentStatusIgnored;
                return result;
            }

            try
            {
                var payment = await repository.FindByReferenceAsync(reference);
                if (payment is null)
                {
                    AppLogger.LogWarning(logger, null, DonorLogMessages.PaymentWebhookUnknown, reference);
                    result.StatusCode = DonorErrorCodes.ServiceUnavailable;
                    result.StatusMessage = DonorMessages.PaymentNotKnownYet;
                    return result;
                }

                var key = await providers.GetOrganizationKeyAsync(new PaymentOrganizationKeyQueryDTO { OrganizationId = payment.OrganizationId, EncryptionKey = mattMoney.Value.OrgKeyEncryptionKey });
                string custom1 = fields.GetValueOrDefault("Custom1") ?? string.Empty;
                if (key is null || string.IsNullOrEmpty(key.OrgKey) || !CryptographicOperations.FixedTimeEquals(Encoding.UTF8.GetBytes(custom1), Encoding.UTF8.GetBytes(key.OrgKey)))
                {
                    AppLogger.LogWarning(logger, null, DonorLogMessages.PaymentWebhookKeyRefused, reference, payment.OrganizationId);
                    result.StatusCode = ErrorCodes.Forbidden;
                    result.StatusMessage = ErrorMessages.Forbidden;
                    return result;
                }

                int transactionType = ConversionHelper.ToInt32(fields.GetValueOrDefault("Transaction_Type"));
                bool isCard = ConversionHelper.ToInt32(fields.GetValueOrDefault("Transaction_Data_Type")) == 0;
                string declined = fields.GetValueOrDefault("Decline_Reason") is { Length: > 0 } reason ? reason : fields.GetValueOrDefault("Decline_Code") ?? string.Empty;
                string achStatus = fields.GetValueOrDefault("ACH_Transaction_Status") ?? string.Empty;
                bool disputed = !string.IsNullOrEmpty(fields.GetValueOrDefault("ACH_Dispute_Code")) || !string.IsNullOrEmpty(fields.GetValueOrDefault("ACH_Dispute_Date"));
                bool reversed = !string.IsNullOrEmpty(fields.GetValueOrDefault("ACH_Reversal_Date"));
                int achValue = ConversionHelper.ToInt32(achStatus);
                PaymentStatus? next = payment.Kind switch
                {
                    PaymentLimits.ReversalVoid => declined.Length > 0 || (achStatus.Length > 0 && achValue == (int)PaymentStatus.Rejected) ? null : PaymentStatus.Cancelled,
                    PaymentLimits.ReversalRefund => declined.Length > 0 || (achStatus.Length > 0 && achValue == (int)PaymentStatus.Rejected) ? null : PaymentStatus.Reversal,
                    _ => transactionType switch
                    {
                        (int)WebhookTransactionType.Void => PaymentStatus.Cancelled,
                        (int)WebhookTransactionType.Refund => PaymentStatus.Reversal,
                        (int)WebhookTransactionType.Return => PaymentStatus.Rejected,
                        (int)WebhookTransactionType.Sale when isCard => declined.Length > 0 ? PaymentStatus.Rejected : PaymentStatus.Funded,
                        (int)WebhookTransactionType.Sale when disputed => PaymentStatus.Disputed,
                        (int)WebhookTransactionType.Sale when reversed => PaymentStatus.Reversal,
                        (int)WebhookTransactionType.Sale when achStatus.Length > 0 && achValue == (int)PaymentStatus.Pending => PaymentStatus.Processing,
                        (int)WebhookTransactionType.Sale when achStatus.Length > 0 && achValue >= (int)PaymentStatus.New && achValue <= (int)PaymentStatus.Disputed => (PaymentStatus)achValue,
                        _ => null
                    }
                };
                if (next is null)
                {
                    result.StatusCode = ErrorCodes.Success;
                    result.StatusMessage = DonorMessages.PaymentStatusIgnored;
                    return result;
                }

                string failed = declined.Length > 0 ? declined : fields.GetValueOrDefault("ACH_Reject_Reason_1") ?? string.Empty;
                var applied = await repository.ApplyWebhookAsync(new PaymentStatusDTO { ProviderReference = reference, PaymentStatusId = (int)next.Value, FailedReason = next == PaymentStatus.Rejected ? (failed.Length > 0 ? (failed.Length > PaymentLimits.FailedReasonMaxLength ? failed[..PaymentLimits.FailedReasonMaxLength] : failed) : DonorMessages.PaymentDeclinedReason) : null });
                switch ((GivingOutcome)applied.Outcome)
                {
                    case GivingOutcome.Done:
                        result.ResultData = applied;
                        result.StatusCode = ErrorCodes.Success;
                        result.StatusMessage = DonorMessages.PaymentStatusUpdated;
                        break;
                    case GivingOutcome.Duplicate:
                        result.ResultData = applied;
                        result.StatusCode = ErrorCodes.Success;
                        result.StatusMessage = DonorMessages.PaymentStatusAlreadyReceived;
                        break;
                    case GivingOutcome.InvalidState:
                        result.ResultData = applied;
                        result.StatusCode = ErrorCodes.Success;
                        result.StatusMessage = DonorMessages.PaymentStatusIgnored;
                        break;
                    case GivingOutcome.NotFound:
                    case GivingOutcome.InvalidReference:
                    default:
                        result.StatusCode = DonorErrorCodes.ServiceUnavailable;
                        result.StatusMessage = DonorMessages.PaymentNotKnownYet;
                        break;
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, DonorLogMessages.PaymentWebhookFailed, reference);
                result.StatusCode = DonorErrorCodes.ServiceUnavailable;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        #endregion POST Methods
    }
}
