namespace CatholicConnect.Parish.Infrastructure.Models.Output.Prayer
{
    /// <summary>
    /// The featured broadcast of the Livestream tab. Status: 1 upcoming, 2 live, 3 ended.
    /// </summary>
    public class LivestreamEventResult
    {
        /// <summary>Gets or sets the event identifier.</summary>
        public int Id { get; set; }

        /// <summary>Gets or sets the title.</summary>
        public string Title { get; set; } = string.Empty;

        /// <summary>Gets or sets the presider.</summary>
        public string Presider { get; set; } = string.Empty;

        /// <summary>Gets or sets when the broadcast starts (UTC).</summary>
        public DateTime StartsAt { get; set; }

        /// <summary>Gets or sets when the broadcast ends (UTC).</summary>
        public DateTime EndsAt { get; set; }

        /// <summary>Gets or sets the text of the schedule.</summary>
        public string WhenText { get; set; } = string.Empty;

        /// <summary>Gets or sets the stream address (empty when none).</summary>
        public string StreamUrl { get; set; } = string.Empty;

        /// <summary>Gets or sets the replay address (empty when none).</summary>
        public string ReplayUrl { get; set; } = string.Empty;

        /// <summary>Gets or sets the status: 1 upcoming, 2 live, 3 ended.</summary>
        public int Status { get; set; }
    }

    /// <summary>
    /// One upcoming broadcast of the list.
    /// </summary>
    public class UpcomingEventResult
    {
        /// <summary>Gets or sets the event identifier.</summary>
        public int Id { get; set; }

        /// <summary>Gets or sets the title.</summary>
        public string Title { get; set; } = string.Empty;

        /// <summary>Gets or sets the presider (empty when none).</summary>
        public string Presider { get; set; } = string.Empty;

        /// <summary>Gets or sets when the broadcast starts (UTC).</summary>
        public DateTime StartsAt { get; set; }

        /// <summary>Gets or sets the text of the schedule.</summary>
        public string WhenText { get; set; } = string.Empty;

        /// <summary>Gets or sets the tag.</summary>
        public string Tag { get; set; } = string.Empty;
    }

    /// <summary>
    /// A recorded video: the shared columns of a homily and a formation video.
    /// </summary>
    public class VideoItemResult
    {
        /// <summary>Gets or sets the video identifier.</summary>
        public int Id { get; set; }

        /// <summary>Gets or sets the title.</summary>
        public string Title { get; set; } = string.Empty;

        /// <summary>Gets or sets the length in seconds.</summary>
        public int DurationSeconds { get; set; }

        /// <summary>Gets or sets the video address (empty when none).</summary>
        public string VideoUrl { get; set; } = string.Empty;
    }

    /// <summary>
    /// A recorded homily.
    /// </summary>
    public class HomilyResult: VideoItemResult
    {
        /// <summary>Gets or sets the line under the title.</summary>
        public string Subtitle { get; set; } = string.Empty;
    }

    /// <summary>
    /// A faith formation video with the caller's progress.
    /// </summary>
    public class FormationVideoResult: VideoItemResult
    {
        /// <summary>Gets or sets the category used by the filter.</summary>
        public string Category { get; set; } = string.Empty;

        /// <summary>Gets or sets the caller's progress: 0 none, 1 watched, 2 continue watching.</summary>
        public int Progress { get; set; }
    }

    /// <summary>
    /// The Livestream tab: the four result sets of Parish.usp_Livestream_Get.
    /// </summary>
    public class LivestreamResult
    {
        /// <summary>Gets or sets the featured broadcast, null when none.</summary>
        public LivestreamEventResult? Featured { get; set; }

        /// <summary>Gets or sets the upcoming broadcasts.</summary>
        public List<UpcomingEventResult> Upcoming { get; set; } = [];

        /// <summary>Gets or sets the latest recorded homilies.</summary>
        public List<HomilyResult> Homilies { get; set; } = [];

        /// <summary>Gets or sets the formation videos.</summary>
        public List<FormationVideoResult> Videos { get; set; } = [];
    }
}
