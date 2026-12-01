namespace CatholicConnect.Donor.Infrastructure.Repositories.Payment
{
    /// <summary>
    /// Dapper (SQL Server) implementation of IPaymentMethodRepository for the Donor microservice.
    /// Infrastructure Responsibility:
    /// - Runs Donor.usp_PaymentMethod_Manage through IDapperHandler with the names of Params. The donor is UserContextData.UserId for every
    ///   action of the signed-in donor (never a value of the request); only the Primary read of the daily job takes the donor of the instalment.
    ///   No card or bank number is ever passed: only MattMoney's tokens, the last 4 digits and the display fields.
    /// </summary>
    public class PaymentMethodRepository(IDapperHandler dapperHandler, UserContextData userContext): IPaymentMethodRepository
    {
        #region GET Methods

        /// <summary>
        /// Lists the signed-in donor's methods of an organisation (no token).
        /// </summary>
        /// <remarks>
        /// Purpose: My Payment Methods and the method picker of Make Donation.
        /// Request Flow: PaymentMethodService.GetListAsync() -> PaymentMethodRepository.GetListAsync() -> Donor.usp_PaymentMethod_Manage.
        /// Validation Details: PaymentMethodQueryDTOValidator ran before the action.
        /// Business Logic: A donor's saved methods of one organisation are a short, bounded list: it is not paged.
        /// Repository Interaction: Donor.usp_PaymentMethod_Manage ActionId 5 (DefaultNumber.Five).
        /// Response Details: The methods, the Primary one first, then the newest.
        /// </remarks>
        /// <param name="query">The organisation.</param>
        /// <returns>The methods.</returns>
        public async Task<List<PaymentMethodResult>> GetListAsync(PaymentMethodQueryDTO query)
        {
            ArgumentNullException.ThrowIfNull(query);
            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.ActionId, (int)DefaultNumber.Five, DbType.Int32);
            parameters.Add(Params.Common.DonorId, userContext.UserId, DbType.Int32);
            parameters.Add(Params.Common.OrganizationId, query.OrganizationId, DbType.Int32);
            var rows = await dapperHandler.QueryAsync<PaymentMethodResult>(StoredProcedure.PaymentMethodManage, parameters, CommandType.StoredProcedure);
            return [.. rows];
        }

        /// <summary>
        /// Reads one of the signed-in donor's methods with its token, for a charge.
        /// </summary>
        /// <remarks>
        /// Purpose: Make Donation with a saved method.
        /// Request Flow: PaymentMethodService.ResolveAsync() -> PaymentMethodRepository.GetForChargeAsync() -> Donor.usp_PaymentMethod_Manage.
        /// Validation Details: None; the method id was validated with the donation.
        /// Business Logic: The method must be the caller's, not deleted and of the organisation given to.
        /// Repository Interaction: Donor.usp_PaymentMethod_Manage ActionId 4 (DefaultNumber.Four).
        /// Response Details: The method with its tokens (server only), or null.
        /// </remarks>
        /// <param name="query">The method and the organisation.</param>
        /// <returns>The method, or null.</returns>
        public async Task<PaymentMethodChargeResult?> GetForChargeAsync(PaymentMethodLookupDTO query)
        {
            ArgumentNullException.ThrowIfNull(query);
            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.ActionId, (int)DefaultNumber.Four, DbType.Int32);
            parameters.Add(Params.Common.PaymentMethodId, query.PaymentMethodId, DbType.Int32);
            parameters.Add(Params.Common.DonorId, userContext.UserId, DbType.Int32);
            parameters.Add(Params.Common.OrganizationId, query.OrganizationId, DbType.Int32);
            return await dapperHandler.QueryFirstOrDefaultAsync<PaymentMethodChargeResult>(StoredProcedure.PaymentMethodManage, parameters, CommandType.StoredProcedure);
        }

        /// <summary>
        /// Reads a donor's Primary method of an organisation with its token.
        /// </summary>
        /// <remarks>
        /// Purpose: Wishlist Pay and the automatic instalments charge the Primary method.
        /// Request Flow: WishlistService / RecurringChargeService -> PaymentMethodRepository.GetPrimaryAsync() -> Donor.usp_PaymentMethod_Manage.
        /// Validation Details: None; the donor comes from UserContextData (Wishlist) or from a claimed instalment (the daily job).
        /// Business Logic: Passes the donor and the organisation.
        /// Repository Interaction: Donor.usp_PaymentMethod_Manage ActionId 6 (DefaultNumber.Six).
        /// Response Details: The Primary method with its tokens (server only), or null.
        /// </remarks>
        /// <param name="query">The donor and the organisation.</param>
        /// <returns>The method, or null.</returns>
        public async Task<PaymentMethodChargeResult?> GetPrimaryAsync(PaymentMethodPrimaryQueryDTO query)
        {
            ArgumentNullException.ThrowIfNull(query);
            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.ActionId, (int)DefaultNumber.Six, DbType.Int32);
            parameters.Add(Params.Common.DonorId, query.DonorId, DbType.Int32);
            parameters.Add(Params.Common.OrganizationId, query.OrganizationId, DbType.Int32);
            return await dapperHandler.QueryFirstOrDefaultAsync<PaymentMethodChargeResult>(StoredProcedure.PaymentMethodManage, parameters, CommandType.StoredProcedure);
        }

        /// <summary>
        /// Tells whether the signed-in donor is an accepted member of an organisation.
        /// </summary>
        /// <remarks>
        /// Purpose: Refuse a card or bank account for an organisation of which the donor is not a member before it reaches MattMoney.
        /// Request Flow: PaymentMethodService.AddAsync() -> PaymentMethodRepository.IsMemberAsync() -> QueryText.PaymentMethodIsMember.
        /// Validation Details: None; the organisation was validated with the method.
        /// Business Logic: The donor is UserContextData.UserId.
        /// Repository Interaction: QueryText.PaymentMethodIsMember (Donor.fn_UserOrganization).
        /// Response Details: True when the donor is an accepted, not deleted member.
        /// </remarks>
        /// <param name="query">The organisation.</param>
        /// <returns>True when the donor is a member.</returns>
        public async Task<bool> IsMemberAsync(PaymentMethodQueryDTO query)
        {
            ArgumentNullException.ThrowIfNull(query);
            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.DonorId, userContext.UserId, DbType.Int32);
            parameters.Add(Params.Common.OrganizationId, query.OrganizationId, DbType.Int32);
            return await dapperHandler.ExecuteScalarAsync<bool>(QueryText.PaymentMethodIsMember, parameters, CommandType.Text);
        }

        #endregion GET Methods

        #region POST Methods

        /// <summary>
        /// Stores a method of the signed-in donor (or revives the one with the same token).
        /// </summary>
        /// <remarks>
        /// Purpose: Keep MattMoney's token of a card or bank account the donor added.
        /// Request Flow: PaymentMethodService -> PaymentMethodRepository.AddAsync() -> Donor.usp_PaymentMethod_Manage.
        /// Validation Details: PaymentMethodAddDTOValidator ran before; MattMoney tokenised the account.
        /// Business Logic: Passes the tokens, the last 4 digits and the display fields typed as the procedure declares them; the card fields only
        /// for a card, the holder type only for a bank account.
        /// Repository Interaction: Donor.usp_PaymentMethod_Manage ActionId 1 (DefaultNumber.One).
        /// Response Details: The outcome row (Outcome, PaymentMethodId, IsPrimary).
        /// </remarks>
        /// <param name="input">The tokens and the display fields.</param>
        /// <returns>The outcome.</returns>
        public async Task<PaymentMethodSavedResult> AddAsync(PaymentMethodSaveDTO input)
        {
            ArgumentNullException.ThrowIfNull(input);
            bool isCard = input.MethodType == PaymentLimits.MethodCard;
            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.ActionId, (int)DefaultNumber.One, DbType.Int32);
            parameters.Add(Params.Common.DonorId, userContext.UserId, DbType.Int32);
            parameters.Add(Params.Common.OrganizationId, input.OrganizationId, DbType.Int32);
            parameters.Add(Params.PaymentMethod.MethodType, input.MethodType, DbType.Byte);
            parameters.Add(Params.PaymentMethod.Token, input.Token, DbType.AnsiString, size: PaymentLimits.TokenMaxLength);
            parameters.Add(Params.PaymentMethod.TokenSf, string.IsNullOrWhiteSpace(input.TokenSf) ? null : input.TokenSf, DbType.AnsiString, size: PaymentLimits.TokenMaxLength);
            parameters.Add(Params.PaymentMethod.Last4, input.Last4, DbType.AnsiStringFixedLength, size: PaymentLimits.Last4Length);
            parameters.Add(Params.PaymentMethod.CardType, isCard ? input.CardType : null, DbType.Byte);
            parameters.Add(Params.PaymentMethod.ExpirationMonth, isCard ? input.ExpirationMonth : null, DbType.Byte);
            parameters.Add(Params.PaymentMethod.ExpirationYear, isCard ? input.ExpirationYear : null, DbType.Int16);
            parameters.Add(Params.PaymentMethod.AchHolderType, isCard ? null : input.AchHolderType, DbType.Byte);
            parameters.Add(Params.PaymentMethod.HolderFirstName, input.HolderFirstName, DbType.String, size: PaymentLimits.HolderNameMaxLength);
            parameters.Add(Params.PaymentMethod.HolderLastName, input.HolderLastName, DbType.String, size: PaymentLimits.HolderNameMaxLength);
            return await dapperHandler.QuerySingleAsync<PaymentMethodSavedResult>(StoredProcedure.PaymentMethodManage, parameters, CommandType.StoredProcedure);
        }

        /// <summary>
        /// Makes one of the signed-in donor's methods the Primary one.
        /// </summary>
        /// <remarks>
        /// Purpose: The Primary radio of My Payment Methods.
        /// Request Flow: PaymentMethodService.SetPrimaryAsync() -> PaymentMethodRepository.SetPrimaryAsync() -> Donor.usp_PaymentMethod_Manage.
        /// Validation Details: PaymentMethodKeyDTOValidator ran before the action.
        /// Business Logic: Passes the method and the caller.
        /// Repository Interaction: Donor.usp_PaymentMethod_Manage ActionId 2 (DefaultNumber.Two).
        /// Response Details: The outcome row (Outcome, PaymentMethodId, IsPrimary).
        /// </remarks>
        /// <param name="key">The method.</param>
        /// <returns>The outcome.</returns>
        public async Task<PaymentMethodSavedResult> SetPrimaryAsync(PaymentMethodKeyDTO key)
        {
            ArgumentNullException.ThrowIfNull(key);
            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.ActionId, (int)DefaultNumber.Two, DbType.Int32);
            parameters.Add(Params.Common.PaymentMethodId, key.PaymentMethodId, DbType.Int32);
            parameters.Add(Params.Common.DonorId, userContext.UserId, DbType.Int32);
            return await dapperHandler.QuerySingleAsync<PaymentMethodSavedResult>(StoredProcedure.PaymentMethodManage, parameters, CommandType.StoredProcedure);
        }

        #endregion POST Methods

        #region DELETE Methods

        /// <summary>
        /// Deletes one of the signed-in donor's methods (soft; never the Primary one).
        /// </summary>
        /// <remarks>
        /// Purpose: The delete of My Payment Methods.
        /// Request Flow: PaymentMethodService.DeleteAsync() -> PaymentMethodRepository.DeleteAsync() -> Donor.usp_PaymentMethod_Manage.
        /// Validation Details: PaymentMethodKeyDTOValidator ran before the action.
        /// Business Logic: Passes the method and the caller.
        /// Repository Interaction: Donor.usp_PaymentMethod_Manage ActionId 3 (DefaultNumber.Three).
        /// Response Details: The outcome row (Outcome, PaymentMethodId, IsPrimary).
        /// </remarks>
        /// <param name="key">The method.</param>
        /// <returns>The outcome.</returns>
        public async Task<PaymentMethodSavedResult> DeleteAsync(PaymentMethodKeyDTO key)
        {
            ArgumentNullException.ThrowIfNull(key);
            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.ActionId, (int)DefaultNumber.Three, DbType.Int32);
            parameters.Add(Params.Common.PaymentMethodId, key.PaymentMethodId, DbType.Int32);
            parameters.Add(Params.Common.DonorId, userContext.UserId, DbType.Int32);
            return await dapperHandler.QuerySingleAsync<PaymentMethodSavedResult>(StoredProcedure.PaymentMethodManage, parameters, CommandType.StoredProcedure);
        }

        #endregion DELETE Methods
    }
}
