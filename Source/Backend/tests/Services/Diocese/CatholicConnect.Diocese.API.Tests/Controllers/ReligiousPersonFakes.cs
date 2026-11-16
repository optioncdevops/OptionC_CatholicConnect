namespace CatholicConnect.Diocese.API.Tests.Controllers
{
    /// <summary>
    /// Hand-written fake of IReligiousPersonService (DPCommon): every method answers with the same configured ResultArgs and records its name, the type and
    /// the argument.
    /// </summary>
    public sealed class FakeReligiousPersonService: IReligiousPersonService
    {
        /// <summary>Gets or sets the answer of every method.</summary>
        public ResultArgs Answer { get; set; } = new() { StatusCode = ErrorCodes.Success, StatusMessage = ErrorMessages.Success };

        /// <summary>Gets the names of the methods called, in order.</summary>
        public List<string> Calls { get; } = [];

        /// <summary>Gets the type received by the last call.</summary>
        public int LastType { get; private set; }

        /// <summary>Gets the last argument received.</summary>
        public object? LastArgument { get; private set; }

        /// <summary>Records a call and returns the configured answer.</summary>
        /// <param name="name">The method name.</param>
        /// <param name="personType">The type.</param>
        /// <param name="argument">The argument received.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> Record(string name, int personType, object? argument = null)
        {
            Calls.Add(name);
            LastType = personType;
            LastArgument = argument;
            return Task.FromResult(Answer);
        }

        /// <summary>Records GetListAsync.</summary>
        /// <param name="personType">The type.</param>
        /// <param name="query">The query.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> GetListAsync(int personType, ReligiousPersonQueryDTO query)
        {
            return Record(nameof(GetListAsync), personType, query);
        }

        /// <summary>Records GetByIdAsync.</summary>
        /// <param name="personType">The type.</param>
        /// <param name="id">The identifier.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> GetByIdAsync(int personType, int id)
        {
            return Record(nameof(GetByIdAsync), personType, id);
        }

        /// <summary>Records GetOptionsAsync.</summary>
        /// <param name="personType">The type.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> GetOptionsAsync(int personType)
        {
            return Record(nameof(GetOptionsAsync), personType);
        }

        /// <summary>Records GetPhotoAsync.</summary>
        /// <param name="personType">The type.</param>
        /// <param name="id">The identifier.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> GetPhotoAsync(int personType, int id)
        {
            return Record(nameof(GetPhotoAsync), personType, id);
        }

        /// <summary>Records AddAsync.</summary>
        /// <param name="personType">The type.</param>
        /// <param name="input">The form.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> AddAsync(int personType, ReligiousPersonDTO input)
        {
            return Record(nameof(AddAsync), personType, input);
        }

        /// <summary>Records UpdateAsync.</summary>
        /// <param name="personType">The type.</param>
        /// <param name="input">The form.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> UpdateAsync(int personType, ReligiousPersonUpdateDTO input)
        {
            return Record(nameof(UpdateAsync), personType, input);
        }

        /// <summary>Records UploadPhotoAsync.</summary>
        /// <param name="personType">The type.</param>
        /// <param name="input">The person and the image.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> UploadPhotoAsync(int personType, ReligiousPersonPhotoDTO input)
        {
            return Record(nameof(UploadPhotoAsync), personType, input);
        }

        /// <summary>Records RemovePhotoAsync.</summary>
        /// <param name="personType">The type.</param>
        /// <param name="id">The identifier.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> RemovePhotoAsync(int personType, int id)
        {
            return Record(nameof(RemovePhotoAsync), personType, id);
        }

        /// <summary>Records DeleteAsync.</summary>
        /// <param name="personType">The type.</param>
        /// <param name="id">The identifier.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> DeleteAsync(int personType, int id)
        {
            return Record(nameof(DeleteAsync), personType, id);
        }
    }
}
