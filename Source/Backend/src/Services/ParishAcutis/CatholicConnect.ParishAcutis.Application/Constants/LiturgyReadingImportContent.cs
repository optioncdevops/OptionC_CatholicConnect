namespace CatholicConnect.ParishAcutis.Application.Constants
{
    /// <summary>
    /// The rule of one text column of an import row: where it is, what it is called in an error, whether it is required, its longest text and the two messages.
    /// </summary>
    /// <param name="Index">The 0-based column of the worksheet.</param>
    /// <param name="Name">The column name shown with an error (the heading without its *).</param>
    /// <param name="Required">True when the column must be filled.</param>
    /// <param name="MaxLength">The longest text in characters.</param>
    /// <param name="RequiredMessage">The message of an empty required cell (empty for an optional column).</param>
    /// <param name="TooLongMessage">The message of a text that is too long.</param>
    public sealed record ImportColumnRule(int Index, string Name, bool Required, int MaxLength, string RequiredMessage, string TooLongMessage);

    /// <summary>
    /// The text of the "Instructions" worksheet of the liturgy reading import template. It is file content (like a mail body), not a message of the API, and it is built from the
    /// same limits the import enforces, so the sheet never states a number the server does not apply.
    /// </summary>
    public static class LiturgyReadingImportContent
    {
        /// <summary>The name of the date column as an error shows it (the first heading without its *).</summary>
        public const string DateColumnName = "Date";

        /// <summary>The rules of the eight text columns (every column after the date), in worksheet order; the messages are those of the add form.</summary>
        public static readonly IReadOnlyList<ImportColumnRule> TextRules =
        [
            new(1, "Title", true, LiturgyReadingLimits.TitleMaxLength, ParishAcutisMessages.ReadingTitleRequired, ParishAcutisMessages.ReadingTitleTooLong),
            new(2, "First Reading", true, LiturgyReadingLimits.TextMaxLength, ParishAcutisMessages.ReadingFirstReadingRequired, ParishAcutisMessages.ReadingFirstReadingTooLong),
            new(3, "Psalm", false, LiturgyReadingLimits.TextMaxLength, string.Empty, ParishAcutisMessages.ReadingPsalmsTooLong),
            new(4, "Second Reading", false, LiturgyReadingLimits.TextMaxLength, string.Empty, ParishAcutisMessages.ReadingSecondReadingTooLong),
            new(5, "Alleluia", true, LiturgyReadingLimits.TextMaxLength, ParishAcutisMessages.ReadingAlleluiaRequired, ParishAcutisMessages.ReadingAlleluiaTooLong),
            new(6, "Gospel", true, LiturgyReadingLimits.TextMaxLength, ParishAcutisMessages.ReadingGospelRequired, ParishAcutisMessages.ReadingGospelTooLong),
            new(7, "Day Of Special", false, LiturgyReadingLimits.TextMaxLength, string.Empty, ParishAcutisMessages.ReadingDayOfSpecialTooLong),
            new(8, "Notes", false, LiturgyReadingLimits.TextMaxLength, string.Empty, ParishAcutisMessages.ReadingNotesTooLong)
        ];

        /// <summary>The rows of the instruction worksheet: a bold title row, then one explanation per row.</summary>
        public static readonly IReadOnlyList<IReadOnlyList<string?>> Instructions =
        [
            ["How To Fill The Reading Worksheet"],
            ["Fill the first worksheet (Reading) and do not change its heading row. Each row below the headings is one reading."],
            ["A heading marked with * is required: Date *, Title *, First Reading *, Alleluia * and Gospel *. Psalm, Second Reading, Day Of Special and Notes may stay empty."],
            [$"Date: one date per row, as an Excel date or as text in the format {LiturgyReadingImportLimits.DateFormat} (for example 2026-12-25), in the years {LiturgyReadingLimits.MinYear} to {LiturgyReadingLimits.MaxYear}. A future date is allowed."],
            ["One reading per date: a date that is repeated in the file, or that already has a reading, is refused."],
            [$"Title: at most {LiturgyReadingLimits.TitleMaxLength} characters, any text."],
            [$"Every reading text (First Reading, Psalm, Second Reading, Alleluia, Gospel, Day Of Special, Notes): at most {LiturgyReadingLimits.TextMaxLength} characters; line breaks inside a cell are kept."],
            [$"The file: an Excel workbook (.xlsx) of at most {LiturgyReadingImportLimits.MaxFileBytes / (1024 * 1024)} MB with at most {LiturgyReadingImportLimits.MaxDataRows} readings. Empty rows are skipped."],
            ["First check the file with Validate Data; the readings are saved only when the file has no error, all of them or none."]
        ];
    }
}
