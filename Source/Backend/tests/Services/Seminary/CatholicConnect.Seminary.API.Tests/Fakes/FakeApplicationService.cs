namespace CatholicConnect.Seminary.API.Tests.Fakes
{
    /// <summary>
    /// Hand-written fake of IApplicationService for the controller tests: every call is recorded with its argument and answers the configured ResultArgs.
    /// </summary>
    public sealed class FakeApplicationService: IApplicationService
    {
        /// <summary>Gets or sets the answer of every call (200 by default).</summary>
        public ResultArgs Answer { get; set; } = new() { StatusCode = ErrorCodes.Success, StatusMessage = ErrorMessages.Success };

        /// <summary>Gets the calls in order: the method name and its argument.</summary>
        public List<(string Method, object? Argument)> Calls { get; } = [];

        /// <summary>Records a call.</summary>
        /// <param name="method">The method.</param>
        /// <param name="argument">The argument, or null.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> Record(string method, object? argument)
        {
            Calls.Add((method, argument));
            return Task.FromResult(Answer);
        }

        /// <summary>Records GetListAsync.</summary>
        /// <param name="query">The query.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> GetListAsync(ApplicationQueryDTO query)
        {
            return Record(nameof(GetListAsync), query);
        }

        /// <summary>Records GetCountsAsync.</summary>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> GetCountsAsync()
        {
            return Record(nameof(GetCountsAsync), null);
        }

        /// <summary>Records GetByIdAsync.</summary>
        /// <param name="id">The application.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> GetByIdAsync(int id)
        {
            return Record(nameof(GetByIdAsync), id);
        }

        /// <summary>Records GetLookupsAsync.</summary>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> GetLookupsAsync()
        {
            return Record(nameof(GetLookupsAsync), null);
        }

        /// <summary>Records GetDuplicatesAsync.</summary>
        /// <param name="query">The query.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> GetDuplicatesAsync(DuplicateQueryDTO query)
        {
            return Record(nameof(GetDuplicatesAsync), query);
        }

        /// <summary>Records GetDocumentAsync.</summary>
        /// <param name="documentId">The document.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> GetDocumentAsync(int documentId)
        {
            return Record(nameof(GetDocumentAsync), documentId);
        }

        /// <summary>Records GetDocumentLinkAsync.</summary>
        /// <param name="documentId">The document.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> GetDocumentLinkAsync(int documentId)
        {
            return Record(nameof(GetDocumentLinkAsync), documentId);
        }

        /// <summary>Records AddAsync.</summary>
        /// <param name="input">The application.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> AddAsync(ApplicationDTO input)
        {
            return Record(nameof(AddAsync), input);
        }

        /// <summary>Records AttachDocumentAsync.</summary>
        /// <param name="input">The row and the file.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> AttachDocumentAsync(ApplicationDocumentDTO input)
        {
            return Record(nameof(AttachDocumentAsync), input);
        }

        /// <summary>Records UpdateAsync.</summary>
        /// <param name="input">The application.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> UpdateAsync(ApplicationUpdateDTO input)
        {
            return Record(nameof(UpdateAsync), input);
        }

        /// <summary>Records UpdateItemAsync.</summary>
        /// <param name="input">The row.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> UpdateItemAsync(ChecklistItemDTO input)
        {
            return Record(nameof(UpdateItemAsync), input);
        }

        /// <summary>Records AcceptAsync.</summary>
        /// <param name="input">The application.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> AcceptAsync(AcceptApplicationDTO input)
        {
            return Record(nameof(AcceptAsync), input);
        }

        /// <summary>Records ReturnAsync.</summary>
        /// <param name="input">The application.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> ReturnAsync(ReturnApplicationDTO input)
        {
            return Record(nameof(ReturnAsync), input);
        }
    }
}
