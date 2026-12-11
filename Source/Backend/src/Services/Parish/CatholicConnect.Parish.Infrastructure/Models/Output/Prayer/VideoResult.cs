namespace CatholicConnect.Parish.Infrastructure.Models.Output.Prayer
{
    /// <summary>
    /// The outcome of saving a video progress (the Result column): 1 saved, 0 no such video or an invalid status.
    /// </summary>
    public class VideoSaveResult
    {
        /// <summary>Gets or sets the outcome value.</summary>
        public int Result { get; set; }
    }
}
