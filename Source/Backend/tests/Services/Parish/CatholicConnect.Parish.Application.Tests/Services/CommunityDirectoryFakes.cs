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
    }
}
