namespace CatholicConnect.Diocese.Application.Tests.Services
{
    /// <summary>
    /// Hand-written fake of IParishRepository: answers with the values a test sets and records the password it received.
    /// </summary>
    public sealed class FakeParishRepository: IParishRepository
    {
        /// <summary>Gets or sets the lists answered by GetParishOptionsAsync (empty by default).</summary>
        public ParishOptionsResult Options { get; set; } = new();

        /// <summary>Gets or sets the parish answered by GetParishByIdAsync.</summary>
        public ParishDetailResult? Parish { get; set; }

        /// <summary>Gets or sets the value answered by AddParishAsync (new id or negative status).</summary>
        public int AddResult { get; set; } = 1;

        /// <summary>Gets or sets the status answered by UpdateParishAsync and DeleteParishAsync.</summary>
        public ParishSaveStatus Status { get; set; } = ParishSaveStatus.Done;

        /// <summary>Gets or sets a value indicating whether every call throws.</summary>
        public bool Throws { get; set; }

        /// <summary>Gets the password of the last add (an update sends none).</summary>
        public string? ReceivedPassword { get; private set; }

        /// <summary>Gets the pastors (not the parish priest) of the last add.</summary>
        public List<int>? ReceivedPastorIds { get; private set; }

        /// <summary>Gets the number of update calls.</summary>
        public int UpdateCalls { get; private set; }

        /// <summary>Gets the history of the last add or update.</summary>
        public string? ReceivedHistory { get; private set; }

        /// <summary>Gets or sets the row answered by GetLogoFileNameAsync (null: the parish is not found).</summary>
        public ParishLogoFileResult? LogoFile { get; set; }

        /// <summary>Gets or sets the outcome answered by SetLogoFileNameAsync and ClearLogoFileNameAsync.</summary>
        public ParishLogoOutcomeResult LogoOutcome { get; set; } = new() { Result = (int)ParishSaveStatus.Done };

        /// <summary>Gets the number of logo calls.</summary>
        public int LogoCalls { get; private set; }

        /// <summary>Gets the parish of the last logo call.</summary>
        public int? ReceivedLogoParishId { get; private set; }

        /// <summary>Gets the stored file name of the last SetLogoFileNameAsync call.</summary>
        public string? ReceivedLogoFileName { get; private set; }

        /// <summary>Returns an empty page.</summary>
        /// <param name="query">The query.</param>
        /// <returns>An empty page.</returns>
        public Task<PagedResult<ParishBaseResult>> GetParishListAsync(ParishQueryDTO query)
        {
            ArgumentNullException.ThrowIfNull(query);
            return Throws ? throw new InvalidOperationException("test") : Task.FromResult(new PagedResult<ParishBaseResult> { PageNumber = query.PageNumber, PageSize = query.PageSize });
        }

        /// <summary>Returns the configured parish.</summary>
        /// <param name="id">Ignored.</param>
        /// <returns>The configured parish.</returns>
        public Task<ParishDetailResult?> GetParishByIdAsync(int id)
        {
            return Throws ? throw new InvalidOperationException("test") : Task.FromResult(Parish);
        }

        /// <summary>Returns the configured lists.</summary>
        /// <returns>The configured lists (empty by default).</returns>
        public Task<ParishOptionsResult> GetParishOptionsAsync()
        {
            return Throws ? throw new InvalidOperationException("test") : Task.FromResult(Options);
        }

        /// <summary>Records the password and returns the configured add result.</summary>
        /// <param name="input">The input; its text and its pastors are recorded.</param>
        /// <param name="adminPassword">The password.</param>
        /// <returns>The configured add result.</returns>
        public Task<int> AddParishAsync(ParishDTO input, string adminPassword)
        {
            ArgumentNullException.ThrowIfNull(input);
            ReceivedHistory = input.History;
            ReceivedPastorIds = input.PastorIds;
            ReceivedPassword = adminPassword;
            return Throws ? throw new InvalidOperationException("test") : Task.FromResult(AddResult);
        }

        /// <summary>Records the update and returns the configured status (an update carries no administrator password).</summary>
        /// <param name="input">The input; its text is recorded.</param>
        /// <returns>The configured status.</returns>
        public Task<ParishSaveStatus> UpdateParishAsync(ParishUpdateDTO input)
        {
            ArgumentNullException.ThrowIfNull(input);
            ReceivedHistory = input.History;
            UpdateCalls++;
            return Throws ? throw new InvalidOperationException("test") : Task.FromResult(Status);
        }

        /// <summary>Returns the configured status.</summary>
        /// <param name="id">Ignored.</param>
        /// <returns>The configured status.</returns>
        public Task<ParishSaveStatus> DeleteParishAsync(int id)
        {
            return Throws ? throw new InvalidOperationException("test") : Task.FromResult(Status);
        }

