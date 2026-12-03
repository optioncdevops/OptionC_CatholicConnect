namespace CatholicConnect.Parish.API.Tests.Controllers.StorePaymentCallback
{
    /// <summary>
    /// Tests for <see cref="StorePaymentCallbackController"/> and the member payment actions of <see cref="StoreShopController"/>: the callback is the one anonymous endpoint (explicit
    /// AllowAnonymous), carries the signature attribute and the rate limit policy, binds a JSON body and calls its service once; the member actions need the shopping right (124)
    /// by verb, bind the right parts and call their service once.
    /// </summary>
    public class StorePaymentCallbackControllerTests
    {
        /// <summary>The callback controller is anonymous on purpose, signature-guarded and rate limited, and has no feature right and no token requirement.</summary>
        [Fact]
        public void Callback_IsAnonymousSignedAndRateLimited()
        {
            var controller = typeof(StorePaymentCallbackController);

            Assert.NotNull(controller.GetCustomAttribute<AllowAnonymousAttribute>());
            Assert.NotNull(controller.GetCustomAttribute<StorePaymentSignatureAttribute>());
            Assert.Null(controller.GetCustomAttribute<AuthorizeAttribute>());
            Assert.Null(controller.GetCustomAttribute<FeatureAccessAttribute>());
            Assert.Equal(PublicRateLimit.CallbackPolicyName, controller.GetCustomAttribute<EnableRateLimitingAttribute>()!.PolicyName);
            Assert.Equal(ApiActionName.Parish.Callback, Assert.Single(ActionResults.AttributesOf<ActionNameAttribute>(controller, nameof(StorePaymentCallbackController.Callback))).Name);
            Assert.Single(ActionResults.AttributesOf<HttpPostAttribute>(controller, nameof(StorePaymentCallbackController.Callback)));
            Assert.NotNull(controller.GetMethod(nameof(StorePaymentCallbackController.Callback))!.GetParameters().Single().GetCustomAttribute<FromBodyAttribute>());
        }

        /// <summary>The callback and the MattMoney webhook are the only controllers of the Parish API with an anonymous payment path: no other store controller allows anonymous callers.</summary>
        [Fact]
        public void NoOtherStoreController_IsAnonymous()
        {
            var controllers = typeof(StorePaymentCallbackController).Assembly.GetTypes().Where(type => type.IsClass && type.Name.StartsWith("Store", StringComparison.Ordinal) && type.Name.EndsWith("Controller", StringComparison.Ordinal) && type != typeof(StorePaymentCallbackController) && type != typeof(StorePaymentWebhookController));

            Assert.All(controllers, controller =>
            {
                Assert.Null(controller.GetCustomAttribute<AllowAnonymousAttribute>());
                Assert.NotNull(controller.GetCustomAttribute<AuthorizeAttribute>());
            });
        }

        /// <summary>The callback passes the body to its service once and maps the status with the envelope unchanged.</summary>
        /// <param name="statusCode">The status of the service answer.</param>
        /// <returns>A task.</returns>
        [Theory]
        [InlineData(ErrorCodes.Success)]
        [InlineData(ErrorCodes.BadRequest)]
        [InlineData(ErrorCodes.NotFound)]
        [InlineData(ErrorCodes.Conflict)]
        [InlineData(ErrorCodes.UnprocessableEntity)]
        [InlineData(ErrorCodes.InternalServerError)]
        public async Task Callback_PassesTheBodyAndMapsTheStatus(int statusCode)
        {
            var service = new FakeStorePaymentCallbackService { Answer = new ResultArgs { StatusCode = statusCode, StatusMessage = "Any Message." } };
            var controller = new StorePaymentCallbackController(service) { ControllerContext = new ControllerContext { HttpContext = new DefaultHttpContext() } };
            var body = new StorePaymentCallbackDTO { ProviderReference = "R", PaymentId = 41, PaymentStatusId = 3 };

            var result = await controller.Callback(body);

            Assert.Same(body, Assert.Single(service.Applied));
            Assert.Equal(statusCode, ActionResults.StatusOf(result));
            Assert.Same(service.Answer, Assert.IsAssignableFrom<ObjectResult>(result).Value);
        }

        /// <summary>The member payment actions of the shop controller carry their verbs, names and bindings and no feature or anonymous override of their own.</summary>
        [Fact]
        public void ShopPaymentActions_CarryTheirVerbsNamesAndBindings()
        {
            var shop = typeof(StoreShopController);

            Assert.Single(ActionResults.AttributesOf<HttpGetAttribute>(shop, nameof(StoreShopController.GetPaymentStatus)));
            Assert.Single(ActionResults.AttributesOf<HttpPostAttribute>(shop, nameof(StoreShopController.StartPayment)));
            Assert.Single(ActionResults.AttributesOf<HttpPostAttribute>(shop, nameof(StoreShopController.PayOrder)));
            Assert.NotNull(shop.GetMethod(nameof(StoreShopController.PayOrder))!.GetParameters().Single().GetCustomAttribute<FromBodyAttribute>());
            Assert.Single(ActionResults.AttributesOf<HttpPostAttribute>(shop, nameof(StoreShopController.ConfirmReturn)));
            Assert.NotNull(shop.GetMethod(nameof(StoreShopController.GetPaymentStatus))!.GetParameters().Single().GetCustomAttribute<FromQueryAttribute>());
            Assert.NotNull(shop.GetMethod(nameof(StoreShopController.StartPayment))!.GetParameters().Single().GetCustomAttribute<FromBodyAttribute>());
            Assert.NotNull(shop.GetMethod(nameof(StoreShopController.ConfirmReturn))!.GetParameters().Single().GetCustomAttribute<FromBodyAttribute>());
            foreach (string action in new[] { nameof(StoreShopController.GetPaymentStatus), nameof(StoreShopController.StartPayment), nameof(StoreShopController.PayOrder), nameof(StoreShopController.ConfirmReturn) })
            {
                Assert.Equal(action, Assert.Single(ActionResults.AttributesOf<ActionNameAttribute>(shop, action)).Name);
                Assert.Empty(ActionResults.AttributesOf<FeatureAccessAttribute>(shop, action));
                Assert.Empty(ActionResults.AttributesOf<AllowAnonymousAttribute>(shop, action));
            }

            Assert.Equal(ParishFeature.StoreShopping, shop.GetCustomAttribute<FeatureAccessAttribute>()!.Feature);
        }

        /// <summary>The member payment actions call the payment service once each with the request values and map its status.</summary>
        /// <returns>A task.</returns>
        [Fact]
        public async Task ShopPaymentActions_CallThePaymentService()
        {
            var payments = new FakeStorePaymentService { Answer = new ResultArgs { StatusCode = ErrorCodes.Conflict, StatusMessage = "Any Message." } };
            var controller = new StoreShopController(new FakeStoreShopService(), payments) { ControllerContext = new ControllerContext { HttpContext = new DefaultHttpContext() } };
            var order = new StoreOrderIdDTO { OrderId = 7 };
            var start = new StorePaymentStartDTO { OrderId = 7, IdempotencyKey = "K" };
            var back = new StorePaymentReturnDTO { OrderId = 7, PaymentId = 41 };
            var pay = new StorePayOrderDTO { OrderId = 7, IdempotencyKey = "K" };

            var status = await controller.GetPaymentStatus(order);
            Assert.Same(order, payments.LastArgument);
            var started = await controller.StartPayment(start);
            Assert.Same(start, payments.LastArgument);
            var paid = await controller.PayOrder(pay);
            Assert.Same(pay, payments.LastArgument);
            var confirmed = await controller.ConfirmReturn(back);
            Assert.Same(back, payments.LastArgument);

            Assert.Equal([nameof(FakeStorePaymentService.GetPaymentStatusAsync), nameof(FakeStorePaymentService.StartPaymentAsync), nameof(FakeStorePaymentService.PayOrderAsync), nameof(FakeStorePaymentService.ConfirmReturnAsync)], payments.Calls);
            Assert.All([status, started, paid, confirmed], result => Assert.Equal(ErrorCodes.Conflict, ActionResults.StatusOf(result)));
        }
    }
}
