namespace CatholicConnect.AIAssistant.Infrastructure.Models.Input.AIRetention
{
    /// <summary>
    /// Input of one step of the retention job: how many rows one delete batch removes and how many batches the step may do. The procedure clamps both, so a wrong value cannot lock the
    /// tables for long.
    /// </summary>
    public class AIRetentionBatchDTO
    {
        /// <summary>
        /// Gets or sets the number of rows one delete batch removes.
        /// </summary>
        public int BatchSize { get; set; } = AIRetentionLimits.DefaultBatchSize;

        /// <summary>
        /// Gets or sets the most batches one step may do; the next run continues where this one stopped.
        /// </summary>
        public int MaxBatches { get; set; } = AIRetentionLimits.DefaultMaxBatches;
    }

    /// <summary>
    /// The bounds of the retention job; they match the clamps of AIAssistant.usp_Retention_Manage.
    /// </summary>
    public static class AIRetentionLimits
    {
        /// <summary>The batch size when none is set.</summary>
        public const int DefaultBatchSize = 1000;

        /// <summary>The smallest batch size the procedure accepts.</summary>
        public const int BatchSizeMin = 100;

        /// <summary>The largest batch size the procedure accepts.</summary>
        public const int BatchSizeMax = 10_000;

        /// <summary>The most batches of one step when none is set.</summary>
        public const int DefaultMaxBatches = 1000;
    }
}
