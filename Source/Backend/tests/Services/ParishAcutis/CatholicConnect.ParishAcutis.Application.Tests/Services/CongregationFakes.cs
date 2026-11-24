namespace CatholicConnect.ParishAcutis.Application.Tests.Services
{
    /// <summary>
    /// Hand-written fake of ICongregationRepository: answers with the values a test sets and records what it was asked.
    /// </summary>
    public sealed class FakeCongregationRepository: ICongregationRepository
    {
        /// <summary>Gets or sets the page answered by GetCongregationListAsync.</summary>
        public PagedResult<CongregationListResult> Page { get; set; } = new();

        /// <summary>Gets or sets the congregation answered by GetCongregationByIdAsync.</summary>
        public CongregationResult? Congregation { get; set; }

        /// <summary>Gets or sets the lists answered by GetCongregationOptionsAsync.</summary>
        public CongregationOptionsResult Options { get; set; } = new();

        /// <summary>Gets or sets the file name answered by GetLogoFileNameAsync.</summary>
        public string? LogoFileName { get; set; }

        /// <summary>Gets or sets the outcome answered by the add, update, delete and logo methods.</summary>
        public CongregationSaveResult Outcome { get; set; } = new() { Result = 1 };

        /// <summary>Gets or sets a value indicating whether every call throws.</summary>
        public bool Throws { get; set; }

        /// <summary>Gets the number of calls of any method.</summary>
        public int Calls { get; private set; }

        /// <summary>Gets the identifier received by the last call that takes one.</summary>
        public int ReceivedId { get; private set; }

        /// <summary>Gets the logo file name received by the last SetLogoAsync call.</summary>
        public string? ReceivedLogoFileName { get; private set; }

        /// <summary>Gets the last input received by an add or update.</summary>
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

        /// <summary>Returns the configured page.</summary>
        /// <param name="query">The query.</param>
        /// <returns>The configured page.</returns>
        public Task<PagedResult<CongregationListResult>> GetCongregationListAsync(CongregationQueryDTO query)
        {
            Touch();
            return Task.FromResult(Page);
        }

        /// <summary>Records the identifier and returns the configured congregation.</summary>
        /// <param name="id">The identifier.</param>
        /// <returns>The configured congregation.</returns>
        public Task<CongregationResult?> GetCongregationByIdAsync(int id)
        {
            Touch();
            ReceivedId = id;
            return Task.FromResult(Congregation);
        }

        /// <summary>Returns the configured lists.</summary>
        /// <param name="query">The query.</param>
        /// <returns>The configured lists.</returns>
        public Task<CongregationOptionsResult> GetCongregationOptionsAsync(CongregationOptionQueryDTO query)
        {
            Touch();
            return Task.FromResult(Options);
        }

        /// <summary>Records the identifier and returns the configured file name.</summary>
        /// <param name="id">The identifier.</param>
        /// <returns>The configured file name.</returns>
        public Task<string?> GetLogoFileNameAsync(int id)
        {
            Touch();
            ReceivedId = id;
            return Task.FromResult(LogoFileName);
        }

        /// <summary>Records the input and returns the configured outcome.</summary>
        /// <param name="input">The form.</param>
        /// <returns>The configured outcome.</returns>
        public Task<CongregationSaveResult> AddCongregationAsync(CongregationDTO input)
        {
            Touch();
            ReceivedInput = input;
            return Task.FromResult(Outcome);
        }

        /// <summary>Records the input and returns the configured outcome.</summary>
        /// <param name="input">The form.</param>
        /// <returns>The configured outcome.</returns>
        public Task<CongregationSaveResult> UpdateCongregationAsync(CongregationUpdateDTO input)
        {
            Touch();
            ReceivedInput = input;
            return Task.FromResult(Outcome);
        }

        /// <summary>Records the identifier and file name and returns the configured outcome.</summary>
        /// <param name="id">The identifier.</param>
        /// <param name="logoFileName">The stored file name.</param>
        /// <returns>The configured outcome.</returns>
        public Task<CongregationSaveResult> SetLogoAsync(int id, string logoFileName)
        {
            Touch();
            ReceivedId = id;
            ReceivedLogoFileName = logoFileName;
            return Task.FromResult(Outcome);
        }

        /// <summary>Records the identifier and returns the configured outcome.</summary>
        /// <param name="id">The identifier.</param>
        /// <returns>The configured outcome.</returns>
        public Task<CongregationSaveResult> DeleteCongregationAsync(int id)
        {
            Touch();
            ReceivedId = id;
            return Task.FromResult(Outcome);
        }

        /// <summary>Records the identifier and returns the configured outcome.</summary>
        /// <param name="id">The identifier.</param>
        /// <returns>The configured outcome.</returns>
        public Task<CongregationSaveResult> ClearLogoAsync(int id)
        {
            Touch();
            ReceivedId = id;
            return Task.FromResult(Outcome);
        }
    }

    /// <summary>
    /// Hand-written fake of ICongregationProvinceRepository: answers with the values a test sets and records what it was asked.
    /// </summary>
    public sealed class FakeCongregationProvinceRepository: ICongregationProvinceRepository
    {
        /// <summary>Gets or sets the page answered by GetProvinceListAsync.</summary>
        public PagedResult<CongregationProvinceListResult> Page { get; set; } = new();

        /// <summary>Gets or sets the province answered by GetProvinceByIdAsync.</summary>
        public CongregationProvinceResult? Province { get; set; }

        /// <summary>Gets or sets the outcome answered by the add, update and delete methods.</summary>
        public int Outcome { get; set; } = 1;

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
        public Task<PagedResult<CongregationProvinceListResult>> GetProvinceListAsync(CongregationProvinceQueryDTO query)
        {
            Touch(query);
            return Task.FromResult(Page);
        }

        /// <summary>Returns the configured province.</summary>
        /// <param name="id">The identifier.</param>
        /// <returns>The configured province.</returns>
        public Task<CongregationProvinceResult?> GetProvinceByIdAsync(int id)
        {
            Touch(id);
            return Task.FromResult(Province);
        }

        /// <summary>Returns the configured outcome.</summary>
        /// <param name="input">The form.</param>
        /// <returns>The configured outcome.</returns>
        public Task<int> AddProvinceAsync(CongregationProvinceDTO input)
        {
            Touch(input);
            return Task.FromResult(Outcome);
        }

        /// <summary>Returns the configured outcome.</summary>
        /// <param name="input">The form.</param>
        /// <returns>The configured outcome.</returns>
        public Task<int> UpdateProvinceAsync(CongregationProvinceUpdateDTO input)
        {
            Touch(input);
            return Task.FromResult(Outcome);
        }

        /// <summary>Returns the configured outcome.</summary>
        /// <param name="id">The identifier.</param>
        /// <returns>The configured outcome.</returns>
        public Task<int> DeleteProvinceAsync(int id)
        {
            Touch(id);
            return Task.FromResult(Outcome);
        }
    }

    /// <summary>
    /// Hand-written fake of ICongregationRequestRepository: answers with the values a test sets and records what it was asked.
    /// </summary>
    public sealed class FakeCongregationRequestRepository: ICongregationRequestRepository
    {
        /// <summary>Gets or sets the page answered by GetRequestListAsync.</summary>
        public PagedResult<CongregationRequestListResult> Page { get; set; } = new();

        /// <summary>Gets or sets the review data answered by GetRequestByIdAsync.</summary>
        public CongregationRequestDetailResult? Detail { get; set; }

        /// <summary>Gets or sets the outcome answered by ApproveRequestAsync.</summary>
        public CongregationRequestApproveResult Approval { get; set; } = new() { Result = 1, CongregationId = 3, PresenceId = 4 };

        /// <summary>Gets or sets the outcome answered by RejectRequestAsync.</summary>
        public int Rejection { get; set; } = 1;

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
        public Task<PagedResult<CongregationRequestListResult>> GetRequestListAsync(CongregationRequestQueryDTO query)
        {
            Touch(query);
            return Task.FromResult(Page);
        }

        /// <summary>Returns the configured review data.</summary>
        /// <param name="id">The identifier.</param>
        /// <returns>The configured review data.</returns>
        public Task<CongregationRequestDetailResult?> GetRequestByIdAsync(int id)
        {
            Touch(id);
            return Task.FromResult(Detail);
        }

        /// <summary>Returns the configured approval outcome.</summary>
        /// <param name="input">The approval.</param>
        /// <returns>The configured outcome.</returns>
        public Task<CongregationRequestApproveResult> ApproveRequestAsync(CongregationRequestApproveDTO input)
        {
            Touch(input);
            return Task.FromResult(Approval);
        }

        /// <summary>Returns the configured rejection outcome.</summary>
        /// <param name="input">The rejection.</param>
        /// <returns>The configured outcome.</returns>
        public Task<int> RejectRequestAsync(CongregationRequestRejectDTO input)
        {
            Touch(input);
            return Task.FromResult(Rejection);
        }
    }
}
