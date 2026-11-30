namespace CatholicConnect.ParishAcutis.API.Tests.Controllers
{
    /// <summary>
    /// Hand-written fake of IOrganizationService: every method answers with the same configured ResultArgs and records its name and argument.
    /// </summary>
    public sealed class FakeOrganizationService: IOrganizationService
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

        /// <summary>Records GetOrganizationListAsync.</summary>
        /// <param name="query">The query.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> GetOrganizationListAsync(OrganizationQueryDTO query)
        {
            return Record(nameof(GetOrganizationListAsync), query);
        }

        /// <summary>Records GetOrganizationByIdAsync.</summary>
        /// <param name="organizationId">The identifier.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> GetOrganizationByIdAsync(int organizationId)
        {
            return Record(nameof(GetOrganizationByIdAsync), organizationId);
        }

        /// <summary>Records GetOrganizationOptionsAsync.</summary>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> GetOrganizationOptionsAsync()
        {
            return Record(nameof(GetOrganizationOptionsAsync), null);
        }

        /// <summary>Records GetAccessRightListAsync.</summary>
        /// <param name="query">The query.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> GetAccessRightListAsync(OrganizationQueryDTO query)
        {
            return Record(nameof(GetAccessRightListAsync), query);
        }

        /// <summary>Records AddOrganizationAsync.</summary>
        /// <param name="input">The input.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> AddOrganizationAsync(OrganizationCreateDTO input)
        {
            return Record(nameof(AddOrganizationAsync), input);
        }

        /// <summary>Records UpdateOrganizationAsync.</summary>
        /// <param name="input">The input.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> UpdateOrganizationAsync(OrganizationUpdateDTO input)
        {
            return Record(nameof(UpdateOrganizationAsync), input);
        }

        /// <summary>Records SaveAccessRightsAsync.</summary>
        /// <param name="input">The input.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> SaveAccessRightsAsync(OrganizationAccessDTO input)
        {
            return Record(nameof(SaveAccessRightsAsync), input);
        }

        /// <summary>Records GetOrganizationLogoAsync.</summary>
        /// <param name="organizationId">The identifier.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> GetOrganizationLogoAsync(int organizationId)
        {
            return Record(nameof(GetOrganizationLogoAsync), organizationId);
        }

        /// <summary>Records GetPublicOrganizationLogoAsync.</summary>
        /// <param name="organizationId">The identifier.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> GetPublicOrganizationLogoAsync(int organizationId)
        {
            return Record(nameof(GetPublicOrganizationLogoAsync), organizationId);
        }

        /// <summary>Records SaveOrganizationLogoAsync.</summary>
        /// <param name="input">The input.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> SaveOrganizationLogoAsync(OrganizationLogoDTO input)
        {
            return Record(nameof(SaveOrganizationLogoAsync), input);
        }

        /// <summary>Records DeleteOrganizationLogoAsync.</summary>
        /// <param name="organizationId">The identifier.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> DeleteOrganizationLogoAsync(int organizationId)
        {
            return Record(nameof(DeleteOrganizationLogoAsync), organizationId);
        }
    }
}
