namespace CatholicConnect.Event.Infrastructure.Models.Input.Payment
{
    /// <summary>
    /// The organisation a key is read for (dbo.usp_OrganizationPayment_Manage ActionId 1), with the passphrase from the settings.
    /// </summary>
    public class PaymentOrganizationKeyQueryDTO
    {
        /// <summary>Gets or sets the organisation.</summary>
        public int OrganizationId { get; set; }

        /// <summary>Gets or sets the passphrase of the OrgKeys (MattMoney:OrgKeyEncryptionKey).</summary>
        public string EncryptionKey { get; set; } = string.Empty;
    }

    /// <summary>
    /// The body of POST api/CreateCCAccount (MattMoney partner API, as Donor sends it): the keys, the holder and the card to tokenise. The number and the CVV exist only in
    /// memory for the call and are never logged. Field names are MattMoney's.
    /// </summary>
    public class MattMoneyCardAccountDTO
    {
        /// <summary>Gets or sets the organisation's OrgKey (decrypted for the call only).</summary>
        public string OrgKey { get; set; } = string.Empty;

        /// <summary>Gets or sets the AppKey of the organisation's product.</summary>
        public string AppKey { get; set; } = string.Empty;

        /// <summary>Gets or sets the holder's first name (at most 32 characters).</summary>
        public string FirstName { get; set; } = string.Empty;

        /// <summary>Gets or sets the holder's last name (at most 32 characters).</summary>
        public string LastName { get; set; } = string.Empty;

        /// <summary>Gets or sets the payer's e-mail (at most 50 characters), or null.</summary>
        public string? EmailAddress { get; set; }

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
    /// The body of POST api/CCSale: the token of the tokenised card, the amount and our reference.
    /// </summary>
    public class MattMoneySaleDTO
    {
        /// <summary>Gets or sets the organisation's OrgKey (decrypted for the call only).</summary>
        public string OrgKey { get; set; } = string.Empty;

        /// <summary>Gets or sets the AppKey of the organisation's product.</summary>
        public string AppKey { get; set; } = string.Empty;

        /// <summary>Gets or sets the account token.</summary>
        public string Token { get; set; } = string.Empty;

        /// <summary>Gets or sets the secondary token, or null when MattMoney gave none.</summary>
        [JsonPropertyName("Token_SF")]
        public string? TokenSf { get; set; }

        /// <summary>Gets or sets the card type (1 to 4).</summary>
        public int CardType { get; set; }

        /// <summary>Gets or sets the amount (at most 2 decimals).</summary>
        public decimal Amount { get; set; }

        /// <summary>Gets or sets our reference (EVT-{PaymentId}).</summary>
        public string? Custom1 { get; set; }

        /// <summary>Gets or sets our reference number (the payment id).</summary>
        public int ReferenceNumber { get; set; }

        /// <summary>Gets or sets the payer's e-mail, or null.</summary>
        public string? EmailAddress { get; set; }
    }
}
