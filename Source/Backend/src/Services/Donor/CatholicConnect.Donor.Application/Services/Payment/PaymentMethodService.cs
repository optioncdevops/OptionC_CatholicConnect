namespace CatholicConnect.Donor.Application.Services.Payment
{
    /// <summary>
    /// Business-logic implementation of IPaymentMethodService for the Donor microservice.
    /// Service Responsibility:
    /// - Keeps the signed-in donor's saved cards and bank accounts as MattMoney's own Member app does (several per organisation, one Primary, soft
    ///   delete, no edit). The card and bank numbers go to MattMoney through IPaymentGateway.CreateAccountAsync only and are never stored, logged
    ///   or answered; only the token, the last 4 digits and the display fields are kept. The donor is always UserContextData.UserId.
    /// </summary>
    public class PaymentMethodService(IPaymentMethodRepository repository, IPaymentProviderRepository providers, IPaymentGateway gateway, IOptions<MattMoneySetting> mattMoney, UserContextData userContext, ILogger<PaymentMethodService> logger): IPaymentMethodService
    {
        #region GET Methods

        /// <summary>
        /// Lists the signed-in donor's methods of an organisation.
        /// </summary>
        /// <remarks>
        /// Purpose: My Payment Methods and the method picker of Make Donation.
        /// Request Flow: PaymentMethodController.List() -> PaymentMethodService.GetListAsync() -> IPaymentMethodRepository.GetListAsync().
        /// Validation Details: PaymentMethodQueryDTOValidator ran before the action.
        /// Business Logic: The Primary one first, then the newest; never a token. An exception is InternalServerError (logged).
        /// Repository Interaction: Donor.usp_PaymentMethod_Manage ActionId 5.
        /// Response Details: ResultArgs Success "Success." with the methods (an empty list when there are none).
        /// </remarks>
        /// <param name="query">The organisation.</param>
        /// <returns>ResultArgs with the methods.</returns>
        public async Task<ResultArgs> GetListAsync(PaymentMethodQueryDTO query)
        {
            ArgumentNullException.ThrowIfNull(query);
            var result = new ResultArgs();
            try
            {
                result.ResultData = await repository.GetListAsync(query);
                result.StatusCode = ErrorCodes.Success;
                result.StatusMessage = ErrorMessages.Success;
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, DonorLogMessages.PaymentMethodsFailed, userContext.UserId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        #endregion GET Methods

        #region POST Methods

        /// <summary>
        /// Adds a card or bank account of the signed-in donor: MattMoney stores it, Donor keeps its token.
        /// </summary>
        /// <remarks>
        /// Purpose: Add on My Payment Methods, and a new method on Make Donation (contract v3 section 1).
        /// Request Flow: PaymentMethodController.Add() / PaymentMethodService.ResolveAsync() -> PaymentMethodService.AddAsync() ->
        /// IPaymentProviderRepository.GetOrganizationKeyAsync() -> IPaymentGateway.CreateAccountAsync() -> IPaymentMethodRepository.AddAsync().
        /// Validation Details: PaymentMethodAddDTOValidator ran before the action (type, holder, card number with its type and check digit, expiry,
        /// CVV, routing and account numbers).
        /// Business Logic: (0) The donor must be an accepted member of the organisation, checked before anything is sent to MattMoney
        /// (security review 2026-11-30) -> else NotFound "No Record Found.". (1) An organisation whose Payment Settings are saved and do not take the type -> UnprocessableEntity "This Organization Does
        /// Not Accept This Payment Method.". (2) MattMoney refuses (its reason in FailedReason) -> UnprocessableEntity "The Payment Method Was Not
        /// Accepted.". (3) The token, the last 4 digits and the display fields are stored: the donor not a member of the organisation -> NotFound
        /// "No Record Found."; done -> Created "Payment Method Saved Successfully." (the first one is Primary; the same card or account again
        /// revives and refreshes the row). MattMoney unreachable, answering an HTTP error or rate-limiting (HttpRequestException) -> 503 "The Payment Provider Is Not Available. Please Try Again Later." (logged). Another exception is InternalServerError (logged without any card or bank data).
        /// Repository Interaction: Donor.usp_PaymentProvider_Manage ActionId 1, Donor.usp_PaymentMethod_Manage ActionId 1.
        /// Response Details: ResultArgs with the PaymentMethodSavedResult (id, IsPrimary, or FailedReason).
        /// </remarks>
        /// <param name="input">The card or bank account.</param>
        /// <returns>ResultArgs with the outcome.</returns>
        public async Task<ResultArgs> AddAsync(PaymentMethodAddDTO input)
        {
            ArgumentNullException.ThrowIfNull(input);
            var result = new ResultArgs();
            try
            {
                if (!await repository.IsMemberAsync(new PaymentMethodQueryDTO { OrganizationId = input.OrganizationId }))
                {
                    result.StatusCode = ErrorCodes.NotFound;
                    result.StatusMessage = ErrorMessages.NoRecordFound;
                    return result;
                }

                bool isCard = input.MethodType == PaymentLimits.MethodCard;
                var settings = await providers.GetOrganizationKeyAsync(new PaymentOrganizationKeyQueryDTO { OrganizationId = input.OrganizationId, EncryptionKey = mattMoney.Value.OrgKeyEncryptionKey });
                if (settings is not null && !(isCard ? settings.IsCardEnabled : settings.IsAchEnabled))
                {
                    result.StatusCode = ErrorCodes.UnprocessableEntity;
                    result.StatusMessage = DonorMessages.PaymentMethodTypeNotAccepted;
                    return result;
                }

                var holder = userContext.UserDetails.FirstOrDefault() ?? new UserDetails();
                var account = await gateway.CreateAccountAsync(new PaymentAccountRequestDTO { OrganizationId = input.OrganizationId, MethodType = input.MethodType, HolderFirstName = input.HolderFirstName, HolderLastName = input.HolderLastName, CardType = input.CardType, CardNumber = input.CardNumber, ExpirationMonth = input.ExpirationMonth, ExpirationYear = input.ExpirationYear, Cvv = input.Cvv, AchHolderType = input.AchHolderType, RoutingNumber = input.RoutingNumber, AccountNumber = input.AccountNumber, Email = holder.Email });
                if (!account.IsCreated)
                {
                    result.ResultData = new PaymentMethodSavedResult { FailedReason = account.FailedReason };
                    result.StatusCode = ErrorCodes.UnprocessableEntity;
                    result.StatusMessage = DonorMessages.PaymentMethodNotAccepted;
                    return result;
                }

                string digits = (isCard ? input.CardNumber : input.AccountNumber) ?? string.Empty;
                var saved = await repository.AddAsync(new PaymentMethodSaveDTO { OrganizationId = input.OrganizationId, MethodType = input.MethodType, HolderFirstName = input.HolderFirstName.Trim(), HolderLastName = input.HolderLastName.Trim(), CardType = input.CardType, ExpirationMonth = input.ExpirationMonth, ExpirationYear = input.ExpirationYear, AchHolderType = input.AchHolderType, Token = account.Token, TokenSf = account.TokenSf, Last4 = digits.Length >= PaymentLimits.Last4Length ? digits[^PaymentLimits.Last4Length..] : digits.PadLeft(PaymentLimits.Last4Length, '0') });
                if (saved.Outcome != (int)GivingOutcome.Done)
                {
                    result.StatusCode = ErrorCodes.NotFound;
                    result.StatusMessage = ErrorMessages.NoRecordFound;
                    return result;
                }

                result.ResultData = saved;
                result.StatusCode = ErrorCodes.Created;
                result.StatusMessage = DonorMessages.PaymentMethodSaved;
            }
            catch (HttpRequestException ex)
            {
                AppLogger.LogError(logger, ex, DonorLogMessages.PaymentMethodSaveFailed, userContext.UserId);
                result.StatusCode = DonorErrorCodes.ServiceUnavailable;
                result.StatusMessage = DonorMessages.PaymentProviderUnavailable;
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, DonorLogMessages.PaymentMethodSaveFailed, userContext.UserId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        /// <summary>
        /// Makes one of the signed-in donor's methods the Primary one.
        /// </summary>
        /// <remarks>
        /// Purpose: The Primary radio of My Payment Methods (as MattMoney's own app).
        /// Request Flow: PaymentMethodController.SetPrimary() -> PaymentMethodService.SetPrimaryAsync() -> IPaymentMethodRepository.SetPrimaryAsync().
        /// Validation Details: PaymentMethodKeyDTOValidator ran before the action.
        /// Business Logic: Done -> Success "Primary Payment Method Updated Successfully." (the previous Primary loses it); not the donor's or deleted
        /// -> NotFound "No Record Found."; an exception -> InternalServerError (logged).
        /// Repository Interaction: Donor.usp_PaymentMethod_Manage ActionId 2.
        /// Response Details: ResultArgs with the PaymentMethodSavedResult.
        /// </remarks>
        /// <param name="key">The method.</param>
        /// <returns>ResultArgs with the outcome.</returns>
        public async Task<ResultArgs> SetPrimaryAsync(PaymentMethodKeyDTO key)
        {
            ArgumentNullException.ThrowIfNull(key);
            var result = new ResultArgs();
            try
            {
                var saved = await repository.SetPrimaryAsync(key);
                if (saved.Outcome != (int)GivingOutcome.Done)
                {
                    result.StatusCode = ErrorCodes.NotFound;
                    result.StatusMessage = ErrorMessages.NoRecordFound;
                    return result;
                }

                result.ResultData = saved;
                result.StatusCode = ErrorCodes.Success;
                result.StatusMessage = DonorMessages.PaymentMethodPrimaryUpdated;
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, DonorLogMessages.PaymentMethodSaveFailed, userContext.UserId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        /// <summary>
        /// Chooses the method a payment is charged to: a saved one, or a new one stored first.
        /// </summary>
        /// <remarks>
        /// Purpose: Make Donation (one-time donations and schedules; a schedule's instalments are later charged to the Primary method).
        /// Request Flow: GivingService -> PaymentMethodService.ResolveAsync() -> PaymentMethodService.AddAsync() (a new one) ->
        /// IPaymentMethodRepository.GetForChargeAsync().
        /// Validation Details: The donation validator checked that exactly one of the two is given and validated the new method.
        /// Business Logic: A new method is added for the organisation given to (its OrganizationId is overwritten): a refusal of AddAsync is
        /// answered as it is. The method read must be the donor's, not deleted and of that organisation, else NotFound "No Record Found.". An
        /// exception -> InternalServerError (logged).
        /// Repository Interaction: Donor.usp_PaymentMethod_Manage ActionIds 1 (new) and 4.
        /// Response Details: ResultArgs Success "Success." with the PaymentMethodChargeResult (it holds the token: the caller never answers it), or
        /// the refusal.
        /// </remarks>
        /// <param name="choice">The saved method or the new one.</param>
        /// <param name="organizationId">The organisation given to.</param>
        /// <returns>ResultArgs with the method, or the refusal.</returns>
        public async Task<ResultArgs> ResolveAsync(PaymentChoiceDTO choice, int organizationId)
        {
            ArgumentNullException.ThrowIfNull(choice);
            var result = new ResultArgs();
            try
            {
                int methodId = choice.PaymentMethodId ?? 0;
                if (choice.NewPaymentMethod is not null)
                {
                    choice.NewPaymentMethod.OrganizationId = organizationId;
                    var added = await AddAsync(choice.NewPaymentMethod);
                    if (added.StatusCode != ErrorCodes.Created || added.ResultData is not PaymentMethodSavedResult saved)
                    {
                        return added;
                    }

                    methodId = saved.PaymentMethodId;
                }

                var method = await repository.GetForChargeAsync(new PaymentMethodLookupDTO { PaymentMethodId = methodId, OrganizationId = organizationId });
                if (method is null)
                {
                    result.StatusCode = ErrorCodes.NotFound;
                    result.StatusMessage = ErrorMessages.NoRecordFound;
                    return result;
                }

                result.ResultData = method;
                result.StatusCode = ErrorCodes.Success;
                result.StatusMessage = ErrorMessages.Success;
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, DonorLogMessages.PaymentMethodSaveFailed, userContext.UserId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        #endregion POST Methods

        #region DELETE Methods

        /// <summary>
        /// Deletes one of the signed-in donor's methods (soft; never the Primary one).
        /// </summary>
        /// <remarks>
        /// Purpose: The delete of My Payment Methods (as MattMoney's own app).
        /// Request Flow: PaymentMethodController.Delete() -> PaymentMethodService.DeleteAsync() -> IPaymentMethodRepository.DeleteAsync().
        /// Validation Details: PaymentMethodKeyDTOValidator ran before the action.
        /// Business Logic: Done -> Success "Deleted Successfully."; not the donor's or deleted -> NotFound "No Record Found."; the Primary one ->
        /// UnprocessableEntity "The Primary Payment Method Cannot Be Deleted."; an exception -> InternalServerError (logged).
        /// Repository Interaction: Donor.usp_PaymentMethod_Manage ActionId 3.
        /// Response Details: ResultArgs with the outcome.
        /// </remarks>
        /// <param name="key">The method.</param>
        /// <returns>ResultArgs with the outcome.</returns>
        public async Task<ResultArgs> DeleteAsync(PaymentMethodKeyDTO key)
        {
            ArgumentNullException.ThrowIfNull(key);
            var result = new ResultArgs();
            try
            {
                var saved = await repository.DeleteAsync(key);
                switch ((GivingOutcome)saved.Outcome)
                {
                    case GivingOutcome.Done:
                        result.StatusCode = ErrorCodes.Success;
                        result.StatusMessage = ErrorMessages.DeleteSuccess;
                        break;
                    case GivingOutcome.InvalidState:
                        result.StatusCode = ErrorCodes.UnprocessableEntity;
                        result.StatusMessage = DonorMessages.PaymentMethodPrimaryNotDeletable;
                        break;
                    case GivingOutcome.NotFound:
                    case GivingOutcome.Duplicate:
                    case GivingOutcome.InvalidReference:
                    default:
                        result.StatusCode = ErrorCodes.NotFound;
                        result.StatusMessage = ErrorMessages.NoRecordFound;
                        break;
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, DonorLogMessages.PaymentMethodSaveFailed, userContext.UserId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        #endregion DELETE Methods
    }
}
