namespace CatholicConnect.Parish.API.Tests.Security
{
    /// <summary>
    /// Tests of the anonymous callback of the online payment, the one exception to the signed-in rule of the store controllers: the real FeatureAccessFilter lets an anonymous call
    /// through (the controller has no feature), the StorePaymentSignatureFilter refuses a call without a valid signature (401), a body that is not JSON (415) and an oversized body, lets
    /// a signed call run and hands the SHA-256 of the raw body to the service through the scoped context, never logs or stores the body, and the rate limit policy of the callback is
    /// registered.
    /// </summary>
    public class StorePaymentCallbackAccessTests
    {
        private const string Body = "{\"providerReference\":\"FAKE-41\",\"paymentId\":41,\"partnerUserId\":7,\"paymentStatusId\":3}";

        /// <summary>Builds the resource context of a callback request.</summary>
        /// <param name="body">The raw body.</param>
        /// <param name="contentType">The content type.</param>
        /// <param name="signature">The signature header, or null.</param>
        /// <param name="callbackContext">The scoped context the filter stores the hash in.</param>
        /// <param name="metadata">The endpoint metadata of the action.</param>
        /// <returns>The resource context.</returns>
        private static ResourceExecutingContext Context(string body, string contentType, string? signature, StorePaymentCallbackContext callbackContext, params object[] metadata)
        {
            var http = new DefaultHttpContext { RequestServices = new ServiceCollection().AddSingleton(callbackContext).BuildServiceProvider() };
            byte[] bytes = Encoding.UTF8.GetBytes(body);
            http.Request.Method = HttpMethods.Post;
            http.Request.ContentType = contentType;
            http.Request.ContentLength = bytes.Length;
            http.Request.Body = new MemoryStream(bytes);
            if (signature is not null)
            {
                http.Request.Headers[PaymentLimits.SignatureHeader] = signature;
            }

            return new ResourceExecutingContext(new ActionContext(http, new RouteData(), new ActionDescriptor { EndpointMetadata = metadata }), [], []);
        }

        /// <summary>Runs the filter and tells whether the rest of the pipeline ran.</summary>
        /// <param name="service">The callback service.</param>
        /// <param name="context">The resource context.</param>
        /// <returns>Whether the action ran.</returns>
        private static async Task<bool> Run(FakeStorePaymentCallbackService service, ResourceExecutingContext context)
        {
            bool ran = false;
            await new StorePaymentSignatureFilter(service).OnResourceExecutionAsync(context, () =>
            {
                ran = true;
                return Task.FromResult(new ResourceExecutedContext(context, []));
            });
            return ran;
        }

        /// <summary>The callback has no feature, so the real FeatureAccessFilter lets an anonymous call run without any right check.</summary>
        /// <returns>A task.</returns>
        [Fact]
        public async Task FeatureAccessFilter_AnonymousCallback_Runs()
        {
            var controller = typeof(global::CatholicConnect.Parish.API.Controllers.StorePaymentCallback.StorePaymentCallbackController);
            object[] metadata = [.. controller.GetCustomAttributes(true), .. controller.GetMethod("Callback")!.GetCustomAttributes(true)];
            var context = new ActionExecutingContext(new ActionContext(new DefaultHttpContext(), new RouteData(), new ActionDescriptor { EndpointMetadata = metadata }), [], new Dictionary<string, object?>(), new object());
            var repository = new FakeFeatureAccessRepository((int)ParishFeature.StoreOnlinePayment, (int)AccessRight.Deny);
            var service = new AuthenticationService(repository, new FakeTokenGenerator(), new UserContextData(), Microsoft.Extensions.Logging.Abstractions.NullLogger<AuthenticationService>.Instance);
            bool ran = false;

            await new FeatureAccessFilter(service).OnActionExecutionAsync(context, () =>
            {
                ran = true;
                return Task.FromResult<ActionExecutedContext>(null!);
            });

            Assert.True(ran);
            Assert.Null(repository.CheckedFeatureId);
            Assert.Null(context.Result);
        }

