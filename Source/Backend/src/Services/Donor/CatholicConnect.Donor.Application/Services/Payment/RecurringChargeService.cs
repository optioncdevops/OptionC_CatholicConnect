namespace CatholicConnect.Donor.Application.Services.Payment
{
    /// <summary>
    /// Business-logic implementation of IRecurringChargeService for the Donor microservice (phase 9, contract v3 section 2).
    /// Service Responsibility:
    /// - One run of the daily job: claims the due automatic instalments in batches (Donor.usp_Payment_Manage ActionId 3), charges each to the
    ///   donor's Primary method of the organisation through IPaymentGateway.ChargeAsync (one call per instalment, a pause between two), and applies
    ///   each answer (ActionId 1). A decline is Rejected with no retry (as MattMoney's own auto-withdrawal). MattMoney's sale is not idempotent per
    ///   donation, so a call that failed (the charge may or may not have happened) moves the instalment to New, which is never claimed again: an
    ///   Admin reconciles it, and a second charge is impossible.
    /// </summary>
    public class RecurringChargeService(IPaymentRepository payments, IPaymentMethodRepository methods, IPaymentGateway gateway, IOptions<RecurringChargeSetting> options, TimeProvider clock, ILogger<RecurringChargeService> logger): IRecurringChargeService
    {
        #region POST Methods

        /// <summary>
        /// Charges the due automatic instalments once, one MattMoney call per instalment.
        /// </summary>
        /// <remarks>
        /// Purpose: The scheduled and recurring instalments are charged on their day without the donor (legacy MMAutoPayment from the MattMoney
        /// scheduler; Donor.FetchDonationForAutowithdrawal was never used).
        /// Request Flow: RecurringChargeJob -> RecurringChargeService.ChargeDueInstalmentsAsync() -> IPaymentRepository.ClaimDueInstalmentsAsync()
        /// -> IPaymentMethodRepository.GetPrimaryAsync() -> IPaymentGateway.ChargeAsync() -> IPaymentRepository.ApplyResultAsync() per instalment.
        /// Validation Details: None; RecurringCharge settings bound the run.
        /// Business Logic: Today is the server's local date; instalments due from Today - MaxDaysOverdue to Today are claimed, BatchSize at a time,
        /// at most MaxBatchesPerRun claims. Each claimed instalment is charged once to the donor's Primary method of the organisation (none any more
        /// -> Rejected "Add A Payment Method Before Paying.") and its answer applied; Done counts as charged. A charge call that throws moves the
        /// instalment to New (counted as failed): it may have been charged, so it is never charged again by the job. Any other outcome or exception
        /// of that instalment counts as failed and is logged with the donation id only (the run goes on). A pause of PauseMilliseconds follows every
        /// charge. Cancellation stops between two instalments. An exception of a claim ends the run: InternalServerError (logged).
        /// Repository Interaction: Calls IPaymentRepository.ClaimDueInstalmentsAsync() (Donor.usp_Payment_Manage ActionId 3), ApplyResultAsync()
        /// (ActionId 1) and IPaymentMethodRepository.GetPrimaryAsync() (Donor.usp_PaymentMethod_Manage ActionId 6).
        /// Response Details: Success "Success" with the RecurringChargeResult, or InternalServerError.
        /// </remarks>
        /// <param name="cancellationToken">Stops the run between two instalments.</param>
        /// <returns>ResultArgs with the counts.</returns>
        public async Task<ResultArgs> ChargeDueInstalmentsAsync(CancellationToken cancellationToken = default)
        {
            var result = new ResultArgs();
            var summary = new RecurringChargeResult();
            var setting = options.Value;
            try
            {
                var today = clock.GetLocalNow().Date;
                for (int batch = 0; batch < setting.MaxBatchesPerRun && !cancellationToken.IsCancellationRequested; batch++)
                {
                    var due = await payments.ClaimDueInstalmentsAsync(new RecurringChargeQueryDTO { Today = today, EarliestDate = today.AddDays(-setting.MaxDaysOverdue), BatchSize = setting.BatchSize });
                    if (due.Count == 0)
                    {
                        break;
                    }

                    summary.Claimed += due.Count;
                    foreach (var instalment in due)
                    {
                        if (cancellationToken.IsCancellationRequested)
                        {
                            break;
                        }

                        try
                        {
                            var method = await methods.GetPrimaryAsync(new PaymentMethodPrimaryQueryDTO { DonorId = instalment.DonorId, OrganizationId = instalment.OrganizationId });
                            PaymentGatewayResult payment;
                            try
                            {
                                payment = method is null
                                    ? new PaymentGatewayResult { PaymentStatusId = (int)PaymentStatus.Rejected, FailedReason = DonorMessages.PaymentMethodRequired }
                                    : await gateway.ChargeAsync(new PaymentChargeDTO { DonationId = instalment.DonationId, Amount = instalment.Amount, OrganizationId = instalment.OrganizationId, Method = method }, cancellationToken);
                            }
                            catch (Exception ex) when (ex is not OperationCanceledException || !cancellationToken.IsCancellationRequested)
                            {
                                AppLogger.LogError(logger, ex, DonorLogMessages.RecurringChargeItemFailed, instalment.DonationId);
                                payment = new PaymentGatewayResult { PaymentStatusId = (int)PaymentStatus.New };
                            }

                            var applied = await payments.ApplyResultAsync(new PaymentApplyDTO { DonationId = instalment.DonationId, PaymentStatusId = payment.PaymentStatusId, ProviderReference = payment.ProviderReference, ProviderFuzeId = payment.ProviderFuzeId, PaymentMethodId = method?.PaymentMethodId, FailedReason = payment.FailedReason });
                            if (applied.Outcome == (int)GivingOutcome.Done && payment.PaymentStatusId != (int)PaymentStatus.New)
                            {
                                summary.Charged++;
                            }
                            else if (applied.Outcome == (int)GivingOutcome.Done)
                            {
                                summary.Failed++;
                            }
                            else
                            {
                                summary.Failed++;
                                AppLogger.LogError(logger, null, DonorLogMessages.PaymentApplyRefused, instalment.DonationId, applied.Outcome);
                            }
                        }
                        catch (Exception ex) when (ex is not OperationCanceledException || !cancellationToken.IsCancellationRequested)
                        {
                            summary.Failed++;
                            AppLogger.LogError(logger, ex, DonorLogMessages.RecurringChargeItemFailed, instalment.DonationId);
                        }

                        if (setting.PauseMilliseconds > 0 && !cancellationToken.IsCancellationRequested)
                        {
                            await Task.Delay(TimeSpan.FromMilliseconds(setting.PauseMilliseconds), clock, CancellationToken.None);
                        }
                    }
                }

                AppLogger.LogInformation(logger, null, DonorLogMessages.RecurringChargeRun, summary.Claimed, summary.Charged, summary.Failed);
                result.ResultData = summary;
                result.StatusCode = ErrorCodes.Success;
                result.StatusMessage = ErrorMessages.Success;
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, DonorLogMessages.RecurringChargeRunFailed);
                result.ResultData = summary;
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        #endregion POST Methods
    }
}
