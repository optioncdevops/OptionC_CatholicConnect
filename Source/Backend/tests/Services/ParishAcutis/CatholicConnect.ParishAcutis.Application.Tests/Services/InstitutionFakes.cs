namespace CatholicConnect.ParishAcutis.Application.Tests.Services
{
    /// <summary>
    /// Hand-written fake of IInstitutionRepository: answers with the values a test sets and records what it was asked.
    /// </summary>
    public sealed class FakeInstitutionRepository: IInstitutionRepository
    {
        /// <summary>Gets or sets the page answered by GetInstitutionListAsync.</summary>
        public PagedResult<InstitutionListResult> Page { get; set; } = new();

        /// <summary>Gets or sets the details answered by GetInstitutionByIdAsync.</summary>
        public InstitutionViewResult? Detail { get; set; }

        /// <summary>Gets or sets the choices answered by GetInstitutionOptionsAsync.</summary>
        public InstitutionOptionsResult Options { get; set; } = new();

        /// <summary>Gets or sets the figures answered by GetInstitutionSummaryAsync.</summary>
        public InstitutionSummaryResult Summary { get; set; } = new();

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

        /// <summary>Returns the configured page.</summary>
        /// <param name="query">The query.</param>
        /// <returns>The configured page.</returns>
        public Task<PagedResult<InstitutionListResult>> GetInstitutionListAsync(InstitutionQueryDTO query)
        {
            Touch(query);
            return Task.FromResult(Page);
        }

        /// <summary>Returns the configured details.</summary>
        /// <param name="id">The identifier.</param>
        /// <returns>The configured details or null.</returns>
        public Task<InstitutionViewResult?> GetInstitutionByIdAsync(int id)
        {
            Touch(id);
            return Task.FromResult(Detail);
        }

        /// <summary>Returns the configured choices.</summary>
        /// <returns>The configured choices.</returns>
        public Task<InstitutionOptionsResult> GetInstitutionOptionsAsync()
        {
            Touch(null);
            return Task.FromResult(Options);
        }

        /// <summary>Returns the configured figures.</summary>
        /// <returns>The configured figures.</returns>
        public Task<InstitutionSummaryResult> GetInstitutionSummaryAsync()
        {
            Touch(null);
            return Task.FromResult(Summary);
        }
    }
}
