namespace CatholicConnect.Donor.Infrastructure.Repositories.Payment
{
    /// <summary>
    /// Dapper (SQL Server) implementation of IPaymentProviderRepository for the Donor microservice.
    /// Infrastructure Responsibility:
    /// - Runs Donor.usp_PaymentProvider_Manage through IDapperHandler with the names of Params. The OrgKey is encrypted and decrypted in SQL
    ///   Server with the passphrase passed as a typed parameter (never in the database, a script or a log); the organisation of the Payment
    ///   Settings is UserContextData.OrganizationId.
    /// </summary>
    public class PaymentProviderRepository(IDapperHandler dapperHandler, UserContextData userContext): IPaymentProviderRepository
    {
        #region GET Methods

        /// <summary>
        /// Reads the decrypted OrgKey of an organisation.
        /// </summary>
        /// <remarks>
        /// Purpose: Every MattMoney call carries it; a webhook must carry it in Custom1.
        /// Request Flow: MattMoneyPaymentGateway / PaymentService -> PaymentProviderRepository.GetOrganizationKeyAsync() -> Donor.usp_PaymentProvider_Manage.
        /// Validation Details: None; the organisation comes from the server.
        /// Business Logic: Passes the organisation and the passphrase (nvarchar(128)).
        /// Repository Interaction: Donor.usp_PaymentProvider_Manage ActionId 1 (DefaultNumber.One).
        /// Response Details: The key (NULL with another passphrase) and the flags, or null when the organisation has no key.
        /// </remarks>
        /// <param name="query">The organisation and the passphrase.</param>
        /// <returns>The key, or null.</returns>
        public async Task<PaymentOrganizationKeyResult?> GetOrganizationKeyAsync(PaymentOrganizationKeyQueryDTO query)
        {
            ArgumentNullException.ThrowIfNull(query);
            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.ActionId, (int)DefaultNumber.One, DbType.Int32);
            parameters.Add(Params.Common.OrganizationId, query.OrganizationId, DbType.Int32);
            parameters.Add(Params.Common.EncryptionKey, query.EncryptionKey, DbType.String, size: PaymentLimits.EncryptionKeyMaxLength);
            return await dapperHandler.QueryFirstOrDefaultAsync<PaymentOrganizationKeyResult>(StoredProcedure.PaymentProviderManage, parameters, CommandType.StoredProcedure);
        }

        /// <summary>
        /// Reads the Payment Settings of the signed-in Admin's organisation (never the key).
        /// </summary>
        /// <remarks>
        /// Purpose: The Payment Settings page.
        /// Request Flow: PaymentSettingsService.GetSettingsAsync() -> PaymentProviderRepository.GetSettingsAsync() -> Donor.usp_PaymentProvider_Manage.
        /// Validation Details: None.
        /// Business Logic: The organisation is UserContextData.OrganizationId.
        /// Repository Interaction: Donor.usp_PaymentProvider_Manage ActionId 2 (DefaultNumber.Two).
        /// Response Details: The settings, or null when the organisation does not exist.
        /// </remarks>
        /// <returns>The settings, or null.</returns>
        public async Task<PaymentSettingsResult?> GetSettingsAsync()
        {
            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.ActionId, (int)DefaultNumber.Two, DbType.Int32);
            parameters.Add(Params.Common.OrganizationId, userContext.OrganizationId, DbType.Int32);
            return await dapperHandler.QueryFirstOrDefaultAsync<PaymentSettingsResult>(StoredProcedure.PaymentProviderManage, parameters, CommandType.StoredProcedure);
        }

        #endregion GET Methods

        #region POST Methods

        /// <summary>
        /// Saves the Payment Settings of an organisation (the key encrypted; dbo.MattMoneyDetails mirrored).
        /// </summary>
        /// <remarks>
        /// Purpose: The Admin enters MattMoney's id and OrgKey after MattMoney registered the organisation.
        /// Request Flow: PaymentSettingsService.SaveSettingsAsync() -> PaymentProviderRepository.SaveSettingsAsync() -> Donor.usp_PaymentProvider_Manage.
        /// Validation Details: PaymentSettingsDTOValidator ran before the action; the key was checked with MattMoney by the service.
        /// Business Logic: A null or empty OrgKey or AppKey keeps the stored one; the registering user is UserContextData.UserId.
        /// Repository Interaction: Donor.usp_PaymentProvider_Manage ActionId 3 (DefaultNumber.Three).
        /// Response Details: The outcome row (Outcome, OrganizationId, CanPay).
        /// </remarks>
        /// <param name="input">The organisation, the settings and the passphrase.</param>
        /// <returns>The outcome.</returns>
        public async Task<PaymentOrganizationSettingsResult> SaveSettingsAsync(PaymentSettingsSaveDTO input)
        {
            ArgumentNullException.ThrowIfNull(input);
            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.ActionId, (int)DefaultNumber.Three, DbType.Int32);
            parameters.Add(Params.Common.OrganizationId, input.OrganizationId, DbType.Int32);
            parameters.Add(Params.Common.ProviderOrganizationId, input.ProviderOrganizationId, DbType.Int32);
            parameters.Add(Params.Common.OrgKey, string.IsNullOrWhiteSpace(input.OrgKey) ? null : input.OrgKey.Trim(), DbType.String, size: PaymentLimits.OrgKeyMaxLength);
            parameters.Add(Params.PaymentSettings.AppKey, string.IsNullOrWhiteSpace(input.AppKey) ? null : input.AppKey.Trim(), DbType.String, size: PaymentLimits.OrgKeyMaxLength);
            parameters.Add(Params.Common.EncryptionKey, input.EncryptionKey, DbType.String, size: PaymentLimits.EncryptionKeyMaxLength);
            parameters.Add(Params.Common.UserId, userContext.UserId, DbType.Int32);
            parameters.Add(Params.PaymentSettings.IsCardEnabled, input.IsCardEnabled, DbType.Boolean);
            parameters.Add(Params.PaymentSettings.IsAchEnabled, input.IsAchEnabled, DbType.Boolean);
            return await dapperHandler.QuerySingleAsync<PaymentOrganizationSettingsResult>(StoredProcedure.PaymentProviderManage, parameters, CommandType.StoredProcedure);
        }

        #endregion POST Methods
    }
}
