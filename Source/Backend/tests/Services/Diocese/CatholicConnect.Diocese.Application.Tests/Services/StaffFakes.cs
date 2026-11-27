namespace CatholicConnect.Diocese.Application.Tests.Services
{
    /// <summary>
    /// Hand-written fake of IStaffRepository: returns the configured values, counts calls, remembers the last stored name, and throws when asked to.
    /// </summary>
    public sealed class FakeStaffRepository: IStaffRepository
    {
        /// <summary>Gets or sets the staff member a by-id read returns (null = not found).</summary>
        public StaffDetailResult? Detail { get; set; }

        /// <summary>Gets or sets the photo name holder a photo read returns (null = staff member not found).</summary>
        public StaffFileNameResult? FileName { get; set; }

        /// <summary>Gets or sets the answer of an add (a new id, or a negative code).</summary>
        public int AddResult { get; set; } = 1;

        /// <summary>Gets or sets the answer of an update or delete.</summary>
        public StaffSaveStatus Status { get; set; } = StaffSaveStatus.Done;

        /// <summary>Gets or sets the answer of a photo save or clear.</summary>
        public StaffFileOutcomeResult FileOutcome { get; set; } = new() { Result = 1 };

        /// <summary>Gets or sets a value indicating whether every call throws.</summary>
        public bool Throws { get; set; }

        /// <summary>Gets the number of calls received.</summary>
        public int Calls { get; private set; }

        /// <summary>Gets the last add body received.</summary>
        public StaffDTO? LastAdd { get; private set; }

        /// <summary>Gets the last update body received.</summary>
        public StaffUpdateDTO? LastUpdate { get; private set; }

        /// <summary>Gets the last stored photo name received.</summary>
        public string? LastStoredName { get; private set; }

        /// <summary>Gets or sets the directory rows GetStaffListAsync returns (empty by default).</summary>
        public List<StaffSummaryResult> Items { get; set; } = [];

        /// <summary>Returns the configured rows with the requested paging.</summary>
        /// <param name="query">The query.</param>
        /// <returns>The page.</returns>
        public Task<PagedResult<StaffSummaryResult>> GetStaffListAsync(StaffQueryDTO query)
        {
            ArgumentNullException.ThrowIfNull(query);
            Calls++;
            return Throws ? throw new InvalidOperationException("test") : Task.FromResult(new PagedResult<StaffSummaryResult> { Items = Items, TotalCount = Items.Count, PageNumber = query.PageNumber, PageSize = query.PageSize });
        }

        /// <summary>Returns the configured detail.</summary>
        /// <param name="id">The identifier.</param>
        /// <returns>The detail or null.</returns>
        public Task<StaffDetailResult?> GetStaffByIdAsync(int id)
        {
            Calls++;
            return Throws ? throw new InvalidOperationException("test") : Task.FromResult(Detail);
        }

        /// <summary>Gets or sets the form lists GetStaffOptionsAsync returns (empty by default).</summary>
        public StaffOptionsResult Options { get; set; } = new();
        /// <summary>Returns empty form lists.</summary>
        /// <returns>The lists.</returns>
        public Task<StaffOptionsResult> GetStaffOptionsAsync()
        {
            Calls++;
            return Throws ? throw new InvalidOperationException("test") : Task.FromResult(Options);
        }

        /// <summary>Returns the configured photo name holder.</summary>
        /// <param name="id">The identifier.</param>
        /// <returns>The holder or null.</returns>
        public Task<StaffFileNameResult?> GetPhotoNameAsync(int id)
        {
            Calls++;
            return Throws ? throw new InvalidOperationException("test") : Task.FromResult(FileName);
        }

        /// <summary>Returns the configured add answer and remembers the body.</summary>
        /// <param name="input">The body.</param>
        /// <returns>The new id or a negative code.</returns>
        public Task<int> AddStaffAsync(StaffDTO input)
        {
            Calls++;
            LastAdd = input;
            return Throws ? throw new InvalidOperationException("test") : Task.FromResult(AddResult);
        }

        /// <summary>Returns the configured status and remembers the body.</summary>
        /// <param name="input">The body.</param>
        /// <returns>The status.</returns>
        public Task<StaffSaveStatus> UpdateStaffAsync(StaffUpdateDTO input)
        {
            Calls++;
            LastUpdate = input;
            return Throws ? throw new InvalidOperationException("test") : Task.FromResult(Status);
        }

        /// <summary>Returns the configured file outcome and remembers the stored name.</summary>
        /// <param name="id">The identifier.</param>
        /// <param name="storedName">The stored name.</param>
        /// <returns>The outcome.</returns>
        public Task<StaffFileOutcomeResult> SavePhotoNameAsync(int id, string storedName)
        {
            Calls++;
            LastStoredName = storedName;
            return Throws ? throw new InvalidOperationException("test") : Task.FromResult(FileOutcome);
        }

        /// <summary>Returns the configured status.</summary>
        /// <param name="id">The identifier.</param>
        /// <returns>The status.</returns>
        public Task<StaffSaveStatus> DeleteStaffAsync(int id)
        {
            Calls++;
            return Throws ? throw new InvalidOperationException("test") : Task.FromResult(Status);
        }

        /// <summary>Returns the configured file outcome.</summary>
        /// <param name="id">The identifier.</param>
        /// <returns>The outcome.</returns>
        public Task<StaffFileOutcomeResult> ClearPhotoNameAsync(int id)
        {
            Calls++;
            return Throws ? throw new InvalidOperationException("test") : Task.FromResult(FileOutcome);
        }
    }
}
