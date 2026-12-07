namespace CatholicConnect.Unified.LegacyDioceseApi
{
    /// <summary>
    /// Typed binding of the "LegacyDioceseApi" configuration section: where the legacy OptionC Diocese API is, how the Diocese service signs its tokens
    /// (owner decisions O1 and O9 of Doc/Migration/OptionCDioceseApi/03-implementation-plan.md), the separate key of the sync calls and the timing of the
    /// background sync queue (owner decision O18). The link of each diocese to
    /// the legacy system is not a setting: it is kept in dbo.LegacyDioceseXref, dbo.LegacyParishXref and dbo.LegacyUserXref (script 156, owner decision
    /// O17), written by the sync calls and by the one-time 1.GoLiveScript/004; no screen or API field sets it.
    /// </summary>
    public class LegacyDioceseApiSetting
    {
        /// <summary>Name of the configuration section.</summary>
        public const string SectionName = "LegacyDioceseApi";

        /// <summary>Shortest life of a legacy token, in minutes.</summary>
        public const int MinTokenMinutes = 1;

        /// <summary>Longest life of a legacy token, in minutes: a token signed for one call never needs more.</summary>
        public const int MaxTokenMinutes = 60;

        /// <summary>
        /// Gets or sets the address of the legacy API without a trailing slash (for example the legacy launch profile on port 5012). Trimmed;
        /// an empty value means the legacy API is not configured and every forwarded call answers 500 with a logged reason.
        /// </summary>
        public string BaseUrl { get; set => field = value?.Trim().TrimEnd('/') ?? string.Empty; } = string.Empty;

        /// <summary>
        /// Gets or sets how long one forwarded call may take, in seconds, before it is abandoned (a report export can be slow).
        /// </summary>
        public int TimeoutSeconds { get; set; } = 280;

        /// <summary>Shortest wait for one sync call to the legacy API, in seconds.</summary>
        public const int MinSyncTimeoutSeconds = 1;

        /// <summary>Longest wait for one sync call to the legacy API, in seconds: an inline call (a new diocese's login, an account's own login) keeps a user waiting.</summary>
        public const int MaxSyncTimeoutSeconds = 60;

        /// <summary>
        /// Gets or sets how long one sync call (a diocese, parish or account login copied to the legacy system, owner decisions O16 to O18) may take, in
        /// seconds. Most calls run in the background worker; the inline ones (a new diocese's login, an account's own login on its first school page) keep
        /// a user waiting, so it is short. A configured value is held between
        /// MinSyncTimeoutSeconds and MaxSyncTimeoutSeconds.
        /// </summary>
        public int SyncTimeoutSeconds { get; set => field = Math.Clamp(value, MinSyncTimeoutSeconds, MaxSyncTimeoutSeconds); } = 15;

        /// <summary>
        /// Gets or sets how long a legacy token signed by the Diocese service is valid, in minutes. A token is signed for every call and
        /// never leaves the server, so a short life is enough. A configured value is held between MinTokenMinutes and MaxTokenMinutes.
        /// </summary>
        public int TokenMinutes { get; set => field = Math.Clamp(value, MinTokenMinutes, MaxTokenMinutes); } = 10;

        /// <summary>
        /// Gets or sets the key the legacy API validates its tokens with (its JWTSetting:SecurityKey). A secret: kept only in user-secrets
        /// or the environment variable LegacyDioceseApi__SigningKey, never in a committed file. Trimmed; empty means not configured.
        /// </summary>
        public string SigningKey { get; set => field = value?.Trim() ?? string.Empty; } = string.Empty;

        /// <summary>
        /// Gets or sets the key of the sync calls only (the legacy CatholicConnectSync:SigningKey, owner decision O18): a token signed with it is accepted by
        /// the legacy CatholicConnectSync endpoints and nowhere else, so an API that only syncs never holds the shared SigningKey. A secret: kept only in
        /// user-secrets or the environment variable LegacyDioceseApi__SyncSigningKey. Trimmed; empty means the sync client is not configured.
        /// </summary>
        public string SyncSigningKey { get; set => field = value?.Trim() ?? string.Empty; } = string.Empty;

        /// <summary>Shortest pause of the background sync worker between two rounds, in seconds.</summary>
        public const int MinQueueIntervalSeconds = 1;

        /// <summary>Longest pause of the background sync worker between two rounds, in seconds.</summary>
        public const int MaxQueueIntervalSeconds = 3600;

        /// <summary>
        /// Gets or sets the pause of the background sync worker (Diocese API) between two rounds over dbo.LegacySyncQueue, in seconds. A configured value is
        /// held between MinQueueIntervalSeconds and MaxQueueIntervalSeconds.
        /// </summary>
        public int QueueIntervalSeconds { get; set => field = Math.Clamp(value, MinQueueIntervalSeconds, MaxQueueIntervalSeconds); } = 10;

        /// <summary>Fewest queue rows one round takes.</summary>
        public const int MinQueueBatchSize = 1;

        /// <summary>Most queue rows one round takes.</summary>
        public const int MaxQueueBatchSize = 200;

        /// <summary>
        /// Gets or sets how many due queue rows one round of the worker takes. A configured value is held between MinQueueBatchSize and MaxQueueBatchSize.
        /// </summary>
        public int QueueBatchSize { get; set => field = Math.Clamp(value, MinQueueBatchSize, MaxQueueBatchSize); } = 20;

        /// <summary>Fewest attempts of a queue row before it is given up.</summary>
        public const int MinQueueMaxAttempts = 1;

        /// <summary>Most attempts of a queue row before it is given up.</summary>
        public const int MaxQueueMaxAttempts = 100;

        /// <summary>
        /// Gets or sets after how many failed attempts a queue row is given up (Status 1, kept for the administrator). With the retry delays of 1, 5, 30 and
        /// then 60 minutes, the default 10 keeps trying for about seven hours. Held between MinQueueMaxAttempts and MaxQueueMaxAttempts.
        /// </summary>
        public int QueueMaxAttempts { get; set => field = Math.Clamp(value, MinQueueMaxAttempts, MaxQueueMaxAttempts); } = 10;

        /// <summary>Shortest pause between two sweeps of the legacy logins of removed accounts, in minutes.</summary>
        public const int MinRemovedUsersSweepMinutes = 1;

        /// <summary>Longest pause between two sweeps of the legacy logins of removed accounts, in minutes (one day).</summary>
        public const int MaxRemovedUsersSweepMinutes = 1440;

        /// <summary>
        /// Gets or sets the pause between two sweeps that disable the legacy logins of removed accounts (deleted, inactive, locked, without Diocese portal
        /// access, moved, or in a deleted or closed diocese), in minutes. The first sweep runs when the worker starts. Held between
        /// MinRemovedUsersSweepMinutes and MaxRemovedUsersSweepMinutes.
        /// </summary>
        public int RemovedUsersSweepMinutes { get; set => field = Math.Clamp(value, MinRemovedUsersSweepMinutes, MaxRemovedUsersSweepMinutes); } = 15;
    }
}
