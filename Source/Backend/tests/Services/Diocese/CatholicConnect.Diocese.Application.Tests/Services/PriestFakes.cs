namespace CatholicConnect.Diocese.Application.Tests.Services
{
    /// <summary>
    /// Hand-written fake of IPriestRepository: answers with the configured values, records the last input and can throw.
    /// </summary>
    public sealed class FakePriestRepository: IPriestRepository
    {
        /// <summary>Gets or sets the detail answered by GetPriestByIdAsync.</summary>
        public PriestDetailResult? Detail { get; set; }

        /// <summary>Gets or sets the file names answered by GetFileNamesAsync.</summary>
        public PriestFileNamesResult? FileNames { get; set; }

        /// <summary>Gets or sets the value answered by AddPriestAsync (new id or negative status).</summary>
        public int AddResult { get; set; } = 1;

        /// <summary>Gets or sets the status answered by UpdatePriestAsync and DeletePriestAsync.</summary>
        public PriestSaveStatus Status { get; set; } = PriestSaveStatus.Done;

        /// <summary>Gets or sets the outcome answered by the four file calls.</summary>
        public PriestFileOutcomeResult FileOutcome { get; set; } = new() { Result = 1 };

        /// <summary>Gets or sets a value indicating whether every call throws.</summary>
        public bool Throws { get; set; }

        /// <summary>Gets the number of calls.</summary>
        public int Calls { get; private set; }

        /// <summary>Gets the password passed to the last add or update.</summary>
        public string? LastPassword { get; private set; }

        /// <summary>Gets the input of the last add.</summary>
        public PriestDTO? LastAdded { get; private set; }

        /// <summary>Gets the stored name passed to the last photo or signature save.</summary>
        public string? LastStoredName { get; private set; }

        /// <summary>Gets or sets the rows of the page GetPriestListAsync returns (none by default).</summary>
        public IReadOnlyList<PriestSummaryResult> ListItems { get; set; } = [];

        /// <summary>Returns a page of ListItems with the query's paging.</summary>
        /// <param name="query">The query.</param>
        /// <returns>The page.</returns>
        public Task<PagedResult<PriestSummaryResult>> GetPriestListAsync(PriestQueryDTO query)
        {
            ArgumentNullException.ThrowIfNull(query);
            Calls++;
            return Throws ? throw new InvalidOperationException("test") : Task.FromResult(new PagedResult<PriestSummaryResult> { Items = [.. ListItems], PageNumber = query.PageNumber, PageSize = query.PageSize });
        }

        /// <summary>Returns the configured detail.</summary>
        /// <param name="id">Ignored.</param>
        /// <returns>The configured detail.</returns>
        public Task<PriestDetailResult?> GetPriestByIdAsync(int id)
        {
            Calls++;
            return Throws ? throw new InvalidOperationException("test") : Task.FromResult(Detail);
        }

        /// <summary>Returns empty lists.</summary>
        /// <returns>An empty options result.</returns>
        public Task<PriestOptionsResult> GetPriestOptionsAsync()
        {
            Calls++;
            return Throws ? throw new InvalidOperationException("test") : Task.FromResult(new PriestOptionsResult());
        }

        /// <summary>Returns the configured file names.</summary>
        /// <param name="id">Ignored.</param>
        /// <returns>The configured file names.</returns>
        public Task<PriestFileNamesResult?> GetFileNamesAsync(int id)
        {
            Calls++;
            return Throws ? throw new InvalidOperationException("test") : Task.FromResult(FileNames);
        }

        /// <summary>Returns the configured add result and records the input and the password.</summary>
        /// <param name="input">The input; recorded.</param>
        /// <param name="password">The password passed.</param>
        /// <returns>The configured add result.</returns>
        public Task<int> AddPriestAsync(PriestDTO input, string? password)
        {
            Calls++;
            LastAdded = input;
            LastPassword = password;
            return Throws ? throw new InvalidOperationException("test") : Task.FromResult(AddResult);
        }

        /// <summary>Returns the configured status and records the password.</summary>
        /// <param name="input">Ignored.</param>
        /// <param name="password">The password passed.</param>
        /// <returns>The configured status.</returns>
        public Task<PriestSaveStatus> UpdatePriestAsync(PriestUpdateDTO input, string? password)
        {
            Calls++;
            LastPassword = password;
            return Throws ? throw new InvalidOperationException("test") : Task.FromResult(Status);
        }

        /// <summary>Returns the configured outcome and records the stored name.</summary>
        /// <param name="id">Ignored.</param>
        /// <param name="storedName">The stored name passed.</param>
        /// <returns>The configured outcome.</returns>
        public Task<PriestFileOutcomeResult> SavePhotoNameAsync(int id, string storedName)
        {
            Calls++;
            LastStoredName = storedName;
            return Throws ? throw new InvalidOperationException("test") : Task.FromResult(FileOutcome);
        }

        /// <summary>Returns the configured outcome and records the stored name.</summary>
        /// <param name="id">Ignored.</param>
        /// <param name="storedName">The stored name passed.</param>
        /// <returns>The configured outcome.</returns>
        public Task<PriestFileOutcomeResult> SaveSignatureNameAsync(int id, string storedName)
        {
            Calls++;
            LastStoredName = storedName;
            return Throws ? throw new InvalidOperationException("test") : Task.FromResult(FileOutcome);
        }

        /// <summary>Returns the configured status.</summary>
        /// <param name="id">Ignored.</param>
        /// <returns>The configured status.</returns>
        public Task<PriestSaveStatus> DeletePriestAsync(int id)
        {
            Calls++;
            return Throws ? throw new InvalidOperationException("test") : Task.FromResult(Status);
        }

        /// <summary>Returns the configured outcome.</summary>
        /// <param name="id">Ignored.</param>
        /// <returns>The configured outcome.</returns>
        public Task<PriestFileOutcomeResult> ClearPhotoNameAsync(int id)
        {
            Calls++;
            return Throws ? throw new InvalidOperationException("test") : Task.FromResult(FileOutcome);
        }

        /// <summary>Returns the configured outcome.</summary>
        /// <param name="id">Ignored.</param>
        /// <returns>The configured outcome.</returns>
        public Task<PriestFileOutcomeResult> ClearSignatureNameAsync(int id)
        {
            Calls++;
            return Throws ? throw new InvalidOperationException("test") : Task.FromResult(FileOutcome);
        }
    }
}
