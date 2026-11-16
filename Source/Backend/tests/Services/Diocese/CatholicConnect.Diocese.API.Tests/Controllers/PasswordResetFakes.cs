namespace CatholicConnect.Diocese.API.Tests.Controllers
{
    /// <summary>
    /// Hand-written fake of <see cref="IPasswordResetService"/>: it records each call and the argument it received, and answers the configured <see cref="ResultArgs"/>.
    /// </summary>
    public sealed class FakePasswordResetService: IPasswordResetService
    {
        /// <summary>Gets or sets the answer every call returns.</summary>
        public ResultArgs Answer { get; set; } = new() { StatusCode = ErrorCodes.Success, StatusMessage = ErrorMessages.Success };

        /// <summary>Gets the names of the methods that were called, in order.</summary>
        public List<string> Calls { get; } = [];

        /// <summary>Gets the argument of the last call.</summary>
        public object? LastArgument { get; private set; }

        /// <summary>Records a call of ForgotPasswordAsync.</summary>
        /// <param name="input">The body.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> ForgotPasswordAsync(ForgotPasswordDTO input)
        {
            Calls.Add(nameof(ForgotPasswordAsync));
            LastArgument = input;
            return Task.FromResult(Answer);
        }

        /// <summary>Records a call of ResetPasswordAsync.</summary>
        /// <param name="input">The body.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> ResetPasswordAsync(ResetPasswordDTO input)
        {
            Calls.Add(nameof(ResetPasswordAsync));
            LastArgument = input;
            return Task.FromResult(Answer);
        }
    }
}
