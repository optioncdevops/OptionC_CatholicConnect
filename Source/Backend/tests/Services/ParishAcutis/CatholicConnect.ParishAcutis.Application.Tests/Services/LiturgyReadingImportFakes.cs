namespace CatholicConnect.ParishAcutis.Application.Tests.Services
{
    /// <summary>
    /// Hand-written fake of ILiturgyReadingImportRepository: answers with the values a test sets and records what it was asked.
    /// </summary>
    public sealed class FakeLiturgyReadingImportRepository: ILiturgyReadingImportRepository
    {
        /// <summary>Gets the row numbers GetExistingDatesAsync reports as taken: a received row with one of these numbers is answered.</summary>
        public List<int> TakenRowNumbers { get; } = [];

        /// <summary>Gets or sets the outcome answered by ImportRowsAsync.</summary>
        public LiturgyImportSaveResult Outcome { get; set; } = new() { Result = 2 };

        /// <summary>Gets or sets a value indicating whether every call throws.</summary>
        public bool Throws { get; set; }

        /// <summary>Gets the number of GetExistingDatesAsync calls.</summary>
        public int ExistingCalls { get; private set; }

        /// <summary>Gets the rows received by the last GetExistingDatesAsync call.</summary>
        public List<LiturgyReadingImportRowDTO> ExistingRows { get; private set; } = [];

        /// <summary>Gets the number of ImportRowsAsync calls.</summary>
        public int ImportCalls { get; private set; }

        /// <summary>Gets the rows received by the last ImportRowsAsync call.</summary>
        public List<LiturgyReadingImportRowDTO> ImportedRows { get; private set; } = [];

        /// <summary>Records the rows and answers the ones listed as taken.</summary>
        /// <param name="rows">The rows that have a usable date.</param>
        /// <returns>The taken rows.</returns>
        public Task<List<LiturgyImportExistingDateResult>> GetExistingDatesAsync(List<LiturgyReadingImportRowDTO> rows)
        {
            ExistingCalls++;
            ExistingRows = rows;
            return Throws ? throw new InvalidOperationException("test") : Task.FromResult(rows.Where(row => TakenRowNumbers.Contains(row.RowNumber)).Select(row => new LiturgyImportExistingDateResult { RowNumber = row.RowNumber, LiturgyDate = row.LiturgyDate!.Value }).ToList());
        }

        /// <summary>Records the rows and returns the configured outcome.</summary>
        /// <param name="rows">The rows to save.</param>
        /// <returns>The configured outcome.</returns>
        public Task<LiturgyImportSaveResult> ImportRowsAsync(List<LiturgyReadingImportRowDTO> rows)
        {
            ImportCalls++;
            ImportedRows = rows;
            return Throws ? throw new InvalidOperationException("test") : Task.FromResult(Outcome);
        }
    }

    /// <summary>
    /// Hand-written fake of IExcelWorkbookService: reads back a prepared sheet (or throws what the real reader throws for a file it cannot open) and records the sheets it was asked to write.
    /// </summary>
    public sealed class FakeExcelWorkbookService: IExcelWorkbookService
    {
        /// <summary>Gets or sets the content answered by ReadFirstSheet.</summary>
        public ExcelSheetContent Content { get; set; } = new();

        /// <summary>Gets or sets a value indicating whether ReadFirstSheet throws InvalidDataException (a file that is not a readable workbook).</summary>
        public bool UnreadableWorkbook { get; set; }

        /// <summary>Gets or sets a value indicating whether CreateWorkbook throws.</summary>
        public bool Throws { get; set; }

        /// <summary>Gets the worksheets received by the last CreateWorkbook call.</summary>
        public IReadOnlyList<ExcelSheetData> CreatedSheets { get; private set; } = [];

        /// <summary>Gets the row limit received by the last ReadFirstSheet call.</summary>
        public int ReadMaxRows { get; private set; }

        /// <summary>Gets the column limit received by the last ReadFirstSheet call.</summary>
        public int ReadMaxColumns { get; private set; }

        /// <summary>Records the sheets and returns three fixed bytes.</summary>
        /// <param name="sheets">The worksheets to write.</param>
        /// <returns>Three bytes standing for the workbook.</returns>
        public byte[] CreateWorkbook(IReadOnlyList<ExcelSheetData> sheets)
        {
            CreatedSheets = sheets;
            return Throws ? throw new InvalidOperationException("test") : [1, 2, 3];
        }

        /// <summary>Records the limits and returns the configured content, or throws InvalidDataException.</summary>
        /// <param name="stream">The stream received.</param>
        /// <param name="maxRows">The row limit.</param>
        /// <param name="maxColumns">The column limit.</param>
        /// <returns>The configured content.</returns>
        public ExcelSheetContent ReadFirstSheet(Stream stream, int maxRows, int maxColumns)
        {
            ReadMaxRows = maxRows;
            ReadMaxColumns = maxColumns;
            return UnreadableWorkbook ? throw new InvalidDataException("test") : Content;
        }
    }
}
