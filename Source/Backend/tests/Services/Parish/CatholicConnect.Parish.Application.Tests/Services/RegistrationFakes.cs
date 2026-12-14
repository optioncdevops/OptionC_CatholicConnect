namespace CatholicConnect.Parish.Application.Tests.Services
{
    /// <summary>
    /// Hand-written fake of IRegistrationRepository: configured answers, a throw switch and a record of the calls.
    /// </summary>
    public sealed class FakeRegistrationRepository: IRegistrationRepository
    {
        /// <summary>Gets or sets the page answered by GetFormAsync (null: an unknown key).</summary>
        public RegistrationFormResult? Form { get; set; } = new();

        /// <summary>Gets or sets the page answered by GetListAsync.</summary>
        public PagedResult<RegistrationListResult> Page { get; set; } = new();

        /// <summary>Gets or sets the registration answered by GetByIdAsync.</summary>
        public RegistrationDetailResult? Detail { get; set; } = new();

        /// <summary>Gets or sets the link answered by GetLinkAsync.</summary>
        public RegistrationLinkResult? Link { get; set; } = new() { RegistrationKey = Guid.NewGuid(), IsOpen = true };

        /// <summary>Gets or sets the page answered by SearchFamiliesAsync.</summary>
        public PagedResult<RegistrationFamilyResult> Families { get; set; } = new();

        /// <summary>Gets or sets the outcome answered by the submissions and the decisions.</summary>
        public RegistrationSaveResult Outcome { get; set; } = new() { Result = 1 };

        /// <summary>Gets or sets a value indicating whether every call throws.</summary>
        public bool Throws { get; set; }

        /// <summary>Gets the names of the methods called, in order.</summary>
        public List<string> Calls { get; } = [];

        /// <summary>Gets the last argument received.</summary>
        public object? ReceivedArgument { get; private set; }

        /// <summary>Records the key and returns the configured page.</summary>
        /// <param name="key">The key.</param>
        /// <returns>The configured page.</returns>
        public Task<RegistrationFormResult?> GetFormAsync(Guid key)
        {
            Record(nameof(GetFormAsync), key);
            return Throws ? throw new InvalidOperationException("test") : Task.FromResult(Form);
        }

        /// <summary>Records the form and returns the configured outcome.</summary>
        /// <param name="input">The form.</param>
        /// <returns>The configured outcome.</returns>
        public Task<RegistrationSaveResult> SubmitFamilyAsync(PublicFamilyRegistrationDTO input)
        {
            Record(nameof(SubmitFamilyAsync), input);
            return Throws ? throw new InvalidOperationException("test") : Task.FromResult(Outcome);
        }

        /// <summary>Records the form and returns the configured outcome.</summary>
        /// <param name="input">The form.</param>
        /// <returns>The configured outcome.</returns>
        public Task<RegistrationSaveResult> SubmitMemberAsync(PublicMemberRegistrationDTO input)
        {
            Record(nameof(SubmitMemberAsync), input);
            return Throws ? throw new InvalidOperationException("test") : Task.FromResult(Outcome);
        }

        /// <summary>Records the query and returns the configured page.</summary>
        /// <param name="query">The query.</param>
        /// <returns>The configured page.</returns>
        public Task<PagedResult<RegistrationListResult>> GetListAsync(RegistrationQueryDTO query)
        {
            Record(nameof(GetListAsync), query);
            return Throws ? throw new InvalidOperationException("test") : Task.FromResult(Page);
        }

        /// <summary>Records the identifier and returns the configured registration.</summary>
        /// <param name="id">The identifier.</param>
        /// <returns>The configured registration.</returns>
        public Task<RegistrationDetailResult?> GetByIdAsync(int id)
        {
            Record(nameof(GetByIdAsync), id);
            return Throws ? throw new InvalidOperationException("test") : Task.FromResult(Detail);
        }

        /// <summary>Records the call and returns the configured link.</summary>
        /// <returns>The configured link.</returns>
        public Task<RegistrationLinkResult?> GetLinkAsync()
        {
            Record(nameof(GetLinkAsync), null);
            return Throws ? throw new InvalidOperationException("test") : Task.FromResult(Link);
        }

        /// <summary>Records the query and returns the configured page.</summary>
        /// <param name="query">The query.</param>
        /// <returns>The configured page.</returns>
        public Task<PagedResult<RegistrationFamilyResult>> SearchFamiliesAsync(RegistrationFamilyQueryDTO query)
        {
            Record(nameof(SearchFamiliesAsync), query);
            return Throws ? throw new InvalidOperationException("test") : Task.FromResult(Families);
        }

        /// <summary>Records the approval and returns the configured outcome.</summary>
        /// <param name="input">The approval.</param>
        /// <returns>The configured outcome.</returns>
        public Task<RegistrationSaveResult> ApproveAsync(RegistrationApproveDTO input)
        {
            Record(nameof(ApproveAsync), input);
            return Throws ? throw new InvalidOperationException("test") : Task.FromResult(Outcome);
        }

        /// <summary>Records the rejection and returns the configured outcome.</summary>
        /// <param name="input">The rejection.</param>
        /// <returns>The configured outcome.</returns>
        public Task<RegistrationSaveResult> RejectAsync(RegistrationRejectDTO input)
        {
            Record(nameof(RejectAsync), input);
            return Throws ? throw new InvalidOperationException("test") : Task.FromResult(Outcome);
        }

        /// <summary>Records the switch and returns the configured outcome.</summary>
        /// <param name="input">The switch value.</param>
        /// <returns>The configured outcome.</returns>
        public Task<RegistrationSaveResult> SetLinkAsync(RegistrationLinkDTO input)
        {
            Record(nameof(SetLinkAsync), input);
            return Throws ? throw new InvalidOperationException("test") : Task.FromResult(Outcome);
        }

        /// <summary>Records a call.</summary>
        /// <param name="name">The method name.</param>
        /// <param name="argument">The argument received.</param>
        public void Record(string name, object? argument)
        {
            Calls.Add(name);
            ReceivedArgument = argument;
        }
    }
}
