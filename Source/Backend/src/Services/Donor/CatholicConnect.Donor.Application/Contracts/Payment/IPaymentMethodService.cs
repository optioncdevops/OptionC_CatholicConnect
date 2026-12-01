namespace CatholicConnect.Donor.Application.Contracts.Payment
{
    /// <summary>
    /// Service contract of the saved payment methods of the signed-in donor (contract v3 section 1: several cards and bank accounts per
    /// organisation, one Primary, as MattMoney's own Member app).
    /// Responsibility:
    /// - Declares the list, the add (tokenised by IPaymentGateway), the Primary change, the delete and the choice of a method for a payment.
    /// </summary>
    public interface IPaymentMethodService
    {
        #region GET Methods

        /// <summary>
        /// Lists the signed-in donor's methods of an organisation.
        /// </summary>
        /// <remarks>
        /// Purpose: My Payment Methods and the method picker of Make Donation.
        /// Request Flow: PaymentMethodController.List() -> IPaymentMethodService.GetListAsync() -> IPaymentMethodRepository.
        /// Validation Details: PaymentMethodQueryDTOValidator ran before the action.
        /// Business Logic: Never a token.
        /// Repository Interaction: IPaymentMethodRepository.GetListAsync().
        /// Response Details: ResultArgs with the methods.
        /// </remarks>
        /// <param name="query">The organisation.</param>
        /// <returns>ResultArgs with the methods.</returns>
        Task<ResultArgs> GetListAsync(PaymentMethodQueryDTO query);

        #endregion GET Methods

        #region POST Methods

        /// <summary>
        /// Adds a card or bank account of the signed-in donor: MattMoney stores it, Donor keeps its token.
        /// </summary>
        /// <remarks>
        /// Purpose: Add on My Payment Methods, and a new method on Make Donation.
        /// Request Flow: PaymentMethodController.Add() / ResolveAsync() -> IPaymentMethodService.AddAsync() -> IPaymentGateway, IPaymentMethodRepository.
        /// Validation Details: PaymentMethodAddDTOValidator ran before the action.
        /// Business Logic: The organisation must take the method type; MattMoney must store it; the first one becomes Primary.
        /// Repository Interaction: IPaymentProviderRepository.GetOrganizationKeyAsync(), IPaymentMethodRepository.AddAsync().
        /// Response Details: ResultArgs with the PaymentMethodSavedResult.
        /// </remarks>
        /// <param name="input">The card or bank account.</param>
        /// <returns>ResultArgs with the outcome.</returns>
        Task<ResultArgs> AddAsync(PaymentMethodAddDTO input);

        /// <summary>
        /// Makes one of the signed-in donor's methods the Primary one.
        /// </summary>
        /// <remarks>
        /// Purpose: The Primary radio of My Payment Methods.
        /// Request Flow: PaymentMethodController.SetPrimary() -> IPaymentMethodService.SetPrimaryAsync() -> IPaymentMethodRepository.
        /// Validation Details: PaymentMethodKeyDTOValidator ran before the action.
        /// Business Logic: Not the donor's -> NotFound.
        /// Repository Interaction: IPaymentMethodRepository.SetPrimaryAsync().
        /// Response Details: ResultArgs with the PaymentMethodSavedResult.
        /// </remarks>
        /// <param name="key">The method.</param>
        /// <returns>ResultArgs with the outcome.</returns>
        Task<ResultArgs> SetPrimaryAsync(PaymentMethodKeyDTO key);

        /// <summary>
        /// Chooses the method a payment is charged to: a saved one, or a new one stored first.
        /// </summary>
        /// <remarks>
        /// Purpose: Make Donation (one-time donations and schedules).
        /// Request Flow: GivingService -> IPaymentMethodService.ResolveAsync() -> IPaymentMethodRepository (and AddAsync for a new one).
        /// Validation Details: The donation validator checked that exactly one of the two is given.
        /// Business Logic: A saved method must be the donor's and of the organisation; a new one is added for that organisation.
        /// Repository Interaction: IPaymentMethodRepository.GetForChargeAsync().
        /// Response Details: ResultArgs Success with the PaymentMethodChargeResult (server only: it holds the token), or the refusal.
        /// </remarks>
        /// <param name="choice">The saved method or the new one.</param>
        /// <param name="organizationId">The organisation given to.</param>
        /// <returns>ResultArgs with the method, or the refusal.</returns>
        Task<ResultArgs> ResolveAsync(PaymentChoiceDTO choice, int organizationId);

        #endregion POST Methods

        #region DELETE Methods

        /// <summary>
        /// Deletes one of the signed-in donor's methods (soft; never the Primary one).
        /// </summary>
        /// <remarks>
        /// Purpose: The delete of My Payment Methods.
        /// Request Flow: PaymentMethodController.Delete() -> IPaymentMethodService.DeleteAsync() -> IPaymentMethodRepository.
        /// Validation Details: PaymentMethodKeyDTOValidator ran before the action.
        /// Business Logic: Not the donor's -> NotFound; the Primary one -> UnprocessableEntity.
        /// Repository Interaction: IPaymentMethodRepository.DeleteAsync().
        /// Response Details: ResultArgs with the outcome.
        /// </remarks>
        /// <param name="key">The method.</param>
        /// <returns>ResultArgs with the outcome.</returns>
        Task<ResultArgs> DeleteAsync(PaymentMethodKeyDTO key);

        #endregion DELETE Methods
    }
}
