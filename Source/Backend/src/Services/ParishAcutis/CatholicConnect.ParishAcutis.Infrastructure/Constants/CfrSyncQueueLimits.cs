namespace CatholicConnect.ParishAcutis.Infrastructure.Constants
{
    /// <summary>
    /// The status of a row of ParishAcutis.CfrSyncQueue (script 578). The values are stored and never change.
    /// </summary>
    public enum CfrSyncQueueStatus
    {
        /// <summary>The row waits for the background worker (or for its next attempt).</summary>
        Waiting = 0,

        /// <summary>The row failed on every allowed attempt; a user queues it again on the CFR Sync Queue page.</summary>
        GivenUp = 1
    }

    /// <summary>
    /// Limits of the CFR sync queue (script 578): how many rows the worker takes in one round, how long it holds them, how often it looks, when a failed row is tried again and
    /// after how many attempts it is given up. The validator of each request is authoritative and the frontend mirrors the status values.
    /// </summary>
    public static class CfrSyncQueueLimits
    {
        /// <summary>The most queue rows (parishes) one round of the worker takes; each parish is pushed in batches of CfrSyncLimits.RowsPerBatch rows.</summary>
        public const int RowsPerRound = 5;

        /// <summary>The seconds a claimed row stays claimed (longer than the slowest parish round, so two workers never push one parish).</summary>
        public const int LockSeconds = 900;

        /// <summary>The seconds between two rounds of the worker.</summary>
        public const int IntervalSeconds = 30;

        /// <summary>The most batches the worker pushes for one parish in one attempt (a parish with its missions and users is far below this; the rest waits for the next attempt).</summary>
        public const int MaxBatchesPerAttempt = 40;

        /// <summary>The attempts after which a failing row is given up.</summary>
        public const int MaxAttempts = 6;

        /// <summary>The minutes before the second attempt (after the first failure).</summary>
        public const int FirstRetryMinutes = 1;

        /// <summary>The minutes before the third attempt.</summary>
        public const int SecondRetryMinutes = 5;

        /// <summary>The minutes before the fourth attempt.</summary>
        public const int ThirdRetryMinutes = 30;

        /// <summary>The minutes before every later attempt.</summary>
        public const int LaterRetryMinutes = 60;

        /// <summary>Size of ParishAcutis.CfrSyncQueue.LastError.</summary>
        public const int ReasonMaxLength = 200;
    }
}
