namespace CatholicConnect.Parish.Application.Tests.Services
{
    /// <summary>
    /// Hand-written fake of ICommunityDirectoryRepository: answers with the values a test sets and records what it was asked.
    /// </summary>
    public sealed class FakeCommunityDirectoryRepository: ICommunityDirectoryRepository
    {
        /// <summary>Gets or sets the counts answered by GetSummaryAsync.</summary>
        public CommunityDirectorySummaryResult? Summary { get; set; }

        /// <summary>Gets or sets the page answered by GetFamilyListAsync.</summary>
        public PagedResult<CommunityDirectoryFamilyResult> Families { get; set; } = new();

        /// <summary>Gets or sets the page answered by GetStaffListAsync.</summary>
        public PagedResult<CommunityDirectoryStaffResult> Staff { get; set; } = new();

        /// <summary>Gets or sets the page answered by GetMinistryListAsync.</summary>
        public PagedResult<CommunityDirectoryMinistryResult> Ministries { get; set; } = new();

        /// <summary>Gets or sets the answer of GetParishAsync.</summary>
        public CommunityDirectoryParishResult Parish { get; set; } = new();

        /// <summary>Gets or sets the answer of GetCouncilsAsync.</summary>
        public List<CommunityDirectoryCouncilResult> Councils { get; set; } = [];

        /// <summary>Gets or sets the answer of GetMeetingsAsync.</summary>
        public List<CommunityDirectoryMeetingResult> Meetings { get; set; } = [];

        /// <summary>Gets or sets the answer of GetSchoolsAsync.</summary>
        public List<CommunityDirectorySchoolResult> Schools { get; set; } = [];

        /// <summary>Gets or sets the answer of GetLettersAsync.</summary>
        public List<string> Letters { get; set; } = [];

        /// <summary>Gets or sets the page answered by SearchAsync.</summary>
        public PagedResult<CommunityDirectorySearchResult> Hits { get; set; } = new();

        /// <summary>Gets or sets the answer of GetMyListingAsync.</summary>
        public CommunityDirectoryListingResult? Listing { get; set; }

        /// <summary>Gets or sets the result code answered by SaveMyListingAsync.</summary>
        public int SaveResult { get; set; } = 1;

        /// <summary>Gets or sets the answer of GetContactListAsync.</summary>
        public List<DirectoryContactListResult> Contacts { get; set; } = [];

        /// <summary>Gets or sets the answer of GetContactByIdAsync.</summary>
        public DirectoryContactResult? Contact { get; set; }

        /// <summary>Gets or sets the answer of GetContactOptionListAsync.</summary>
        public List<DirectoryContactOptionResult> ContactOptions { get; set; } = [];

        /// <summary>Gets or sets the result code answered by AddContactAsync, UpdateContactAsync, DeleteContactAsync and ExpressInterestAsync.</summary>
        public int ContactResult { get; set; } = 1;

        /// <summary>Gets or sets a value indicating whether every call throws.</summary>
        public bool Throws { get; set; }

        /// <summary>Gets the number of calls of any method.</summary>
        public int Calls { get; private set; }

        /// <summary>Gets the last argument received.</summary>
        public object? Received { get; private set; }

        /// <summary>Counts a call, records the argument and throws when configured to.</summary>
        /// <param name="argument">The argument received.</param>
        public void Touch(object? argument)
        {
            Calls++;
            Received = argument;
            if (Throws)
            {
                throw new InvalidOperationException("test");
            }
        }

        /// <summary>Returns the configured counts.</summary>
        /// <returns>The configured counts or null.</returns>
        public Task<CommunityDirectorySummaryResult?> GetSummaryAsync()
        {
            Touch(null);
            return Task.FromResult(Summary);
        }

        /// <summary>Returns the configured family page.</summary>
        /// <param name="query">The query.</param>
        /// <returns>The configured page.</returns>
        public Task<PagedResult<CommunityDirectoryFamilyResult>> GetFamilyListAsync(CommunityDirectoryFamilyQueryDTO query)
        {
            Touch(query);
            return Task.FromResult(Families);
        }

        /// <summary>Returns the configured staff page.</summary>
        /// <param name="query">The query.</param>
        /// <returns>The configured page.</returns>
        public Task<PagedResult<CommunityDirectoryStaffResult>> GetStaffListAsync(CommunityDirectoryQueryDTO query)
        {
            Touch(query);
            return Task.FromResult(Staff);
        }

