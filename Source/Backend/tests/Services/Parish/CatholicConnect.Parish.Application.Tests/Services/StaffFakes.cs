namespace CatholicConnect.Parish.Application.Tests.Services
{
    /// <summary>
    /// Hand-written fake of IStaffRepository: answers with the values a test sets and records what it was asked, the stored photo name of a save included.
    /// </summary>
    public sealed class FakeStaffRepository: IStaffRepository
    {
        /// <summary>Gets or sets the page answered by GetStaffListAsync.</summary>
        public PagedResult<StaffBaseResult> Page { get; set; } = new();

        /// <summary>Gets or sets the page answered by GetArchivedListAsync.</summary>
        public PagedResult<ArchivedStaffResult> ArchivedPage { get; set; } = new();

        /// <summary>Gets or sets the staff member answered by GetStaffByIdAsync.</summary>
        public StaffDetailResult? Staff { get; set; }

        /// <summary>Gets or sets the lists answered by GetOptionsAsync.</summary>
        public StaffOptionsResult Options { get; set; } = new();

        /// <summary>Gets or sets the file name answered by GetPhotoFileNameAsync.</summary>
        public string? PhotoFileName { get; set; }

        /// <summary>Gets or sets the outcome answered by the add, update, delete, archive and restore methods.</summary>
        public StaffSaveResult Outcome { get; set; } = new() { Result = 1 };

        /// <summary>Gets or sets a value indicating whether every call throws.</summary>
        public bool Throws { get; set; }

        /// <summary>Gets the number of calls of any method.</summary>
        public int Calls { get; private set; }

        /// <summary>Gets the last query, identifier or form received.</summary>
        public object? ReceivedArgument { get; private set; }

        /// <summary>Gets the stored photo name received by the last add or update call.</summary>
        public string? ReceivedPhotoFileName { get; private set; }

        /// <summary>Records the query and returns the configured page.</summary>
        /// <param name="query">The query.</param>
        /// <returns>The configured page.</returns>
        public Task<PagedResult<StaffBaseResult>> GetStaffListAsync(StaffQueryDTO query)
        {
            Calls++;
            ReceivedArgument = query;
            return Throws ? throw new InvalidOperationException("test") : Task.FromResult(Page);
        }

        /// <summary>Records the query and returns the configured archived page.</summary>
        /// <param name="query">The query.</param>
        /// <returns>The configured archived page.</returns>
        public Task<PagedResult<ArchivedStaffResult>> GetArchivedListAsync(StaffQueryDTO query)
        {
            Calls++;
            ReceivedArgument = query;
            return Throws ? throw new InvalidOperationException("test") : Task.FromResult(ArchivedPage);
        }

        /// <summary>Records the identifier and returns the configured staff member.</summary>
        /// <param name="id">The identifier.</param>
        /// <returns>The configured staff member.</returns>
        public Task<StaffDetailResult?> GetStaffByIdAsync(int id)
        {
            Calls++;
            ReceivedArgument = id;
            return Throws ? throw new InvalidOperationException("test") : Task.FromResult(Staff);
        }

        /// <summary>Counts the call and returns the configured lists.</summary>
        /// <returns>The configured lists.</returns>
        public Task<StaffOptionsResult> GetOptionsAsync()
        {
            Calls++;
            return Throws ? throw new InvalidOperationException("test") : Task.FromResult(Options);
        }

        /// <summary>Records the identifier and returns the configured file name.</summary>
        /// <param name="id">The identifier.</param>
        /// <returns>The configured file name.</returns>
        public Task<string?> GetPhotoFileNameAsync(int id)
        {
            Calls++;
            ReceivedArgument = id;
            return Throws ? throw new InvalidOperationException("test") : Task.FromResult(PhotoFileName);
        }

        /// <summary>Records the form and the photo name and returns the configured outcome.</summary>
        /// <param name="input">The form.</param>
        /// <param name="photoFileName">The stored photo name.</param>
        /// <returns>The configured outcome.</returns>
        public Task<StaffSaveResult> AddStaffAsync(StaffDTO input, string? photoFileName)
        {
            Calls++;
            ReceivedArgument = input;
            ReceivedPhotoFileName = photoFileName;
            return Throws ? throw new InvalidOperationException("test") : Task.FromResult(Outcome);
        }

        /// <summary>Records the form and the photo name and returns the configured outcome.</summary>
        /// <param name="input">The form.</param>
        /// <param name="photoFileName">The stored photo name.</param>
        /// <returns>The configured outcome.</returns>
        public Task<StaffSaveResult> UpdateStaffAsync(StaffUpdateDTO input, string? photoFileName)
        {
            Calls++;
            ReceivedArgument = input;
            ReceivedPhotoFileName = photoFileName;
            return Throws ? throw new InvalidOperationException("test") : Task.FromResult(Outcome);
        }

        /// <summary>Records the identifier and returns the configured outcome.</summary>
        /// <param name="id">The identifier.</param>
        /// <returns>The configured outcome.</returns>
        public Task<StaffSaveResult> DeleteStaffAsync(int id)
        {
            Calls++;
            ReceivedArgument = id;
            return Throws ? throw new InvalidOperationException("test") : Task.FromResult(Outcome);
        }

        /// <summary>Records the identifier and returns the configured outcome.</summary>
        /// <param name="id">The identifier.</param>
        /// <returns>The configured outcome.</returns>
        public Task<StaffSaveResult> ArchiveStaffAsync(int id)
        {
            Calls++;
            ReceivedArgument = id;
            return Throws ? throw new InvalidOperationException("test") : Task.FromResult(Outcome);
        }

        /// <summary>Records the identifier and returns the configured outcome.</summary>
        /// <param name="id">The identifier.</param>
        /// <returns>The configured outcome.</returns>
        public Task<StaffSaveResult> RestoreStaffAsync(int id)
        {
            Calls++;
            ReceivedArgument = id;
            return Throws ? throw new InvalidOperationException("test") : Task.FromResult(Outcome);
        }
    }

    /// <summary>
    /// Hand-written fake of IStaffNoteRepository: answers with the values a test sets and records what it was asked.
    /// </summary>
    public sealed class FakeStaffNoteRepository: IStaffNoteRepository
    {
        /// <summary>Gets or sets the notes answered by GetNotesAsync.</summary>
        public List<StaffNoteResult> Notes { get; set; } = [];

        /// <summary>Gets or sets the note answered by GetNoteByIdAsync.</summary>
        public StaffNoteResult? Note { get; set; }

        /// <summary>Gets or sets the outcome answered by the add, update and delete methods.</summary>
        public StaffNoteSaveResult Outcome { get; set; } = new() { Result = 1 };

        /// <summary>Gets or sets a value indicating whether every call throws.</summary>
        public bool Throws { get; set; }

        /// <summary>Gets the number of calls of any method.</summary>
        public int Calls { get; private set; }

        /// <summary>Gets the last identifier or form received.</summary>
        public object? ReceivedArgument { get; private set; }

        /// <summary>Records the staff member and returns the configured notes.</summary>
        /// <param name="staffId">The staff member identifier.</param>
        /// <returns>The configured notes.</returns>
        public Task<List<StaffNoteResult>> GetNotesAsync(int staffId)
        {
            Calls++;
            ReceivedArgument = staffId;
            return Throws ? throw new InvalidOperationException("test") : Task.FromResult(Notes);
        }

        /// <summary>Records the identifier and returns the configured note.</summary>
        /// <param name="id">The identifier.</param>
        /// <returns>The configured note.</returns>
        public Task<StaffNoteResult?> GetNoteByIdAsync(int id)
        {
            Calls++;
            ReceivedArgument = id;
            return Throws ? throw new InvalidOperationException("test") : Task.FromResult(Note);
        }

        /// <summary>Records the form and returns the configured outcome.</summary>
        /// <param name="input">The form.</param>
        /// <returns>The configured outcome.</returns>
        public Task<StaffNoteSaveResult> AddNoteAsync(StaffNoteDTO input)
        {
            Calls++;
            ReceivedArgument = input;
            return Throws ? throw new InvalidOperationException("test") : Task.FromResult(Outcome);
        }

        /// <summary>Records the form and returns the configured outcome.</summary>
        /// <param name="input">The form.</param>
        /// <returns>The configured outcome.</returns>
        public Task<StaffNoteSaveResult> UpdateNoteAsync(StaffNoteUpdateDTO input)
        {
            Calls++;
            ReceivedArgument = input;
            return Throws ? throw new InvalidOperationException("test") : Task.FromResult(Outcome);
        }

        /// <summary>Records the identifier and returns the configured outcome.</summary>
        /// <param name="id">The identifier.</param>
        /// <returns>The configured outcome.</returns>
        public Task<StaffNoteSaveResult> DeleteNoteAsync(int id)
        {
            Calls++;
            ReceivedArgument = id;
            return Throws ? throw new InvalidOperationException("test") : Task.FromResult(Outcome);
        }
    }
}
