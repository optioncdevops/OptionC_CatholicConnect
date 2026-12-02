namespace CatholicConnect.Donor.Infrastructure.Models.Input.Payment
{
    /// <summary>
    /// The key every MattMoney partner call carries (contract v3, Parties and keys): the organisation's OrgKey. Sent server to server only; never
    /// logged. Field names are MattMoney's (it reads them case-insensitively).
    /// </summary>
    public class MattMoneyOrganizationKeyDTO
    {
        /// <summary>Gets or sets the organisation's OrgKey (decrypted for the call only).</summary>
        public string OrgKey { get; set; } = string.Empty;
    }

    /// <summary>
    /// The keys of a MattMoney call made for the "Catholic Connect Donor" product: the OrgKey and the product's AppKey (MattMoney scopes tokens and
    /// webhooks per product).
    /// </summary>
    public class MattMoneyPartnerDTO: MattMoneyOrganizationKeyDTO
    {
        /// <summary>Gets or sets the product's AppKey.</summary>
        public string AppKey { get; set; } = string.Empty;
    }

    /// <summary>
    /// The account holder of POST api/CreateCCAccount and api/CreateACHAccount (contract v3 section 1).
    /// </summary>
    public class MattMoneyAccountHolderDTO: MattMoneyPartnerDTO
    {
        /// <summary>Gets or sets the holder's first name (at most 32 characters).</summary>
        public string FirstName { get; set; } = string.Empty;

        /// <summary>Gets or sets the holder's last name (at most 32 characters).</summary>
        public string LastName { get; set; } = string.Empty;

        /// <summary>Gets or sets the payer's e-mail (at most 50 characters), or null.</summary>
        public string? EmailAddress { get; set; }
    }

    /// <summary>
    /// The body of POST api/CreateCCAccount: the card to tokenise. The number and the CVV exist only in memory for this call and are never logged.
    /// </summary>
    public class MattMoneyCardAccountDTO: MattMoneyAccountHolderDTO
    {
        /// <summary>Gets or sets the card type: 1 American Express, 2 Discover, 3 MasterCard, 4 Visa.</summary>
        public int CardType { get; set; }

        /// <summary>Gets or sets the card number, digits only.</summary>
        public string CardNumber { get; set; } = string.Empty;

        /// <summary>Gets or sets the expiry month (1 to 12).</summary>
        public int ExpirationMonth { get; set; }

        /// <summary>Gets or sets the expiry year (four digits).</summary>
        public int ExpirationYear { get; set; }

        /// <summary>Gets or sets the card security code (3 or 4 digits).</summary>
        [JsonPropertyName("CVV")]
        public string Cvv { get; set; } = string.Empty;
    }

    /// <summary>
    /// The body of POST api/CreateACHAccount: the bank account to tokenise. The routing and account numbers exist only in memory for this call.
    /// </summary>
    public class MattMoneyBankAccountDTO: MattMoneyAccountHolderDTO
    {
        /// <summary>Gets or sets the account number (7 to 17 digits).</summary>
        public string AccountNo { get; set; } = string.Empty;

        /// <summary>Gets or sets the routing number (9 digits).</summary>
        public string RoutingNo { get; set; } = string.Empty;

        /// <summary>Gets or sets the account type: 0 Checking (the only one Donor sends, as MattMoney's own form), 1 Savings.</summary>
        [JsonPropertyName("ACHType")]
        public int AchType { get; set; }

        /// <summary>Gets or sets the holder type: 0 Personal, 1 Business.</summary>
        [JsonPropertyName("ACHAccountHolderType")]
        public int AchAccountHolderType { get; set; }
    }

    /// <summary>
    /// The stored account a sale, void or refund is made with (contract v3 sections 2 and 3).
    /// </summary>
    public class MattMoneyTokenDTO: MattMoneyPartnerDTO
    {
        /// <summary>Gets or sets the account token.</summary>
        public string Token { get; set; } = string.Empty;

        /// <summary>Gets or sets the secondary token, or null when MattMoney gave none.</summary>
        [JsonPropertyName("Token_SF")]
        public string? TokenSf { get; set; }

        /// <summary>Gets or sets the amount (at most 2 decimals).</summary>
        public decimal Amount { get; set; }

        /// <summary>Gets or sets our reference (DON-{DonationId}); MattMoney returns it in the webhook as Custom2.</summary>
        public string? Custom1 { get; set; }

        /// <summary>Gets or sets the payer's e-mail, or null.</summary>
        public string? EmailAddress { get; set; }
    }

    /// <summary>
    /// The body of POST api/CCSale and api/ACHSale (the card type is sent for a card only).
    /// </summary>
    public class MattMoneySaleDTO: MattMoneyTokenDTO
    {
        /// <summary>Gets or sets the stored card's type (1 to 4), or null for a bank account.</summary>
        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
        public int? CardType { get; set; }

        /// <summary>Gets or sets our reference number (the donation id).</summary>
        public int ReferenceNumber { get; set; }
    }

    /// <summary>
    /// The body of POST api/CCVoid, api/ACHVoid, api/CCRefund and api/ACHRefund: the sale to cancel or refund (always the full amount, owner 2026-11-30).
    /// </summary>
    public class MattMoneyReversalDTO: MattMoneyTokenDTO
    {
        /// <summary>Gets or sets the sale's transRefID.</summary>
        [JsonPropertyName("TransRefID")]
        public long TransRefId { get; set; }

        /// <summary>Gets or sets the sale's fuzeID.</summary>
        [JsonPropertyName("FuzeID")]
        public long FuzeId { get; set; }
    }
}
