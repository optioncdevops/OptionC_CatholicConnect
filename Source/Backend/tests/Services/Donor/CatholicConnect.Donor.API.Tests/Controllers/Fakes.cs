namespace CatholicConnect.Donor.API.Tests.Controllers
{
    /// <summary>
    /// Hand-written fake of the Donor services: every method answers with the same configured ResultArgs and records its name and argument.
    /// </summary>
    public sealed class FakeServices: IAuthenticationService, IPasswordResetService, IRegistrationService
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

        /// <summary>Records GetSessionAsync.</summary>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> GetSessionAsync()
        {
            return Record(nameof(GetSessionAsync));
        }

        /// <summary>Records CheckRoleAccessAsync.</summary>
        /// <param name="roles">The roles of the action.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> CheckRoleAccessAsync(IReadOnlyCollection<DonorRole> roles)
        {
            return Record(nameof(CheckRoleAccessAsync), roles);
        }

        /// <summary>Records SignInAsync.</summary>
        /// <param name="input">The body.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> SignInAsync(SignInDTO input)
        {
            return Record(nameof(SignInAsync), input);
        }

        /// <summary>Records SelectOrganizationAsync.</summary>
        /// <param name="input">The body.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> SelectOrganizationAsync(SelectOrganizationDTO input)
        {
            return Record(nameof(SelectOrganizationAsync), input);
        }

        /// <summary>Records SwitchRoleAsync.</summary>
        /// <param name="input">The body.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> SwitchRoleAsync(SwitchRoleDTO input)
        {
            return Record(nameof(SwitchRoleAsync), input);
        }

        /// <summary>Records ChangePasswordAsync.</summary>
        /// <param name="input">The body.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> ChangePasswordAsync(ChangePasswordDTO input)
        {
            return Record(nameof(ChangePasswordAsync), input);
        }

        /// <summary>Records ForgotPasswordAsync.</summary>
        /// <param name="input">The body.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> ForgotPasswordAsync(ForgotPasswordDTO input)
        {
            return Record(nameof(ForgotPasswordAsync), input);
        }

        /// <summary>Records ResetPasswordAsync.</summary>
        /// <param name="input">The body.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> ResetPasswordAsync(ResetPasswordDTO input)
        {
            return Record(nameof(ResetPasswordAsync), input);
        }

        /// <summary>Records GetOrganizationsAsync.</summary>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> GetOrganizationsAsync()
        {
            return Record(nameof(GetOrganizationsAsync));
        }

        /// <summary>Records CheckEmailAsync.</summary>
        /// <param name="input">The body.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> CheckEmailAsync(CheckEmailDTO input)
        {
            return Record(nameof(CheckEmailAsync), input);
        }

        /// <summary>Records SignUpAsync.</summary>
        /// <param name="input">The body.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> SignUpAsync(SignUpDTO input)
        {
            return Record(nameof(SignUpAsync), input);
        }
    }

    /// <summary>
    /// Reads the HTTP status of an action result and the attributes of a controller method.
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
}
