namespace CatholicConnect.Parish.Application.Services.StorePayment
{
    /// <summary>
    /// Business-logic implementation of IStorePaymentService for the Parish microservice.
    /// Service Responsibility:
    /// - Owns the ResultArgs responses of the member side of the online payment (feature 124, own order only): starts a payment (the attempt through the payment procedure, the hosted
    ///   page through IPaymentGateway, the page expiry or the start failure back through the procedure), answers the payment status and reads the signed return as a hint. The amount is
    ///   the stored order total; no order is paid here. Nothing about a card, a key, a page address or the member's contact values is logged.
    /// </summary>
    public class StorePaymentService(IStorePaymentRepository repository, IPaymentGateway gateway, IPaymentSignatureVerifier verifier, IOptions<MattMoneyGatewaySetting> mattMoney, UserContextData userContext, ILogger<StorePaymentService> logger): IStorePaymentService
    {
        #region GET Methods

        /// <summary>
        /// Returns the payment status of an order of the signed-in member.
        /// </summary>
        /// <remarks>
        /// Purpose: The poll of the return page and My Orders.
        /// Request Flow: StoreShopController.GetPaymentStatus() -> StorePaymentService.GetPaymentStatusAsync() -> IStorePaymentRepository.GetPaymentStatusAsync().
        /// Validation Details: StoreOrderIdDTOValidator ran before the action; the request must carry a user.
        /// Business Logic: Only the member's own order; no gateway data is answered.
        /// Repository Interaction: Calls IStorePaymentRepository.GetPaymentStatusAsync().
        /// Response Details: Success with the status; UnAuthorized; NotFound; InternalServerError (logged).
        /// </remarks>
        /// <param name="input">The order.</param>
        /// <returns>ResultArgs containing the status.</returns>
        public async Task<ResultArgs> GetPaymentStatusAsync(StoreOrderIdDTO input)
        {
            ArgumentNullException.ThrowIfNull(input);
            var result = new ResultArgs();
            try
            {
                if (userContext.UserId <= 0)
                {
                    result.StatusCode = ErrorCodes.UnAuthorized;
                    result.StatusMessage = ErrorMessages.UnAuthorized;
                }
                else
                {
                    var status = await repository.GetPaymentStatusAsync(new StorePaymentStatusDTO { OrderId = input.OrderId });
                    (result.StatusCode, result.StatusMessage) = status is null ? (ErrorCodes.NotFound, ErrorMessages.NoRecordFound) : (ErrorCodes.Success, ErrorMessages.DataRetrievedSuccessfully);
                    result.ResultData = status;
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, StorePaymentLogMessages.GetPaymentFailed, userContext.ParishId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        #endregion GET Methods

        #region POST Methods

        /// <summary>
        /// Starts the online payment of an order: creates the attempt and opens the provider's hosted page.
        /// </summary>
        /// <remarks>
        /// Purpose: The Pay Now button and the step after Place Order.
        /// Request Flow: StoreShopController.StartPayment() -> StorePaymentService.StartPaymentAsync() -> IStorePaymentRepository.StartAttemptAsync(), IPaymentGateway.StartCheckoutAsync(), IStorePaymentRepository.RecordStartAsync().
        /// Validation Details: StorePaymentStartDTOValidator ran before the action; the request must carry a user.
        /// Business Logic: The amount is the stored order total, never a request value; the same key answers the same attempt (a new page is opened for it while it is Created or Redirected); a provider refusal or failure records a start failure and answers 503 with a fixed message; the page address is returned once and never stored or logged.
        /// Repository Interaction: Calls IStorePaymentRepository.StartAttemptAsync() and RecordStartAsync(), and IPaymentGateway.StartCheckoutAsync().
        /// Response Details: Success with "Payment Started Successfully." and the page address; UnAuthorized; NotFound; Conflict (not awaiting payment); UnprocessableEntity (online payment off); 503 (provider); InternalServerError (logged).
        /// </remarks>
        /// <param name="input">The order and the key.</param>
        /// <returns>ResultArgs containing the page address.</returns>
        public async Task<ResultArgs> StartPaymentAsync(StorePaymentStartDTO input)
        {
            ArgumentNullException.ThrowIfNull(input);
            var result = new ResultArgs();
            try
            {
                if (userContext.UserId <= 0)
                {
                    result.StatusCode = ErrorCodes.UnAuthorized;
                    result.StatusMessage = ErrorMessages.UnAuthorized;
                }
                else
                {
                    var setting = mattMoney.Value;
                    var attempt = await repository.StartAttemptAsync(new StorePaymentAttemptStartDTO
                    {
                        OrderId = input.OrderId,
                        IdempotencyKey = input.IdempotencyKey,
                        EncryptionKey = string.IsNullOrEmpty(setting.OrgKeyEncryptionKey) ? null : setting.OrgKeyEncryptionKey
                    });
                    if (attempt.Result != (int)StoreSaveStatus.Done)
                    {
                        (result.StatusCode, result.StatusMessage) = StoreOrderService.MapRefusal(attempt.Result);
                    }
                    else if (attempt.Replayed && attempt.Status is not (StorePaymentLimits.AttemptStatusMin or StorePaymentLimits.AttemptStatusRedirected))
                    {
                        (result.StatusCode, result.StatusMessage) = (ErrorCodes.Conflict, StorePaymentMessages.NotAwaitingPayment);
                    }
                    else
                    {
                        var checkout = await gateway.StartCheckoutAsync(new PaymentCheckoutRequest
                        {
                            OrgKey = attempt.OrgKey ?? string.Empty,
                            PaymentId = attempt.AttemptId ?? 0,
                            PartnerUserId = userContext.UserId,
                            Amount = attempt.Amount ?? 0m,
                            Currency = attempt.Currency,
                            ReturnUrl = setting.ReturnUrl,
                            Email = attempt.MemberEmail,
                            FirstName = attempt.MemberFirstName,
                            LastName = attempt.MemberLastName
                        });
                        var record = new StorePaymentStartRecordDTO { AttemptId = attempt.AttemptId ?? 0 };
                        bool opened = checkout.Outcome == PaymentCheckoutOutcome.Opened && !string.IsNullOrEmpty(checkout.ProfileUrl);
                        if (opened)
                        {
                            record.PageExpiresAt = checkout.PageExpiresAt ?? DateTime.UtcNow.AddMinutes(PaymentLimits.HostedPageMinutes);
                        }
                        else
                        {
                            record.FailureCode = StorePaymentLimits.FailureProviderStartFailed;
                            AppLogger.LogWarning(logger, null, StorePaymentLogMessages.StartPaymentProviderFailed, record.AttemptId, checkout.Outcome);
                        }

                        var recorded = await repository.RecordStartAsync(record);
                        if (opened && recorded.Result == (int)StoreSaveStatus.Done)
                        {
                            result.ResultData = new StorePaymentCheckoutResult
                            {
                                RedirectUrl = checkout.ProfileUrl!,
                                AttemptId = record.AttemptId,
                                PaymentNumber = attempt.PaymentNumber ?? string.Empty,
                                OrderId = attempt.OrderId ?? input.OrderId,
                                PageExpiresAt = record.PageExpiresAt!.Value
                            };
                            (result.StatusCode, result.StatusMessage) = (ErrorCodes.Success, StorePaymentMessages.PaymentStarted);
                        }
                        else
                        {
                            (result.StatusCode, result.StatusMessage) = opened ? StoreOrderService.MapRefusal(recorded.Result) : (StatusCodes.Status503ServiceUnavailable, StorePaymentMessages.ProviderUnavailable);
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, StorePaymentLogMessages.SavePaymentFailed, userContext.ParishId, userContext.UserId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        /// <summary>
        /// Reads the signed return of the hosted page as a hint and answers the payment status from the server.
        /// </summary>
        /// <remarks>
        /// Purpose: The return page of the member app.
        /// Request Flow: StoreShopController.ConfirmReturn() -> StorePaymentService.ConfirmReturnAsync() -> IPaymentSignatureVerifier.VerifyReturn(), IStorePaymentRepository.GetPaymentStatusAsync().
        /// Validation Details: StorePaymentReturnDTOValidator ran before the action; the request must carry a user.
        /// Business Logic: The signature, its age (300 seconds) and the partner user (the caller) are checked; an amount in the return must equal the stored amount; nothing is stored and no order is ever marked paid here.
        /// Repository Interaction: Calls IStorePaymentRepository.GetPaymentStatusAsync().
        /// Response Details: Success with the status; BadRequest (the return is not valid); UnAuthorized; NotFound; UnprocessableEntity (amount); InternalServerError (logged).
        /// </remarks>
        /// <param name="input">The signed return.</param>
        /// <returns>ResultArgs containing the status.</returns>
        public async Task<ResultArgs> ConfirmReturnAsync(StorePaymentReturnDTO input)
        {
            ArgumentNullException.ThrowIfNull(input);
            var result = new ResultArgs();
            try
            {
                if (userContext.UserId <= 0)
                {
                    result.StatusCode = ErrorCodes.UnAuthorized;
                    result.StatusMessage = ErrorMessages.UnAuthorized;
                }
                else if (input.PartnerUserId != userContext.UserId || !verifier.VerifyReturn(new PaymentReturnData
                {
                    T = input.T,
                    PaymentId = input.PaymentId,
                    PartnerUserId = input.PartnerUserId,
                    MMUserId = input.MMUserId,
                    ResultCode = input.ResultCode,
                    RefId = input.RefId,
                    TotalAmount = input.TotalAmount,
                    Signature = input.Sig
                }))
                {
                    (result.StatusCode, result.StatusMessage) = (ErrorCodes.BadRequest, StorePaymentMessages.ReturnInvalid);
                }
                else
                {
                    var status = await repository.GetPaymentStatusAsync(new StorePaymentStatusDTO { OrderId = input.OrderId, AttemptId = input.PaymentId });
                    if (status is null)
                    {
                        (result.StatusCode, result.StatusMessage) = (ErrorCodes.NotFound, ErrorMessages.NoRecordFound);
                    }
                    else if (!string.IsNullOrEmpty(input.TotalAmount) && (!decimal.TryParse(input.TotalAmount, NumberStyles.Number, CultureInfo.InvariantCulture, out decimal total) || total != status.Amount))
                    {
                        (result.StatusCode, result.StatusMessage) = (ErrorCodes.UnprocessableEntity, StorePaymentMessages.AmountMismatch);
                    }
                    else
                    {
                        result.ResultData = status;
                        (result.StatusCode, result.StatusMessage) = (ErrorCodes.Success, StorePaymentMessages.ReturnChecked);
                    }
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, StorePaymentLogMessages.GetPaymentFailed, userContext.ParishId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        #endregion POST Methods
    }
}
