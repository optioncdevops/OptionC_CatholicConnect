namespace CatholicConnect.Unified.StoreOrders
{
    /// <summary>
    /// Typed binding of the "StoreOrderExpiry" configuration section: the background job of the Parish API that closes the Virtual Store orders whose hold has ended and releases
    /// their reserved stock. Values outside their range are held to it.
    /// </summary>
    public class StoreOrderExpirySetting
    {
        /// <summary>Name of the configuration section.</summary>
        public const string SectionName = "StoreOrderExpiry";

        /// <summary>Shortest wait between two rounds of the job, in minutes.</summary>
        public const int MinIntervalMinutes = 1;

        /// <summary>Longest wait between two rounds of the job, in minutes (one day).</summary>
        public const int MaxIntervalMinutes = 1440;

        /// <summary>Fewest orders one round may close.</summary>
        public const int MinBatchSize = 1;

        /// <summary>Most orders one round may close (the procedure caps it at 1000).</summary>
        public const int MaxBatchSize = 1000;

        /// <summary>Gets or sets a value indicating whether the job runs at all (true by default).</summary>
        public bool Enabled { get; set; } = true;

        /// <summary>Gets or sets the wait between two rounds, in minutes; held between MinIntervalMinutes and MaxIntervalMinutes.</summary>
        public int IntervalMinutes { get; set => field = Math.Clamp(value, MinIntervalMinutes, MaxIntervalMinutes); } = 5;

        /// <summary>Gets or sets the most orders one round closes; held between MinBatchSize and MaxBatchSize.</summary>
        public int BatchSize { get; set => field = Math.Clamp(value, MinBatchSize, MaxBatchSize); } = 200;
    }
}
