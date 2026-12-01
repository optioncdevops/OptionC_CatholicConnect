namespace CatholicConnect.Donor.Application.Services.Giving
{
    /// <summary>
    /// Business-logic implementation of IGivingService for the Donor microservice.
    /// Service Responsibility:
    /// - Reads the Make Donation form and sets CanPay through IPaymentGateway (the set-up of the organisation given to, not the token's, legacy
    ///   defect 14); the set-up itself never leaves the server.
    /// - Saves a donation in the flow of PHASE.md 2.1: the target and the payment set-up are checked, the donation is saved Pending in one
    ///   transaction, a one-time donation is charged to the chosen or new payment method (IPaymentMethodService.ResolveAsync) through IPaymentGateway.ChargeAsync and the answer applied through
    ///   IPaymentRepository.ApplyResultAsync (Funded, or Rejected with its reason); the instalments of a schedule stay Pending, nothing charges
    ///   them until the MattMoney step. The donor is always the token's user; a failure is never reported as saved.
    /// </summary>
    public class GivingService(IGivingRepository repository, IPaymentRepository payments, IPaymentGateway gateway, IPaymentMethodService paymentMethods, UserContextData userContext, ILogger<GivingService> logger): IGivingService
    {
        #region GET Methods

        /// <summary>
        /// Returns the Make Donation form of an event or an organisation of the caller.
        /// </summary>
        /// <remarks>
        /// Purpose: The page header, Pay enabled or not, the joined groups and the categories (legacy get-event-info and GetDetailsforDonation; the
        /// read wrote IsDMSAccess, defect 19, and read the set-up of the token's organisation, defect 14).
        /// Request Flow: GivingController.GetDonationForm() -> GivingService.GetDonationFormAsync() -> IGivingRepository.GetFormAsync().
        /// Validation Details: DonationTargetDTOValidator ran before the action.
        /// Business Logic: An event that is not a fund-raising, not-deleted event of one of the caller's organisations, or an organisation that is
        /// not one of his, is NotFound; CanPay = IPaymentGateway.CanPay(set-up of the organisation given to and the donor's account).
        /// Repository Interaction: Calls IGivingRepository.GetFormAsync() (Donor.usp_Giving_Manage ActionId 4).
        /// Response Details: Success "Data Retrieved Successfully." with the DonationFormResult; NotFound "No Record Found."; InternalServerError
        /// (logged).
        /// </remarks>
        /// <param name="target">The event or the organisation.</param>
        /// <returns>ResultArgs with the form.</returns>
        public async Task<ResultArgs> GetDonationFormAsync(DonationTargetDTO target)
        {
            ArgumentNullException.ThrowIfNull(target);
            var result = new ResultArgs();
            try
            {
                var form = await repository.GetFormAsync(target);
                if (form is null)
                {
                    result.StatusCode = ErrorCodes.NotFound;
                    result.StatusMessage = ErrorMessages.NoRecordFound;
                    return result;
                }

                form.CanPay = gateway.CanPay(form.Setup);
                result.ResultData = form;
                result.StatusCode = ErrorCodes.Success;
                result.StatusMessage = ErrorMessages.DataRetrievedSuccessfully;
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, DonorLogMessages.GetDonationFormFailed, userContext.UserId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        /// <summary>
        /// Returns a schedule or money pledge of the caller for edit, with the form of its event or organisation.
        /// </summary>
        /// <remarks>
        /// Purpose: Make Donation in edit mode (legacy get-donation-info read a schedule by any id and another database, defects 4, 11, 18).
        /// Request Flow: GivingController.GetSchedule() -> GivingService.GetScheduleAsync() -> IGivingRepository.GetScheduleAsync().
        /// Validation Details: ScheduleKeyDTOValidator ran before the action (exactly one of scheduleId and donationId).
        /// Business Logic: A schedule or pledge that is not the caller's is NotFound; CanPay = IPaymentGateway.CanPay(set-up of the organisation
        /// given to); IsEditable tells the page whether Update is offered (a stopped schedule or a pledge no longer open answers it false).
        /// Repository Interaction: Calls IGivingRepository.GetScheduleAsync() (Donor.usp_Giving_Manage ActionId 5).
        /// Response Details: Success "Data Retrieved Successfully." with the ScheduleFormResult; NotFound "No Record Found."; InternalServerError
        /// (logged).
        /// </remarks>
        /// <param name="key">The schedule or the money pledge.</param>
        /// <returns>ResultArgs with the form and the values.</returns>
        public async Task<ResultArgs> GetScheduleAsync(ScheduleKeyDTO key)
        {
            ArgumentNullException.ThrowIfNull(key);
            var result = new ResultArgs();
            try
            {
                var form = await repository.GetScheduleAsync(key);
                if (form is null)
                {
                    result.StatusCode = ErrorCodes.NotFound;
                    result.StatusMessage = ErrorMessages.NoRecordFound;
                    return result;
                }

                form.CanPay = gateway.CanPay(form.Setup);
                result.ResultData = form;
                result.StatusCode = ErrorCodes.Success;
                result.StatusMessage = ErrorMessages.DataRetrievedSuccessfully;
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, DonorLogMessages.GetScheduleFailed, userContext.UserId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        /// <summary>
        /// Returns one page of My Giving, Single Transaction, with the total amount of the filter.
        /// </summary>
        /// <remarks>
        /// Purpose: The Single Transaction tab (legacy get-my-giving with the donor from the browser, built in the browser, defects 4, 13).
        /// Request Flow: GivingController.GetSingleGiving() -> GivingService.GetSingleGivingAsync() -> IGivingRepository.GetSingleGivingAsync().
        /// Validation Details: SingleGivingQueryDTOValidator ran before the action.
        /// Business Logic: The caller's own donations, or those of his joined groups; filtered, sorted, paged and totalled in SQL.
        /// Repository Interaction: Calls IGivingRepository.GetSingleGivingAsync() (Donor.usp_Giving_Manage ActionId 6).
        /// Response Details: Success "Data Retrieved Successfully." with a DonationPagedResult of SingleGivingResult; InternalServerError (logged).
        /// </remarks>
        /// <param name="query">Filters, paging and sort.</param>
        /// <returns>ResultArgs with the page.</returns>
        public async Task<ResultArgs> GetSingleGivingAsync(SingleGivingQueryDTO query)
        {
            ArgumentNullException.ThrowIfNull(query);
            var result = new ResultArgs();
            try
            {
                result.ResultData = await repository.GetSingleGivingAsync(query);
                result.StatusCode = ErrorCodes.Success;
                result.StatusMessage = ErrorMessages.DataRetrievedSuccessfully;
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, DonorLogMessages.GetMyGivingFailed, userContext.UserId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        /// <summary>
        /// Returns one page of the caller's active or inactive schedules, each with its instalments.
        /// </summary>
        /// <remarks>
        /// Purpose: The Recurring Transaction tab (legacy get-my-giving TransactionType 2, which hid funded instalments of running schedules and
        /// labelled money pledges "Weekly", defect 13).
        /// Request Flow: GivingController.GetRecurringGiving() -> GivingService.GetRecurringGivingAsync() -> IGivingRepository.GetRecurringGivingAsync().
        /// Validation Details: RecurringGivingQueryDTOValidator ran before the action.
        /// Business Logic: The caller's schedules of frequencies 2 to 5, active or inactive, with every instalment.
        /// Repository Interaction: Calls IGivingRepository.GetRecurringGivingAsync() (Donor.usp_Giving_Manage ActionId 7).
        /// Response Details: Success "Data Retrieved Successfully." with a PagedResult of RecurringGivingResult; InternalServerError (logged).
        /// </remarks>
        /// <param name="query">The tab, paging and sort.</param>
        /// <returns>ResultArgs with the page.</returns>
        public async Task<ResultArgs> GetRecurringGivingAsync(RecurringGivingQueryDTO query)
        {
            ArgumentNullException.ThrowIfNull(query);
            var result = new ResultArgs();
            try
            {
                result.ResultData = await repository.GetRecurringGivingAsync(query);
                result.StatusCode = ErrorCodes.Success;
                result.StatusMessage = ErrorMessages.DataRetrievedSuccessfully;
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, DonorLogMessages.GetMyGivingFailed, userContext.UserId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        /// <summary>
        /// Returns one page of the caller's rejected online donations or rejected in-hand cheques.
        /// </summary>
        /// <remarks>
        /// Purpose: Failed Donations (legacy FetchAllFailedDonations, always empty for online rows and matched by a shared provider account,
        /// defect 16).
        /// Request Flow: GivingController.GetFailedDonations() -> GivingService.GetFailedDonationsAsync() -> IGivingRepository.GetFailedDonationsAsync().
        /// Validation Details: FailedDonationQueryDTOValidator ran before the action.
        /// Business Logic: Online = the caller's donations with status 2 (FailedReason, FailedOn); cheques = the caller's rejected cheques.
        /// Repository Interaction: Calls IGivingRepository.GetFailedDonationsAsync() (Donor.usp_Giving_Manage ActionId 8).
        /// Response Details: Success "Data Retrieved Successfully." with a DonationPagedResult of FailedDonationResult; InternalServerError (logged).
        /// </remarks>
        /// <param name="query">The tab, paging and sort.</param>
        /// <returns>ResultArgs with the page.</returns>
        public async Task<ResultArgs> GetFailedDonationsAsync(FailedDonationQueryDTO query)
        {
            ArgumentNullException.ThrowIfNull(query);
            var result = new ResultArgs();
            try
            {
                result.ResultData = await repository.GetFailedDonationsAsync(query);
                result.StatusCode = ErrorCodes.Success;
                result.StatusMessage = ErrorMessages.DataRetrievedSuccessfully;
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, DonorLogMessages.GetFailedDonationsFailed, userContext.UserId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        #endregion GET Methods

        #region POST Methods

        /// <summary>
        /// Saves a one-time donation and starts its payment, or saves a schedule with its instalments.
        /// </summary>
        /// <remarks>
        /// Purpose: Pay on Make Donation (legacy save-donation-details: a GET with the donor, organisation and provider ids from the browser, no
        /// transaction, the provider's token asked for on every save and "200" answered whatever the provider said, defects 4, 5, 6, 9).
        /// Request Flow: GivingController.SaveDonation() -> GivingService.SaveDonationAsync() -> IGivingRepository.GetFormAsync(), CreateAsync() ->
        /// IPaymentMethodService.ResolveAsync() -> IPaymentGateway.ChargeAsync() -> IPaymentRepository.ApplyResultAsync().
        /// Validation Details: DonationSaveDTOValidator ran before the action (amount, frequency, dates, days, Pay As, category, prayer).
        /// Business Logic: (1) The target is read as the form is: not the caller's -> NotFound "No Record Found."; IPaymentGateway.CanPay false ->
        /// UnprocessableEntity "Online Payment Is Not Available For This Organization.". (1b) The payment method is resolved first
        /// (IPaymentMethodService.ResolveAsync): a saved method that is not the donor's -> NotFound; a new card / bank account MattMoney refuses ->
        /// UnprocessableEntity "The Payment Method Was Not Accepted." with its reason in FailedReason (a new one accepted is saved, the first one
        /// Primary). (2) The donation is created Pending in one transaction: outcome NotFound (a group the caller has not joined) -> NotFound;
        /// InvalidReference (a category that is not the organisation's or the global one, an organisation donation that is not one-time, no
        /// instalment) -> UnprocessableEntity "The Donation Details Are Not Valid."; any other code -> InternalServerError "Failed To Save
        /// Record.". (3) A schedule (frequencies 2 to 5) answers Created "Saved Successfully." (the legacy toast) with its instalments Pending: the
        /// daily job charges them to the donor's Primary method. (4) A one-time donation is charged to the method and the gateway's answer applied:
        /// Funded -> Created "Your Payment Has Been Processed Successfully."; Rejected -> UnprocessableEntity "Your Payment Was Rejected." (the
        /// donation keeps status 2 with FailedReason and FailedOn); New, Processing or Pending -> Created "Your Payment Is Being Processed.". A
        /// result the procedure refuses is logged and answered InternalServerError. MattMoney unreachable, answering an HTTP error or rate-limiting (HttpRequestException) -> 503 "The Payment Provider Is Not Available. Please Try Again Later." (logged). Another exception is InternalServerError (logged): a one-time
        /// donation whose payment did not start stays Pending and is never shown as paid.
        /// Repository Interaction: Calls IGivingRepository.GetFormAsync() (ActionId 4), IGivingRepository.CreateAsync() (Donor.usp_Giving_Manage
        /// ActionId 1) and IPaymentRepository.ApplyResultAsync() (Donor.usp_Payment_Manage ActionId 1).
        /// Response Details: ResultArgs with the GivingSaveResult (donation, schedule, instalments, payment status, reference, reason).
        /// </remarks>
        /// <param name="input">The donation.</param>
        /// <returns>ResultArgs with the outcome.</returns>
        public async Task<ResultArgs> SaveDonationAsync(DonationSaveDTO input)
        {
            ArgumentNullException.ThrowIfNull(input);
            var result = new ResultArgs();
            try
            {
                var form = await repository.GetFormAsync(new DonationTargetDTO { EventId = input.EventId, OrganizationId = input.OrganizationId });
                if (form is null)
                {
                    result.StatusCode = ErrorCodes.NotFound;
                    result.StatusMessage = ErrorMessages.NoRecordFound;
                    return result;
                }

                if (!gateway.CanPay(form.Setup))
                {
                    result.StatusCode = ErrorCodes.UnprocessableEntity;
                    result.StatusMessage = DonorMessages.PaymentNotAvailable;
                    return result;
                }

                var resolved = await paymentMethods.ResolveAsync(input.Payment ?? new PaymentChoiceDTO(), form.Setup.OrganizationId);
                if (resolved.ResultData is not PaymentMethodChargeResult method)
                {
                    result.StatusCode = resolved.StatusCode;
                    result.StatusMessage = resolved.StatusMessage;
                    result.ResultData = resolved.ResultData is PaymentMethodSavedResult refused ? new GivingSaveResult { FailedReason = refused.FailedReason } : null;
                    return result;
                }

                var saved = await repository.CreateAsync(input);
                var outcome = (GivingOutcome)saved.Outcome;
                if (outcome != GivingOutcome.Done)
                {
                    result.StatusCode = outcome switch
                    {
                        GivingOutcome.NotFound => ErrorCodes.NotFound,
                        GivingOutcome.InvalidReference => ErrorCodes.UnprocessableEntity,
                        GivingOutcome.Done or GivingOutcome.InvalidState or GivingOutcome.Duplicate => ErrorCodes.InternalServerError,
                        _ => ErrorCodes.InternalServerError
                    };
                    result.StatusMessage = outcome switch
                    {
                        GivingOutcome.NotFound => ErrorMessages.NoRecordFound,
                        GivingOutcome.InvalidReference => DonorMessages.DonationDetailsInvalid,
                        GivingOutcome.Done or GivingOutcome.InvalidState or GivingOutcome.Duplicate => ErrorMessages.SaveFailed,
                        _ => ErrorMessages.SaveFailed
                    };
                    return result;
                }

                if (input.DonationFrequency != GivingLimits.FrequencyOneTime)
                {
                    result.ResultData = saved;
                    result.StatusCode = ErrorCodes.Created;
                    result.StatusMessage = ErrorMessages.SavedSuccessfully;
                    return result;
                }

                var payer = userContext.UserDetails.FirstOrDefault() ?? new UserDetails();
                var payment = await gateway.ChargeAsync(new PaymentChargeDTO { DonationId = saved.DonationId, Amount = input.Amount, OrganizationId = saved.OrganizationId, Method = method, Email = payer.Email });
                var applied = await payments.ApplyResultAsync(new PaymentApplyDTO { DonationId = saved.DonationId, PaymentStatusId = payment.PaymentStatusId, ProviderReference = payment.ProviderReference, ProviderFuzeId = payment.ProviderFuzeId, PaymentMethodId = method.PaymentMethodId, FailedReason = payment.FailedReason });
                if (applied.Outcome != (int)GivingOutcome.Done)
                {
                    AppLogger.LogError(logger, null, DonorLogMessages.PaymentApplyRefused, saved.DonationId, applied.Outcome);
                    result.StatusCode = ErrorCodes.InternalServerError;
                    result.StatusMessage = ErrorMessages.SaveFailed;
                    return result;
                }

                var status = (PaymentStatus)applied.PaymentStatusId;
                saved.PaymentStatusId = applied.PaymentStatusId;
                saved.ProviderReference = applied.ProviderReference;
                saved.FailedReason = status == PaymentStatus.Rejected ? payment.FailedReason : null;
                result.ResultData = saved;
                result.StatusCode = status == PaymentStatus.Rejected ? ErrorCodes.UnprocessableEntity : ErrorCodes.Created;
                result.StatusMessage = status switch
                {
                    PaymentStatus.Funded => DonorMessages.PaymentSucceeded,
                    PaymentStatus.Rejected => DonorMessages.PaymentRejected,
                    PaymentStatus.New or PaymentStatus.Processing or PaymentStatus.Pending or PaymentStatus.Cancelled or PaymentStatus.Reversal or PaymentStatus.Disputed => DonorMessages.PaymentProcessing,
                    _ => DonorMessages.PaymentProcessing
                };
            }
            catch (HttpRequestException ex)
            {
                AppLogger.LogError(logger, ex, DonorLogMessages.SaveDonationFailed, userContext.UserId);
                result.StatusCode = DonorErrorCodes.ServiceUnavailable;
                result.StatusMessage = DonorMessages.PaymentProviderUnavailable;
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, DonorLogMessages.SaveDonationFailed, userContext.UserId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        #endregion POST Methods

        #region PUT Methods

        /// <summary>
        /// Updates a schedule or a money pledge of the caller in place; a money pledge changed to One Time (Immediate) is charged now.
        /// </summary>
        /// <remarks>
        /// Purpose: Update on Make Donation in edit mode (legacy Update-donation-details: a GET, inline SQL comparing date strings, a new schedule
        /// orphaning the old one, no transaction, "Updated Successfully." whatever happened, defects 5, 10, 11).
        /// Request Flow: GivingController.UpdateSchedule() -> GivingService.UpdateScheduleAsync() -> IGivingRepository.GetScheduleAsync(),
        /// UpdateAsync() -> IPaymentMethodService.ResolveAsync() -> IPaymentGateway.ChargeAsync() -> IPaymentRepository.ApplyResultAsync().
        /// Validation Details: ScheduleKeyDTOValidator and DonationValuesDTOValidator ran before the action.
        /// Business Logic: (1) The record is read as for edit: not the caller's -> NotFound "No Record Found."; not editable -> UnprocessableEntity
        /// "This Donation Can No Longer Be Changed."; IPaymentGateway.CanPay false -> UnprocessableEntity "Online Payment Is Not Available For This
        /// Organization.". (2) The update runs in one transaction: outcome NotFound (a group the caller has not joined) -> NotFound; InvalidState ->
        /// UnprocessableEntity "This Donation Can No Longer Be Changed."; InvalidReference (One Time (Immediate) for a schedule that is not a money
        /// pledge, no instalment in the range) -> UnprocessableEntity "The Donation Details Are Not Valid."; any other code -> InternalServerError
        /// "Failed To Save Record.". (3) Frequencies 2 to 5 answer Success "Updated Successfully.". (4) A money pledge paid now is charged as a
        /// one-time save is: Funded -> Success "Your Payment Has Been Processed Successfully."; Rejected -> UnprocessableEntity "Your Payment Was
        /// Rejected." (status 2 with its reason); New, Processing or Pending -> Success "Your Payment Is Being Processed."; a result the procedure
        /// refuses is logged and answered InternalServerError. MattMoney unreachable, answering an HTTP error or rate-limiting (HttpRequestException) -> 503 "The Payment Provider Is Not Available. Please Try Again Later." (logged). Another exception is InternalServerError (logged).
        /// Repository Interaction: Calls IGivingRepository.GetScheduleAsync() (ActionId 5), IGivingRepository.UpdateAsync() (Donor.usp_Giving_Manage
        /// ActionId 2) and IPaymentRepository.ApplyResultAsync() (Donor.usp_Payment_Manage ActionId 1).
        /// Response Details: ResultArgs with the GivingSaveResult.
        /// </remarks>
        /// <param name="key">The schedule or the money pledge.</param>
        /// <param name="input">The new values.</param>
        /// <returns>ResultArgs with the outcome.</returns>
        public async Task<ResultArgs> UpdateScheduleAsync(ScheduleKeyDTO key, DonationValuesDTO input)
        {
            ArgumentNullException.ThrowIfNull(key);
            ArgumentNullException.ThrowIfNull(input);
            var result = new ResultArgs();
            try
            {
                var form = await repository.GetScheduleAsync(key);
                if (form is null)
                {
                    result.StatusCode = ErrorCodes.NotFound;
                    result.StatusMessage = ErrorMessages.NoRecordFound;
                    return result;
                }

                if (!form.IsEditable)
                {
                    result.StatusCode = ErrorCodes.UnprocessableEntity;
                    result.StatusMessage = DonorMessages.ScheduleNotEditable;
                    return result;
                }

                if (!gateway.CanPay(form.Setup))
                {
                    result.StatusCode = ErrorCodes.UnprocessableEntity;
                    result.StatusMessage = DonorMessages.PaymentNotAvailable;
                    return result;
                }

                PaymentMethodChargeResult? method = null;
                if (input.DonationFrequency == GivingLimits.FrequencyOneTime)
                {
                    var resolved = await paymentMethods.ResolveAsync(input.Payment ?? new PaymentChoiceDTO(), form.Setup.OrganizationId);
                    if (resolved.ResultData is not PaymentMethodChargeResult chosen)
                    {
                        result.StatusCode = resolved.StatusCode;
                        result.StatusMessage = resolved.StatusMessage;
                        result.ResultData = resolved.ResultData is PaymentMethodSavedResult refused ? new GivingSaveResult { FailedReason = refused.FailedReason } : null;
                        return result;
                    }

                    method = chosen;
                }

                var saved = await repository.UpdateAsync(key, input);
                var outcome = (GivingOutcome)saved.Outcome;
                if (outcome != GivingOutcome.Done)
                {
                    result.StatusCode = outcome switch
                    {
                        GivingOutcome.NotFound => ErrorCodes.NotFound,
                        GivingOutcome.InvalidState or GivingOutcome.InvalidReference => ErrorCodes.UnprocessableEntity,
                        GivingOutcome.Done or GivingOutcome.Duplicate => ErrorCodes.InternalServerError,
                        _ => ErrorCodes.InternalServerError
                    };
                    result.StatusMessage = outcome switch
                    {
                        GivingOutcome.NotFound => ErrorMessages.NoRecordFound,
                        GivingOutcome.InvalidState => DonorMessages.ScheduleNotEditable,
                        GivingOutcome.InvalidReference => DonorMessages.DonationDetailsInvalid,
                        GivingOutcome.Done or GivingOutcome.Duplicate => ErrorMessages.SaveFailed,
                        _ => ErrorMessages.SaveFailed
                    };
                    return result;
                }

                if (input.DonationFrequency != GivingLimits.FrequencyOneTime)
                {
                    result.ResultData = saved;
                    result.StatusCode = ErrorCodes.Success;
                    result.StatusMessage = ErrorMessages.UpdatedSuccessfully;
                    return result;
                }

                var chargedMethod = method ?? throw new InvalidOperationException(DonorMessages.PaymentMethodRequired);
                var payer = userContext.UserDetails.FirstOrDefault() ?? new UserDetails();
                var payment = await gateway.ChargeAsync(new PaymentChargeDTO { DonationId = saved.DonationId, Amount = input.Amount, OrganizationId = saved.OrganizationId, Method = chargedMethod, Email = payer.Email });
                var applied = await payments.ApplyResultAsync(new PaymentApplyDTO { DonationId = saved.DonationId, PaymentStatusId = payment.PaymentStatusId, ProviderReference = payment.ProviderReference, ProviderFuzeId = payment.ProviderFuzeId, PaymentMethodId = chargedMethod.PaymentMethodId, FailedReason = payment.FailedReason });
                if (applied.Outcome != (int)GivingOutcome.Done)
                {
                    AppLogger.LogError(logger, null, DonorLogMessages.PaymentApplyRefused, saved.DonationId, applied.Outcome);
                    result.StatusCode = ErrorCodes.InternalServerError;
                    result.StatusMessage = ErrorMessages.SaveFailed;
                    return result;
                }

                var status = (PaymentStatus)applied.PaymentStatusId;
                saved.PaymentStatusId = applied.PaymentStatusId;
                saved.ProviderReference = applied.ProviderReference;
                saved.FailedReason = status == PaymentStatus.Rejected ? payment.FailedReason : null;
                result.ResultData = saved;
                result.StatusCode = status == PaymentStatus.Rejected ? ErrorCodes.UnprocessableEntity : ErrorCodes.Success;
                result.StatusMessage = status switch
                {
                    PaymentStatus.Funded => DonorMessages.PaymentSucceeded,
                    PaymentStatus.Rejected => DonorMessages.PaymentRejected,
                    PaymentStatus.New or PaymentStatus.Processing or PaymentStatus.Pending or PaymentStatus.Cancelled or PaymentStatus.Reversal or PaymentStatus.Disputed => DonorMessages.PaymentProcessing,
                    _ => DonorMessages.PaymentProcessing
                };
            }
            catch (HttpRequestException ex)
            {
                AppLogger.LogError(logger, ex, DonorLogMessages.UpdateScheduleFailed, userContext.UserId);
                result.StatusCode = DonorErrorCodes.ServiceUnavailable;
                result.StatusMessage = DonorMessages.PaymentProviderUnavailable;
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, DonorLogMessages.UpdateScheduleFailed, userContext.UserId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        /// <summary>
        /// Stops a schedule of the caller: its open instalments dated on or after Stop On are cancelled.
        /// </summary>
        /// <remarks>
        /// Purpose: Stop Recurring on My Giving (legacy stop-recurring: a GET with any schedule id that cancelled every unpaid instalment, and the
        /// toast "Recurring Stoped Successfully.", defects 4, 5, 12, 28).
        /// Request Flow: GivingController.StopSchedule() -> GivingService.StopScheduleAsync() -> IGivingRepository.StopAsync().
        /// Validation Details: ScheduleStopDTOValidator ran before the action (schedule, Stop On not before today, comment at most 200).
        /// Business Logic: Outcome Done -> Success "Recurring Stopped Successfully."; NotFound -> NotFound "No Record Found."; InvalidState ->
        /// UnprocessableEntity "This Recurring Donation Is Already Stopped."; InvalidReference -> UnprocessableEntity "The Donation Details Are Not
        /// Valid."; any other code -> InternalServerError "Failed To Save Record.". An exception is InternalServerError (logged).
        /// Repository Interaction: Calls IGivingRepository.StopAsync() (Donor.usp_Giving_Manage ActionId 3).
        /// Response Details: ResultArgs with the GivingSaveResult (InstalmentCount = the instalments cancelled).
        /// </remarks>
        /// <param name="input">The schedule, Stop On and the comment.</param>
        /// <returns>ResultArgs with the outcome.</returns>
        public async Task<ResultArgs> StopScheduleAsync(ScheduleStopDTO input)
        {
            ArgumentNullException.ThrowIfNull(input);
            var result = new ResultArgs();
            try
            {
                var saved = await repository.StopAsync(input);
                var outcome = (GivingOutcome)saved.Outcome;
                result.ResultData = outcome == GivingOutcome.Done ? saved : null;
                result.StatusCode = outcome switch
                {
                    GivingOutcome.Done => ErrorCodes.Success,
                    GivingOutcome.NotFound => ErrorCodes.NotFound,
                    GivingOutcome.InvalidState or GivingOutcome.InvalidReference => ErrorCodes.UnprocessableEntity,
                    GivingOutcome.Duplicate => ErrorCodes.InternalServerError,
                    _ => ErrorCodes.InternalServerError
                };
                result.StatusMessage = outcome switch
                {
                    GivingOutcome.Done => DonorMessages.RecurringStopped,
                    GivingOutcome.NotFound => ErrorMessages.NoRecordFound,
                    GivingOutcome.InvalidState => DonorMessages.RecurringAlreadyStopped,
                    GivingOutcome.InvalidReference => DonorMessages.DonationDetailsInvalid,
                    GivingOutcome.Duplicate => ErrorMessages.SaveFailed,
                    _ => ErrorMessages.SaveFailed
                };
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, DonorLogMessages.StopScheduleFailed, userContext.UserId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        #endregion PUT Methods
    }
}
