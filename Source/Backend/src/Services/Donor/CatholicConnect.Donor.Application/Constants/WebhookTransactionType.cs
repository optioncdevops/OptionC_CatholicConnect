namespace CatholicConnect.Donor.Application.Constants
{
    /// <summary>
    /// The Transaction_Type of a MattMoney webhook update (MattMoney Webhooks document, section 3.2). The values are MattMoney's and never change.
    /// </summary>
    public enum WebhookTransactionType
    {
        /// <summary>A sale (card charge or bank debit).</summary>
        Sale = 1,

        /// <summary>A refund of a settled sale.</summary>
        Refund = 2,

        /// <summary>A void of a sale before settlement.</summary>
        Void = 3,

        /// <summary>A type the processor does not name.</summary>
        Unknown = 4,

        /// <summary>A return of a bank debit (the bank refused it after the sale).</summary>
        Return = 5
    }
}
