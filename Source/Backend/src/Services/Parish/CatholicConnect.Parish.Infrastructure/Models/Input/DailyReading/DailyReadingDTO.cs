namespace CatholicConnect.Parish.Infrastructure.Models.Input.DailyReading
{
    /// <summary>
    /// Input DTO to add a daily reading: the title (unique in the parish), the date, the book, the Bible verse, the reference and the content. The parish is the
    /// token's. Bound from the JSON body of DailyReadingController.SaveDailyReading.
    /// </summary>
    public class DailyReadingDTO
    {
        /// <summary>Gets or sets the title (required, at most 50 characters).</summary>
        public string Title { get; set; } = string.Empty;

        /// <summary>Gets or sets the date of the reading (required).</summary>
        public DateTime? ReadingDate { get; set; }

        /// <summary>Gets or sets the book name (required, at most 50 characters).</summary>
        public string BookName { get; set; } = string.Empty;

        /// <summary>Gets or sets the Bible verse (required, at most 15 characters).</summary>
        public string BibleVerse { get; set; } = string.Empty;

        /// <summary>Gets or sets the reference, or null.</summary>
        public string? Reference { get; set; }

        /// <summary>Gets or sets the content (required).</summary>
        public string Content { get; set; } = string.Empty;
    }

    /// <summary>
    /// Input DTO to update a daily reading: the columns of the add and the identifier. Bound from the JSON body of DailyReadingController.UpdateDailyReading.
    /// </summary>
    public class DailyReadingUpdateDTO: DailyReadingDTO
    {
        /// <summary>Gets or sets the identifier of the reading to update.</summary>
        public int Id { get; set; }
    }

    /// <summary>
    /// Query of the daily readings: the shared paging, search (prefix of the title or the book) and sort (readingDate, the default latest first, title,
    /// bookName). Bound from the query string of DailyReadingController.GetDailyReadings.
    /// </summary>
    public class DailyReadingQueryDTO: PagedQueryDTO
    {
    }
}
