namespace CatholicConnect.Donor.Infrastructure.Interfaces.Payment
{
    /// <summary>
    /// Repository interface of the MattMoney set-up of organisations (Donor.usp_PaymentProvider_Manage, script 040) in the Donor microservice.
    /// Repository Responsibility:
    /// - Declares the read of an organisation's decrypted key, the registration details, the store of a registration answer (the key encrypted
    ///   in SQL Server) and the signed settings push.
    /// </summary>
    public interface IPaymentProviderRepository
    {
        #region GET Methods

        /// <summary>
        /// Reads the MattMoney key of an organisation.
        /// </summary>
        /// <remarks>
        /// Purpose: Every partner call carries the organisation's OrgKey (contract 1, 3).
        /// Request Flow: MattMoneyPaymentGateway -> IPaymentProviderRepository.GetOrganizationKeyAsync() -> SQL Server.
        /// Validation Details: None.
        /// Business Logic: With CallerMustBeMember the signed-in caller (UserContextData.UserId) must be an accepted member of the organisation.
        /// Repository Interaction: Donor.usp_PaymentProvider_Manage ActionId 1 (DefaultNumber.One).
        /// Response Details: The key row, or null.
        /// </remarks>
        /// <param name="query">The organisation, the member check and the passphrase.</param>
        /// <returns>The key row, or null.</returns>
        Task<PaymentOrganizationKeyResult?> GetOrganizationKeyAsync(PaymentOrganizationKeyQueryDTO query);

        /// <summary>
        /// Reads the registration details of an organisation.
        /// </summary>
        /// <remarks>
        /// Purpose: The body of MMUpdateOrgDetails (contract 6).
        /// Request Flow: PaymentAccountService -> IPaymentProviderRepository.GetRegistrationAsync() -> SQL Server.
        /// Validation Details: None.
        /// Business Logic: Found 0 none, 1 found, 2 an OptionC school.
        /// Repository Interaction: Donor.usp_PaymentProvider_Manage ActionId 2 (DefaultNumber.Two), two result sets.
        /// Response Details: The lookup code and the details.
        /// </remarks>
        /// <param name="organizationId">The organisation.</param>
        /// <returns>The lookup.</returns>
        Task<PaymentRegistrationLookupResult> GetRegistrationAsync(int organizationId);

        #endregion GET Methods

        #region POST Methods

        /// <summary>
        /// Stores a registration answer: MattMoney's id and the OrgKey, encrypted by the procedure.
        /// </summary>
        /// <remarks>
        /// Purpose: The OrgKey is returned once by MMUpdateOrgDetails (contract 6) and kept server side only.
        /// Request Flow: PaymentAccountService -> IPaymentProviderRepository.SaveRegistrationAsync() -> SQL Server.
        /// Validation Details: None; the values come from the gateway.
        /// Business Logic: RegisteredBy is UserContextData.UserId.
        /// Repository Interaction: Donor.usp_PaymentProvider_Manage ActionId 3 (DefaultNumber.Three).
        /// Response Details: The outcome (1 done, 2 not found, 3 the provider id belongs to another organisation).
        /// </remarks>
        /// <param name="input">The registration answer.</param>
        /// <returns>The outcome.</returns>
        Task<PaymentOrganizationSettingsResult> SaveRegistrationAsync(PaymentRegistrationSaveDTO input);

        /// <summary>
        /// Applies a signed settings push of MattMoney to an organisation.
        /// </summary>
        /// <remarks>
        /// Purpose: Contract 6 (legacy anonymous api/MattMoneySettings, dbo.UpdateMMSettings by MMOrganizationId, D-A.4).
        /// Request Flow: PaymentService -> IPaymentProviderRepository.ApplyOrganizationSettingsAsync() -> SQL Server.
        /// Validation Details: None; the signature was checked and PaymentOrganizationSettingsDTOValidator ran before the action.
        /// Business Logic: Matched on both the organisation and MattMoney's id; dbo.MattMoneyDetails follows whether it can take payments.
        /// Repository Interaction: Donor.usp_PaymentProvider_Manage ActionId 4 (DefaultNumber.Four).
        /// Response Details: The outcome and CanPay.
        /// </remarks>
        /// <param name="input">The settings.</param>
        /// <returns>The outcome.</returns>
        Task<PaymentOrganizationSettingsResult> ApplyOrganizationSettingsAsync(PaymentOrganizationSettingsDTO input);

        #endregion POST Methods
    }
}