        /// <summary>Returns the configured ministry page.</summary>
        /// <param name="query">The query.</param>
        /// <returns>The configured page.</returns>
        public Task<PagedResult<CommunityDirectoryMinistryResult>> GetMinistryListAsync(CommunityDirectoryMinistryQueryDTO query)
        {
            Touch(query);
            return Task.FromResult(Ministries);
        }

        /// <summary>Returns the configured answer of GetParishAsync.</summary>
        /// <returns>The configured answer.</returns>
        public Task<CommunityDirectoryParishResult> GetParishAsync()
        {
            Touch(null);
            return Task.FromResult(Parish);
        }

        /// <summary>Returns the configured answer of GetCouncilsAsync.</summary>
        /// <returns>The configured answer.</returns>
        public Task<List<CommunityDirectoryCouncilResult>> GetCouncilsAsync()
        {
            Touch(null);
            return Task.FromResult(Councils);
        }

        /// <summary>Returns the configured answer of GetMeetingsAsync.</summary>
        /// <returns>The configured answer.</returns>
        public Task<List<CommunityDirectoryMeetingResult>> GetMeetingsAsync()
        {
            Touch(null);
            return Task.FromResult(Meetings);
        }

        /// <summary>Returns the configured answer of GetSchoolsAsync.</summary>
        /// <returns>The configured answer.</returns>
        public Task<List<CommunityDirectorySchoolResult>> GetSchoolsAsync()
        {
            Touch(null);
            return Task.FromResult(Schools);
        }

        /// <summary>Returns the configured answer of GetLettersAsync.</summary>
        /// <returns>The configured answer.</returns>
        public Task<List<string>> GetLettersAsync()
        {
            Touch(null);
            return Task.FromResult(Letters);
        }

        /// <summary>Returns the configured search page.</summary>
        /// <param name="query">The query.</param>
        /// <returns>The configured page.</returns>
        public Task<PagedResult<CommunityDirectorySearchResult>> SearchAsync(CommunityDirectoryQueryDTO query)
        {
            Touch(query);
            return Task.FromResult(Hits);
        }

        /// <summary>Returns the configured household listing.</summary>
        /// <returns>The configured listing or null.</returns>
        public Task<CommunityDirectoryListingResult?> GetMyListingAsync()
        {
            Touch(null);
            return Task.FromResult(Listing);
        }

        /// <summary>Records the save and returns the configured result code.</summary>
        /// <param name="input">The switches.</param>
        /// <returns>The configured result code.</returns>
        public Task<int> SaveMyListingAsync(CommunityDirectoryListingDTO input)
        {
            Touch(input);
            return Task.FromResult(SaveResult);
        }

        /// <summary>Returns the configured topics.</summary>
        /// <returns>The configured topics.</returns>
        public Task<List<DirectoryContactListResult>> GetContactListAsync()
        {
            Touch(null);
            return Task.FromResult(Contacts);
        }

        /// <summary>Records the id and returns the configured topic.</summary>
        /// <param name="id">The id.</param>
        /// <returns>The configured topic or null.</returns>
        public Task<DirectoryContactResult?> GetContactByIdAsync(int id)
        {
            Touch(id);
            return Task.FromResult(Contact);
        }

        /// <summary>Returns the configured people.</summary>
        /// <returns>The configured people.</returns>
        public Task<List<DirectoryContactOptionResult>> GetContactOptionListAsync()
        {
            Touch(null);
            return Task.FromResult(ContactOptions);
        }

        /// <summary>Records the add and returns the configured result code.</summary>
        /// <param name="input">The topic.</param>
        /// <returns>The configured result code.</returns>
        public Task<int> AddContactAsync(DirectoryContactDTO input)
        {
            Touch(input);
            return Task.FromResult(ContactResult);
        }

        /// <summary>Records the update and returns the configured result code.</summary>
        /// <param name="input">The topic and its id.</param>
        /// <returns>The configured result code.</returns>
        public Task<int> UpdateContactAsync(DirectoryContactUpdateDTO input)
        {
            Touch(input);
            return Task.FromResult(ContactResult);
        }

        /// <summary>Records the delete and returns the configured result code.</summary>
        /// <param name="id">The id.</param>
        /// <returns>The configured result code.</returns>
        public Task<int> DeleteContactAsync(int id)
        {
            Touch(id);
            return Task.FromResult(ContactResult);
        }

        /// <summary>Records the interest and returns the configured result code.</summary>
        /// <param name="input">The ministry and the note.</param>
        /// <returns>The configured result code.</returns>
        public Task<int> ExpressInterestAsync(MinistryInterestDTO input)
        {
            Touch(input);
            return Task.FromResult(ContactResult);
        }
    }
}
