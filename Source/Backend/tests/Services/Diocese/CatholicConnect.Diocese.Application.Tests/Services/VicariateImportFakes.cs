namespace CatholicConnect.Diocese.Application.Tests.Services
{
    /// <summary>
    /// Hand-written fake of IVicariateImportRepository: answers with the configured checks and outcome, records the rows it received and can throw.
    /// </summary>
    public sealed class FakeVicariateImportRepository: IVicariateImportRepository
    {
        /// <summary>Gets or sets the failed checks CheckRowsAsync answers.</summary>
        public List<VicariateImportCheckResult> CheckErrors { get; set; } = [];

        /// <summary>Gets or sets the outcome CommitRowsAsync answers.</summary>
        public VicariateImportOutcomeResult Outcome { get; set; } = new() { ImportedRows = 1 };

        /// <summary>Gets or sets a value indicating whether every call throws.</summary>
        public bool Throws { get; set; }

        /// <summary>Gets the number of calls.</summary>
        public int Calls { get; private set; }

        /// <summary>Gets the rows the last call received.</summary>
        public IReadOnlyList<VicariateImportRowDTO> ReceivedRows { get; private set; } = [];

        /// <summary>Records CheckRowsAsync.</summary>
        /// <param name="rows">The rows.</param>
        /// <returns>The configured failed checks, or throws when Throws is set.</returns>
        public Task<List<VicariateImportCheckResult>> CheckRowsAsync(IReadOnlyList<VicariateImportRowDTO> rows)
        {
            Calls++;
            ReceivedRows = rows;
            return Throws ? throw new InvalidOperationException("test") : Task.FromResult(CheckErrors);
        }

        /// <summary>Records CommitRowsAsync.</summary>
        /// <param name="rows">The rows.</param>
        /// <returns>The configured outcome, or throws when Throws is set.</returns>
        public Task<VicariateImportOutcomeResult> CommitRowsAsync(IReadOnlyList<VicariateImportRowDTO> rows)
        {
            Calls++;
            ReceivedRows = rows;
            return Throws ? throw new InvalidOperationException("test") : Task.FromResult(Outcome);
        }
    }

    /// <summary>
    /// Hand-written fake of IExcelWorkbookService: CreateWorkbook records the sheets and returns three bytes; ReadFirstSheet answers the configured content or throws
    /// InvalidDataException when UnreadableWorkbook is set.
    /// </summary>
    public sealed class FakeExcelWorkbookService: IExcelWorkbookService
    {
        /// <summary>Gets or sets the content ReadFirstSheet answers.</summary>
        public ExcelSheetContent Content { get; set; } = new();

        /// <summary>Gets or sets a value indicating whether ReadFirstSheet throws InvalidDataException.</summary>
        public bool UnreadableWorkbook { get; set; }

        /// <summary>Gets the sheets of the last CreateWorkbook call.</summary>
        public IReadOnlyList<ExcelSheetData> CreatedSheets { get; private set; } = [];

        /// <summary>Gets the row limit of the last ReadFirstSheet call.</summary>
        public int ReadMaxRows { get; private set; }

        /// <summary>Gets the column limit of the last ReadFirstSheet call.</summary>
        public int ReadMaxColumns { get; private set; }

        /// <summary>Records the sheets and returns three bytes.</summary>
        /// <param name="sheets">The sheets.</param>
        /// <returns>Three bytes.</returns>
        public byte[] CreateWorkbook(IReadOnlyList<ExcelSheetData> sheets)
        {
            CreatedSheets = sheets;
            return [1, 2, 3];
        }

        /// <summary>Records the limits and answers the configured content.</summary>
        /// <param name="stream">The workbook stream (not read).</param>
        /// <param name="maxRows">The row limit.</param>
        /// <param name="maxColumns">The column limit.</param>
        /// <returns>The configured content, or throws when UnreadableWorkbook is set.</returns>
        public ExcelSheetContent ReadFirstSheet(Stream stream, int maxRows, int maxColumns)
        {
            ReadMaxRows = maxRows;
            ReadMaxColumns = maxColumns;
            return UnreadableWorkbook ? throw new InvalidDataException("test") : Content;
        }
    }
}
