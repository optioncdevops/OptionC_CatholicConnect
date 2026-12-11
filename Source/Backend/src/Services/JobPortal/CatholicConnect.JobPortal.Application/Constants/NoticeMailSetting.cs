namespace CatholicConnect.JobPortal.Application.Constants
{
    /// <summary>
    /// The settings of the notice digest mail (section NoticeMail, phase JP6 PHASE.md D6-13, JP-D10): built and tested, off in every environment (Q6-2). The
    /// digest is sent only when Enabled and SMTPMailConfig:SendMailFlag are both on; minors never get it. Kept in this service as BackgroundJobSetting is.
    /// </summary>
    public class NoticeMailSetting
    {
        /// <summary>Name of the configuration section.</summary>
        public const string SectionName = "NoticeMail";

        /// <summary>Shortest age limit of the mailed notices, in hours.</summary>
        public const int MinMaxAgeHours = 1;

        /// <summary>Longest age limit of the mailed notices, in hours (one week).</summary>
        public const int MaxMaxAgeHours = 168;

        /// <summary>Fewest accounts of one mail batch.</summary>
        public const int MinBatchSize = 1;

        /// <summary>Most accounts of one mail batch.</summary>
        public const int MaxBatchSize = 1000;

        /// <summary>Gets or sets a value indicating whether the digest is mailed at all (false by default and in every committed settings file).</summary>
        public bool Enabled { get; set; }

        /// <summary>Gets or sets the age limit of the mailed notices, in hours (24 by default): older unread notices are never mailed.</summary>
        public int MaxAgeHours { get; set => field = Math.Clamp(value, MinMaxAgeHours, MaxMaxAgeHours); } = 24;

        /// <summary>Gets or sets the most accounts of one mail batch (100 by default).</summary>
        public int BatchSize { get; set => field = Math.Clamp(value, MinBatchSize, MaxBatchSize); } = 100;

        /// <summary>Gets or sets the Job Portal address the mail links to (where the person signs in); trimmed. Unless it is an absolute http or https address (the placeholder "&lt;set-at-deployment&gt;" is not) the mail step does not run.</summary>
        public string AppUrl { get; set => field = value?.Trim() ?? string.Empty; } = string.Empty;
    }
}
