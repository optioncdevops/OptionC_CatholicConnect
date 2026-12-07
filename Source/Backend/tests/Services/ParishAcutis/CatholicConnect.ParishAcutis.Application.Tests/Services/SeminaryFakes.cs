namespace CatholicConnect.ParishAcutis.Application.Tests.Services
{
    /// <summary>
    /// Hand-written fake of ISeminaryRepository: answers with the values a test sets and records what it was asked.
    /// </summary>
    public sealed class FakeSeminaryRepository: ISeminaryRepository
    {
        /// <summary>Gets or sets the page answered by GetSeminaryListAsync.</summary>
        public PagedResult<AcutisSeminaryListResult> Page { get; set; } = new();

        /// <summary>Gets or sets the seminary answered by GetSeminaryByIdAsync.</summary>
        public AcutisSeminaryResult? Seminary { get; set; }

        /// <summary>Gets or sets the lists answered by GetSeminaryOptionsAsync.</summary>
        public AcutisSeminaryOptionsResult Options { get; set; } = new();

        /// <summary>Gets or sets the outcome answered by the add, update, status and transfer methods.</summary>
        public int Outcome { get; set; } = 1;

        /// <summary>Gets or sets a value indicating whether every call throws.</summary>
        public bool Throws { get; set; }

        /// <summary>Gets the number of calls of any method.</summary>
        public int Calls { get; private set; }

        /// <summary>Gets the last argument received.</summary>
        public object? Received { get; private set; }

        /// <summary>Counts a call, records its argument and throws when configured to.</summary>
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
        public Task<PagedResult<AcutisSeminaryListResult>> GetSeminaryListAsync(AcutisSeminaryQueryDTO query)
        {
            Touch(query);
            return Task.FromResult(Page);
        }

        /// <summary>Records the identifier and returns the configured seminary.</summary>
        /// <param name="id">The identifier.</param>
        /// <returns>The configured seminary.</returns>
        public Task<AcutisSeminaryResult?> GetSeminaryByIdAsync(int id)
        {
            Touch(id);
            return Task.FromResult(Seminary);
        }

        /// <summary>Returns the configured lists.</summary>
        /// <returns>The configured lists.</returns>
        public Task<AcutisSeminaryOptionsResult> GetSeminaryOptionsAsync()
        {
            Touch(null);
            return Task.FromResult(Options);
        }

        /// <summary>Records the form and returns the configured outcome.</summary>
        /// <param name="input">The form.</param>
        /// <returns>The configured outcome.</returns>
        public Task<int> AddSeminaryAsync(AcutisSeminaryDTO input)
        {
            Touch(input);
            return Task.FromResult(Outcome);
        }

        /// <summary>Records the form and returns the configured outcome.</summary>
        /// <param name="input">The form.</param>
        /// <returns>The configured outcome.</returns>
        public Task<int> UpdateSeminaryAsync(AcutisSeminaryUpdateDTO input)
        {
            Touch(input);
            return Task.FromResult(Outcome);
        }

        /// <summary>Records the status change and returns the configured outcome.</summary>
        /// <param name="input">The status change.</param>
        /// <returns>The configured outcome.</returns>
        public Task<int> SetSeminaryStatusAsync(AcutisSeminaryStatusDTO input)
        {
            Touch(input);
            return Task.FromResult(Outcome);
        }

        /// <summary>Records the transfer and returns the configured outcome.</summary>
        /// <param name="input">The transfer.</param>
        /// <returns>The configured outcome.</returns>
        public Task<int> TransferSeminaryOwnershipAsync(AcutisSeminaryTransferDTO input)
        {
            Touch(input);
            return Task.FromResult(Outcome);
        }
    }
}
