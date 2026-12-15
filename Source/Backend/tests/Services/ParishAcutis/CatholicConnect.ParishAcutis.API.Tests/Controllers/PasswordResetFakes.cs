namespace CatholicConnect.ParishAcutis.API.Tests.Controllers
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

        /// <summary>Records a call of ValidateResetTokenAsync.</summary>
        /// <param name="input">The body.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> ValidateResetTokenAsync(ValidateResetTokenDTO input)
        {
            Calls.Add(nameof(ValidateResetTokenAsync));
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

    /// <summary>
    /// Hand-written fake of <see cref="ILoginTransferService"/>: it records each call and the arguments it received, and answers the configured <see cref="ResultArgs"/>.
    /// </summary>
    public sealed class FakeLoginTransferService: ILoginTransferService
    {
        /// <summary>Gets or sets the answer every call returns.</summary>
        public ResultArgs Answer { get; set; } = new() { StatusCode = ErrorCodes.Success, StatusMessage = ErrorMessages.Success };

        /// <summary>Gets the names of the methods that were called, in order.</summary>
        public List<string> Calls { get; } = [];

        /// <summary>Gets the portal of the last call.</summary>
        public LoginTransferPortal? LastPortal { get; private set; }

        /// <summary>Gets the target id of the last call.</summary>
        public int? LastTargetId { get; private set; }

        /// <summary>Gets the user id of the last CreateUserTransferAsync call.</summary>
        public int? LastUserId { get; private set; }

        /// <summary>Records a call of CreateTransferAsync.</summary>
        /// <param name="portal">The portal to open.</param>
        /// <param name="targetId">The id of the diocese or parish.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> CreateTransferAsync(LoginTransferPortal portal, int targetId)
        {
            Calls.Add(nameof(CreateTransferAsync));
            LastPortal = portal;
            LastTargetId = targetId;
            return Task.FromResult(Answer);
        }

        /// <summary>Records a call of CreateUserTransferAsync.</summary>
        /// <param name="portal">The portal to open.</param>
        /// <param name="targetId">The id of the diocese or parish.</param>
        /// <param name="userId">The id of the user to sign in as.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> CreateUserTransferAsync(LoginTransferPortal portal, int targetId, int userId)
        {
            Calls.Add(nameof(CreateUserTransferAsync));
            LastPortal = portal;
            LastTargetId = targetId;
            LastUserId = userId;
            return Task.FromResult(Answer);
        }
    }
}
