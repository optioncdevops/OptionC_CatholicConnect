namespace CatholicConnect.Parish.API.Tests.Controllers
{
    /// <summary>
    /// Hand-written fake of ICongregationParishViewService (DPCommon): every method answers with the configured ResultArgs and records its name and argument.
    /// </summary>
    public sealed class FakeCongregationParishViewService: ICongregationParishViewService
    {
        /// <summary>Gets or sets the answer of every method.</summary>
        public ResultArgs Answer { get; set; } = new() { StatusCode = ErrorCodes.Success, StatusMessage = ErrorMessages.Success };

        /// <summary>Gets the names of the methods called, in order.</summary>
        public List<string> Calls { get; } = [];

        /// <summary>Gets the argument of the last call.</summary>
        public object? LastArgument { get; private set; }

        /// <summary>Records a call and returns the configured answer.</summary>
        /// <param name="name">The method name.</param>
        /// <param name="argument">The argument.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> Record(string name, object? argument)
        {
            Calls.Add(name);
            LastArgument = argument;
            return Task.FromResult(Answer);
        }

        /// <summary>Records GetCongregationsAsync.</summary>
        /// <param name="query">The query.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> GetCongregationsAsync(CongregationParishViewQueryDTO query)
        {
            return Record(nameof(GetCongregationsAsync), query);
        }

        /// <summary>Records GetReligiousServingAsync.</summary>
        /// <param name="query">The query.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> GetReligiousServingAsync(CongregationParishViewQueryDTO query)
        {
            return Record(nameof(GetReligiousServingAsync), query);
        }

        /// <summary>Records GetCongregationAsync.</summary>
        /// <param name="id">The presence.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> GetCongregationAsync(int id)
        {
            return Record(nameof(GetCongregationAsync), id);
        }
    }
}
