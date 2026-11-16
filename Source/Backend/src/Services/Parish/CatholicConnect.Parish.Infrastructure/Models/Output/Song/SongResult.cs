namespace CatholicConnect.Parish.Infrastructure.Models.Output.Song
{
    /// <summary>
    /// One row of the song library grid (Parish.usp_Song_Manage ActionId 5).
    /// </summary>
    public class SongListResult
    {
        /// <summary>Gets or sets the identifier.</summary>
        public int Id { get; set; }

        /// <summary>Gets or sets the category.</summary>
        public int CategoryId { get; set; }

        /// <summary>Gets or sets the category name.</summary>
        public string CategoryName { get; set; } = string.Empty;

        /// <summary>Gets or sets the title.</summary>
        public string Title { get; set; } = string.Empty;

        /// <summary>Gets or sets the link.</summary>
        public string Link { get; set; } = string.Empty;
    }

    /// <summary>
    /// One song for the form (Parish.usp_Song_Manage ActionId 4): the grid columns and the lyrics.
    /// </summary>
    public class SongResult: SongListResult
    {
        /// <summary>Gets or sets the lyrics, or null.</summary>
        public string? Lyrics { get; set; }
    }
}
