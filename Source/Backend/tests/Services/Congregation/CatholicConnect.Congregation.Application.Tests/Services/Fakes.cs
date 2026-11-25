namespace CatholicConnect.Congregation.Application.Tests.Services
{
    /// <summary>
    /// Hand-written fake of <see cref="ISmtpMailService"/>: it records the mails the service asks for and never sends one.
    /// </summary>
    public sealed class FakeSmtpMailService: ISmtpMailService
    {
        /// <summary>Gets or sets the answer of SendMailAsync (false stands for "mail is off or the send failed").</summary>
        public bool Sent { get; set; } = true;

        /// <summary>Gets or sets a value indicating whether SendMailAsync throws.</summary>
        public bool Throws { get; set; }

        /// <summary>Gets the subject of the last mail.</summary>
        public string? Subject { get; private set; }

        /// <summary>Gets the HTML body of the last mail.</summary>
        public string? Body { get; private set; }

        /// <summary>Gets the recipient of the last mail.</summary>
        public string? To { get; private set; }

        /// <summary>Gets the number of mails that were asked for.</summary>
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
            return Throws ? throw new InvalidOperationException("test") : Task.FromResult(Sent);
        }
    }

    /// <summary>
    /// Hand-written fake of ICongregationReportRepository (Religious Congregations RC9): every list answers an empty page with the query's paging, records its method name and query,
    /// and can throw.
    /// </summary>
    public sealed class FakeCongregationReportRepository: ICongregationReportRepository
    {
        /// <summary>Gets or sets a value indicating whether every call throws.</summary>
        public bool Throws { get; set; }

        /// <summary>Gets the names of the methods called, in order.</summary>
        public List<string> Calls { get; } = [];

        /// <summary>Gets the last query received.</summary>
        public object? LastQuery { get; private set; }

        /// <summary>Records a call, throws when configured and returns an empty page with the query's paging.</summary>
        /// <typeparam name="T">The row type of the page.</typeparam>
        /// <param name="name">The method name.</param>
        /// <param name="query">The query.</param>
        /// <returns>An empty page.</returns>
        public Task<PagedResult<T>> Page<T>(string name, PagedQueryDTO query)
        {
            ArgumentNullException.ThrowIfNull(query);
            Calls.Add(name);
            LastQuery = query;
            if (Throws)
            {
                throw new InvalidOperationException("test");
            }

            return Task.FromResult(new PagedResult<T> { PageNumber = query.PageNumber, PageSize = query.PageSize });
        }

        /// <summary>Records the call and returns an empty page.</summary>
        /// <param name="query">The query.</param>
        /// <returns>An empty page.</returns>
        public Task<PagedResult<CongregationSummaryResult>> GetSummaryListAsync(CongregationSummaryQueryDTO query)
        {
            return Page<CongregationSummaryResult>(nameof(GetSummaryListAsync), query);
        }

        /// <summary>Records the call and returns an empty page.</summary>
        /// <param name="query">The query.</param>
        /// <returns>An empty page.</returns>
        public Task<PagedResult<CongregationAwayMemberResult>> GetAwayMemberListAsync(CongregationAwayQueryDTO query)
        {
            return Page<CongregationAwayMemberResult>(nameof(GetAwayMemberListAsync), query);
        }

        /// <summary>Records the call and returns an empty page.</summary>
        /// <param name="query">The query.</param>
        /// <returns>An empty page.</returns>
        public Task<PagedResult<CongregationAssignmentEndingResult>> GetAssignmentEndingListAsync(CongregationAssignmentEndingQueryDTO query)
        {
            return Page<CongregationAssignmentEndingResult>(nameof(GetAssignmentEndingListAsync), query);
        }

        /// <summary>Records the call and returns an empty page.</summary>
        /// <param name="query">The query.</param>
        /// <returns>An empty page.</returns>
        public Task<PagedResult<CongregationHouseReportResult>> GetHouseListAsync(CongregationPlaceQueryDTO query)
        {
            return Page<CongregationHouseReportResult>(nameof(GetHouseListAsync), query);
        }

        /// <summary>Records the call and returns an empty page.</summary>
        /// <param name="query">The query.</param>
        /// <returns>An empty page.</returns>
        public Task<PagedResult<CongregationWorkReportResult>> GetWorkListAsync(CongregationPlaceQueryDTO query)
        {
            return Page<CongregationWorkReportResult>(nameof(GetWorkListAsync), query);
        }

        /// <summary>Records the call and returns an empty page.</summary>
        /// <param name="query">The query.</param>
        /// <returns>An empty page.</returns>
        public Task<PagedResult<CongregationSummaryResult>> GetPortalSummaryListAsync(CongregationSummaryQueryDTO query)
        {
            return Page<CongregationSummaryResult>(nameof(GetPortalSummaryListAsync), query);
        }

        /// <summary>Records the call and returns an empty page.</summary>
        /// <param name="query">The query.</param>
        /// <returns>An empty page.</returns>
        public Task<PagedResult<CongregationAwayMemberResult>> GetPortalAwayMemberListAsync(CongregationAwayQueryDTO query)
        {
            return Page<CongregationAwayMemberResult>(nameof(GetPortalAwayMemberListAsync), query);
        }

        /// <summary>Records the call and returns an empty page.</summary>
        /// <param name="query">The query.</param>
        /// <returns>An empty page.</returns>
        public Task<PagedResult<CongregationAssignmentEndingResult>> GetPortalAssignmentEndingListAsync(CongregationAssignmentEndingQueryDTO query)
        {
            return Page<CongregationAssignmentEndingResult>(nameof(GetPortalAssignmentEndingListAsync), query);
        }
    }

    /// <summary>
    /// User contexts of tests that need a staff user or no user (both are refused by every Congregation service).
    /// </summary>
    public static class TestUsers
    {
        /// <summary>A signed-in staff user of diocese 1 with role 1 (no congregation).</summary>
        /// <returns>The user context.</returns>
        public static UserContextData SignedIn()
        {
            return new UserContextData { UserId = 7, DioceseId = 1, RoleId = 1 };
        }

        /// <summary>A request without a user.</summary>
        /// <returns>An empty user context.</returns>
        public static UserContextData Anonymous()
        {
            return new UserContextData();
        }
    }
}