        /// <summary>Records the parish and returns the configured logo row.</summary>
        /// <param name="id">The parish.</param>
        /// <returns>The configured row.</returns>
        public Task<ParishLogoFileResult?> GetLogoFileNameAsync(int id)
        {
            LogoCalls++;
            ReceivedLogoParishId = id;
            return Throws ? throw new InvalidOperationException("test") : Task.FromResult(LogoFile);
        }

        /// <summary>Records the parish and the stored name and returns the configured logo outcome.</summary>
        /// <param name="id">The parish.</param>
        /// <param name="fileName">The stored file name.</param>
        /// <returns>The configured outcome.</returns>
        public Task<ParishLogoOutcomeResult> SetLogoFileNameAsync(int id, string fileName)
        {
            LogoCalls++;
            ReceivedLogoParishId = id;
            ReceivedLogoFileName = fileName;
            return Throws ? throw new InvalidOperationException("test") : Task.FromResult(LogoOutcome);
        }

        /// <summary>Records the parish and returns the configured logo outcome.</summary>
        /// <param name="id">The parish.</param>
        /// <returns>The configured outcome.</returns>
        public Task<ParishLogoOutcomeResult> ClearLogoFileNameAsync(int id)
        {
            LogoCalls++;
            ReceivedLogoParishId = id;
            return Throws ? throw new InvalidOperationException("test") : Task.FromResult(LogoOutcome);
        }
    }

    /// <summary>
    /// Hand-written fake of IClusterRepository.
    /// </summary>
    public sealed class FakeClusterRepository: IClusterRepository
    {
        /// <summary>Gets or sets the cluster answered by GetClusterByIdAsync.</summary>
        public ClusterResult? Cluster { get; set; }

        /// <summary>Gets or sets the outcome answered by AddClusterAsync and UpdateClusterAsync.</summary>
        public ClusterSaveOutcomeResult Outcome { get; set; } = new() { Result = 1 };

        /// <summary>Gets or sets the status answered by DeleteClusterAsync.</summary>
        public ClusterSaveStatus Status { get; set; } = ClusterSaveStatus.Done;

        /// <summary>Gets or sets a value indicating whether every call throws.</summary>
        public bool Throws { get; set; }

        /// <summary>Gets the notes of the last add or update.</summary>
        public string? ReceivedNotes { get; private set; }

        /// <summary>Gets the number of calls.</summary>
        public int Calls { get; private set; }

        /// <summary>Returns an empty page with the query's paging.</summary>
        /// <param name="query">The query.</param>
        /// <returns>An empty page.</returns>
        public Task<PagedResult<ClusterSummaryResult>> GetClusterListAsync(ClusterQueryDTO query)
        {
            ArgumentNullException.ThrowIfNull(query);
            Calls++;
            return Throws ? throw new InvalidOperationException("test") : Task.FromResult(new PagedResult<ClusterSummaryResult> { PageNumber = query.PageNumber, PageSize = query.PageSize });
        }

        /// <summary>Returns the configured cluster.</summary>
        /// <param name="id">Ignored.</param>
        /// <returns>The configured cluster.</returns>
        public Task<ClusterResult?> GetClusterByIdAsync(int id)
        {
            Calls++;
            return Throws ? throw new InvalidOperationException("test") : Task.FromResult(Cluster);
        }

        /// <summary>Returns empty lists.</summary>
        /// <returns>Empty lists.</returns>
        public Task<ClusterOptionsResult> GetClusterOptionsAsync()
        {
            Calls++;
            return Throws ? throw new InvalidOperationException("test") : Task.FromResult(new ClusterOptionsResult());
        }

        /// <summary>Records the notes and returns the configured outcome.</summary>
        /// <param name="input">The input; its notes are recorded.</param>
        /// <returns>The configured outcome.</returns>
        public Task<ClusterSaveOutcomeResult> AddClusterAsync(ClusterDTO input)
        {
            ArgumentNullException.ThrowIfNull(input);
            Calls++;
            ReceivedNotes = input.Notes;
            return Throws ? throw new InvalidOperationException("test") : Task.FromResult(Outcome);
        }

        /// <summary>Records the notes and returns the configured outcome.</summary>
        /// <param name="input">The input; its notes are recorded.</param>
        /// <returns>The configured outcome.</returns>
        public Task<ClusterSaveOutcomeResult> UpdateClusterAsync(ClusterUpdateDTO input)
        {
            ArgumentNullException.ThrowIfNull(input);
            Calls++;
            ReceivedNotes = input.Notes;
            return Throws ? throw new InvalidOperationException("test") : Task.FromResult(Outcome);
        }

        /// <summary>Returns the configured status.</summary>
        /// <param name="id">Ignored.</param>
        /// <returns>The configured status.</returns>
        public Task<ClusterSaveStatus> DeleteClusterAsync(int id)
        {
            Calls++;
            return Throws ? throw new InvalidOperationException("test") : Task.FromResult(Status);
        }
    }
}
