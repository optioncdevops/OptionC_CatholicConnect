namespace CatholicConnect.Seminary.API.Tests.Controllers.Authentication
{
    /// <summary>
    /// Hand-written fake of IAuthenticationService for the controller and security tests: records every call and answers the configured ResultArgs.
    /// </summary>
    public sealed class FakeAuthenticationService: IAuthenticationService
    {
        /// <summary>Gets or sets the answer of every call (200 by default).</summary>
        public ResultArgs Answer { get; set; } = new() { StatusCode = ErrorCodes.Success, StatusMessage = ErrorMessages.Success };

        /// <summary>Gets the names of the methods called, in order.</summary>
        public List<string> Calls { get; } = [];

        /// <summary>Gets the argument of the last call that took one.</summary>
        public object? LastArgument { get; private set; }

        /// <summary>Gets the requests the access check was asked for, in order.</summary>
        public List<FeatureAccessRequest> CheckedRequests { get; } = [];

        /// <summary>Records a call of GetSessionAsync.</summary>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> GetSessionAsync()
        {
            Calls.Add(nameof(GetSessionAsync));
            return Task.FromResult(Answer);
        }

        /// <summary>Records a call of GetMySeminariesAsync.</summary>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> GetMySeminariesAsync()
        {
            Calls.Add(nameof(GetMySeminariesAsync));
            return Task.FromResult(Answer);
        }

        /// <summary>Records a call of CheckFeatureAccessAsync.</summary>
        /// <param name="access">The feature, verb and group of the action.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> CheckFeatureAccessAsync(FeatureAccessRequest access)
        {
            Calls.Add(nameof(CheckFeatureAccessAsync));
            CheckedRequests.Add(access);
            return Task.FromResult(Answer);
        }

        /// <summary>Records a call of SignInAsync.</summary>
        /// <param name="input">The body.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> SignInAsync(SignInDTO input)
        {
            Calls.Add(nameof(SignInAsync));
            LastArgument = input;
            return Task.FromResult(Answer);
        }

        /// <summary>Records a call of ChooseSeminaryAsync.</summary>
        /// <param name="input">The body.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> ChooseSeminaryAsync(ChooseSeminaryDTO input)
        {
            Calls.Add(nameof(ChooseSeminaryAsync));
            LastArgument = input;
            return Task.FromResult(Answer);
        }
    }
}
