namespace CatholicConnect.Diocese.API.Tests.Controllers
{
    /// <summary>
    /// Hand-written fake of ILegacyWriteGuard: answers the configured result and counts the calls.
    /// </summary>
    public sealed class FakeLegacyWriteGuard: ILegacyWriteGuard
    {
        /// <summary>Gets or sets the answer of CheckAsync.</summary>
        public ResultArgs Answer { get; set; } = new() { StatusCode = ErrorCodes.Success, StatusMessage = ErrorMessages.Success };

        /// <summary>Gets the number of calls.</summary>
        public int Calls { get; private set; }

        /// <summary>Counts the call and answers the configured result.</summary>
        /// <param name="context">The current request.</param>
        /// <param name="target">The allowed call.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> CheckAsync(HttpContext context, LegacyForwardResult target)
        {
            Calls++;
            return Task.FromResult(Answer);
        }
    }

    /// <summary>
    /// Hand-written fake of ILegacyWriteCheckService: answers the configured name check, records what it was asked, and makes the training content
    /// "safe" by marking it, so a test sees that the guard wrote the prepared content back.
    /// </summary>
    public sealed class FakeLegacyWriteCheckService: ILegacyWriteCheckService
    {
        /// <summary>The text the fake puts in front of a prepared training content.</summary>
        public const string SafeMark = "safe:";

        /// <summary>Gets or sets the answer of CheckSchoolGroupNameAsync.</summary>
        public ResultArgs NameAnswer { get; set; } = new() { StatusCode = ErrorCodes.Success, StatusMessage = ErrorMessages.Success };

        /// <summary>Gets the group id the last name check excluded.</summary>
        public int? LastSchoolGroupId { get; private set; }

        /// <summary>Gets the name the last name check was asked for.</summary>
        public string? LastName { get; private set; }

        /// <summary>Records the call and answers the configured result.</summary>
        /// <param name="input">The group being saved.</param>
        /// <param name="schoolGroupId">The id of the edited group, 0 for an insert.</param>
        /// <param name="target">The allowed call.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> CheckSchoolGroupNameAsync(LegacySchoolGroupSaveDTO input, int schoolGroupId, LegacyForwardResult target)
        {
            ArgumentNullException.ThrowIfNull(input);
            LastSchoolGroupId = schoolGroupId;
            LastName = input.Name;
            return Task.FromResult(NameAnswer);
        }

        /// <summary>Marks the content as prepared.</summary>
        /// <param name="input">The event being saved.</param>
        /// <returns>Success.</returns>
        public ResultArgs PrepareTrainingEvent(LegacyTrainingEventSaveDTO input)
        {
            ArgumentNullException.ThrowIfNull(input);
            input.Description = SafeMark + input.Description;
            return new ResultArgs { StatusCode = ErrorCodes.Success, StatusMessage = ErrorMessages.Success };
        }
    }

    /// <summary>
    /// Hand-written HTTP message handler for the reader tests: answers the configured status and body and records the request.
    /// </summary>
    /// <param name="status">The status of the answer.</param>
    /// <param name="body">The body of the answer.</param>
    public sealed class FakeLegacyHttpHandler(HttpStatusCode status, string body): HttpMessageHandler
    {
        /// <summary>Gets the last request sent.</summary>
        public HttpRequestMessage? LastRequest { get; private set; }

        /// <summary>Records the request and answers the configured status and body.</summary>
        /// <param name="request">The request.</param>
        /// <param name="cancellationToken">Cancels the call.</param>
        /// <returns>The configured answer.</returns>
        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            LastRequest = request;
            return Task.FromResult(new HttpResponseMessage(status) { Content = new StringContent(body, Encoding.UTF8, "application/json") });
        }
    }

    /// <summary>
    /// Hand-written IHttpClientFactory that hands out clients over one handler.
    /// </summary>
    /// <param name="handler">The handler of every client.</param>
    public sealed class FakeHttpClientFactory(HttpMessageHandler handler): IHttpClientFactory
    {
        /// <summary>Gets the name of the last client asked for.</summary>
        public string? LastName { get; private set; }

        /// <summary>Returns a client over the handler (the handler is not disposed with the client).</summary>
        /// <param name="name">The client name.</param>
        /// <returns>The client.</returns>
        public HttpClient CreateClient(string name)
        {
            LastName = name;
            return new HttpClient(handler, disposeHandler: false);
        }
    }
}
