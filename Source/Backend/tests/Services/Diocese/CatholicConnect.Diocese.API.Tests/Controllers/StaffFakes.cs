namespace CatholicConnect.Diocese.API.Tests.Controllers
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

        /// <summary>Records GetStaffByIdAsync.</summary>
        /// <param name="id">The identifier.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> GetStaffByIdAsync(int id)
        {
            return Record(nameof(GetStaffByIdAsync), id);
        }

        /// <summary>Records GetStaffOptionsAsync.</summary>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> GetStaffOptionsAsync()
        {
            return Record(nameof(GetStaffOptionsAsync));
        }

        /// <summary>Records GetPhotoAsync.</summary>
        /// <param name="id">The identifier.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> GetPhotoAsync(int id)
        {
            return Record(nameof(GetPhotoAsync), id);
        }

        /// <summary>Records AddStaffAsync.</summary>
        /// <param name="input">The body.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> AddStaffAsync(StaffDTO input)
        {
            return Record(nameof(AddStaffAsync), input);
        }

        /// <summary>Records UpdateStaffAsync.</summary>
        /// <param name="input">The body.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> UpdateStaffAsync(StaffUpdateDTO input)
        {
            return Record(nameof(UpdateStaffAsync), input);
        }

        /// <summary>Records SavePhotoAsync.</summary>
        /// <param name="input">The form.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> SavePhotoAsync(StaffPhotoDTO input)
        {
            return Record(nameof(SavePhotoAsync), input);
        }

        /// <summary>Records DeleteStaffAsync.</summary>
        /// <param name="id">The identifier.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> DeleteStaffAsync(int id)
        {
            return Record(nameof(DeleteStaffAsync), id);
        }

        /// <summary>Records DeletePhotoAsync.</summary>
        /// <param name="id">The identifier.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> DeletePhotoAsync(int id)
        {
            return Record(nameof(DeletePhotoAsync), id);
        }
    }
}
