namespace CatholicConnect.ParishAcutis.Infrastructure.Models.Input.Organization
{
    /// <summary>
    /// The body of POST OrganizationPayment/SaveOrganizationPayment (the Payment Settings tab of Edit Organization): the organisation chosen on the screen, its MattMoney
    /// organisation id, the keys MattMoney issued and the methods it takes. The keys are write-only: they are never read back. The user who saves is UserContextData.
    /// </summary>
    public class OrganizationPaymentDTO
    {
        /// <summary>Gets or sets the organisation (dbo.Organizations.OrganizationId of optionccom_ed).</summary>
        public int OrganizationId { get; set; }

        /// <summary>Gets or sets the MattMoney organisation id.</summary>
        public int ProviderOrganizationId { get; set; }

        /// <summary>Gets or sets the Organization Key MattMoney issued, or null / empty to keep the stored one.</summary>
        public string? OrgKey { get; set; }

        /// <summary>Gets or sets the Application Key of the organisation's product at MattMoney, or null / empty to keep the stored one.</summary>
        public string? AppKey { get; set; }

        /// <summary>Gets or sets a value indicating whether the organisation takes credit cards.</summary>
        public bool IsCardEnabled { get; set; }

        /// <summary>Gets or sets a value indicating whether the organisation takes eCheck (ACH).</summary>
        public bool IsAchEnabled { get; set; }
    }

    /// <summary>
    /// The settings saved for an organisation (dbo.usp_OrganizationPayment_Manage ActionId 3): the body, the keys trimmed (null keeps the stored one) and the passphrase.
    /// </summary>
    public class OrganizationPaymentSaveDTO: OrganizationPaymentDTO
    {
        /// <summary>Gets or sets the passphrase the keys are encrypted with (MattMoney:OrgKeyEncryptionKey).</summary>
        public string EncryptionKey { get; set; } = string.Empty;
    }

    /// <summary>
    /// The body of MattMoney's api/FuzeHealthCheck: the Organization Key to check. Sent server to server only; never logged. The field name is MattMoney's.
    /// </summary>
    public class MattMoneyOrganizationKeyDTO
    {
        /// <summary>Gets or sets the Organization Key.</summary>
        public string OrgKey { get; set; } = string.Empty;
    }
}
