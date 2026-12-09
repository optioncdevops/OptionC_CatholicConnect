namespace CatholicConnect.Parish.API.Tests.Controllers
{
    /// <summary>
    /// Hand-written fake of IClusterDashboardService: one fixed answer, the names of the methods called and the last argument.
    /// </summary>
    public sealed class FakeClusterDashboardService: IClusterDashboardService
    {
        /// <summary>Gets or sets the answer of every method.</summary>
        public ResultArgs Answer { get; set; } = new() { StatusCode = ErrorCodes.Success, StatusMessage = ErrorMessages.DataRetrievedSuccessfully };

        /// <summary>Gets the names of the methods called, in order.</summary>
        public List<string> Calls { get; } = [];

        /// <summary>Gets the argument of the last call.</summary>
        public object? LastArgument { get; private set; }

        /// <summary>Records the call and answers.</summary>
        /// <param name="query">The query.</param>
        /// <returns>The answer.</returns>
        public Task<ResultArgs> GetClusterDashboardAsync(ClusterDashboardQueryDTO query)
        {
            Calls.Add(nameof(GetClusterDashboardAsync));
            LastArgument = query;
            return Task.FromResult(Answer);
        }
    }
}
