namespace CatholicConnect.Diocese.API.Tests.Controllers
{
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
}
