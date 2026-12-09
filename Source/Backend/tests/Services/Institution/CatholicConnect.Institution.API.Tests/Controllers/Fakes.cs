namespace CatholicConnect.Institution.API.Tests.Controllers
{
    /// <summary>
    /// Helpers that read an action's HTTP answer and attributes.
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

        /// <summary>Gives a controller an HTTP context, as MVC does.</summary>
        /// <typeparam name="T">The controller type.</typeparam>
        /// <param name="controller">The controller.</param>
        /// <returns>The same controller.</returns>
        public static T WithContext<T>(T controller)
            where T : ControllerBase
        {
            ArgumentNullException.ThrowIfNull(controller);
            controller.ControllerContext = new ControllerContext { HttpContext = new DefaultHttpContext() };
            return controller;
        }
    }

    /// <summary>
    /// Base of the hand-written service fakes: every method answers with the same configured ResultArgs and records its name and its argument.
    /// </summary>
    public abstract class RecordingFake
    {
        /// <summary>Gets or sets the answer of every method.</summary>
        public ResultArgs Answer { get; set; } = new() { StatusCode = ErrorCodes.Success, StatusMessage = ErrorMessages.Success };

        /// <summary>Gets the names of the methods called, in order.</summary>
        public List<string> Calls { get; } = [];

        /// <summary>Gets the last argument received.</summary>
        public object? LastArgument { get; private set; }

        /// <summary>Records a call and answers the configured result.</summary>
        /// <param name="name">The method name.</param>
        /// <param name="argument">The argument, or null.</param>
        /// <returns>The configured answer.</returns>
        protected Task<ResultArgs> Record(string name, object? argument = null)
        {
            Calls.Add(name);
            LastArgument = argument;
            return Task.FromResult(Answer);
        }
    }

    /// <summary>
    /// A hand-written fake of IAuthenticationService.
    /// </summary>
    public sealed class FakeAuthenticationService: RecordingFake, IAuthenticationService
    {
        /// <summary>Gets the access requests CheckFeatureAccessAsync received.</summary>
        public List<FeatureAccessRequest> CheckedRequests { get; } = [];

        /// <summary>Records GetSessionAsync.</summary>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> GetSessionAsync()
        {
            return Record(nameof(GetSessionAsync));
        }

        /// <summary>Records GetInstitutionsAsync.</summary>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> GetInstitutionsAsync()
        {
            return Record(nameof(GetInstitutionsAsync));
        }

        /// <summary>Records CheckFeatureAccessAsync.</summary>
        /// <param name="access">The access request.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> CheckFeatureAccessAsync(FeatureAccessRequest access)
        {
            CheckedRequests.Add(access);
            return Record(nameof(CheckFeatureAccessAsync), access);
        }

        /// <summary>Records SignInAsync.</summary>
        /// <param name="input">The body.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> SignInAsync(SignInDTO input)
        {
            return Record(nameof(SignInAsync), input);
        }

        /// <summary>Records SelectInstitutionAsync.</summary>
        /// <param name="input">The body.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> SelectInstitutionAsync(SelectInstitutionDTO input)
        {
            return Record(nameof(SelectInstitutionAsync), input);
        }

        /// <summary>Records StartSessionAsync.</summary>
        /// <param name="input">The account and institution.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> StartSessionAsync(SessionStartDTO input)
        {
            return Record(nameof(StartSessionAsync), input);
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

        /// <summary>Records SetPasswordAsync.</summary>
        /// <param name="input">The body.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> SetPasswordAsync(SetPasswordDTO input)
        {
            return Record(nameof(SetPasswordAsync), input);
        }
    }

    /// <summary>
    /// A hand-written fake of ICfrLaunchService.
    /// </summary>
    public sealed class FakeCfrLaunchService: RecordingFake, ICfrLaunchService
    {
        /// <summary>Records AuthenticateLaunchAsync.</summary>
        /// <param name="input">The body.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> AuthenticateLaunchAsync(CfrLaunchDTO input)
        {
            return Record(nameof(AuthenticateLaunchAsync), input);
        }
    }

    /// <summary>
    /// A hand-written fake of IProfileService.
    /// </summary>
    public sealed class FakeProfileService: RecordingFake, IProfileService
    {
        /// <summary>Records GetProfileAsync.</summary>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> GetProfileAsync()
        {
            return Record(nameof(GetProfileAsync));
        }

        /// <summary>Records UpdateProfileAsync.</summary>
        /// <param name="input">The body.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> UpdateProfileAsync(ProfileDTO input)
        {
            return Record(nameof(UpdateProfileAsync), input);
        }
    }

    /// <summary>
    /// A hand-written fake of IMenuService.
    /// </summary>
    public sealed class FakeMenuService: RecordingFake, IMenuService
    {
        /// <summary>Records GetMenuAsync.</summary>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> GetMenuAsync()
        {
            return Record(nameof(GetMenuAsync));
        }
    }
}
