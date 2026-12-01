namespace CatholicConnect.DPCommon.Application.Tests.Services
{
    /// <summary>
    /// The shared recording of the institution repository fakes: the write outcome, a throw switch, the call count and the last argument.
    /// </summary>
    public abstract class InstitutionRepositoryFake
    {
        /// <summary>Gets or sets the result of the writes.</summary>
        public int Outcome { get; set; } = 1;

        /// <summary>Gets or sets a value indicating whether every call throws.</summary>
        public bool Throws { get; set; }

        /// <summary>Gets the number of calls.</summary>
        public int Calls { get; private set; }

        /// <summary>Gets the argument of the last call.</summary>
        public object? ReceivedArgument { get; private set; }

        /// <summary>Counts and records a call, then throws when configured to.</summary>
        /// <param name="argument">The argument.</param>
        public void Record(object? argument)
        {
            Calls++;
            ReceivedArgument = argument;
            if (Throws)
            {
                throw new InvalidOperationException("Database unavailable.");
            }
        }
    }

    /// <summary>
    /// Hand-written fake of IInstitutionRepository (phase IN0).
    /// </summary>
    public sealed class FakeInstitutionRepository: InstitutionRepositoryFake, IInstitutionRepository
    {
        /// <summary>Gets or sets the page of GetListAsync.</summary>
        public PagedResult<InstitutionListResult> Page { get; set; } = new();

        /// <summary>Gets or sets the answer of GetByIdAsync.</summary>
        public InstitutionDetailResult? Detail { get; set; }

        /// <summary>Gets or sets the answer of GetOptionsAsync.</summary>
        public InstitutionOptionsResult Options { get; set; } = new();

        /// <summary>Gets or sets the answer of GetSimilarAsync.</summary>
        public List<InstitutionSimilarResult> Similar { get; set; } = [];

        /// <summary>Gets or sets the answer of GetAdministratorsAsync.</summary>
        public List<InstitutionAdministratorResult> Administrators { get; set; } = [];

        /// <summary>Records GetListAsync.</summary>
        /// <param name="query">The query.</param>
        /// <returns>The configured page.</returns>
        public Task<PagedResult<InstitutionListResult>> GetListAsync(InstitutionQueryDTO query)
        {
            Record(query);
            return Task.FromResult(Page);
        }

        /// <summary>Records GetByIdAsync.</summary>
        /// <param name="id">The identifier.</param>
        /// <returns>The configured institution.</returns>
        public Task<InstitutionDetailResult?> GetByIdAsync(int id)
        {
            Record(id);
            return Task.FromResult(Detail);
        }

        /// <summary>Records GetOptionsAsync.</summary>
        /// <returns>The configured options.</returns>
        public Task<InstitutionOptionsResult> GetOptionsAsync()
        {
            Record(null);
            return Task.FromResult(Options);
        }

        /// <summary>Records GetSimilarAsync.</summary>
        /// <param name="query">The query.</param>
        /// <returns>The configured institutions.</returns>
        public Task<List<InstitutionSimilarResult>> GetSimilarAsync(InstitutionSimilarQueryDTO query)
        {
            Record(query);
            return Task.FromResult(Similar);
        }

        /// <summary>Records GetAdministratorsAsync.</summary>
        /// <param name="id">The identifier.</param>
        /// <returns>The configured Admins.</returns>
        public Task<List<InstitutionAdministratorResult>> GetAdministratorsAsync(int id)
        {
            Record(id);
            return Task.FromResult(Administrators);
        }

        /// <summary>Records AddAsync.</summary>
        /// <param name="input">The form.</param>
        /// <returns>The configured outcome.</returns>
        public Task<int> AddAsync(InstitutionDTO input)
        {
            Record(input);
            return Task.FromResult(Outcome);
        }

        /// <summary>Records UpdateAsync.</summary>
        /// <param name="input">The form.</param>
        /// <returns>The configured outcome.</returns>
        public Task<int> UpdateAsync(InstitutionUpdateDTO input)
        {
            Record(input);
            return Task.FromResult(Outcome);
        }

        /// <summary>Records CloseAsync.</summary>
        /// <param name="input">The dialog.</param>
        /// <returns>The configured outcome.</returns>
        public Task<int> CloseAsync(InstitutionCloseDTO input)
        {
            Record(input);
            return Task.FromResult(Outcome);
        }

        /// <summary>Records ReopenAsync.</summary>
        /// <param name="id">The identifier.</param>
        /// <returns>The configured outcome.</returns>
        public Task<int> ReopenAsync(int id)
        {
            Record(id);
            return Task.FromResult(Outcome);
        }

        /// <summary>Records DeleteAsync.</summary>
        /// <param name="id">The identifier.</param>
        /// <returns>The configured outcome.</returns>
        public Task<int> DeleteAsync(int id)
        {
            Record(id);
            return Task.FromResult(Outcome);
        }
    }

    /// <summary>
    /// Hand-written fake of IInstitutionParishRepository.
    /// </summary>
    public sealed class FakeInstitutionParishRepository: InstitutionRepositoryFake, IInstitutionParishRepository
    {
        /// <summary>Gets or sets the answer of GetListAsync.</summary>
        public List<InstitutionParishResult> Links { get; set; } = [];

        /// <summary>Records GetListAsync.</summary>
        /// <param name="institutionId">The institution.</param>
        /// <returns>The configured links.</returns>
        public Task<List<InstitutionParishResult>> GetListAsync(int institutionId)
        {
            Record(institutionId);
            return Task.FromResult(Links);
        }

        /// <summary>Records AddAsync.</summary>
        /// <param name="input">The dialog.</param>
        /// <returns>The configured outcome.</returns>
        public Task<int> AddAsync(InstitutionParishDTO input)
        {
            Record(input);
            return Task.FromResult(Outcome);
        }

        /// <summary>Records EndAsync.</summary>
        /// <param name="input">The dialog.</param>
        /// <returns>The configured outcome.</returns>
        public Task<int> EndAsync(InstitutionParishEndDTO input)
        {
            Record(input);
            return Task.FromResult(Outcome);
        }

        /// <summary>Records DeleteAsync.</summary>
        /// <param name="id">The identifier.</param>
        /// <returns>The configured outcome.</returns>
        public Task<int> DeleteAsync(int id)
        {
            Record(id);
            return Task.FromResult(Outcome);
        }
    }

    /// <summary>
    /// Hand-written fake of IInstitutionImportRepository: records the rows sent and answers the configured findings and commit outcome.
    /// </summary>
    public sealed class FakeInstitutionImportRepository: InstitutionRepositoryFake, IInstitutionImportRepository
    {
        /// <summary>Gets or sets the findings of CheckRowsAsync.</summary>
        public List<InstitutionImportFindingResult> Findings { get; set; } = [];

        /// <summary>Gets or sets the answer of CommitRowsAsync.</summary>
        public InstitutionImportOutcomeResult Committed { get; set; } = new();

        /// <summary>Gets the rows of the last call.</summary>
        public IReadOnlyList<InstitutionImportRowDTO> ReceivedRows { get; private set; } = [];

        /// <summary>Records CheckRowsAsync.</summary>
        /// <param name="rows">The rows.</param>
        /// <returns>The configured findings.</returns>
        public Task<List<InstitutionImportFindingResult>> CheckRowsAsync(IReadOnlyList<InstitutionImportRowDTO> rows)
        {
            Record(rows);
            ReceivedRows = rows;
            return Task.FromResult(Findings);
        }

        /// <summary>Records CommitRowsAsync.</summary>
        /// <param name="rows">The rows.</param>
        /// <returns>The configured outcome.</returns>
        public Task<InstitutionImportOutcomeResult> CommitRowsAsync(IReadOnlyList<InstitutionImportRowDTO> rows)
        {
            Record(rows);
            ReceivedRows = rows;
            return Task.FromResult(Committed);
        }
    }

    /// <summary>
    /// Hand-written fake of IExcelWorkbookService for the Institutions import: answers the configured sheet and records the sheets of a created workbook.
    /// </summary>
    public sealed class FakeInstitutionExcelWorkbookService: IExcelWorkbookService
    {
        /// <summary>Gets or sets the content ReadFirstSheet answers.</summary>
        public ExcelSheetContent Content { get; set; } = new();

        /// <summary>Gets or sets a value indicating whether ReadFirstSheet throws InvalidDataException.</summary>
        public bool UnreadableWorkbook { get; set; }

        /// <summary>Gets the sheets of the last CreateWorkbook call.</summary>
        public IReadOnlyList<ExcelSheetData> CreatedSheets { get; private set; } = [];

        /// <summary>Records the sheets and returns three bytes.</summary>
        /// <param name="sheets">The sheets.</param>
        /// <returns>Three bytes.</returns>
        public byte[] CreateWorkbook(IReadOnlyList<ExcelSheetData> sheets)
        {
            CreatedSheets = sheets;
            return [1, 2, 3];
        }

        /// <summary>Answers the configured content.</summary>
        /// <param name="stream">The workbook stream (not read).</param>
        /// <param name="maxRows">The row limit.</param>
        /// <param name="maxColumns">The column limit.</param>
        /// <returns>The configured content, or throws when UnreadableWorkbook is set.</returns>
        public ExcelSheetContent ReadFirstSheet(Stream stream, int maxRows, int maxColumns)
        {
            return UnreadableWorkbook ? throw new InvalidDataException("test") : Content;
        }
    }
}