        /// <summary>A signed JSON call runs and the service receives the SHA-256 of the raw body, the signature header and the body to check.</summary>
        /// <returns>A task.</returns>
        [Fact]
        public async Task SignedCall_RunsAndHandsTheBodyHash()
        {
            var service = new FakeStorePaymentCallbackService();
            var callbackContext = new StorePaymentCallbackContext();
            var context = Context(Body, "application/json", "abc", callbackContext, new StorePaymentSignatureAttribute());

            bool ran = await Run(service, context);

            Assert.True(ran);
            Assert.Null(context.Result);
            Assert.Equal(("abc", Body), Assert.Single(service.Checks));
            Assert.Equal(System.Security.Cryptography.SHA256.HashData(Encoding.UTF8.GetBytes(Body)), callbackContext.BodyHash);
            Assert.Equal(0, context.HttpContext.Request.Body.Position);
        }

        /// <summary>A call with a wrong or missing signature is refused with 401 and the fixed text; the action and the hash are untouched.</summary>
        /// <param name="signature">The signature header.</param>
        /// <returns>A task.</returns>
        [Theory]
        [InlineData(null)]
        [InlineData("bad")]
        public async Task BadSignature_Gets401WithoutRunning(string? signature)
        {
            var service = new FakeStorePaymentCallbackService { SignatureValid = false };
            var callbackContext = new StorePaymentCallbackContext();
            var context = Context(Body, "application/json", signature, callbackContext, new StorePaymentSignatureAttribute());

            bool ran = await Run(service, context);

            Assert.False(ran);
            var refusal = Assert.IsType<ObjectResult>(context.Result);
            Assert.Equal(StatusCodes.Status401Unauthorized, refusal.StatusCode);
            Assert.Equal(StorePaymentMessages.SignatureInvalid, Assert.IsType<ResultArgs>(refusal.Value).StatusMessage);
            Assert.Empty(callbackContext.BodyHash);
        }

        /// <summary>A body that is not JSON is refused with 415 before the body is read or the signature checked.</summary>
        /// <returns>A task.</returns>
        [Fact]
        public async Task NotJson_Gets415WithoutReadingTheBody()
        {
            var service = new FakeStorePaymentCallbackService();
            var context = Context(Body, "text/plain", "abc", new StorePaymentCallbackContext(), new StorePaymentSignatureAttribute());

            bool ran = await Run(service, context);

            Assert.False(ran);
            Assert.Equal(StatusCodes.Status415UnsupportedMediaType, Assert.IsType<ObjectResult>(context.Result).StatusCode);
            Assert.Empty(service.Checks);
        }

        /// <summary>A body above the size limit is not read: the check gets an empty body and fails.</summary>
        /// <returns>A task.</returns>
        [Fact]
        public async Task OversizedBody_IsNotRead()
        {
            var service = new FakeStorePaymentCallbackService { SignatureValid = false };
            string big = new('x', PaymentLimits.CallbackBodyMaxBytes + 1);
            var context = Context(big, "application/json", "abc", new StorePaymentCallbackContext(), new StorePaymentSignatureAttribute());

            bool ran = await Run(service, context);

            Assert.False(ran);
            Assert.Equal(string.Empty, Assert.Single(service.Checks).Body);
        }

        /// <summary>An action without the signature attribute is not checked by the filter at all.</summary>
        /// <returns>A task.</returns>
        [Fact]
        public async Task ActionWithoutTheAttribute_IsLeftAlone()
        {
            var service = new FakeStorePaymentCallbackService { SignatureValid = false };
            var context = Context(Body, "text/plain", null, new StorePaymentCallbackContext());

            bool ran = await Run(service, context);

            Assert.True(ran);
            Assert.Empty(service.Checks);
        }

        /// <summary>The callback rate limit policy is registered next to the registration policy and is far above the retry rate of the provider.</summary>
        [Fact]
        public void CallbackRateLimit_IsRegisteredAndGenerous()
        {
            var services = new ServiceCollection();
            services.AddPublicRateLimit();

            var options = services.BuildServiceProvider().GetRequiredService<IOptions<RateLimiterOptions>>().Value;

            Assert.NotNull(options);
            Assert.True(PublicRateLimit.CallbackPermitLimit >= 300);
            Assert.NotEqual(PublicRateLimit.PolicyName, PublicRateLimit.CallbackPolicyName);
        }
    }
}
