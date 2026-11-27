namespace CatholicConnect.Event.Infrastructure.Models.Output.Payment
{
    /// <summary>
    /// The answer of the MattMoney access token call: a result code and, as the result detail, the access token.
    /// </summary>
    public sealed class MattMoneyTokenAnswer
    {
        /// <summary>
        /// Gets or sets the result code of MattMoney.
        /// </summary>
        public int ResultCode { get; set; }

        /// <summary>
        /// Gets or sets the result detail: the access token when the call worked.
        /// </summary>
        public string? ResultDetail { get; set; }
    }
}
