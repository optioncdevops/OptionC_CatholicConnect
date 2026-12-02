namespace CatholicConnect.ParishAcutis.API.Tests.Security
{
    /// <summary>
    /// Hand-written fake of IAuthenticationRepository that answers one access right, so the real AuthenticationService and the real
    /// FeatureAccessFilter can be run against the metadata of the real controllers.
    /// </summary>
    public sealed class FakeAccessRepository(int accessRight): IAuthenticationRepository
    {
        /// <summary>Not used by the access check.</summary>
        /// <param name="email">The e-mail.</param>
        /// <param name="password">The password.</param>
        /// <returns>Nothing: this fake does not support the call.</returns>
        public Task<AccountLookupResult> GetAccountByEmailAsync(string email, string password)
        {
            throw new NotSupportedException();
        }

        /// <summary>Not used by the access check.</summary>
        /// <returns>Nothing: this fake does not support the call.</returns>
        public Task<AccountLookupResult> GetAccountByIdAsync()
        {
            throw new NotSupportedException();
        }

        /// <summary>Not used by the access check.</summary>
        /// <returns>Nothing: this fake does not support the call.</returns>
        public Task<UserProfileResult?> GetProfileAsync()
        {
            throw new NotSupportedException();
        }

        /// <summary>Answers the configured access right.</summary>
        /// <param name="featureId">The feature asked for.</param>
        /// <returns>The access right.</returns>
        public Task<int> GetAccessRightAsync(int featureId)
        {
            return Task.FromResult(accessRight);
        }

        /// <summary>Not used by the access check.</summary>
        /// <param name="input">The current and the new password.</param>
        /// <returns>Nothing: this fake does not support the call.</returns>
        public Task<int> ChangePasswordAsync(ChangePasswordDTO input)
        {
            throw new NotSupportedException();
        }

        /// <summary>Not supported by this fake.</summary>
        /// <param name="userId">The user.</param>
        /// <param name="client">The client.</param>
        /// <returns>Nothing: this fake does not support the call.</returns>
        public Task<int> RecordLoginAsync(int userId, SignInClientDTO? client)
        {
            throw new NotSupportedException();
        }
    }

    /// <summary>
    /// End-to-end tests of the server-side rights of the user administration: the real FeatureAccessFilter and AuthenticationService run against
    /// the attributes of the real UserController and LookupController actions. A role without the UserDetails right gets 403, Read Only can read
    /// but not write, Read/Write can do everything, and a request without a user gets 401 (closes phase 0 case API-28 at unit level).
    /// </summary>
    public class UserAccessTests
    {
        private static readonly string[] _readActions = [nameof(UserController.GetUsers), nameof(UserController.GetUser), nameof(UserController.GetRoles), nameof(UserController.GetPhoto)];
        private static readonly string[] _writeActions = [nameof(UserController.SaveUser), nameof(UserController.UpdateUser), nameof(UserController.UpdateUserStatus), nameof(UserController.ResetUserPassword), nameof(UserController.DeleteUser)];

        /// <summary>Gets every read action of the UserController.</summary>
        public static TheoryData<string> ReadActions { get; } = [.. _readActions];

        /// <summary>Gets every write action of the UserController.</summary>
        public static TheoryData<string> WriteActions { get; } = [.. _writeActions];

        private static async Task<(bool Ran, ObjectResult? Refusal)> Run(Type controller, string action, int accessRight, int userId = 7)
        {
            var method = controller.GetMethod(action)!;
            object[] metadata = [.. controller.GetCustomAttributes(true), .. method.GetCustomAttributes(true)];
            var http = new DefaultHttpContext();
            http.Request.Method = method.GetCustomAttributes(true).Any(attribute => attribute is HttpGetAttribute) ? HttpMethods.Get : method.GetCustomAttributes(true).Any(attribute => attribute is HttpPutAttribute) ? HttpMethods.Put : method.GetCustomAttributes(true).Any(attribute => attribute is HttpDeleteAttribute) ? HttpMethods.Delete : HttpMethods.Post;
            var context = new ActionExecutingContext(new ActionContext(http, new RouteData(), new ActionDescriptor { EndpointMetadata = metadata }), [], new Dictionary<string, object?>(), new object());
            var service = new AuthenticationService(new FakeAccessRepository(accessRight), new FakeTokenGenerator(), new UnusedFileHandlerService(), new UserContextData { UserId = userId, RoleId = 37 }, Microsoft.Extensions.Logging.Abstractions.NullLogger<AuthenticationService>.Instance);
            bool ran = false;

            await new FeatureAccessFilter(service).OnActionExecutionAsync(context, () =>
            {
                ran = true;
                return Task.FromResult<ActionExecutedContext>(null!);
            });

            return (ran, context.Result as ObjectResult);
        }

        [Theory]
        [MemberData(nameof(ReadActions))]
        [MemberData(nameof(WriteActions))]
        public async Task Action_RoleWithoutTheRight_Gets403AndTheActionDoesNotRun(string action)
        {
            var (ran, refusal) = await Run(typeof(UserController), action, (int)AccessRight.Deny);

            Assert.False(ran);
            Assert.Equal(StatusCodes.Status403Forbidden, refusal!.StatusCode);
            Assert.Equal(ErrorMessages.Forbidden, Assert.IsType<ResultArgs>(refusal.Value).StatusMessage);
        }

        [Theory]
        [MemberData(nameof(ReadActions))]
        public async Task ReadAction_ReadOnlyRole_Runs(string action)
        {
            var (ran, refusal) = await Run(typeof(UserController), action, (int)AccessRight.ReadOnly);

            Assert.True(ran);
            Assert.Null(refusal);
        }

        [Theory]
        [MemberData(nameof(WriteActions))]
        public async Task WriteAction_ReadOnlyRole_Gets403AndTheActionDoesNotRun(string action)
        {
            var (ran, refusal) = await Run(typeof(UserController), action, (int)AccessRight.ReadOnly);

            Assert.False(ran);
            Assert.Equal(StatusCodes.Status403Forbidden, refusal!.StatusCode);
        }

        [Theory]
        [MemberData(nameof(ReadActions))]
        [MemberData(nameof(WriteActions))]
        public async Task Action_ReadWriteRole_Runs(string action)
        {
            var (ran, refusal) = await Run(typeof(UserController), action, (int)AccessRight.ReadWrite);

            Assert.True(ran);
            Assert.Null(refusal);
        }

        [Theory]
        [MemberData(nameof(ReadActions))]
        [MemberData(nameof(WriteActions))]
        public async Task Action_NoUser_Gets401AndTheActionDoesNotRun(string action)
        {
            var (ran, refusal) = await Run(typeof(UserController), action, (int)AccessRight.ReadWrite, userId: 0);

            Assert.False(ran);
            Assert.Equal(StatusCodes.Status401Unauthorized, refusal!.StatusCode);
        }

        [Fact]
        public void UserController_EveryPublicActionIsCoveredByTheTests()
        {
            string[] actions = [.. typeof(UserController).GetMethods(BindingFlags.Public | BindingFlags.Instance | BindingFlags.DeclaredOnly).Select(method => method.Name)];

            Assert.Equal(_readActions.Concat(_writeActions).Order(), actions.Order());
        }

        [Fact]
        public void UserController_NoActionIsAnonymous()
        {
            foreach (string action in _readActions.Concat(_writeActions))
            {
                Assert.Empty(ActionResults.AttributesOf<AllowAnonymousAttribute>(typeof(UserController), action));
            }

            Assert.Null(typeof(UserController).GetCustomAttribute<AllowAnonymousAttribute>());
        }

        [Theory]
        [InlineData(nameof(LookupController.GetCountries))]
        [InlineData(nameof(LookupController.GetStates))]
        public async Task LookupAction_AnyRole_RunsBecauseItNeedsNoFeature(string action)
        {
            var (ran, refusal) = await Run(typeof(LookupController), action, (int)AccessRight.Deny);

            Assert.True(ran);
            Assert.Null(refusal);
        }
    }

    /// <summary>
    /// A token generator fake the access check never calls.
    /// </summary>
    public sealed class FakeTokenGenerator: IJwtTokenGenerator
    {
        /// <summary>Not used by the access check.</summary>
        /// <param name="account">The account.</param>
        /// <returns>Nothing: this fake does not support the call.</returns>
        public TokenResult CreateToken(AccountBaseResult account)
        {
            throw new NotSupportedException();
        }
    }
}
