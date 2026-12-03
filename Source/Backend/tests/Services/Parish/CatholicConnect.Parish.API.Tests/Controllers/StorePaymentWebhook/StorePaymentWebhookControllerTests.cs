namespace CatholicConnect.Parish.API.Tests.Controllers.StorePaymentWebhook
{
    /// <summary>
    /// Tests for <see cref="StorePaymentWebhookController"/>: it is anonymous on purpose, rate limited, takes the key from the query and the body from JSON, limits the body and calls its service once.
    /// </summary>
    public class StorePaymentWebhookControllerTests
    {
        /// <summary>The webhook controller is anonymous, rate limited, has no feature right and a size-limited POST action.</summary>
        [Fact]
        public void Webhook_IsAnonymousRateLimitedAndSizeLimited()
        {
            var controller = typeof(StorePaymentWebhookController);
            string action = nameof(StorePaymentWebhookController.Webhook);

            Assert.NotNull(controller.GetCustomAttribute<AllowAnonymousAttribute>());
            Assert.Null(controller.GetCustomAttribute<AuthorizeAttribute>());
            Assert.Null(controller.GetCustomAttribute<FeatureAccessAttribute>());
            Assert.Equal(PublicRateLimit.CallbackPolicyName, controller.GetCustomAttribute<EnableRateLimitingAttribute>()!.PolicyName);
            Assert.Equal(ApiActionName.Parish.Webhook, Assert.Single(ActionResults.AttributesOf<ActionNameAttribute>(controller, action)).Name);
            Assert.Single(ActionResults.AttributesOf<HttpPostAttribute>(controller, action));
            Assert.Single(ActionResults.AttributesOf<RequestSizeLimitAttribute>(controller, action));
            var parameters = controller.GetMethod(action)!.GetParameters();
            Assert.NotNull(parameters[0].GetCustomAttribute<FromQueryAttribute>());
            Assert.NotNull(parameters[1].GetCustomAttribute<FromBodyAttribute>());
        }

        /// <summary>The webhook passes the key to its service once and maps the status with the envelope unchanged.</summary>
        /// <param name="statusCode">The status of the service answer.</param>
        /// <returns>A task.</returns>
        [Theory]
        [InlineData(ErrorCodes.Success)]
        [InlineData(ErrorCodes.NotFound)]
        [InlineData(ErrorCodes.Forbidden)]
        [InlineData(StatusCodes.Status503ServiceUnavailable)]
        public async Task Webhook_CallsTheServiceOnce(int statusCode)
        {
            var service = new FakeStorePaymentWebhookService { Answer = new ResultArgs { StatusCode = statusCode, StatusMessage = "Any Message." } };
            var controller = new StorePaymentWebhookController(service) { ControllerContext = new ControllerContext { HttpContext = new DefaultHttpContext() } };

            var result = await controller.Webhook("the-key", JsonDocument.Parse("{}").RootElement);

            Assert.Equal("the-key", Assert.Single(service.Keys));
            Assert.Equal(statusCode, ActionResults.StatusOf(result));
        }
    }
}
