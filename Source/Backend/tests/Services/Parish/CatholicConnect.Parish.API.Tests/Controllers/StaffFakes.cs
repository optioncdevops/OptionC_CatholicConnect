namespace CatholicConnect.Parish.API.Tests.Controllers
{
    /// <summary>
    /// Hand-written fake of IStaffService: every method answers with the same configured ResultArgs and records its name and argument.
    /// </summary>
    public sealed class FakeStaffService: IStaffService
    {
        /// <summary>Gets or sets the answer of every method.</summary>
        public ResultArgs Answer { get; set; } = new() { StatusCode = ErrorCodes.Success, StatusMessage = ErrorMessages.Success };

        /// <summary>Gets the names of the methods called, in order.</summary>
        public List<string> Calls { get; } = [];

        /// <summary>Gets the last argument received.</summary>
        public object? LastArgument { get; private set; }

        /// <summary>Records a call and returns the configured answer.</summary>
        /// <param name="name">The method name.</param>
        /// <param name="argument">The argument received.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> Record(string name, object? argument = null)
        {
            Calls.Add(name);
            LastArgument = argument;
            return Task.FromResult(Answer);
        }

        /// <summary>Records GetStaffListAsync.</summary>
        /// <param name="query">The query.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> GetStaffListAsync(StaffQueryDTO query)
        {
            return Record(nameof(GetStaffListAsync), query);
        }

        /// <summary>Records GetArchivedListAsync.</summary>
        /// <param name="query">The query.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> GetArchivedListAsync(StaffQueryDTO query)
        {
            return Record(nameof(GetArchivedListAsync), query);
        }

        /// <summary>Records GetStaffByIdAsync.</summary>
        /// <param name="id">The identifier.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> GetStaffByIdAsync(int id)
        {
            return Record(nameof(GetStaffByIdAsync), id);
        }

        /// <summary>Records GetOptionsAsync.</summary>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> GetOptionsAsync()
        {
            return Record(nameof(GetOptionsAsync));
        }

        /// <summary>Records GetPhotoAsync.</summary>
        /// <param name="id">The identifier.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> GetPhotoAsync(int id)
        {
            return Record(nameof(GetPhotoAsync), id);
        }

        /// <summary>Records AddStaffAsync.</summary>
        /// <param name="input">The form.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> AddStaffAsync(StaffDTO input)
        {
            return Record(nameof(AddStaffAsync), input);
        }

        /// <summary>Records UpdateStaffAsync.</summary>
        /// <param name="input">The form.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> UpdateStaffAsync(StaffUpdateDTO input)
        {
            return Record(nameof(UpdateStaffAsync), input);
        }

        /// <summary>Records DeleteStaffAsync.</summary>
        /// <param name="id">The identifier.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> DeleteStaffAsync(int id)
        {
            return Record(nameof(DeleteStaffAsync), id);
        }

        /// <summary>Records ArchiveStaffAsync.</summary>
        /// <param name="id">The identifier.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> ArchiveStaffAsync(int id)
        {
            return Record(nameof(ArchiveStaffAsync), id);
        }

        /// <summary>Records RestoreStaffAsync.</summary>
        /// <param name="id">The identifier.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> RestoreStaffAsync(int id)
        {
            return Record(nameof(RestoreStaffAsync), id);
        }
    }

    /// <summary>
    /// Hand-written fake of IStaffNoteService: every method answers with the same configured ResultArgs and records its name and argument.
    /// </summary>
    public sealed class FakeStaffNoteService: IStaffNoteService
    {
        /// <summary>Gets or sets the answer of every method.</summary>
        public ResultArgs Answer { get; set; } = new() { StatusCode = ErrorCodes.Success, StatusMessage = ErrorMessages.Success };

        /// <summary>Gets the names of the methods called, in order.</summary>
        public List<string> Calls { get; } = [];

        /// <summary>Gets the last argument received.</summary>
        public object? LastArgument { get; private set; }

        /// <summary>Records a call and returns the configured answer.</summary>
        /// <param name="name">The method name.</param>
        /// <param name="argument">The argument received.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> Record(string name, object? argument = null)
        {
            Calls.Add(name);
            LastArgument = argument;
            return Task.FromResult(Answer);
        }

        /// <summary>Records GetNotesAsync.</summary>
        /// <param name="staffId">The staff member identifier.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> GetNotesAsync(int staffId)
        {
            return Record(nameof(GetNotesAsync), staffId);
        }

        /// <summary>Records GetNoteByIdAsync.</summary>
        /// <param name="id">The identifier.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> GetNoteByIdAsync(int id)
        {
            return Record(nameof(GetNoteByIdAsync), id);
        }

        /// <summary>Records AddNoteAsync.</summary>
        /// <param name="input">The form.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> AddNoteAsync(StaffNoteDTO input)
        {
            return Record(nameof(AddNoteAsync), input);
        }

        /// <summary>Records UpdateNoteAsync.</summary>
        /// <param name="input">The form.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> UpdateNoteAsync(StaffNoteUpdateDTO input)
        {
            return Record(nameof(UpdateNoteAsync), input);
        }

        /// <summary>Records DeleteNoteAsync.</summary>
        /// <param name="id">The identifier.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> DeleteNoteAsync(int id)
        {
            return Record(nameof(DeleteNoteAsync), id);
        }
    }
}
