namespace CatholicConnect.Donor.Infrastructure.Repositories.Payment
{
    /// <summary>
    /// Dapper (SQL Server) implementation of IPaymentProviderRepository for the Donor microservice.
    /// Infrastructure Responsibility:
    /// - Runs Donor.usp_PaymentProvider_Manage through IDapperHandler with the names of Params. The OrgKey is encrypted and decrypted in SQL Server
    ///   (ENCRYPTBYPASSPHRASE, AES-256) with the passphrase of the settings, passed as a typed parameter; the key is never stored in clear.
    /// </summary>
    public class PaymentProviderRepository(IDapperHandler dapperHandler, UserContextData userContext): IPaymentProviderRepository
    {
        #region GET Methods

        /// <summary>
        /// Reads the MattMoney key of an organisation.
        /// </summary>
        /// <remarks>
        /// Purpose: Every partner call carries the organisation's OrgKey (contract 1, 3).
        /// Request Flow: MattMoneyPaymentGateway -> PaymentProviderRepository.GetOrganizationKeyAsync() -> Donor.usp_PaymentProvider_Manage.
        /// Validation Details: None.
        /// Business Logic: With CallerMustBeMember the procedure gets UserContextData.UserId and answers only an organisation he is an accepted
        /// member of; otherwise @UserId is NULL (the daily job and a payment of an already checked form).
        /// Repository Interaction: Donor.usp_PaymentProvider_Manage ActionId 1 (DefaultNumber.One).
        /// Response Details: The key row, or null.
        /// </remarks>
        /// <param name="query">The organisation, the member check and the passphrase.</param>
        /// <returns>The key row, or null.</returns>
        public async Task<PaymentOrganizationKeyResult?> GetOrganizationKeyAsync(PaymentOrganizationKeyQueryDTO query)
        {
            ArgumentNullException.ThrowIfNull(query);
            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.ActionId, (int)DefaultNumber.One, DbType.Int32);
            parameters.Add(Params.Common.OrganizationId, query.OrganizationId, DbType.Int32);
            parameters.Add(Params.Common.EncryptionKey, query.EncryptionKey, DbType.String, size: PaymentLimits.EncryptionKeyMaxLength);
            parameters.Add(Params.Common.UserId, query.CallerMustBeMember ? userContext.UserId : null, DbType.Int32);
            var row = await dapperHandler.QueryFirstOrDefaultAsync<PaymentOrganizationKeyResult>(StoredProcedure.PaymentProviderManage, parameters, CommandType.StoredProcedure);
            return row;
        }

