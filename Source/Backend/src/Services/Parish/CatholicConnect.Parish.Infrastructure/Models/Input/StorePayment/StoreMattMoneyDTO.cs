namespace CatholicConnect.Parish.Infrastructure.Models.Input.StorePayment
{
    /// <summary>
    /// The key every MattMoney partner call carries (contract v3, Parties and keys): the organisation's OrgKey. Sent server to server only; never logged. Field names are MattMoney's (it reads them case-insensitively).
    /// </summary>
    public class StoreMattMoneyOrganizationKeyDTO
    {
        /// <summary>Gets or sets the organisation's OrgKey (decrypted for the call only).</summary>
        public string OrgKey { get; set; } = string.Empty;
    }

    /// <summary>
    /// A partner call that also carries the AppKey of the store's own product on MattMoney. Sent server to server only; never logged.
    /// </summary>
    public class StoreMattMoneyPartnerDTO: StoreMattMoneyOrganizationKeyDTO
    {
        /// <summary>Gets or sets the Application Key (decrypted for the call only).</summary>
        public string AppKey { get; set; } = string.Empty;
    }

    /// <summary>
    /// The holder of an account stored with MattMoney.
    /// </summary>
    public class StoreMattMoneyAccountHolderDTO: StoreMattMoneyPartnerDTO
    {
        /// <summary>Gets or sets the holder's first name.</summary>
        public string FirstName { get; set; } = string.Empty;

        /// <summary>Gets or sets the holder's last name.</summary>
        public string LastName { get; set; } = string.Empty;

        /// <summary>Gets or sets the payer's e-mail (optional).</summary>
        public string? EmailAddress { get; set; }
    }

    /// <summary>
    /// The body of api/CreateCCAccount: a card, in memory on its way to MattMoney only.
    /// </summary>
    public class StoreMattMoneyCardAccountDTO: StoreMattMoneyAccountHolderDTO
    {
        /// <summary>Gets or sets the card type (1 American Express, 2 Discover, 3 MasterCard, 4 Visa).</summary>
        public int CardType { get; set; }

        /// <summary>Gets or sets the card number.</summary>
        public string CardNumber { get; set; } = string.Empty;

        /// <summary>Gets or sets the expiry month (1 to 12).</summary>
        public int ExpirationMonth { get; set; }

        /// <summary>Gets or sets the expiry year (four digits).</summary>
        public int ExpirationYear { get; set; }

        /// <summary>Gets or sets the security code.</summary>
        [JsonPropertyName("CVV")]
        public string Cvv { get; set; } = string.Empty;
    }

    /// <summary>
    /// The body of api/CreateACHAccount: a bank account, in memory on its way to MattMoney only.
    /// </summary>
    public class StoreMattMoneyBankAccountDTO: StoreMattMoneyAccountHolderDTO
    {
        /// <summary>Gets or sets the account number.</summary>
        public string AccountNo { get; set; } = string.Empty;

        /// <summary>Gets or sets the routing number.</summary>
        public string RoutingNo { get; set; } = string.Empty;

        /// <summary>Gets or sets the account type (0 Checking).</summary>
        [JsonPropertyName("ACHType")]
        public int AchType { get; set; }

        /// <summary>Gets or sets the holder type (0 Personal, 1 Business).</summary>
        [JsonPropertyName("ACHAccountHolderType")]
        public int AchAccountHolderType { get; set; }
    }

    /// <summary>
    /// The body of api/CCSale and api/ACHSale: the token of the stored account and the amount.
    /// </summary>
    public class StoreMattMoneySaleDTO: StoreMattMoneyPartnerDTO
    {
        /// <summary>Gets or sets the token MattMoney answered to the account call.</summary>
        public string Token { get; set; } = string.Empty;

        /// <summary>Gets or sets the second token of the account call (optional).</summary>
        [JsonPropertyName("Token_SF")]
        public string? TokenSf { get; set; }

        /// <summary>Gets or sets the amount (the stored order total).</summary>
        public decimal Amount { get; set; }

        /// <summary>Gets or sets the reference (STO- and the attempt id).</summary>
        public string? Custom1 { get; set; }

        /// <summary>Gets or sets the payer's e-mail (optional).</summary>
        public string? EmailAddress { get; set; }

        /// <summary>Gets or sets the card type (a card sale only).</summary>
        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
        public int? CardType { get; set; }

        /// <summary>Gets or sets the attempt id.</summary>
        public int ReferenceNumber { get; set; }
    }
}
