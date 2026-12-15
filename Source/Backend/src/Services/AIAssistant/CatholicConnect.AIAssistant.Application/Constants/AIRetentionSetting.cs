namespace CatholicConnect.AIAssistant.Application.Constants
{
    /// <summary>
    /// The settings of the daily retention job (section AIRetention): whether it runs, at which hour (UTC) and how big its delete batches are. It holds no secret. The retention periods
    /// themselves (ChatTextRetentionDays, UsageRetentionYears) are rows of AIAssistant.Setting, not settings of this class. The job is off in Development so a developer database is never purged
    /// by accident; Pilot, Staging and Live turn it on in their appsettings file.
    /// </summary>
    public class AIRetentionSetting
    {
        /// <summary>Name of the configuration section.</summary>
        public const string SectionName = "AIRetention";

        /// <summary>The first valid hour of the day.</summary>
        public const int HourMin = 0;

        /// <summary>The last valid hour of the day.</summary>
        public const int HourMax = 23;

        /// <summary>The hour (UTC) used when the setting is missing or out of range: a quiet hour for a parish application.</summary>
        public const int DefaultRunHourUtc = 3;

        /// <summary>
        /// Gets or sets a value indicating whether the job runs; false (the default) means the hosted service starts and does nothing.
        /// </summary>
        public bool Enabled { get; set; }

        /// <summary>
        /// Gets or sets the hour of the day (UTC, 0 to 23) the job runs; a value outside the range runs at <see cref="DefaultRunHourUtc"/>.
        /// </summary>
        public int RunHourUtc
        {
            get;
            set => field = value is >= HourMin and <= HourMax ? value : DefaultRunHourUtc;
        } = DefaultRunHourUtc;

        /// <summary>
        /// Gets or sets the rows one delete batch removes; the procedure clamps it to 100 to 10000, so a wrong value cannot lock a table for long.
        /// </summary>
        public int BatchSize { get; set; } = AIRetentionDefaults.BatchSize;

        /// <summary>
        /// Gets or sets the most batches one step of a run does; what is left is removed by the next run.
        /// </summary>
        public int MaxBatches { get; set; } = AIRetentionDefaults.MaxBatches;

        /// <summary>
        /// Computes how long to wait from now until the next run hour (UTC): today when the hour is still ahead, otherwise tomorrow. A moment exactly at the run hour waits a full day, so a run
        /// never repeats within the same hour.
        /// </summary>
        /// <param name="utcNow">The current time (UTC).</param>
        /// <returns>The wait, always greater than zero and at most one day.</returns>
        public TimeSpan DelayUntilNextRun(DateTimeOffset utcNow)
        {
            var today = new DateTimeOffset(utcNow.UtcDateTime.Date, TimeSpan.Zero).AddHours(RunHourUtc);
            var next = today > utcNow ? today : today.AddDays(1);
            return next - utcNow;
        }
    }

    /// <summary>
    /// The default batch bounds of the retention job; they equal the defaults of AIAssistant.usp_Retention_Manage.
    /// </summary>
    public static class AIRetentionDefaults
    {
        /// <summary>The rows of one delete batch.</summary>
        public const int BatchSize = 1000;

        /// <summary>The batches of one step.</summary>
        public const int MaxBatches = 1000;
    }

    /// <summary>
    /// Log templates written by the retention job. They carry counts only: never a message, a title or any chat text.
    /// </summary>
    public static class AIRetentionLogMessages
    {
        /// <summary>The job is switched off by its setting; logged once at start.</summary>
        public const string Disabled = "The AI retention job is switched off (the Enabled setting of the AI Settings page is off).";

        /// <summary>The job is on; the argument is the hour (UTC) it runs.</summary>
        public const string Scheduled = "The AI retention job runs every day at {RunHourUtc}:00 UTC.";

        /// <summary>The chat text step finished; the arguments are the counts and the retention days.</summary>
        public const string ChatTextPurged = "AI retention removed {MessagesDeleted} messages, cleared {TitlesCleared} titles and removed {ConversationsDeleted} empty conversations older than {RetentionDays} days.";

        /// <summary>The history step finished; the arguments are the counts and the retention years.</summary>
        public const string HistoryPurged = "AI retention removed {KeyEventsDeleted} key events, {AccountEventsDeleted} account events and {AuditRowsDeleted} audit rows older than {RetentionYears} years.";

        /// <summary>The question sample step finished; the arguments are the number of rows whose sample was cleared and the retention days.</summary>
        public const string QuestionSamplesCleared = "AI retention cleared the samples of {SamplesCleared} question statistics older than {RetentionDays} days.";

        /// <summary>The promoted Draft step finished; the arguments are the number of Draft FAQ entries whose answer and phrases were cleared and the retention days.</summary>
        public const string PromotedDraftsCleared = "AI retention cleared the answer and phrases of {DraftsCleared} unedited Draft FAQ entries made from top questions, older than {RetentionDays} days.";

        /// <summary>The single-ask statistics step finished; the arguments are the number of rows deleted and the period in days.</summary>
        public const string QuestionSingletonsDeleted = "AI retention deleted {RowsDeleted} question statistics that were asked once, held no sample and were older than {RetentionDays} days.";

        /// <summary>The security event step finished; the arguments are the number of events deleted and the period in days.</summary>
        public const string SecurityEventsDeleted = "AI retention deleted {RowsDeleted} security events older than {RetentionDays} days.";

        /// <summary>A step failed; the argument is the step name. The run goes on with the next day.</summary>
        public const string StepFailed = "The AI retention step {Step} failed; it runs again at the next scheduled time.";
    }
}
