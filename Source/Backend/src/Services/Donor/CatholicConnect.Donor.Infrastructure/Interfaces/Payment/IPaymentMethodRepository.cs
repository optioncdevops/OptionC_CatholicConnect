namespace CatholicConnect.Donor.Infrastructure.Interfaces.Payment
{
    /// <summary>
    /// Repository contract of the saved payment methods of donors (Donor.usp_PaymentMethod_Manage, script 065): several per donor and organisation,
    /// one Primary, soft delete, as MattMoney's own Member app.
    /// </summary>
    public interface IPaymentMethodRepository
    {
        #region GET Methods

        /// <summary>
        /// Lists the signed-in donor's methods of an organisation (no token).
        /// </summary>
        /// <remarks>
        /// Purpose: My Payment Methods and the method picker of Make Donation.
        /// Request Flow: PaymentMethodService.GetListAsync() -> IPaymentMethodRepository.GetListAsync() -> Donor.usp_PaymentMethod_Manage.
        /// Repository Interaction: Donor.usp_PaymentMethod_Manage ActionId 5 with UserContextData.UserId.
        /// Response Details: The methods, the Primary one first.
        /// </remarks>
        /// <param name="query">The organisation.</param>
        /// <returns>The methods.</returns>
        Task<List<PaymentMethodResult>> GetListAsync(PaymentMethodQueryDTO query);

        /// <summary>
        /// Reads one of the signed-in donor's methods with its token, for a charge.
        /// </summary>
        /// <remarks>
        /// Purpose: Make Donation with a saved method.
        /// Request Flow: PaymentMethodService.ResolveAsync() -> IPaymentMethodRepository.GetForChargeAsync() -> Donor.usp_PaymentMethod_Manage.
        /// Repository Interaction: Donor.usp_PaymentMethod_Manage ActionId 4 with UserContextData.UserId.
        /// Response Details: The method, or null when it is not the donor's, deleted or of another organisation.
        /// </remarks>
        /// <param name="query">The method and the organisation.</param>
        /// <returns>The method, or null.</returns>
        Task<PaymentMethodChargeResult?> GetForChargeAsync(PaymentMethodLookupDTO query);

        /// <summary>
        /// Reads a donor's Primary method of an organisation with its token.
        /// </summary>
        /// <remarks>
        /// Purpose: Wishlist Pay and the automatic instalments charge the Primary method.
        /// Request Flow: WishlistService / RecurringChargeService -> IPaymentMethodRepository.GetPrimaryAsync() -> Donor.usp_PaymentMethod_Manage.
        /// Repository Interaction: Donor.usp_PaymentMethod_Manage ActionId 6.
        /// Response Details: The Primary method, or null when the donor has none.
        /// </remarks>
        /// <param name="query">The donor and the organisation.</param>
        /// <returns>The method, or null.</returns>
        Task<PaymentMethodChargeResult?> GetPrimaryAsync(PaymentMethodPrimaryQueryDTO query);

        /// <summary>
        /// Tells whether the signed-in donor is an accepted member of an organisation.
        /// </summary>
        /// <remarks>
        /// Purpose: Refuse a card or bank account for an organisation of which the donor is not a member before it reaches MattMoney.
        /// Request Flow: PaymentMethodService.AddAsync() -> IPaymentMethodRepository.IsMemberAsync() -> QueryText.PaymentMethodIsMember.
        /// Repository Interaction: QueryText.PaymentMethodIsMember with UserContextData.UserId.
        /// Response Details: True when the donor is an accepted, not deleted member.
        /// </remarks>
        /// <param name="query">The organisation.</param>
        /// <returns>True when the donor is a member.</returns>
        Task<bool> IsMemberAsync(PaymentMethodQueryDTO query);

        #endregion GET Methods

        #region POST Methods

        /// <summary>
        /// Stores a method of the signed-in donor (or revives the one with the same token).
        /// </summary>
        /// <remarks>
        /// Purpose: Keep MattMoney's token of a card or bank account the donor added.
        /// Request Flow: PaymentMethodService -> IPaymentMethodRepository.AddAsync() -> Donor.usp_PaymentMethod_Manage.
        /// Repository Interaction: Donor.usp_PaymentMethod_Manage ActionId 1 with UserContextData.UserId.
        /// Response Details: The outcome (2 when the donor is not a member of the organisation), the method and whether it is Primary.
        /// </remarks>
        /// <param name="input">The tokens and the display fields.</param>
        /// <returns>The outcome.</returns>
        Task<PaymentMethodSavedResult> AddAsync(PaymentMethodSaveDTO input);

        /// <summary>
        /// Makes one of the signed-in donor's methods the Primary one.
        /// </summary>
        /// <remarks>
        /// Purpose: The Primary radio of My Payment Methods.
        /// Request Flow: PaymentMethodService.SetPrimaryAsync() -> IPaymentMethodRepository.SetPrimaryAsync() -> Donor.usp_PaymentMethod_Manage.
        /// Repository Interaction: Donor.usp_PaymentMethod_Manage ActionId 2 with UserContextData.UserId.
        /// Response Details: The outcome (2 when it is not the donor's).
        /// </remarks>
        /// <param name="key">The method.</param>
        /// <returns>The outcome.</returns>
        Task<PaymentMethodSavedResult> SetPrimaryAsync(PaymentMethodKeyDTO key);

        #endregion POST Methods

        #region DELETE Methods

        /// <summary>
        /// Deletes one of the signed-in donor's methods (soft; never the Primary one).
        /// </summary>
        /// <remarks>
        /// Purpose: The delete of My Payment Methods.
        /// Request Flow: PaymentMethodService.DeleteAsync() -> IPaymentMethodRepository.DeleteAsync() -> Donor.usp_PaymentMethod_Manage.
        /// Repository Interaction: Donor.usp_PaymentMethod_Manage ActionId 3 with UserContextData.UserId.
        /// Response Details: The outcome (2 when it is not the donor's, 3 when it is the Primary one).
        /// </remarks>
        /// <param name="key">The method.</param>
        /// <returns>The outcome.</returns>
        Task<PaymentMethodSavedResult> DeleteAsync(PaymentMethodKeyDTO key);

        #endregion DELETE Methods
    }
}
