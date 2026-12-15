namespace CatholicConnect.Parish.API.Tests.Controllers
{
    /// <summary>
    /// Hand-written fake of ICommunityDirectoryService: every method answers with the same configured ResultArgs and records its name and argument.
    /// </summary>
    public sealed class FakeCommunityDirectoryService: ICommunityDirectoryService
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
        public Task<ResultArgs> Record(string name, object? argument)
        {
            Calls.Add(name);
            LastArgument = argument;
            return Task.FromResult(Answer);
        }

        /// <summary>Records GetSummaryAsync.</summary>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> GetSummaryAsync()
        {
            return Record(nameof(GetSummaryAsync), null);
        }

        /// <summary>Records GetFamilyListAsync.</summary>
        /// <param name="query">The query.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> GetFamilyListAsync(CommunityDirectoryFamilyQueryDTO query)
        {
            return Record(nameof(GetFamilyListAsync), query);
        }

        /// <summary>Records GetStaffListAsync.</summary>
        /// <param name="query">The query.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> GetStaffListAsync(CommunityDirectoryQueryDTO query)
        {
            return Record(nameof(GetStaffListAsync), query);
        }

        /// <summary>Records GetMinistryListAsync.</summary>
        /// <param name="query">The query.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> GetMinistryListAsync(CommunityDirectoryMinistryQueryDTO query)
        {
            return Record(nameof(GetMinistryListAsync), query);
        }

        /// <summary>Records GetParishAsync.</summary>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> GetParishAsync()
        {
            return Record(nameof(GetParishAsync), null);
        }

        /// <summary>Records GetCouncilsAsync.</summary>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> GetCouncilsAsync()
        {
            return Record(nameof(GetCouncilsAsync), null);
        }

        /// <summary>Records GetMeetingsAsync.</summary>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> GetMeetingsAsync()
        {
            return Record(nameof(GetMeetingsAsync), null);
        }

        /// <summary>Records GetSchoolsAsync.</summary>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> GetSchoolsAsync()
        {
            return Record(nameof(GetSchoolsAsync), null);
        }

        /// <summary>Records GetLettersAsync.</summary>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> GetLettersAsync()
        {
            return Record(nameof(GetLettersAsync), null);
        }

        /// <summary>Records SearchAsync.</summary>
        /// <param name="query">The query.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> SearchAsync(CommunityDirectoryQueryDTO query)
        {
            return Record(nameof(SearchAsync), query);
        }

        /// <summary>Records GetMyListingAsync.</summary>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> GetMyListingAsync()
        {
            return Record(nameof(GetMyListingAsync), null);
        }

        /// <summary>Records SaveMyListingAsync.</summary>
        /// <param name="input">The switches.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> SaveMyListingAsync(CommunityDirectoryListingDTO input)
        {
            return Record(nameof(SaveMyListingAsync), input);
        }

        /// <summary>Records GetContactListAsync.</summary>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> GetContactListAsync()
        {
            return Record(nameof(GetContactListAsync), null);
        }

        /// <summary>Records GetContactByIdAsync.</summary>
        /// <param name="key">The key.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> GetContactByIdAsync(DirectoryContactKeyDTO key)
        {
            return Record(nameof(GetContactByIdAsync), key);
        }

        /// <summary>Records GetContactOptionListAsync.</summary>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> GetContactOptionListAsync()
        {
            return Record(nameof(GetContactOptionListAsync), null);
        }

        /// <summary>Records AddContactAsync.</summary>
        /// <param name="input">The topic.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> AddContactAsync(DirectoryContactDTO input)
        {
            return Record(nameof(AddContactAsync), input);
        }

        /// <summary>Records ExpressInterestAsync.</summary>
        /// <param name="input">The ministry and the note.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> ExpressInterestAsync(MinistryInterestDTO input)
        {
            return Record(nameof(ExpressInterestAsync), input);
        }

        /// <summary>Records UpdateContactAsync.</summary>
        /// <param name="input">The topic and its id.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> UpdateContactAsync(DirectoryContactUpdateDTO input)
        {
            return Record(nameof(UpdateContactAsync), input);
        }

        /// <summary>Records DeleteContactAsync.</summary>
        /// <param name="key">The key.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> DeleteContactAsync(DirectoryContactKeyDTO key)
        {
            return Record(nameof(DeleteContactAsync), key);
        }
    }
}
