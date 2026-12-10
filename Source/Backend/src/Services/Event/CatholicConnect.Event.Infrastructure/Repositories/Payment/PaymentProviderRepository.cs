namespace CatholicConnect.Event.Infrastructure.Repositories.Payment
{
    /// <summary>
    /// Dapper (SQL Server) implementation of IPaymentProviderRepository for the Event microservice.
    /// Infrastructure Responsibility:
    /// - Runs dbo.usp_OrganizationPayment_Manage ActionId 1 through IDapperHandler with the names of Params. The keys are decrypted in SQL Server with the passphrase passed
    ///   as a typed parameter (never in the database, a script or a log).
    /// </summary>
    public class PaymentProviderRepository(IDapperHandler dapperHandler): IPaymentProviderRepository
    {
        #region GET Methods

        /// <summary>
        /// Reads the decrypted keys of an organisation.
        /// </summary>
        /// <remarks>
        /// Purpose: Every MattMoney call of a card payment carries them.
        /// Request Flow: MattMoneyPaymentGateway.ChargeCardAsync() -> PaymentProviderRepository.GetOrganizationKeyAsync() -> dbo.usp_OrganizationPayment_Manage.
        /// Validation Details: None; the organisation comes from the stored event.
        /// Business Logic: Passes the organisation and the passphrase (nvarchar(128)).
        /// Repository Interaction: dbo.usp_OrganizationPayment_Manage ActionId 1 (DefaultNumber.One).
        /// Response Details: The keys (NULL with another passphrase) and the flags, or null when the organisation has no key.
        /// </remarks>
        /// <param name="query">The organisation and the passphrase.</param>
        /// <returns>The keys, or null.</returns>
        public async Task<PaymentOrganizationKeyResult?> GetOrganizationKeyAsync(PaymentOrganizationKeyQueryDTO query)
        {
            ArgumentNullException.ThrowIfNull(query);
            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.ActionId, (int)DefaultNumber.One, DbType.Int32);
            parameters.Add(Params.Common.OrganizationId, query.OrganizationId, DbType.Int32);
            parameters.Add(Params.Common.EncryptionKey, query.EncryptionKey, DbType.String, size: PaymentLimits.EncryptionKeyMaxLength);
            return await dapperHandler.QueryFirstOrDefaultAsync<PaymentOrganizationKeyResult>(StoredProcedure.OrganizationPaymentManage, parameters, CommandType.StoredProcedure);
        }

        #endregion GET Methods
    }
}
