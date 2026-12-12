namespace CatholicConnect.AIAssistant.Infrastructure.Models.Output.AICustomerKey
{
    /// <summary>
    /// One model a key was bought for, shown on the key lists. Mapped by Dapper from the last result set of the key list procedures (KeyId, ModelId, ModelCode, DisplayName, SizeTier).
    /// </summary>
    public class AIKeyModelResult
    {
        /// <summary>
        /// Gets or sets the key the model belongs to; used to attach the model to its key row, not shown on the screen.
        /// </summary>
        public int KeyId { get; set; }

        /// <summary>
        /// Gets or sets the model identifier (AIAssistant.Model.Id).
        /// </summary>
        public int ModelId { get; set; }

        /// <summary>
        /// Gets or sets the code the provider API knows the model by.
        /// </summary>
        public string ModelCode { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets the display name of the model.
        /// </summary>
        public string DisplayName { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets the size of the model: 1 Small, 2 Medium, 3 Large; null when not classified.
        /// </summary>
        public int? SizeTier { get; set; }
    }

    /// <summary>
    /// The token limit, the tokens used and the chosen models every key row carries, declared once for the key list, the platform key list and the keys of a customer.
    /// </summary>
    public class AIKeyLimitResult
    {
        /// <summary>
        /// Gets or sets the token limit of the key; null when the key has no limit.
        /// </summary>
        public long? TokenLimit { get; set; }

        /// <summary>
        /// Gets or sets how the limit counts: 1 Total (one time), 2 Monthly (refilled each month); null when the key has no limit.
        /// </summary>
        public int? LimitPeriod { get; set; }

        /// <summary>
        /// Gets or sets the tokens counted against the limit in the current period; for a key with no limit, the weighted tokens the key has used in total.
        /// </summary>
        public long TokensUsed { get; set; }

        /// <summary>
        /// Gets or sets the tokens left under the limit (never below zero); null when the key has no limit.
        /// </summary>
        public long? TokensRemaining { get; set; }

        /// <summary>
        /// Gets or sets the models the key was bought for; empty means every active model of the provider.
        /// </summary>
        public List<AIKeyModelResult> Models { get; set; } = [];
    }
}
