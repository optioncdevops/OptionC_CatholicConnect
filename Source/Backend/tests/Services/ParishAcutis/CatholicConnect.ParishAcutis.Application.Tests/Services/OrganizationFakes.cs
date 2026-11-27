namespace CatholicConnect.ParishAcutis.Application.Tests.Services
{
    /// <summary>
    /// Hand-written fake of IOrganizationRepository: answers with the values a test sets and records what it was asked.
    /// </summary>
    public sealed class FakeOrganizationRepository: IOrganizationRepository
    {
        /// <summary>Gets or sets the page answered by GetOrganizationListAsync.</summary>
        public PagedResult<OrganizationListResult> Page { get; set; } = new();

        /// <summary>Gets or sets the page answered by GetAccessRightListAsync.</summary>
        public PagedResult<OrganizationAccessResult> AccessPage { get; set; } = new();

        /// <summary>Gets or sets the organisation answered by GetOrganizationByIdAsync.</summary>
        public OrganizationResult? Organization { get; set; }

        /// <summary>Gets or sets the lists answered by GetOrganizationOptionsAsync.</summary>
        public OrganizationOptionsResult Options { get; set; } = new();

        /// <summary>Gets or sets the outcome answered by the add and the update.</summary>
        public OrganizationSaveResult Outcome { get; set; } = new() { Outcome = 1, OrganizationId = 1005 };

        /// <summary>Gets or sets the outcome answered by SaveAccessRightsAsync.</summary>
        public OrganizationAccessSaveResult AccessOutcome { get; set; } = new() { Outcome = 1, RowsAffected = 1 };

        /// <summary>Gets or sets the file name answered by GetLogoFileNameAsync.</summary>
        public string? LogoFileName { get; set; }

        /// <summary>Gets or sets the outcome answered by SetLogoAsync and ClearLogoAsync.</summary>
        public OrganizationLogoSaveResult LogoOutcome { get; set; } = new() { Outcome = 1 };

        /// <summary>Gets the file name received by the last SetLogoAsync call.</summary>
        public string? ReceivedLogoFileName { get; private set; }

        /// <summary>Gets or sets a value indicating whether every call throws.</summary>
        public bool Throws { get; set; }

        /// <summary>Gets the number of calls of any method.</summary>
        public int Calls { get; private set; }

        /// <summary>Gets the query received by the last list call.</summary>
        public OrganizationQueryDTO? ReceivedQuery { get; private set; }

        /// <summary>Gets the identifier received by the last GetOrganizationByIdAsync call.</summary>
        public int ReceivedId { get; private set; }

        /// <summary>Gets the last input received by an add, update or access-rights save.</summary>
        public object? ReceivedInput { get; private set; }

        /// <summary>Counts a call and throws when configured to.</summary>
        public void Touch()
        {
            Calls++;
            if (Throws)
            {
                throw new InvalidOperationException("test");
            }
        }

        /// <summary>Records the query and returns the configured page.</summary>
        /// <param name="query">The query.</param>
        /// <returns>The configured page.</returns>
        public Task<PagedResult<OrganizationListResult>> GetOrganizationListAsync(OrganizationQueryDTO query)
        {
            Touch();
            ReceivedQuery = query;
            return Task.FromResult(Page);
        }

        /// <summary>Records the identifier and returns the configured organisation.</summary>
        /// <param name="organizationId">The identifier.</param>
        /// <returns>The configured organisation.</returns>
        public Task<OrganizationResult?> GetOrganizationByIdAsync(int organizationId)
        {
            Touch();
            ReceivedId = organizationId;
            return Task.FromResult(Organization);
        }

        /// <summary>Returns the configured lists.</summary>
        /// <returns>The configured lists.</returns>
        public Task<OrganizationOptionsResult> GetOrganizationOptionsAsync()
        {
            Touch();
            return Task.FromResult(Options);
        }

        /// <summary>Records the query and returns the configured access-rights page.</summary>
        /// <param name="query">The query.</param>
        /// <returns>The configured page.</returns>
        public Task<PagedResult<OrganizationAccessResult>> GetAccessRightListAsync(OrganizationQueryDTO query)
        {
            Touch();
            ReceivedQuery = query;
            return Task.FromResult(AccessPage);
        }

        /// <summary>Records the input and returns the configured outcome.</summary>
        /// <param name="input">The input.</param>
        /// <returns>The configured outcome.</returns>
        public Task<OrganizationSaveResult> AddOrganizationAsync(OrganizationCreateDTO input)
        {
            Touch();
            ReceivedInput = input;
            return Task.FromResult(Outcome);
        }

        /// <summary>Records the input and returns the configured outcome.</summary>
        /// <param name="input">The input.</param>
        /// <returns>The configured outcome.</returns>
        public Task<OrganizationSaveResult> UpdateOrganizationAsync(OrganizationUpdateDTO input)
        {
            Touch();
            ReceivedInput = input;
            return Task.FromResult(Outcome);
        }

        /// <summary>Records the input and returns the configured access outcome.</summary>
        /// <param name="input">The input.</param>
        /// <returns>The configured outcome.</returns>
        public Task<OrganizationAccessSaveResult> SaveAccessRightsAsync(OrganizationAccessDTO input)
        {
            Touch();
            ReceivedInput = input;
            return Task.FromResult(AccessOutcome);
        }

        /// <summary>Records the identifier and returns the configured file name.</summary>
        /// <param name="organizationId">The identifier.</param>
        /// <returns>The configured file name.</returns>
        public Task<string?> GetLogoFileNameAsync(int organizationId)
        {
            Touch();
            ReceivedId = organizationId;
            return Task.FromResult(LogoFileName);
        }

        /// <summary>Records the identifier and file name and returns the configured logo outcome.</summary>
        /// <param name="organizationId">The identifier.</param>
        /// <param name="fileName">The stored file name.</param>
        /// <returns>The configured logo outcome.</returns>
        public Task<OrganizationLogoSaveResult> SetLogoAsync(int organizationId, string fileName)
        {
            Touch();
            ReceivedId = organizationId;
            ReceivedLogoFileName = fileName;
            return Task.FromResult(LogoOutcome);
        }

        /// <summary>Records the identifier and returns the configured logo outcome.</summary>
        /// <param name="organizationId">The identifier.</param>
        /// <returns>The configured logo outcome.</returns>
        public Task<OrganizationLogoSaveResult> ClearLogoAsync(int organizationId)
        {
            Touch();
            ReceivedId = organizationId;
            return Task.FromResult(LogoOutcome);
        }
    }
}
