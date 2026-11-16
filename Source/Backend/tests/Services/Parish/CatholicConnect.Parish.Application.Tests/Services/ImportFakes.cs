namespace CatholicConnect.Parish.Application.Tests.Services
{
    /// <summary>
    /// Hand-written fake of IStaffImportRepository: answers with the values a test sets and records what it was asked.
    /// </summary>
    public sealed class FakeStaffImportRepository: IStaffImportRepository
    {
        /// <summary>Gets or sets the summary answered by GetSummaryAsync and StageAsync.</summary>
        public StaffImportSummaryResult? Summary { get; set; } = new() { BatchId = 7, FileName = "staff.xlsx", TotalRows = 2 };

        /// <summary>Gets or sets the page answered by GetRowsAsync.</summary>
        public PagedResult<StaffImportRowResult> Page { get; set; } = new();

        /// <summary>Gets or sets the lists answered by GetOptionsAsync.</summary>
        public ImportOptionsResult Options { get; set; } = new();

        /// <summary>Gets or sets the outcome answered by ConfirmAsync.</summary>
        public StaffImportCommitResult Commit { get; set; } = new() { Result = 1, Imported = 2 };

        /// <summary>Gets or sets the outcome answered by DiscardAsync.</summary>
        public int Discarded { get; set; } = 1;

        /// <summary>Gets or sets a value indicating whether every call throws.</summary>
        public bool Throws { get; set; }

        /// <summary>Gets the number of calls of any method.</summary>
        public int Calls { get; private set; }

        /// <summary>Gets the file name received by StageAsync.</summary>
        public string? StagedFileName { get; private set; }

        /// <summary>Gets the rows received by StageAsync.</summary>
        public IReadOnlyList<StaffImportRowDTO> StagedRows { get; private set; } = [];

        /// <summary>Gets the batch received by ConfirmAsync.</summary>
        public int ConfirmedBatchId { get; private set; }

        /// <summary>Gets the query received by GetRowsAsync.</summary>
        public ImportRowQueryDTO? ReceivedQuery { get; private set; }

        /// <summary>Counts the call and returns the configured summary.</summary>
        /// <returns>The configured summary.</returns>
        public Task<StaffImportSummaryResult?> GetSummaryAsync()
        {
            Calls++;
            return Throws ? throw new InvalidOperationException("test") : Task.FromResult(Summary);
        }

        /// <summary>Records the query and returns the configured page.</summary>
        /// <param name="query">The query.</param>
        /// <returns>The configured page.</returns>
        public Task<PagedResult<StaffImportRowResult>> GetRowsAsync(ImportRowQueryDTO query)
        {
            Calls++;
            ReceivedQuery = query;
            return Throws ? throw new InvalidOperationException("test") : Task.FromResult(Page);
        }

        /// <summary>Counts the call and returns the configured lists.</summary>
        /// <returns>The configured lists.</returns>
        public Task<ImportOptionsResult> GetOptionsAsync()
        {
            Calls++;
            return Throws ? throw new InvalidOperationException("test") : Task.FromResult(Options);
        }

        /// <summary>Records the upload and returns the configured summary.</summary>
        /// <param name="fileName">The file name.</param>
        /// <param name="rows">The rows.</param>
        /// <returns>The configured summary.</returns>
        public Task<StaffImportSummaryResult> StageAsync(string fileName, IReadOnlyList<StaffImportRowDTO> rows)
        {
            Calls++;
            StagedFileName = fileName;
            StagedRows = rows;
            return Throws ? throw new InvalidOperationException("test") : Task.FromResult(Summary ?? new StaffImportSummaryResult());
        }

        /// <summary>Records the batch and returns the configured outcome.</summary>
        /// <param name="batchId">The batch.</param>
        /// <returns>The configured outcome.</returns>
        public Task<StaffImportCommitResult> ConfirmAsync(int batchId)
        {
            Calls++;
            ConfirmedBatchId = batchId;
            return Throws ? throw new InvalidOperationException("test") : Task.FromResult(Commit);
        }

        /// <summary>Counts the call and returns the configured outcome.</summary>
        /// <returns>The configured outcome.</returns>
        public Task<int> DiscardAsync()
        {
            Calls++;
            return Throws ? throw new InvalidOperationException("test") : Task.FromResult(Discarded);
        }
    }

    /// <summary>
    /// Hand-written fake of IFamilyImportRepository: answers with the values a test sets and records what it was asked.
    /// </summary>
    public sealed class FakeFamilyImportRepository: IFamilyImportRepository
    {
        /// <summary>Gets or sets the summary answered by GetSummaryAsync and StageAsync.</summary>
        public FamilyImportSummaryResult? Summary { get; set; } = new() { BatchId = 9, FileName = "families.xlsx", TotalFamilies = 1, TotalMembers = 2 };

        /// <summary>Gets or sets the page answered by GetFamilyRowsAsync.</summary>
        public PagedResult<FamilyImportFamilyRowResult> Families { get; set; } = new();

        /// <summary>Gets or sets the page answered by GetMemberRowsAsync.</summary>
        public PagedResult<FamilyImportMemberRowResult> Members { get; set; } = new();

        /// <summary>Gets or sets the lists answered by GetOptionsAsync.</summary>
        public FamilyImportOptionsResult Options { get; set; } = new();

        /// <summary>Gets or sets the outcome answered by ConfirmAsync.</summary>
        public FamilyImportCommitResult Commit { get; set; } = new() { Result = 1, ImportedFamilies = 1, ImportedMembers = 2 };

        /// <summary>Gets or sets the outcome answered by DiscardAsync.</summary>
        public int Discarded { get; set; } = 1;

        /// <summary>Gets or sets a value indicating whether every call throws.</summary>
        public bool Throws { get; set; }

        /// <summary>Gets the number of calls of any method.</summary>
        public int Calls { get; private set; }

        /// <summary>Gets the file name received by StageAsync.</summary>
        public string? StagedFileName { get; private set; }

        /// <summary>Gets the family rows received by StageAsync.</summary>
        public IReadOnlyList<FamilyImportFamilyDTO> StagedFamilies { get; private set; } = [];

        /// <summary>Gets the member rows received by StageAsync.</summary>
        public IReadOnlyList<FamilyImportMemberDTO> StagedMembers { get; private set; } = [];

        /// <summary>Gets the batch received by ConfirmAsync.</summary>
        public int ConfirmedBatchId { get; private set; }

        /// <summary>Counts the call and returns the configured summary.</summary>
        /// <returns>The configured summary.</returns>
        public Task<FamilyImportSummaryResult?> GetSummaryAsync()
        {
            Calls++;
            return Throws ? throw new InvalidOperationException("test") : Task.FromResult(Summary);
        }

        /// <summary>Counts the call and returns the configured page.</summary>
        /// <param name="query">The query.</param>
        /// <returns>The configured page.</returns>
        public Task<PagedResult<FamilyImportFamilyRowResult>> GetFamilyRowsAsync(ImportRowQueryDTO query)
        {
            Calls++;
            return Throws ? throw new InvalidOperationException("test") : Task.FromResult(Families);
        }

        /// <summary>Counts the call and returns the configured page.</summary>
        /// <param name="query">The query.</param>
        /// <returns>The configured page.</returns>
        public Task<PagedResult<FamilyImportMemberRowResult>> GetMemberRowsAsync(ImportRowQueryDTO query)
        {
            Calls++;
            return Throws ? throw new InvalidOperationException("test") : Task.FromResult(Members);
        }

        /// <summary>Counts the call and returns the configured lists.</summary>
        /// <returns>The configured lists.</returns>
        public Task<FamilyImportOptionsResult> GetOptionsAsync()
        {
            Calls++;
            return Throws ? throw new InvalidOperationException("test") : Task.FromResult(Options);
        }

        /// <summary>Records the upload and returns the configured summary.</summary>
        /// <param name="fileName">The file name.</param>
        /// <param name="families">The family rows.</param>
        /// <param name="members">The member rows.</param>
        /// <returns>The configured summary.</returns>
        public Task<FamilyImportSummaryResult> StageAsync(string fileName, IReadOnlyList<FamilyImportFamilyDTO> families, IReadOnlyList<FamilyImportMemberDTO> members)
        {
            Calls++;
            StagedFileName = fileName;
            StagedFamilies = families;
            StagedMembers = members;
            return Throws ? throw new InvalidOperationException("test") : Task.FromResult(Summary ?? new FamilyImportSummaryResult());
        }

        /// <summary>Records the batch and returns the configured outcome.</summary>
        /// <param name="batchId">The batch.</param>
        /// <returns>The configured outcome.</returns>
        public Task<FamilyImportCommitResult> ConfirmAsync(int batchId)
        {
            Calls++;
            ConfirmedBatchId = batchId;
            return Throws ? throw new InvalidOperationException("test") : Task.FromResult(Commit);
        }

        /// <summary>Counts the call and returns the configured outcome.</summary>
        /// <returns>The configured outcome.</returns>
        public Task<int> DiscardAsync()
        {
            Calls++;
            return Throws ? throw new InvalidOperationException("test") : Task.FromResult(Discarded);
        }
    }

    /// <summary>
    /// Builds the workbooks the import tests upload: a template filled cell by cell as a user would, wrapped in an IFormFile.
    /// </summary>
    public static class ImportWorkbooks
    {
        /// <summary>
        /// Fills cells of a workbook and returns the saved file.
        /// </summary>
        /// <param name="file">The workbook (a template).</param>
        /// <param name="sheetName">The sheet to fill.</param>
        /// <param name="cells">The cells: row, column (1-based) and value.</param>
        /// <returns>The filled workbook.</returns>
        public static byte[] Fill(byte[] file, string sheetName, IEnumerable<(int Row, int Column, object Value)> cells)
        {
            ArgumentNullException.ThrowIfNull(cells);
            using var workbook = Workbook.Open(new MemoryStream(file));
            var sheet = workbook.Worksheets[sheetName];
            foreach (var (row, column, value) in cells)
            {
                sheet.Cells[row, column].Value = value;
            }

            using var content = workbook.ToStream();
            using var buffer = new MemoryStream();
            content.CopyTo(buffer);
            return buffer.ToArray();
        }

        /// <summary>
        /// Wraps the bytes of a file in an IFormFile as the model binder would.
        /// </summary>
        /// <param name="content">The bytes.</param>
        /// <param name="fileName">The file name.</param>
        /// <returns>The upload.</returns>
        public static ImportFileDTO Upload(byte[] content, string fileName)
        {
            ArgumentNullException.ThrowIfNull(content);
            return new ImportFileDTO { File = new FormFile(new MemoryStream(content), 0, content.Length, "File", fileName) };
        }

        /// <summary>
        /// The column number of a header of a sheet definition.
        /// </summary>
        /// <param name="sheet">The sheet definition.</param>
        /// <param name="header">The header.</param>
        /// <returns>The 1-based column.</returns>
        public static int Column(ExcelSheetDefinition sheet, string header)
        {
            ArgumentNullException.ThrowIfNull(sheet);
            return sheet.Columns.Select(column => column.Header).ToList().IndexOf(header) + 1;
        }
    }
}
