namespace CatholicConnect.Seminary.API.Tests.Fakes
{
    /// <summary>
    /// Hand-written fake of ISeminarianService for the controller tests: every call is recorded with its argument and answers the configured ResultArgs.
    /// </summary>
    public sealed class FakeSeminarianService: ISeminarianService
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
        public Task<ResultArgs> GetListAsync(SeminarianQueryDTO query)
        {
            return Record(nameof(GetListAsync), query);
        }

        /// <summary>Records GetByIdAsync.</summary>
        /// <param name="id">The seminarian.</param>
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

        /// <summary>Records GetDocumentAsync with the two ids as a tuple.</summary>
        /// <param name="seminarianId">The seminarian.</param>
        /// <param name="documentId">The document.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> GetDocumentAsync(int seminarianId, int documentId)
        {
            return Record(nameof(GetDocumentAsync), (seminarianId, documentId));
        }

        /// <summary>Records ChangeStatusAsync.</summary>
        /// <param name="input">The change.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> ChangeStatusAsync(ChangeStatusDTO input)
        {
            return Record(nameof(ChangeStatusAsync), input);
        }
    }
}
