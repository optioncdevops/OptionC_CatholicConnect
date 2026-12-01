namespace CatholicConnect.Donor.API.Tests.Security
{
    /// <summary>
    /// Security tests of the payment controllers (phase 3 and the phase 9 rework, contract v3). GivingController and PaymentMethodController need
    /// a token and only the Donor role, PaymentSettingsController and the Void / Refund of PaymentController only the Admin role
    /// (DonorRoleAccessFilter with the real AuthenticationService: anonymous 401, another role 403). The webhook is anonymous, so the real
    /// PaymentService refuses a wrong path key (404) and an update whose Custom1 is not the organisation's OrgKey (403) and never applies them.
    /// </summary>
    public class PaymentSecurityTests
    {
        private const string PathKey = "webhook-path-key-of-at-least-32-characters";

        /// <summary>Runs DonorRoleAccessFilter for the role attribute of a controller or action as the given user.</summary>
        /// <param name="attribute">The DonorRoleAccessAttribute of the endpoint.</param>
        /// <param name="user">The signed-in user.</param>
        /// <returns>Whether the action ran and the refusal.</returns>
        private static async Task<(bool Ran, ObjectResult? Refusal)> Run(DonorRoleAccessAttribute attribute, UserContextData user)
        {
            var service = new AuthenticationService(new FakeAccessRepository(true), new FakeTokenGenerator(), new FakeCfrLaunchClient(), new FakeCfrLaunchRouter(), user, NullLogger<AuthenticationService>.Instance);
            var action = new ActionContext(new DefaultHttpContext(), new RouteData(), new ActionDescriptor { EndpointMetadata = [attribute] });
            var context = new ActionExecutingContext(action, [], new Dictionary<string, object?>(), new object());
            bool ran = false;

            await new DonorRoleAccessFilter(service).OnActionExecutionAsync(context, () =>
            {
                ran = true;
                return Task.FromResult<ActionExecutedContext>(null!);
            });

            return (ran, context.Result as ObjectResult);
        }

        /// <summary>A user of the given role.</summary>
        /// <param name="role">The role.</param>
        /// <returns>The user.</returns>
        private static UserContextData As(DonorRole role)
        {
            return new UserContextData { UserId = 7, OrganizationId = role == DonorRole.SuperAdmin ? 0 : 1047, RoleId = (int)role };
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

        /// <summary>Only the webhook of PaymentController is anonymous; PaymentSettings and PaymentMethod have no anonymous action.</summary>
        [Fact]
        public void Payment_OnlyTheWebhookIsAnonymous()
        {
            Assert.Equal([nameof(PaymentController.Webhook)], typeof(PaymentController).GetMethods(BindingFlags.Public | BindingFlags.Instance | BindingFlags.DeclaredOnly).Where(method => method.GetCustomAttribute<AllowAnonymousAttribute>() is not null).Select(method => method.Name));
            Assert.DoesNotContain(typeof(PaymentSettingsController).GetMethods(BindingFlags.Public | BindingFlags.Instance | BindingFlags.DeclaredOnly), method => method.GetCustomAttribute<AllowAnonymousAttribute>() is not null);
            Assert.DoesNotContain(typeof(PaymentMethodController).GetMethods(BindingFlags.Public | BindingFlags.Instance | BindingFlags.DeclaredOnly), method => method.GetCustomAttribute<AllowAnonymousAttribute>() is not null);
        }

        /// <summary>An anonymous call of Make Donation, a saved method, the Payment Settings or a refund is refused with 401.</summary>
        [Fact]
        public async Task Anonymous_IsRefusedWith401()
        {
            var attributes = new[] { typeof(GivingController).GetCustomAttribute<DonorRoleAccessAttribute>()!, typeof(PaymentMethodController).GetCustomAttribute<DonorRoleAccessAttribute>()!, typeof(PaymentSettingsController).GetCustomAttribute<DonorRoleAccessAttribute>()!, typeof(PaymentController).GetMethod(nameof(PaymentController.Refund))!.GetCustomAttribute<DonorRoleAccessAttribute>()! };

            foreach (var attribute in attributes)
            {
                var (ran, refusal) = await Run(attribute, new UserContextData());
                Assert.False(ran);
                Assert.Equal(StatusCodes.Status401Unauthorized, Assert.IsType<ObjectResult>(refusal).StatusCode);
            }
        }

        /// <summary>Make Donation and the saved methods run for a Donor only; the SuperAdmin and an Admin are refused with 403.</summary>
        /// <param name="role">The role.</param>
        /// <param name="runs">Whether the action runs.</param>
        [Theory]
        [InlineData(DonorRole.SuperAdmin, false)]
        [InlineData(DonorRole.Admin, false)]
        [InlineData(DonorRole.Donor, true)]
        public async Task DonorEndpoints_Role_IsCheckedOnTheServer(DonorRole role, bool runs)
        {
            var (givingRan, _) = await Run(typeof(GivingController).GetCustomAttribute<DonorRoleAccessAttribute>()!, As(role));
            var (methodsRan, methodsRefusal) = await Run(typeof(PaymentMethodController).GetCustomAttribute<DonorRoleAccessAttribute>()!, As(role));

            Assert.Equal((runs, runs), (givingRan, methodsRan));
            Assert.Equal(runs ? null : StatusCodes.Status403Forbidden, methodsRefusal?.StatusCode);
        }

        /// <summary>The Payment Settings, the void and the refund run for an Admin only; a Donor and the SuperAdmin are refused with 403.</summary>
        /// <param name="role">The role.</param>
        /// <param name="runs">Whether the action runs.</param>
        [Theory]
        [InlineData(DonorRole.SuperAdmin, false)]
        [InlineData(DonorRole.Admin, true)]
        [InlineData(DonorRole.Donor, false)]
        public async Task AdminEndpoints_Role_IsCheckedOnTheServer(DonorRole role, bool runs)
        {
            var (settingsRan, _) = await Run(typeof(PaymentSettingsController).GetCustomAttribute<DonorRoleAccessAttribute>()!, As(role));
            var (voidRan, voidRefusal) = await Run(typeof(PaymentController).GetMethod(nameof(PaymentController.Void))!.GetCustomAttribute<DonorRoleAccessAttribute>()!, As(role));

            Assert.Equal((runs, runs), (settingsRan, voidRan));
            Assert.Equal(runs ? null : StatusCodes.Status403Forbidden, voidRefusal?.StatusCode);
        }

        /// <summary>The void / refund state is Admin only: a Donor is refused with 403.</summary>
        [Fact]
        public async Task GetReversal_IsAdminOnly()
        {
            var (ran, refusal) = await Run(typeof(PaymentController).GetMethod(nameof(PaymentController.GetReversal))!.GetCustomAttribute<DonorRoleAccessAttribute>()!, As(DonorRole.Donor));

            Assert.False(ran);
            Assert.Equal(StatusCodes.Status403Forbidden, refusal?.StatusCode);
        }

        /// <summary>The real PaymentService refuses a webhook on a wrong path (404) or with another OrgKey (403), and applies neither.</summary>
        [Fact]
        public async Task Webhook_WrongPathOrKey_IsRefusedAndNotApplied()
        {
            var payments = new WebhookPaymentRepository();
            var providers = new WebhookProviderRepository();
            var service = new PaymentService(payments, providers, new StubPaymentGateway(Options.Create(new PaymentGatewaySetting())), Options.Create(new PaymentGatewaySetting { WebhookPathKey = PathKey }), Options.Create(new MattMoneySetting { OrgKeyEncryptionKey = new string('k', 40) }), NullLogger<PaymentService>.Instance);
            var controller = new PaymentController(service) { ControllerContext = new ControllerContext { HttpContext = new DefaultHttpContext() } };

            var wrongPath = await controller.Webhook("not-the-key", JsonDocument.Parse("{\"TransRefID\":1,\"Custom1\":\"ORG-KEY\",\"Transaction_Type\":3}").RootElement);
            var wrongKey = await controller.Webhook(PathKey, JsonDocument.Parse("{\"TransRefID\":1,\"Custom1\":\"FORGED\",\"Transaction_Type\":3}").RootElement);
            var accepted = await controller.Webhook(PathKey, JsonDocument.Parse("{\"TransRefID\":1,\"Custom1\":\"ORG-KEY\",\"Transaction_Type\":3}").RootElement);

            Assert.Equal(StatusCodes.Status404NotFound, Controllers.ActionResults.StatusOf(wrongPath));
            Assert.Equal(StatusCodes.Status403Forbidden, Controllers.ActionResults.StatusOf(wrongKey));
            Assert.Equal(StatusCodes.Status200OK, Controllers.ActionResults.StatusOf(accepted));
            Assert.Equal(1, payments.Applied);
        }
    }

    /// <summary>
    /// IPaymentRepository of the webhook security test: every reference is donation 501 of organisation 1040; counts the applied updates.
    /// </summary>
    public sealed class WebhookPaymentRepository: IPaymentRepository
    {
        /// <summary>Gets the number of webhook updates applied.</summary>
        public int Applied { get; private set; }

        /// <summary>Answers donation 501 of organisation 1040.</summary>
        /// <param name="reference">Ignored.</param>
        /// <returns>The payment.</returns>
        public Task<PaymentReferenceResult?> FindByReferenceAsync(string reference)
        {
            return Task.FromResult<PaymentReferenceResult?>(new PaymentReferenceResult { DonationId = 501, OrganizationId = 1040 });
        }

        /// <summary>Counts the update and answers Done.</summary>
        /// <param name="input">The update.</param>
        /// <returns>Done.</returns>
        public Task<PaymentApplyResult> ApplyWebhookAsync(PaymentStatusDTO input)
        {
            ArgumentNullException.ThrowIfNull(input);
            Applied++;
            return Task.FromResult(new PaymentApplyResult { Outcome = 1, DonationId = 501, PaymentStatusId = input.PaymentStatusId });
        }

        /// <summary>Not used.</summary>
        /// <param name="key">Ignored.</param>
        /// <returns>Never.</returns>
        public Task<PaymentReversalSourceResult?> GetReversalSourceAsync(PaymentReversalKeyDTO key)
        {
            throw new NotSupportedException(nameof(GetReversalSourceAsync));
        }

        /// <summary>Not used.</summary>
        /// <param name="input">Ignored.</param>
        /// <returns>Never.</returns>
        public Task<PaymentApplyResult> ApplyResultAsync(PaymentApplyDTO input)
        {
            throw new NotSupportedException(nameof(ApplyResultAsync));
        }

        /// <summary>Not used.</summary>
        /// <param name="query">Ignored.</param>
        /// <returns>Never.</returns>
        public Task<List<DueInstalmentResult>> ClaimDueInstalmentsAsync(RecurringChargeQueryDTO query)
        {
            throw new NotSupportedException(nameof(ClaimDueInstalmentsAsync));
        }

        /// <summary>Not used.</summary>
        /// <param name="input">Ignored.</param>
        /// <returns>Never.</returns>
        public Task<PaymentReversalResult> ClaimReversalAsync(PaymentReversalClaimDTO input)
        {
            throw new NotSupportedException(nameof(ClaimReversalAsync));
        }

        /// <summary>Not used.</summary>
        /// <param name="input">Ignored.</param>
        /// <returns>Never.</returns>
        public Task<PaymentReversalResult> RecordReversalAsync(PaymentReversalSaveDTO input)
        {
            throw new NotSupportedException(nameof(RecordReversalAsync));
        }
    }

    /// <summary>
    /// IPaymentProviderRepository of the webhook security test: organisation 1040 has the OrgKey "ORG-KEY".
    /// </summary>
    public sealed class WebhookProviderRepository: IPaymentProviderRepository
    {
        /// <summary>Answers the key "ORG-KEY".</summary>
        /// <param name="query">The query.</param>
        /// <returns>The key.</returns>
        public Task<PaymentOrganizationKeyResult?> GetOrganizationKeyAsync(PaymentOrganizationKeyQueryDTO query)
        {
            ArgumentNullException.ThrowIfNull(query);
            return Task.FromResult<PaymentOrganizationKeyResult?>(new PaymentOrganizationKeyResult { OrganizationId = query.OrganizationId, OrgKey = "ORG-KEY", IsActive = true });
        }

        /// <summary>Not used.</summary>
        /// <returns>Never.</returns>
        public Task<PaymentSettingsResult?> GetSettingsAsync()
        {
            throw new NotSupportedException(nameof(GetSettingsAsync));
        }

        /// <summary>Not used.</summary>
        /// <param name="input">Ignored.</param>
        /// <returns>Never.</returns>
        public Task<PaymentOrganizationSettingsResult> SaveSettingsAsync(PaymentSettingsSaveDTO input)
        {
            throw new NotSupportedException(nameof(SaveSettingsAsync));
        }
    }
}
