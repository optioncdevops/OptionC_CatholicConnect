namespace CatholicConnect.Donor.Application.Services.Payment
{
    /// <summary>
    /// Business-logic implementation of IPaymentAccountService for the Donor microservice (phase 9, contract 1, 2 and 6).
    /// Service Responsibility:
    /// - Opens the hosted page for the signed-in donor's account set-up, records a verified hosted-page return (the payer's MattMoney id and the
    ///   payment's reference; never a final status, which comes only from the signed callback), and registers an organisation with MattMoney,
    ///   storing its OrgKey encrypted. The payer and the registering SuperAdmin are always UserContextData.
    /// </summary>
    public class PaymentAccountService(IPaymentRepository payments, IPaymentProviderRepository providers, IPaymentGateway gateway, IOptions<MattMoneySetting> mattMoney, UserContextData userContext, ILogger<PaymentAccountService> logger): IPaymentAccountService
    {
        #region POST Methods

        /// <summary>
        /// Opens the hosted page to add or change the signed-in donor's saved account.
        /// </summary>
        /// <remarks>
        /// Purpose: Account set-up (legacy add-mmaccount-info, which took the user id, the e-mail and the return address from the browser).
        /// Request Flow: PaymentAccountController.StartSetup() -> PaymentAccountService.StartSetupAsync() -> IPaymentGateway.StartAccountSetupAsync().
        /// Validation Details: PaymentAccountSetupDTOValidator ran before the action (an organisation id above 0).
        /// Business Logic: The payer (id, e-mail, names) is UserContextData. A page -> Success "Opening The Payment Page." with RedirectUrl; no page
        /// and no refusal (the stub) -> Success "No Payment Account Set-Up Is Needed."; a refusal (the caller is not a member, the organisation
        /// cannot take payments, MattMoney refused) -> UnprocessableEntity with the gateway's reason; MattMoney unreachable -> InternalServerError
        /// "The Payment Provider Is Not Available. Please Try Again Later."; any other exception -> InternalServerError (logged).
        /// Repository Interaction: None directly (the gateway reads the organisation's key).
        /// Response Details: ResultArgs with the PaymentAccountSetupResult.
        /// </remarks>
        /// <param name="input">The organisation.</param>
        /// <returns>ResultArgs with the outcome.</returns>
        public async Task<ResultArgs> StartSetupAsync(PaymentAccountSetupDTO input)
        {
            ArgumentNullException.ThrowIfNull(input);
            var result = new ResultArgs();
            try
            {
                var user = userContext.UserDetails.FirstOrDefault() ?? new UserDetails();
                var answer = await gateway.StartAccountSetupAsync(new PaymentRequestDTO { OrganizationId = input.OrganizationId, PartnerUserId = userContext.UserId, Email = user.Email, FirstName = user.FirstName, LastName = user.LastName, IsRecurring = true, IsChangeAccount = true });
                if (answer.PaymentStatusId == (int)PaymentStatus.Rejected)
                {
                    result.StatusCode = ErrorCodes.UnprocessableEntity;
                    result.StatusMessage = answer.FailedReason ?? DonorMessages.PaymentNotAvailable;
                    return result;
                }

                result.ResultData = new PaymentAccountSetupResult { RedirectUrl = answer.RedirectUrl };
                result.StatusCode = ErrorCodes.Success;
                result.StatusMessage = answer.RedirectUrl is null ? DonorMessages.PaymentAccountNotNeeded : DonorMessages.PaymentPageOpening;
            }
            catch (Exception ex) when (ex is HttpRequestException or TaskCanceledException)
            {
                AppLogger.LogError(logger, ex, DonorLogMessages.StartAccountSetupFailed, userContext.UserId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = DonorMessages.PaymentProviderUnavailable;
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, DonorLogMessages.StartAccountSetupFailed, userContext.UserId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        /// <summary>
        /// Records a verified hosted-page return of the signed-in donor.
        /// </summary>
        /// <remarks>
        /// Purpose: The return page of the donor app (contract 2; legacy Donor.UpdatePaymentInfo took the status from the address, defect 1).
        /// Request Flow: PaymentAccountController.Return() -> PaymentAccountService.ReturnAsync() -> IPaymentGateway.VerifyReturn() ->
        /// IPaymentRepository.RecordReturnAsync().
        /// Validation Details: PaymentReturnDTOValidator ran before the action (ids not negative, result code 0 to 2, lengths, 64-hex signature).
        /// Business Logic: (1) An invalid or expired signature, or a signed PartnerUserId that is not UserContextData.UserId (contract v2: a set-up
        /// return cannot be replayed onto another account) -> UnprocessableEntity "The Payment Page Answer Could Not Be Verified." (logged with
        /// the caller, not the values). (2) The MattMoney id is stored on the caller; a RefId is stored as the donation's reference; a decline or
        /// cancellation without RefId (ResultCode 1 or 2) marks the caller's Pending donation Rejected "Your Payment Was Not Completed." (no
        /// transaction exists, so no callback will come). (3) Outcomes: NotFound (not the caller's donation) -> NotFound "No Record Found.";
        /// InvalidState (the donation already has another reference or is no longer Pending) -> UnprocessableEntity "The Payment Status Cannot
        /// Change From Its Current State." (logged); Done or Duplicate -> a set-up: Success "Your Payment Account Has Been Saved."; a payment with
        /// ResultCode 0: Success "Your Payment Has Been Processed Successfully." when already Funded by the callback, else "Your Payment Is Being
        /// Processed."; ResultCode 1 or 2: UnprocessableEntity "Your Payment Was Not Completed.". Any other code or an exception ->
        /// InternalServerError (logged).
        /// Repository Interaction: Calls IPaymentRepository.RecordReturnAsync() (Donor.usp_Payment_Manage ActionId 3).
        /// Response Details: ResultArgs with the PaymentReturnResult.
        /// </remarks>
        /// <param name="input">The return as read from the address.</param>
        /// <returns>ResultArgs with the outcome.</returns>
        public async Task<ResultArgs> ReturnAsync(PaymentReturnDTO input)
        {
            ArgumentNullException.ThrowIfNull(input);
            var result = new ResultArgs();
            try
            {
                if (!gateway.VerifyReturn(input))
                {
                    AppLogger.LogWarning(logger, null, DonorLogMessages.PaymentReturnRefused, userContext.UserId);
                    result.StatusCode = ErrorCodes.UnprocessableEntity;
                    result.StatusMessage = DonorMessages.PaymentReturnInvalid;
                    return result;
                }

                if (input.PartnerUserId != userContext.UserId)
                {
                    AppLogger.LogWarning(logger, null, DonorLogMessages.PaymentReturnOtherUser, input.PartnerUserId, userContext.UserId);
                    result.StatusCode = ErrorCodes.UnprocessableEntity;
                    result.StatusMessage = DonorMessages.PaymentReturnInvalid;
                    return result;
                }

                bool completed = input.ResultCode == 0;
                string? reference = string.IsNullOrWhiteSpace(input.RefId) ? null : input.RefId.Trim();
                bool declined = !completed && reference is null && input.PaymentId > 0;
                var applied = await payments.RecordReturnAsync(new PaymentReturnApplyDTO { DonationId = input.PaymentId, ProviderUserId = input.MMUserId, ProviderReference = reference, PaymentStatusId = declined ? (int)PaymentStatus.Rejected : null, FailedReason = declined ? DonorMessages.PaymentNotCompleted : null });
                var outcome = (GivingOutcome)applied.Outcome;
                if (outcome is GivingOutcome.Done or GivingOutcome.Duplicate)
                {
                    result.ResultData = new PaymentReturnResult { DonationId = input.PaymentId, PaymentStatusId = applied.PaymentStatusId, HasPaymentAccount = input.MMUserId > 0 };
                    result.StatusCode = completed ? ErrorCodes.Success : ErrorCodes.UnprocessableEntity;
                    result.StatusMessage = !completed ? DonorMessages.PaymentNotCompleted
                        : input.PaymentId == 0 ? DonorMessages.PaymentAccountSaved
                        : applied.PaymentStatusId == (int)PaymentStatus.Funded ? DonorMessages.PaymentSucceeded
                        : DonorMessages.PaymentProcessing;
                    return result;
                }

                AppLogger.LogWarning(logger, null, DonorLogMessages.PaymentReturnNotApplied, input.PaymentId, applied.Outcome);
                result.StatusCode = outcome switch
                {
                    GivingOutcome.NotFound => ErrorCodes.NotFound,
                    GivingOutcome.InvalidState => ErrorCodes.UnprocessableEntity,
                    GivingOutcome.Done or GivingOutcome.Duplicate or GivingOutcome.InvalidReference => ErrorCodes.InternalServerError,
                    _ => ErrorCodes.InternalServerError
                };
                result.StatusMessage = outcome switch
                {
                    GivingOutcome.NotFound => ErrorMessages.NoRecordFound,
                    GivingOutcome.InvalidState => DonorMessages.PaymentStatusInvalidState,
                    GivingOutcome.Done or GivingOutcome.Duplicate or GivingOutcome.InvalidReference => ErrorMessages.SaveFailed,
                    _ => ErrorMessages.SaveFailed
                };
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, DonorLogMessages.PaymentReturnFailed, userContext.UserId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        /// <summary>
        /// Registers an organisation with MattMoney and stores its key encrypted (SuperAdmin).
        /// </summary>
        /// <remarks>
        /// Purpose: Contract 6 (legacy DMS_SuperAdminController.SaveOrganization POSTed MMUpdateOrgDetails and stored MMOrganizationId; phase 1
        /// deferred it to this step).
        /// Request Flow: PaymentAccountController.RegisterOrganization() -> PaymentAccountService.RegisterOrganizationAsync() ->
        /// IPaymentProviderRepository.GetRegistrationAsync() -> IPaymentGateway.RegisterOrganizationAsync() -> IPaymentProviderRepository.SaveRegistrationAsync().
        /// Validation Details: PaymentOrganizationRegisterDTOValidator ran before the action; DonorRoleAccessFilter allowed the SuperAdmin only.
        /// Business Logic: Unknown organisation -> NotFound "No Record Found."; an OptionC school -> UnprocessableEntity "This Organization Cannot
        /// Take Online Payments."; already registered -> Conflict "The Organization Is Already Registered For Online Payments." (MattMoney returns
        /// the key only once; a second registration would create a second organisation there); MattMoney refuses -> UnprocessableEntity "The
        /// Payment Provider Refused The Organization."; the answer stored (the key encrypted with MattMoney:OrgKeyEncryptionKey) -> Created
        /// "Organization Registered For Online Payments."; the id belongs to another organisation -> Conflict "The Payment Provider Id Belongs To
        /// Another Organization."; MattMoney unreachable -> InternalServerError "The Payment Provider Is Not Available. Please Try Again Later.";
        /// any other code or exception -> InternalServerError (logged with the organisation; the key is never logged). The organisation takes
        /// payments only after MattMoney's signed settings push.
        /// Repository Interaction: Calls IPaymentProviderRepository.GetRegistrationAsync() (ActionId 2) and SaveRegistrationAsync() (ActionId 3).
        /// Response Details: ResultArgs with the PaymentRegistrationSavedResult (never the key).
        /// </remarks>
        /// <param name="input">The organisation.</param>
        /// <returns>ResultArgs with the outcome.</returns>
        public async Task<ResultArgs> RegisterOrganizationAsync(PaymentOrganizationRegisterDTO input)
        {
            ArgumentNullException.ThrowIfNull(input);
            var result = new ResultArgs();
            try
            {
                var lookup = await providers.GetRegistrationAsync(input.OrganizationId);
                if (lookup.Organization is null || lookup.Found != PaymentLimits.RegistrationFound)
                {
                    result.StatusCode = lookup.Found == PaymentLimits.RegistrationOptionCSchool ? ErrorCodes.UnprocessableEntity : ErrorCodes.NotFound;
                    result.StatusMessage = lookup.Found == PaymentLimits.RegistrationOptionCSchool ? DonorMessages.OrganizationPaymentNotAllowed : ErrorMessages.NoRecordFound;
                    return result;
                }

                if (lookup.Organization.ProviderOrganizationId > 0)
                {
                    result.StatusCode = ErrorCodes.Conflict;
                    result.StatusMessage = DonorMessages.OrganizationPaymentAlreadyRegistered;
                    return result;
                }

                var registered = await gateway.RegisterOrganizationAsync(lookup.Organization);
                if (!registered.IsRegistered)
                {
                    result.StatusCode = ErrorCodes.UnprocessableEntity;
                    result.StatusMessage = DonorMessages.OrganizationPaymentRefused;
                    return result;
                }

                var saved = await providers.SaveRegistrationAsync(new PaymentRegistrationSaveDTO { OrganizationId = input.OrganizationId, ProviderOrganizationId = registered.ProviderOrganizationId, OrgKey = registered.OrgKey, EncryptionKey = mattMoney.Value.OrgKeyEncryptionKey });
                switch ((GivingOutcome)saved.Outcome)
                {
                    case GivingOutcome.Done:
                        result.ResultData = new PaymentRegistrationSavedResult { OrganizationId = input.OrganizationId, ProviderOrganizationId = registered.ProviderOrganizationId };
                        result.StatusCode = ErrorCodes.Created;
                        result.StatusMessage = DonorMessages.OrganizationPaymentRegistered;
                        break;
                    case GivingOutcome.NotFound:
                        result.StatusCode = ErrorCodes.NotFound;
                        result.StatusMessage = ErrorMessages.NoRecordFound;
                        break;
                    case GivingOutcome.InvalidState:
                        result.StatusCode = ErrorCodes.Conflict;
                        result.StatusMessage = DonorMessages.OrganizationPaymentIdTaken;
                        break;
                    case GivingOutcome.Duplicate:
                    case GivingOutcome.InvalidReference:
                    default:
                        AppLogger.LogError(logger, null, DonorLogMessages.RegisterOrganizationPaymentFailed, input.OrganizationId);
                        result.StatusCode = ErrorCodes.InternalServerError;
                        result.StatusMessage = ErrorMessages.SaveFailed;
                        break;
                }
            }
            catch (Exception ex) when (ex is HttpRequestException or TaskCanceledException)
            {
                AppLogger.LogError(logger, ex, DonorLogMessages.RegisterOrganizationPaymentFailed, input.OrganizationId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = DonorMessages.PaymentProviderUnavailable;
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, DonorLogMessages.RegisterOrganizationPaymentFailed, input.OrganizationId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        #endregion POST Methods
    }
}
