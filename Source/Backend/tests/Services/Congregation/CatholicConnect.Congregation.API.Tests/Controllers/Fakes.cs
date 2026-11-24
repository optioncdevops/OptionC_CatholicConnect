namespace CatholicConnect.Congregation.API.Tests.Controllers
{
    /// <summary>
    /// Reads the HTTP status of an action result.
    /// </summary>
    public static class ActionResults
    {
        /// <summary>The status code of a result that carries one.</summary>
        /// <param name="result">The action result.</param>
        /// <returns>The HTTP status code.</returns>
        public static int? StatusOf(IActionResult result)
        {
            return result switch
            {
                IStatusCodeActionResult status => status.StatusCode,
                _ => null
            };
        }

        /// <summary>The attributes of a controller method.</summary>
        /// <typeparam name="T">The attribute type.</typeparam>
        /// <param name="controller">The controller type.</param>
        /// <param name="action">The method name.</param>
        /// <returns>The attributes found.</returns>
        public static T[] AttributesOf<T>(Type controller, string action)
            where T : Attribute
        {
            ArgumentNullException.ThrowIfNull(controller);
            return [.. controller.GetMethod(action, BindingFlags.Public | BindingFlags.Instance | BindingFlags.DeclaredOnly)!.GetCustomAttributes<T>()];
        }
    }

    /// <summary>
    /// Base of the hand-written service fakes of the phase 6 controller tests: every method answers with the same configured ResultArgs and records its name, its argument and the
    /// kind (owner or ministry kind) the controller passed.
    /// </summary>
    public abstract class RecordingFake
    {
        /// <summary>Gets or sets the answer of every method.</summary>
        public ResultArgs Answer { get; set; } = new() { StatusCode = ErrorCodes.Success, StatusMessage = ErrorMessages.Success };

        /// <summary>Gets the names of the methods called, in order.</summary>
        public List<string> Calls { get; } = [];

        /// <summary>Gets the last argument received.</summary>
        public object? LastArgument { get; private set; }

        /// <summary>Gets the last kind received, or null when the method takes none.</summary>
        public object? LastKind { get; private set; }

        /// <summary>Records a call and returns the configured answer.</summary>
        /// <param name="name">The method name.</param>
        /// <param name="argument">The argument received.</param>
        /// <param name="kind">The kind received, or null.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> Record(string name, object? argument = null, object? kind = null)
        {
            Calls.Add(name);
            LastArgument = argument;
            LastKind = kind;
            return Task.FromResult(Answer);
        }
    }

    /// <summary>
    /// Hand-written fake of IReportService: every method answers with the same configured ResultArgs and records its name and query.
    /// </summary>
    public sealed class FakePortalReportService: RecordingFake, IReportService
    {
        /// <summary>Records GetSummaryListAsync.</summary>
        /// <param name="query">The query.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> GetSummaryListAsync(ReportSummaryQueryDTO query)
        {
            return Record(nameof(GetSummaryListAsync), query);
        }

        /// <summary>Records GetAwayMemberListAsync.</summary>
        /// <param name="query">The query.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> GetAwayMemberListAsync(ReportAwayQueryDTO query)
        {
            return Record(nameof(GetAwayMemberListAsync), query);
        }

        /// <summary>Records GetAssignmentEndingListAsync.</summary>
        /// <param name="query">The query.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> GetAssignmentEndingListAsync(ReportAssignmentEndingQueryDTO query)
        {
            return Record(nameof(GetAssignmentEndingListAsync), query);
        }
    }
}
