namespace CatholicConnect.Parish.Application.Tests.Services
{
    /// <summary>
    /// Hand-written fake of IMassRequestRepository: answers with the configured page, row, options and outcomes, records every call with its argument, and can
    /// throw.
    /// </summary>
    public sealed class FakeMassRequestRepository: IMassRequestRepository
    {
        /// <summary>Gets or sets the page of the list.</summary>
        public PagedResult<MassRequestListResult> Page { get; set; } = new() { Items = [new MassRequestListResult { Id = 1, FirstName = "Max", LastName = "Smith", FamilyName = "Smith", ChurchName = "Saint Mary", Intention = "Thanksgiving", Email = "max@example.org", Mobile = "5550000000", Status = 1, FirstChoiceDate = new DateTime(2027, 1, 10), RequestedAt = new DateTime(2026, 11, 1) }], TotalCount = 1, PageNumber = 1, PageSize = 20 };

        /// <summary>Gets or sets the row of the get by id, or null for none.</summary>
        public MassRequestResult? Row { get; set; } = new() { Id = 3 };

        /// <summary>Gets or sets the options.</summary>
        public MassRequestOptionsResult Options { get; set; } = new() { Churches = [new LookupResult { Id = 12, Name = "Saint Mary" }] };

        /// <summary>Gets or sets the member page.</summary>
        public PagedResult<MassRequestMemberResult> Members { get; set; } = new() { Items = [new MassRequestMemberResult { Id = 5 }], TotalCount = 1 };

        /// <summary>Gets or sets the outcome of the add, update and delete.</summary>
        public int SaveResult { get; set; } = 1;

        /// <summary>Gets or sets the outcome of a decision.</summary>
        public MassRequestDecisionResult Decision { get; set; } = new() { Result = 1, Email = "max@example.org", FirstName = "Max", LastName = "<Smith>", Intention = "Thanks & praise", FirstChoiceDate = new DateTime(2027, 1, 10), ChurchName = "Saint Mary", PaymentAmount = 25.5m, DecisionReason = "No <slot>." };

        /// <summary>Gets or sets a value indicating whether every method throws.</summary>
        public bool Throws { get; set; }

        /// <summary>Gets the names of the methods called, in order.</summary>
        public List<string> Calls { get; } = [];

        /// <summary>Gets the last argument received.</summary>
        public object? LastArgument { get; private set; }

        /// <summary>Gets the page size of the last list call at the time of the call.</summary>
        public int LastPageSize { get; private set; }

        /// <summary>Gets the decision of the last DecideAsync call.</summary>
        public MassRequestStatus? LastDecision { get; private set; }

        /// <summary>Records a call, throws when configured, otherwise returns the value.</summary>
        /// <typeparam name="T">The value type.</typeparam>
        /// <param name="name">The method name.</param>
        /// <param name="argument">The argument.</param>
        /// <param name="value">The value to return.</param>
        /// <returns>The value.</returns>
        public Task<T> Record<T>(string name, object? argument, T value)
        {
            Calls.Add(name);
            LastArgument = argument;
            return Throws ? throw new InvalidOperationException("test") : Task.FromResult(value);
        }

        /// <summary>Records GetListAsync with the page size at the time of the call.</summary>
        /// <param name="query">The query.</param>
        /// <returns>The configured page.</returns>
        public Task<PagedResult<MassRequestListResult>> GetListAsync(MassRequestQueryDTO query)
        {
            ArgumentNullException.ThrowIfNull(query);
            LastPageSize = query.PageSize;
            return Record(nameof(GetListAsync), query, Page);
        }

        /// <summary>Records GetByIdAsync.</summary>
        /// <param name="id">The id.</param>
        /// <returns>The configured row.</returns>
        public Task<MassRequestResult?> GetByIdAsync(int id)
        {
            return Record(nameof(GetByIdAsync), id, Row);
        }

        /// <summary>Records GetOptionsAsync.</summary>
        /// <returns>The configured options.</returns>
        public Task<MassRequestOptionsResult> GetOptionsAsync()
        {
            return Record(nameof(GetOptionsAsync), null, Options);
        }

        /// <summary>Records SearchMembersAsync.</summary>
        /// <param name="query">The query.</param>
        /// <returns>The configured page.</returns>
        public Task<PagedResult<MassRequestMemberResult>> SearchMembersAsync(MassRequestMemberQueryDTO query)
        {
            return Record(nameof(SearchMembersAsync), query, Members);
        }

        /// <summary>Records AddAsync.</summary>
        /// <param name="input">The request.</param>
        /// <returns>The configured outcome.</returns>
        public Task<MassRequestSaveResult> AddAsync(MassRequestDTO input)
        {
            return Record(nameof(AddAsync), input, new MassRequestSaveResult { Result = SaveResult });
        }

        /// <summary>Records UpdateAsync.</summary>
        /// <param name="input">The request.</param>
        /// <returns>The configured outcome.</returns>
        public Task<MassRequestSaveResult> UpdateAsync(MassRequestUpdateDTO input)
        {
            return Record(nameof(UpdateAsync), input, new MassRequestSaveResult { Result = SaveResult });
        }

        /// <summary>Records DecideAsync with the decision.</summary>
        /// <param name="input">The request.</param>
        /// <param name="status">The decision.</param>
        /// <returns>The configured outcome.</returns>
        public Task<MassRequestDecisionResult> DecideAsync(MassRequestDecisionDTO input, MassRequestStatus status)
        {
            LastDecision = status;
            return Record(nameof(DecideAsync), input, Decision);
        }

        /// <summary>Records DeleteAsync.</summary>
        /// <param name="id">The id.</param>
        /// <returns>The configured outcome.</returns>
        public Task<MassRequestSaveResult> DeleteAsync(int id)
        {
            return Record(nameof(DeleteAsync), id, new MassRequestSaveResult { Result = SaveResult });
        }
    }

    /// <summary>
    /// Hand-written fake of ISmtpMailService: records the mails the service asks for and never sends one.
    /// </summary>
    public sealed class FakeParishMailService: ISmtpMailService
    {
        /// <summary>Gets or sets the answer of SendMailAsync (false stands for "mail is off or the send failed").</summary>
        public bool Sent { get; set; } = true;

        /// <summary>Gets the subject of the last mail.</summary>
        public string? Subject { get; private set; }

        /// <summary>Gets the HTML body of the last mail.</summary>
        public string? Body { get; private set; }

        /// <summary>Gets the recipient of the last mail.</summary>
        public string? To { get; private set; }

        /// <summary>Gets the number of mails asked for.</summary>
        public int Mails { get; private set; }

        /// <summary>Returns the content unchanged.</summary>
        /// <param name="mailContent">The content.</param>
        /// <returns>The same content.</returns>
        public string FormatMailContent(string mailContent)
        {
            return mailContent;
        }

        /// <summary>Records a mail.</summary>
        /// <param name="mailSubject">The subject.</param>
        /// <param name="mailContent">The body.</param>
        /// <param name="toAddress">The recipient.</param>
        /// <param name="cCAddress">Unused.</param>
        /// <param name="attachmentFile">Unused.</param>
        /// <param name="bCCAddress">Unused.</param>
        /// <param name="cancellationToken">Unused.</param>
        /// <returns>The configured answer.</returns>
        public Task<bool> SendMailAsync(string mailSubject, string mailContent, string toAddress, string cCAddress = "", string attachmentFile = "", string bCCAddress = "", CancellationToken cancellationToken = default)
        {
            Mails++;
            Subject = mailSubject;
            Body = mailContent;
            To = toAddress;
            return Task.FromResult(Sent);
        }
    }
}
