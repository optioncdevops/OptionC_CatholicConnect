namespace CatholicConnect.ParishAcutis.Infrastructure.Models.Output.Organization
{
    /// <summary>
    /// The payment settings of an organisation for the Payment Settings tab (dbo.usp_OrganizationPayment_Manage ActionId 2): never a key, only whether one is stored.
    /// </summary>
    public class OrganizationPaymentResult
    {
        /// <summary>Gets or sets the organisation identifier.</summary>
        public int OrganizationId { get; set; }

        /// <summary>Gets or sets the MattMoney organisation id, or null when none is saved.</summary>
        public int? ProviderOrganizationId { get; set; }

        /// <summary>Gets or sets a value indicating whether an Organization Key is stored.</summary>
        public bool HasOrgKey { get; set; }

        /// <summary>Gets or sets a value indicating whether an Application Key is stored.</summary>
        public bool HasAppKey { get; set; }

        /// <summary>Gets or sets a value indicating whether the organisation takes credit cards.</summary>
        public bool IsCardEnabled { get; set; }

        /// <summary>Gets or sets a value indicating whether the organisation takes eCheck (ACH).</summary>
        public bool IsAchEnabled { get; set; }

        /// <summary>Gets or sets when the settings were last saved, or null when never.</summary>
        public DateTime? SettingsUpdatedOn { get; set; }
    }

    /// <summary>
    /// The answer of a save (dbo.usp_OrganizationPayment_Manage ActionId 3): the outcome (OrganizationPaymentOutcome), the organisation and whether it can now take payments
    /// (an Organization Key and at least one method).
    /// </summary>
    public class OrganizationPaymentSaveResult: OrganizationSaveResult
    {
        /// <summary>Gets or sets a value indicating whether the organisation can take payments.</summary>
        public bool CanPay { get; set; }
    }

    /// <summary>
    /// The answer of MattMoney's api/FuzeHealthCheck: its status code (0 approved) and description. Field names are MattMoney's.
    /// </summary>
    public class MattMoneyHealthResult
    {
        /// <summary>Gets or sets the status code (0 approved).</summary>
        public int StatusCode { get; set; }

        /// <summary>Gets or sets MattMoney's description of the result.</summary>
        public string? StatusMessage { get; set; }
    }
}
