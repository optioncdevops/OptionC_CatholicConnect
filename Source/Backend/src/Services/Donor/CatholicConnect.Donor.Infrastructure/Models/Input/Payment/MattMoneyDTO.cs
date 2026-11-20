namespace CatholicConnect.Donor.Infrastructure.Models.Input.Payment
{
    /// <summary>
    /// The keys every MattMoney partner payment call carries (contract, Parties and keys): the organisation's OrgKey and the product's AppKey.
    /// Sent server to server only; never logged.
    /// </summary>
    public class MattMoneyPartnerDTO
    {
        /// <summary>Gets or sets the organisation's OrgKey (decrypted for the call only).</summary>
        public string OrgKey { get; set; } = string.Empty;

        /// <summary>Gets or sets the product's AppKey.</summary>
        public string AppKey { get; set; } = string.Empty;
    }

    /// <summary>
    /// The body of POST api/MMPayment/MMAccessToken (contract 1): opens the hosted page for a payment or an account set-up.
    /// </summary>
    public class MattMoneyAccessTokenDTO: MattMoneyPartnerDTO
    {
        /// <summary>Gets or sets our donation id (0 = account set-up only).</summary>
        public int PaymentId { get; set; }

        /// <summary>Gets or sets our user id of the payer.</summary>
        public int PartnerUserId { get; set; }

        /// <summary>Gets or sets the payer's MattMoney id (0 = none yet).</summary>
        public int MMUserId { get; set; }

        /// <summary>Gets or sets the amount (decimal(18,2); 0 for set-up only).</summary>
        public decimal Amount { get; set; }

        /// <summary>Gets or sets a value indicating whether the account is kept for later automatic charges.</summary>
        public bool IsRecurring { get; set; }

        /// <summary>Gets or sets a value indicating whether the payer adds or changes the saved account.</summary>
        public bool IsChangeAccount { get; set; }

        /// <summary>Gets or sets the absolute return address (MattMoney:ReturnUrl, allow-listed by MattMoney).</summary>
        public string RedirectUrl { get; set; } = string.Empty;

        /// <summary>Gets or sets the payer's e-mail.</summary>
        public string Email { get; set; } = string.Empty;

        /// <summary>Gets or sets the payer's first name.</summary>
        public string FirstName { get; set; } = string.Empty;

        /// <summary>Gets or sets the payer's last name.</summary>
        public string LastName { get; set; } = string.Empty;
    }

    /// <summary>
    /// The body of POST api/MMAutoPayment (contract 3): charges the payer's saved account; idempotent per (OrgKey, PaymentId) at MattMoney.
    /// </summary>
    public class MattMoneyAutoPaymentDTO: MattMoneyPartnerDTO
    {
        /// <summary>Gets or sets the payer's MattMoney id.</summary>
        public int MMUserId { get; set; }

        /// <summary>Gets or sets our donation id.</summary>
        public int PaymentId { get; set; }

        /// <summary>Gets or sets the amount (decimal(18,2)).</summary>
        public decimal PaymentAmount { get; set; }
    }

    /// <summary>
    /// The body of POST api/MMUpdateOrgDetails (contract 6): registers an organisation (header X-MattMoney-Platform-Key carries the platform key).
    /// </summary>
    public class MattMoneyOrganizationDTO
    {
        /// <summary>Gets or sets the product's AppKey.</summary>
        public string AppKey { get; set; } = string.Empty;

        /// <summary>Gets or sets our organisation id.</summary>
        public int PartnerOrganizationId { get; set; }

        /// <summary>Gets or sets the name.</summary>
        public string OrganizationName { get; set; } = string.Empty;

        /// <summary>Gets or sets the street address.</summary>
        public string? Address { get; set; }

        /// <summary>Gets or sets the city.</summary>
        public string? City { get; set; }

        /// <summary>Gets or sets the state.</summary>
        public string? State { get; set; }

        /// <summary>Gets or sets the postal code.</summary>
        public string? Zip { get; set; }

        /// <summary>Gets or sets the e-mail.</summary>
        public string? Email { get; set; }

        /// <summary>Gets or sets the phone.</summary>
        public string? Phone { get; set; }
    }
}
