namespace CatholicConnect.Parish.Infrastructure.Models.Output.DailyReading
{
    /// <summary>
    /// One row of the daily readings grid (Parish.usp_DailyReading_Manage ActionId 5).
    /// </summary>
    public class DailyReadingListResult
    {
        /// <summary>Gets or sets the identifier.</summary>
        public int Id { get; set; }

        /// <summary>Gets or sets the title.</summary>
        public string Title { get; set; } = string.Empty;

        /// <summary>Gets or sets the date of the reading.</summary>
        public DateTime ReadingDate { get; set; }

        /// <summary>Gets or sets the book name.</summary>
        public string BookName { get; set; } = string.Empty;

        /// <summary>Gets or sets the Bible verse.</summary>
        public string BibleVerse { get; set; } = string.Empty;

        /// <summary>Gets or sets the reference, or null.</summary>
        public string? Reference { get; set; }
    }

    /// <summary>
    /// One daily reading for the form (Parish.usp_DailyReading_Manage ActionId 4): the grid columns and the content.
    /// </summary>
    public class DailyReadingResult: DailyReadingListResult
    {
        /// <summary>Gets or sets the content.</summary>
        public string Content { get; set; } = string.Empty;
    }

    /// <summary>
    /// The outcome row of the add, update and delete actions of Parish.usp_DailyReading_Manage and Parish.usp_Song_Manage.
    /// </summary>
    public class WorshipContentSaveResult
    {
        /// <summary>Gets or sets the result: the new identifier after an add (positive), 1 after an update or delete, or a WorshipContentSaveStatus.</summary>
        public int Result { get; set; }
    }

    /// <summary>
    /// The result codes of Parish.usp_DailyReading_Manage and Parish.usp_Song_Manage.
    /// </summary>
    public enum WorshipContentSaveStatus
    {
        /// <summary>The title (or the category name) exists in the parish.</summary>
        Exists = -99,

        /// <summary>The song category is not of the parish.</summary>
        CategoryInvalid = -5,

        /// <summary>The song is used by a worship schedule item.</summary>
        InUse = -4,

        /// <summary>Not found (the parish is gone, or the row is not a live one of the parish).</summary>
        NotFound = 0,

        /// <summary>Done.</summary>
        Done = 1
    }
}