        /// <summary>
        /// Reads the registration details of an organisation.
        /// </summary>
        /// <remarks>
        /// Purpose: The body of MMUpdateOrgDetails (contract 6).
        /// Request Flow: PaymentAccountService -> PaymentProviderRepository.GetRegistrationAsync() -> Donor.usp_PaymentProvider_Manage.
        /// Validation Details: None.
        /// Business Logic: Result set 1 is the lookup code, result set 2 the details (only when found).
        /// Repository Interaction: Donor.usp_PaymentProvider_Manage ActionId 2 (DefaultNumber.Two) through IDapperHandler.QueryMultipleAsync.
        /// Response Details: The lookup code and the details.
        /// </remarks>
        /// <param name="organizationId">The organisation.</param>
        /// <returns>The lookup.</returns>
        public async Task<PaymentRegistrationLookupResult> GetRegistrationAsync(int organizationId)
        {
            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.ActionId, (int)DefaultNumber.Two, DbType.Int32);
            parameters.Add(Params.Common.OrganizationId, organizationId, DbType.Int32);
            var lookup = await dapperHandler.QueryMultipleAsync(StoredProcedure.PaymentProviderManage, parameters, async grid => new PaymentRegistrationLookupResult { Found = await grid.ReadSingleAsync<int>(), Organization = await grid.ReadFirstOrDefaultAsync<PaymentRegistrationResult>() }, CommandType.StoredProcedure);
            return lookup;
        }

        #endregion GET Methods

        #region POST Methods

        /// <summary>
        /// Stores a registration answer: MattMoney's id and the OrgKey, encrypted by the procedure.
        /// </summary>
        /// <remarks>
        /// Purpose: The OrgKey is returned once by MMUpdateOrgDetails (contract 6) and kept server side only.
        /// Request Flow: PaymentAccountService -> PaymentProviderRepository.SaveRegistrationAsync() -> Donor.usp_PaymentProvider_Manage.
        /// Validation Details: None; the values come from the gateway.
        /// Business Logic: RegisteredBy is UserContextData.UserId.
        /// Repository Interaction: Donor.usp_PaymentProvider_Manage ActionId 3 (DefaultNumber.Three).
        /// Response Details: The outcome (1 done, 2 not found, 3 the provider id belongs to another organisation).
        /// </remarks>
        /// <param name="input">The registration answer.</param>
        /// <returns>The outcome.</returns>
        public async Task<PaymentOrganizationSettingsResult> SaveRegistrationAsync(PaymentRegistrationSaveDTO input)
        {
            ArgumentNullException.ThrowIfNull(input);
            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.ActionId, (int)DefaultNumber.Three, DbType.Int32);
            parameters.Add(Params.Common.OrganizationId, input.OrganizationId, DbType.Int32);
            parameters.Add(Params.Common.ProviderOrganizationId, input.ProviderOrganizationId, DbType.Int32);
            parameters.Add(Params.Common.OrgKey, input.OrgKey, DbType.String, size: PaymentLimits.OrgKeyMaxLength);
            parameters.Add(Params.Common.EncryptionKey, input.EncryptionKey, DbType.String, size: PaymentLimits.EncryptionKeyMaxLength);
            parameters.Add(Params.Common.UserId, userContext.UserId, DbType.Int32);
            var outcome = await dapperHandler.QuerySingleAsync<PaymentOrganizationSettingsResult>(StoredProcedure.PaymentProviderManage, parameters, CommandType.StoredProcedure);
            return outcome;
        }

        /// <summary>
        /// Applies a signed settings push of MattMoney to an organisation.
        /// </summary>
        /// <remarks>
        /// Purpose: Contract 6 (legacy anonymous api/MattMoneySettings).
        /// Request Flow: PaymentService -> PaymentProviderRepository.ApplyOrganizationSettingsAsync() -> Donor.usp_PaymentProvider_Manage.
        /// Validation Details: None; the signature was checked and PaymentOrganizationSettingsDTOValidator ran before the action.
        /// Business Logic: Passes both ids and the three flags.
        /// Repository Interaction: Donor.usp_PaymentProvider_Manage ActionId 4 (DefaultNumber.Four).
        /// Response Details: The outcome and CanPay.
        /// </remarks>
        /// <param name="input">The settings.</param>
        /// <returns>The outcome.</returns>
        public async Task<PaymentOrganizationSettingsResult> ApplyOrganizationSettingsAsync(PaymentOrganizationSettingsDTO input)
        {
            ArgumentNullException.ThrowIfNull(input);
            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.ActionId, (int)DefaultNumber.Four, DbType.Int32);
            parameters.Add(Params.Common.OrganizationId, input.PartnerOrganizationId, DbType.Int32);
            parameters.Add(Params.Common.ProviderOrganizationId, input.MMOrganizationId, DbType.Int32);
            parameters.Add(Params.Common.IsActive, input.IsActive, DbType.Boolean);
            parameters.Add(Params.Payment.IsCardEnabled, input.IsCardEnabled, DbType.Boolean);
            parameters.Add(Params.Payment.IsAchEnabled, input.IsAchEnabled, DbType.Boolean);
            var outcome = await dapperHandler.QuerySingleAsync<PaymentOrganizationSettingsResult>(StoredProcedure.PaymentProviderManage, parameters, CommandType.StoredProcedure);
            return outcome;
        }

        #endregion POST Methods
    }
}
