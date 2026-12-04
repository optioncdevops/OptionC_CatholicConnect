namespace CatholicConnect.Parish.Application.Constants
{
    /// <summary>
    /// MattMoney's Transaction_Type of a webhook (the same values Donor and Event read).
    /// </summary>
    public enum StoreWebhookTransactionType
    {
        /// <summary>A sale (a card is final at once; a bank debit moves through its ACH statuses).</summary>
        Sale = 1,

        /// <summary>A refund.</summary>
        Refund = 2,

        /// <summary>A void.</summary>
        Void = 3,

        /// <summary>A transaction type the store does not know.</summary>
        Unknown = 4,

        /// <summary>A return of a bank debit.</summary>
        Return = 5
    }
}
