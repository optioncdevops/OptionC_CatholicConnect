namespace CatholicConnect.Donor.Infrastructure.Repositories.Payment
{
    /// <summary>
    /// Dapper (SQL Server) implementation of IPaymentProviderRepository for the Donor microservice.
    /// Infrastructure Responsibility:
    /// - Runs dbo.usp_OrganizationPayment_Manage ActionId 1 through IDapperHandler with the names of Params. The keys are decrypted in SQL Server with the
    ///   passphrase passed as a typed parameter (never in the database, a script or a log). They are saved by the Acutis portal (owner decision 2026-12-01).
    /// </summary>
    public class PaymentProviderRepository(IDapperHandler dapperHandler): IPaymentProviderRepository
    {
        #region GET Methods

        /// <summary>
        /// Reads the decrypted keys of an organisation.
        /// </summary>
        /// <remarks>
        /// Purpose: Every MattMoney call carries them; a webhook must carry the OrgKey in Custom1.
        /// Request Flow: MattMoneyPaymentGateway / PaymentService -> PaymentProviderRepository.GetOrganizationKeyAsync() -> dbo.usp_OrganizationPayment_Manage.
        /// Validation Details: None; the organisation comes from the server.
        /// Business Logic: Passes the organisation and the passphrase (nvarchar(128)).
        /// Repository Interaction: dbo.usp_OrganizationPayment_Manage ActionId 1 (DefaultNumber.One).
        /// Response Details: The keys (NULL with another passphrase) and the flags, or null when the organisation has no OrgKey.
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
