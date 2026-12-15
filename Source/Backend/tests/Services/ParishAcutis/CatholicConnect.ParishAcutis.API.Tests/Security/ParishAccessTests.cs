namespace CatholicConnect.ParishAcutis.API.Tests.Security
{
    /// <summary>
    /// Hand-written fake of IAuthenticationRepository that answers one access right for every feature and records the feature it was asked about.
    /// </summary>
    public sealed class FakeFeatureRecordingRepository(int accessRight): IAuthenticationRepository
    {
        /// <summary>Gets the feature asked for by the last GetAccessRightAsync call.</summary>
        public int RequestedFeatureId { get; private set; }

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

        /// <summary>Records the feature and answers the configured access right.</summary>
        /// <param name="featureId">The feature asked for.</param>
        /// <returns>The access right.</returns>
        public Task<int> GetAccessRightAsync(int featureId)
        {
            RequestedFeatureId = featureId;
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
    /// End-to-end tests of the server-side rights of the parish administration: the real FeatureAccessFilter and AuthenticationService run against
    /// the attributes of the real ParishController actions. A role without the Parish right gets 403, Read Only can read but not write, Read/Write
    /// can do everything, and a request without a user gets 401 (phase 4 security cases at unit level).
    /// </summary>
    public class ParishAccessTests
    {
        private static readonly string[] _readActions = [nameof(ParishController.GetParishes), nameof(ParishController.GetParish), nameof(ParishController.GetParishOptions), nameof(ParishController.GetParishUsers), nameof(ParishController.GetLogo)];
        private static readonly string[] _writeActions = [nameof(ParishController.SaveParish), nameof(ParishController.UpdateParish), nameof(ParishController.DeleteParish), nameof(ParishController.CreateLoginTransfer), nameof(ParishController.CreateUserLoginTransfer)];

        /// <summary>Gets every read action of the ParishController.</summary>
        public static TheoryData<string> ReadActions { get; } = [.. _readActions];

        /// <summary>Gets every write action of the ParishController.</summary>
        public static TheoryData<string> WriteActions { get; } = [.. _writeActions];

        private static async Task<(bool Ran, ObjectResult? Refusal, int RequestedFeature)> Run(string action, int accessRight, int userId = 7)
        {
            var controller = typeof(ParishController);
            var method = controller.GetMethod(action)!;
            object[] metadata = [.. controller.GetCustomAttributes(true), .. method.GetCustomAttributes(true)];
            var http = new DefaultHttpContext();
            http.Request.Method = method.GetCustomAttributes(true).Any(attribute => attribute is HttpGetAttribute) ? HttpMethods.Get : method.GetCustomAttributes(true).Any(attribute => attribute is HttpPutAttribute) ? HttpMethods.Put : method.GetCustomAttributes(true).Any(attribute => attribute is HttpDeleteAttribute) ? HttpMethods.Delete : HttpMethods.Post;
            var context = new ActionExecutingContext(new ActionContext(http, new RouteData(), new ActionDescriptor { EndpointMetadata = metadata }), [], new Dictionary<string, object?>(), new object());
            var repository = new FakeFeatureRecordingRepository(accessRight);
            var service = new AuthenticationService(repository, new FakeTokenGenerator(), new UnusedFileHandlerService(), new UserContextData { UserId = userId, RoleId = 37 }, Microsoft.Extensions.Logging.Abstractions.NullLogger<AuthenticationService>.Instance);
            bool ran = false;

            await new FeatureAccessFilter(service).OnActionExecutionAsync(context, () =>
            {
                ran = true;
                return Task.FromResult<ActionExecutedContext>(null!);
            });

            return (ran, context.Result as ObjectResult, repository.RequestedFeatureId);
        }

        [Theory]
        [MemberData(nameof(ReadActions))]
        [MemberData(nameof(WriteActions))]
        public async Task Action_RoleWithoutTheRight_Gets403AndTheActionDoesNotRun(string action)
        {
            var (ran, refusal, _) = await Run(action, (int)AccessRight.Deny);

            Assert.False(ran);
            Assert.Equal(StatusCodes.Status403Forbidden, refusal!.StatusCode);
            Assert.Equal(ErrorMessages.Forbidden, Assert.IsType<ResultArgs>(refusal.Value).StatusMessage);
        }

        [Theory]
        [MemberData(nameof(ReadActions))]
        public async Task ReadAction_ReadOnlyRole_Runs(string action)
        {
            var (ran, refusal, _) = await Run(action, (int)AccessRight.ReadOnly);

            Assert.True(ran);
            Assert.Null(refusal);
        }

        [Theory]
        [MemberData(nameof(WriteActions))]
        public async Task WriteAction_ReadOnlyRole_Gets403AndTheActionDoesNotRun(string action)
        {
            var (ran, refusal, _) = await Run(action, (int)AccessRight.ReadOnly);

            Assert.False(ran);
            Assert.Equal(StatusCodes.Status403Forbidden, refusal!.StatusCode);
        }

        [Theory]
        [MemberData(nameof(ReadActions))]
        [MemberData(nameof(WriteActions))]
        public async Task Action_ReadWriteRole_Runs(string action)
        {
            var (ran, refusal, _) = await Run(action, (int)AccessRight.ReadWrite);

            Assert.True(ran);
            Assert.Null(refusal);
        }

        [Theory]
        [MemberData(nameof(ReadActions))]
        [MemberData(nameof(WriteActions))]
        public async Task Action_NoUser_Gets401AndTheActionDoesNotRun(string action)
        {
            var (ran, refusal, _) = await Run(action, (int)AccessRight.ReadWrite, userId: 0);

            Assert.False(ran);
            Assert.Equal(StatusCodes.Status401Unauthorized, refusal!.StatusCode);
        }

        [Theory]
        [MemberData(nameof(ReadActions))]
        [MemberData(nameof(WriteActions))]
        public async Task Action_ChecksTheParishFeatureNotTheDioceseFeature(string action)
        {
            var (_, _, feature) = await Run(action, (int)AccessRight.ReadWrite);

            Assert.Equal((int)ParishAcutisFeature.Parish, feature);
        }

        [Fact]
        public void ParishController_EveryPublicActionIsCoveredByTheTests()
        {
            string[] actions = [.. typeof(ParishController).GetMethods(BindingFlags.Public | BindingFlags.Instance | BindingFlags.DeclaredOnly).Select(method => method.Name)];

            Assert.Equal(_readActions.Concat(_writeActions).Order(), actions.Order());
        }

        [Fact]
        public void ParishController_NoActionIsAnonymous()
        {
            foreach (string action in _readActions.Concat(_writeActions))
            {
                Assert.Empty(ActionResults.AttributesOf<AllowAnonymousAttribute>(typeof(ParishController), action));
            }

            Assert.Null(typeof(ParishController).GetCustomAttribute<AllowAnonymousAttribute>());
        }
    }
}
