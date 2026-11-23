namespace CatholicConnect.Donor.API.Tests.Security
{
    /// <summary>
    /// Security tests of the phase 3 controllers. GivingController needs a token and only the Donor role (DonorRoleAccessFilter with the real
    /// AuthenticationService: anonymous 401, SuperAdmin and Admin 403, Donor runs). PaymentController is anonymous but signed:
    /// PaymentSignatureFilter with the real PaymentService and StubPaymentGateway refuses a missing, wrong or unconfigured signature and a body
    /// above the limit with 401 before the action, lets a valid HMAC-SHA256 signature through with the body rewound for the model binder, and
    /// ignores actions without PaymentSignatureAttribute.
    /// </summary>
    public class PaymentSecurityTests
    {
        private const string Secret = "0123456789abcdef0123456789abcdef0123456789abcdef";

        private const string Body = /*lang=json,strict*/ "{\"providerReference\":\"STUB-1\",\"paymentStatusId\":3}";

        /// <summary>Runs DonorRoleAccessFilter for GivingController as the given user.</summary>
        /// <param name="user">The signed-in user.</param>
        /// <returns>Whether the action ran and the refusal.</returns>
        private static async Task<(bool Ran, ObjectResult? Refusal)> RunGiving(UserContextData user)
        {
            var service = new AuthenticationService(new FakeAccessRepository(true), new FakeTokenGenerator(), new FakeCfrLaunchClient(), new FakeCfrLaunchRouter(), user, NullLogger<AuthenticationService>.Instance);
            var action = new ActionContext(new DefaultHttpContext(), new RouteData(), new ActionDescriptor { EndpointMetadata = [typeof(GivingController).GetCustomAttribute<DonorRoleAccessAttribute>()!] });
            var context = new ActionExecutingContext(action, [], new Dictionary<string, object?>(), new object());
            bool ran = false;

            await new DonorRoleAccessFilter(service).OnActionExecutionAsync(context, () =>
            {
                ran = true;
                return Task.FromResult<ActionExecutedContext>(null!);
            });

            return (ran, context.Result as ObjectResult);
        }

        /// <summary>Runs PaymentSignatureFilter over a request with the given body and signature.</summary>
        /// <param name="secret">The configured callback secret.</param>
        /// <param name="signature">The signature header, or null.</param>
        /// <param name="signed">Whether the action carries PaymentSignatureAttribute.</param>
        /// <returns>Whether the action ran, the refusal and the request.</returns>
        private static async Task<(bool Ran, ObjectResult? Refusal, HttpRequest Request)> RunCallback(string secret, string? signature, bool signed)
        {
            var gateway = new StubPaymentGateway(Options.Create(new PaymentGatewaySetting { CallbackSecret = secret }));
            var service = new PaymentService(new UnusedPaymentRepository(), new UnusedPaymentProviderRepository(), gateway, NullLogger<PaymentService>.Instance);
            var http = new DefaultHttpContext();
            byte[] bytes = Encoding.UTF8.GetBytes(Body);
            http.Request.Body = new MemoryStream(bytes);
            http.Request.ContentLength = bytes.Length;
            if (signature is not null)
            {
                http.Request.Headers[PaymentLimits.SignatureHeader] = signature;
            }

            object[] metadata = signed ? [new PaymentSignatureAttribute()] : [];
            var action = new ActionContext(http, new RouteData(), new ActionDescriptor { EndpointMetadata = metadata });
            var context = new ResourceExecutingContext(action, [], []);
            bool ran = false;

            await new PaymentSignatureFilter(service).OnResourceExecutionAsync(context, () =>
            {
                ran = true;
                return Task.FromResult<ResourceExecutedContext>(null!);
            });

            return (ran, context.Result as ObjectResult, http.Request);
        }

        /// <summary>The HMAC-SHA256 of the body under a key, as lower-case hexadecimal text.</summary>
        /// <param name="key">The key.</param>
        /// <returns>The signature.</returns>
        private static string Sign(string key)
        {
            return Convert.ToHexString(HMACSHA256.HashData(Encoding.UTF8.GetBytes(key), Encoding.UTF8.GetBytes(Body))).ToLowerInvariant();
        }

        /// <summary>GivingController needs a token and only the Donor role, and no action is anonymous.</summary>
        [Fact]
        public void Giving_NeedsATokenAndOnlyTheDonorRole()
        {
            var controller = typeof(GivingController);

            Assert.NotNull(controller.GetCustomAttribute<AuthorizeAttribute>());
            Assert.Null(controller.GetCustomAttribute<AllowAnonymousAttribute>());
            Assert.Equal([DonorRole.Donor], controller.GetCustomAttribute<DonorRoleAccessAttribute>()!.Roles);
            Assert.DoesNotContain(controller.GetMethods(BindingFlags.Public | BindingFlags.Instance | BindingFlags.DeclaredOnly), method => method.GetCustomAttribute<AllowAnonymousAttribute>() is not null);
        }

        /// <summary>An anonymous call of Make Donation is refused with 401.</summary>
        [Fact]
        public async Task Giving_Anonymous_IsRefusedWith401()
        {
            var (ran, refusal) = await RunGiving(new UserContextData());

            Assert.False(ran);
            Assert.Equal(StatusCodes.Status401Unauthorized, Assert.IsType<ObjectResult>(refusal).StatusCode);
        }

        /// <summary>The SuperAdmin and an Admin are refused with 403; a Donor runs the action.</summary>
        /// <param name="role">The role.</param>
        /// <param name="runs">Whether the action runs.</param>
        [Theory]
        [InlineData(DonorRole.SuperAdmin, false)]
        [InlineData(DonorRole.Admin, false)]
        [InlineData(DonorRole.Donor, true)]
        public async Task Giving_Role_IsCheckedOnTheServer(DonorRole role, bool runs)
        {
            var (ran, refusal) = await RunGiving(new UserContextData { UserId = 7, OrganizationId = role == DonorRole.SuperAdmin ? 0 : 1047, RoleId = (int)role });

            Assert.Equal(runs, ran);
            Assert.Equal(runs ? null : StatusCodes.Status403Forbidden, refusal?.StatusCode);
        }

        /// <summary>A valid signature runs the action, and the body is rewound for the model binder.</summary>
        [Fact]
        public async Task Callback_ValidSignature_RunsTheActionWithTheBodyRewound()
        {
            var (ran, refusal, request) = await RunCallback(Secret, Sign(Secret), true);

            Assert.True(ran);
            Assert.Null(refusal);
            Assert.Equal(0, request.Body.Position);
            Assert.Equal(Body, await new StreamReader(request.Body).ReadToEndAsync());
        }

        /// <summary>A missing, wrong, malformed or other-key signature is refused with 401 "Invalid Signature." before the action.</summary>
        /// <param name="signature">The signature header.</param>
        [Theory]
        [InlineData(null)]
        [InlineData("")]
        [InlineData("not-a-signature")]
        [InlineData("00000000000000000000000000000000000000000000000000000000000000zz")]
        [InlineData("0000000000000000000000000000000000000000000000000000000000000000")]
        public async Task Callback_InvalidSignature_IsRefusedWith401(string? signature)
        {
            var (ran, refusal, _) = await RunCallback(Secret, signature, true);

            Assert.False(ran);
            var result = Assert.IsType<ObjectResult>(refusal);
            Assert.Equal(StatusCodes.Status401Unauthorized, result.StatusCode);
            Assert.Equal(DonorMessages.PaymentSignatureInvalid, Assert.IsType<ResultArgs>(result.Value).StatusMessage);
        }

        /// <summary>A signature made with another key is refused.</summary>
        [Fact]
        public async Task Callback_SignatureOfAnotherKey_IsRefusedWith401()
        {
            var (ran, refusal, _) = await RunCallback(Secret, Sign(Secret + "x"), true);

            Assert.False(ran);
            Assert.Equal(StatusCodes.Status401Unauthorized, Assert.IsType<ObjectResult>(refusal).StatusCode);
        }

        /// <summary>Without a configured secret (the committed settings) even a signature made with the empty key is refused.</summary>
        [Fact]
        public async Task Callback_NoSecretConfigured_RefusesEverySignature()
        {
            var (ran, refusal, _) = await RunCallback(string.Empty, Sign(string.Empty), true);
            var (ranShort, refusalShort, _) = await RunCallback("short", Sign("short"), true);

            Assert.False(ran);
            Assert.False(ranShort);
            Assert.Equal(StatusCodes.Status401Unauthorized, Assert.IsType<ObjectResult>(refusal).StatusCode);
            Assert.Equal(StatusCodes.Status401Unauthorized, Assert.IsType<ObjectResult>(refusalShort).StatusCode);
        }

        /// <summary>An action without PaymentSignatureAttribute is not checked.</summary>
        [Fact]
        public async Task Callback_UnmarkedAction_IsNotChecked()
        {
            var (ran, refusal, _) = await RunCallback(Secret, null, false);

            Assert.True(ran);
            Assert.Null(refusal);
        }

        /// <summary>A body above the limit is not read and fails the check.</summary>
        [Fact]
        public async Task Callback_BodyAboveTheLimit_IsRefusedWith401()
        {
            var gateway = new StubPaymentGateway(Options.Create(new PaymentGatewaySetting { CallbackSecret = Secret }));
            var http = new DefaultHttpContext();
            http.Request.Body = new MemoryStream(new byte[PaymentLimits.CallbackBodyMaxBytes + 1]);
            http.Request.ContentLength = PaymentLimits.CallbackBodyMaxBytes + 1;
            http.Request.Headers[PaymentLimits.SignatureHeader] = Sign(Secret);
            var context = new ResourceExecutingContext(new ActionContext(http, new RouteData(), new ActionDescriptor { EndpointMetadata = [new PaymentSignatureAttribute()] }), [], []);
            bool ran = false;

            await new PaymentSignatureFilter(new PaymentService(new UnusedPaymentRepository(), new UnusedPaymentProviderRepository(), gateway, NullLogger<PaymentService>.Instance)).OnResourceExecutionAsync(context, () =>
            {
                ran = true;
                return Task.FromResult<ResourceExecutedContext>(null!);
            });

            Assert.False(ran);
            Assert.Equal(StatusCodes.Status401Unauthorized, Assert.IsType<ObjectResult>(context.Result).StatusCode);
        }
    }

    /// <summary>
    /// IPaymentRepository for the signature tests: the signature check never touches the database, so every call fails the test.
    /// </summary>
    public sealed class UnusedPaymentRepository: IPaymentRepository
    {
        /// <summary>Not used by the signature check.</summary>
        /// <param name="input">Ignored.</param>
        /// <returns>Never returns.</returns>
        public Task<PaymentApplyResult> ApplyResultAsync(PaymentApplyDTO input)
        {
            throw new NotSupportedException(nameof(ApplyResultAsync));
        }

        /// <summary>Not used by the signature check.</summary>
        /// <param name="input">Ignored.</param>
        /// <returns>Never returns.</returns>
        public Task<PaymentApplyResult> RecordCallbackAsync(PaymentCallbackDTO input)
        {
            throw new NotSupportedException(nameof(RecordCallbackAsync));
        }

        /// <summary>Not used by the signature check.</summary>
        /// <param name="input">Ignored.</param>
        /// <returns>Never returns.</returns>
        public Task<PaymentApplyResult> RecordReturnAsync(PaymentReturnApplyDTO input)
        {
            throw new NotSupportedException(nameof(RecordReturnAsync));
        }

        /// <summary>Not used by the signature check.</summary>
        /// <param name="query">Ignored.</param>
        /// <returns>Never returns.</returns>
        public Task<List<DueInstalmentResult>> ClaimDueInstalmentsAsync(RecurringChargeQueryDTO query)
        {
            throw new NotSupportedException(nameof(ClaimDueInstalmentsAsync));
        }
    }

    /// <summary>
    /// IPaymentProviderRepository for the signature tests: the signature check never touches the database, so every call fails the test.
    /// </summary>
    public sealed class UnusedPaymentProviderRepository: IPaymentProviderRepository
    {
        /// <summary>Not used by the signature check.</summary>
        /// <param name="query">Ignored.</param>
        /// <returns>Never returns.</returns>
        public Task<PaymentOrganizationKeyResult?> GetOrganizationKeyAsync(PaymentOrganizationKeyQueryDTO query)
        {
            throw new NotSupportedException(nameof(GetOrganizationKeyAsync));
        }

        /// <summary>Not used by the signature check.</summary>
        /// <param name="organizationId">Ignored.</param>
        /// <returns>Never returns.</returns>
        public Task<PaymentRegistrationLookupResult> GetRegistrationAsync(int organizationId)
        {
            throw new NotSupportedException(nameof(GetRegistrationAsync));
        }

        /// <summary>Not used by the signature check.</summary>
        /// <param name="input">Ignored.</param>
        /// <returns>Never returns.</returns>
        public Task<PaymentOrganizationSettingsResult> SaveRegistrationAsync(PaymentRegistrationSaveDTO input)
        {
            throw new NotSupportedException(nameof(SaveRegistrationAsync));
        }

        /// <summary>Not used by the signature check.</summary>
        /// <param name="input">Ignored.</param>
        /// <returns>Never returns.</returns>
        public Task<PaymentOrganizationSettingsResult> ApplyOrganizationSettingsAsync(PaymentOrganizationSettingsDTO input)
        {
            throw new NotSupportedException(nameof(ApplyOrganizationSettingsAsync));
        }
    }
}
