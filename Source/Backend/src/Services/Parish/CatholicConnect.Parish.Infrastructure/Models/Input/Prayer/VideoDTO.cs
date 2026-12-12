namespace CatholicConnect.Parish.Infrastructure.Models.Input.Prayer
{
    /// <summary>
    /// Input of the video progress: the video and the status (1 watched, 2 continue watching).
    /// </summary>
    public class VideoProgressDTO
    {
        /// <summary>Gets or sets the video identifier.</summary>
        public int Id { get; set; }

        /// <summary>Gets or sets the status: 1 watched, 2 continue watching.</summary>
        public int Status { get; set; }
    }
}
