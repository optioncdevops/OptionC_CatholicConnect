namespace CatholicConnect.Parish.API.Tests.Controllers
{
    /// <summary>
    /// Hand-written fake of INotificationService: every method answers with the same configured ResultArgs and records its name and argument.
    /// </summary>
    public sealed class FakeNotificationService: INotificationService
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
        public Task<ResultArgs> Record(string name, object? argument = null)
        {
            Calls.Add(name);
            LastArgument = argument;
            return Task.FromResult(Answer);
        }

        /// <summary>Records GetNotificationsAsync.</summary>
        /// <param name="query">The argument.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> GetNotificationsAsync(NotificationQueryDTO query)
        {
            return Record(nameof(GetNotificationsAsync), query);
        }

        /// <summary>Records GetSummaryAsync.</summary>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> GetSummaryAsync()
        {
            return Record(nameof(GetSummaryAsync));
        }

        /// <summary>Records MarkReadAsync.</summary>
        /// <param name="input">The argument.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> MarkReadAsync(NotificationIdDTO input)
        {
            return Record(nameof(MarkReadAsync), input);
        }

        /// <summary>Records MarkAllReadAsync.</summary>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> MarkAllReadAsync()
        {
            return Record(nameof(MarkAllReadAsync));
        }

        /// <summary>Records DeleteAsync.</summary>
        /// <param name="id">The argument.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> DeleteAsync(int id)
        {
            return Record(nameof(DeleteAsync), id);
        }
    }

    /// <summary>
    /// Hand-written fake of ISacramentRequestService: every method answers with the same configured ResultArgs and records its name, argument and register.
    /// </summary>
    public sealed class FakeSacramentRequestService: ISacramentRequestService
    {
        /// <summary>Gets or sets the answer of every method.</summary>
        public ResultArgs Answer { get; set; } = new() { StatusCode = ErrorCodes.Success, StatusMessage = ErrorMessages.Success };

        /// <summary>Gets the names of the methods called, in order.</summary>
        public List<string> Calls { get; } = [];

        /// <summary>Gets the last argument received.</summary>
        public object? LastArgument { get; private set; }

        /// <summary>Gets the register of the last request saved.</summary>
        public SacramentRequestKind? LastKind { get; private set; }

        /// <summary>Records a call and returns the configured answer.</summary>
        /// <param name="name">The method name.</param>
        /// <param name="argument">The argument received.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> Record(string name, object? argument = null)
        {
            Calls.Add(name);
            LastArgument = argument;
            return Task.FromResult(Answer);
        }

        /// <summary>Records GetRequestsAsync.</summary>
        /// <param name="query">The argument.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> GetRequestsAsync(SacramentRequestQueryDTO query)
        {
            return Record(nameof(GetRequestsAsync), query);
        }

        /// <summary>Records GetMyRequestsAsync.</summary>
        /// <param name="query">The argument.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> GetMyRequestsAsync(SacramentRequestQueryDTO query)
        {
            return Record(nameof(GetMyRequestsAsync), query);
        }

        /// <summary>Records AddRequestAsync and its register.</summary>
        /// <param name="kind">The register.</param>
        /// <param name="input">The argument.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> AddRequestAsync(SacramentRequestKind kind, SacramentRequestDTO input)
        {
            LastKind = kind;
            return Record(nameof(AddRequestAsync), input);
        }

        /// <summary>Records ApproveAsync.</summary>
        /// <param name="input">The argument.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> ApproveAsync(SacramentRequestDecisionDTO input)
        {
            return Record(nameof(ApproveAsync), input);
        }

        /// <summary>Records RejectAsync.</summary>
        /// <param name="input">The argument.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> RejectAsync(SacramentRequestRejectDTO input)
        {
            return Record(nameof(RejectAsync), input);
        }
    }

    /// <summary>
    /// Hand-written fake of ISacramentApplicationService: every method answers with the same configured ResultArgs and records its name and argument.
    /// </summary>
    public sealed class FakeSacramentApplicationService: ISacramentApplicationService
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
        public Task<ResultArgs> Record(string name, object? argument = null)
        {
            Calls.Add(name);
            LastArgument = argument;
            return Task.FromResult(Answer);
        }

        /// <summary>Records GetApplicationsAsync.</summary>
        /// <param name="query">The argument.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> GetApplicationsAsync(SacramentApplicationQueryDTO query)
        {
            return Record(nameof(GetApplicationsAsync), query);
        }

        /// <summary>Records GetMyApplicationsAsync.</summary>
        /// <param name="query">The argument.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> GetMyApplicationsAsync(SacramentApplicationQueryDTO query)
        {
            return Record(nameof(GetMyApplicationsAsync), query);
        }

        /// <summary>Records GetMyOptionsAsync.</summary>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> GetMyOptionsAsync()
        {
            return Record(nameof(GetMyOptionsAsync));
        }

        /// <summary>Records AddApplicationAsync.</summary>
        /// <param name="input">The argument.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> AddApplicationAsync(SacramentApplicationDTO input)
        {
            return Record(nameof(AddApplicationAsync), input);
        }

        /// <summary>Records ApproveAsync.</summary>
        /// <param name="input">The argument.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> ApproveAsync(SacramentApplicationDecisionDTO input)
        {
            return Record(nameof(ApproveAsync), input);
        }

        /// <summary>Records RejectAsync.</summary>
        /// <param name="input">The argument.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> RejectAsync(SacramentApplicationRejectDTO input)
        {
            return Record(nameof(RejectAsync), input);
        }
    }
}
