namespace CatholicConnect.Parish.Infrastructure.Models.Input.Song
{
    /// <summary>
    /// Input DTO to add a song: the category (of the parish), the title (unique in the parish), the link and the lyrics. The parish is the token's. Bound from
    /// the JSON body of SongController.SaveSong.
    /// </summary>
    public class SongDTO
    {
        /// <summary>Gets or sets the category (Parish.SongCategory of the parish, required).</summary>
        public int CategoryId { get; set; }

        /// <summary>Gets or sets the title (required, at most 50 characters).</summary>
        public string Title { get; set; } = string.Empty;

        /// <summary>Gets or sets the link (required, an absolute http or https address of at most 1,000 characters).</summary>
        public string Link { get; set; } = string.Empty;

        /// <summary>Gets or sets the lyrics, or null.</summary>
        public string? Lyrics { get; set; }
    }

    /// <summary>
    /// Input DTO to update a song: the columns of the add and the identifier. Bound from the JSON body of SongController.UpdateSong.
    /// </summary>
    public class SongUpdateDTO: SongDTO
    {
        /// <summary>Gets or sets the identifier of the song to update.</summary>
        public int Id { get; set; }
    }

    /// <summary>
    /// Query of the song library: the shared paging, search (prefix of the title) and sort (title, the default, or category), and an optional category.
    /// Bound from the query string of SongController.GetSongs.
    /// </summary>
    public class SongQueryDTO: PagedQueryDTO
    {
        /// <summary>Gets or sets the category to filter by, or null for every category.</summary>
        public int? CategoryId { get; set; }
    }

    /// <summary>
    /// Input DTO of the inline "add category" of the song form: the category name (unique in the parish). Bound from the JSON body of
    /// SongController.SaveSongCategory.
    /// </summary>
    public class SongCategoryDTO
    {
        /// <summary>Gets or sets the category name (required, at most 100 characters).</summary>
        public string Name { get; set; } = string.Empty;
    }
}
