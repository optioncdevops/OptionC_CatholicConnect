namespace CatholicConnect.Parish.API.Tests.Controllers.StoreShop
{
    /// <summary>
    /// Tests for <see cref="StoreShopController"/>: the class is protected by the token and the Store Shopping feature (124) (Read for the GETs, Read/Write for the POSTs, decided by
    /// the verb), no action overrides it or is anonymous, each action carries its verb and action name, the reads take the query string and the writes a JSON body, no request carries
    /// a parish, a user, a member, a role, an audit value or a computed value (a price, a total), each action calls its service method once with the request values and maps the status
    /// of the ResultArgs to the HTTP answer with the envelope unchanged (placing an order answers 201).
    /// </summary>
    public class StoreShopControllerTests
    {
        private static readonly string[] _gets =
        [
            nameof(StoreShopController.GetShopOptions), nameof(StoreShopController.GetCart), nameof(StoreShopController.GetMyOrders), nameof(StoreShopController.GetMyOrder),
            nameof(StoreShopController.GetMyReceipts), nameof(StoreShopController.GetMyReceipt), nameof(StoreShopController.GetMyReturns), nameof(StoreShopController.GetDeliveryFee), nameof(StoreShopController.GetMyDeliveryZones), nameof(StoreShopController.GetPaymentStatus)
        ];

        private static readonly string[] _posts =
        [
            nameof(StoreShopController.SaveCartLine), nameof(StoreShopController.ClearCart), nameof(StoreShopController.PlaceOrder), nameof(StoreShopController.CancelMyOrder), nameof(StoreShopController.StartPayment), nameof(StoreShopController.PayOrder), nameof(StoreShopController.ConfirmReturn)
        ];

        private readonly FakeStoreShopService _service = new();

        /// <summary>Gets every action of the controller.</summary>
        public static TheoryData<string> Actions { get; } = [.. _gets, .. _posts];

        /// <summary>Creates the controller over the fake service with an HTTP context.</summary>
        /// <returns>The controller.</returns>
        private StoreShopController Create()
        {
            return new StoreShopController(_service, new FakeStorePaymentService()) { ControllerContext = new ControllerContext { HttpContext = new DefaultHttpContext() } };
        }

        /// <summary>The controller requires a token and the Store Shopping feature, with the right decided by the verb.</summary>
        [Fact]
        public void Class_RequiresATokenAndTheStoreShoppingFeature()
        {
            var controller = typeof(StoreShopController);
            var access = controller.GetCustomAttribute<FeatureAccessAttribute>()!;

            Assert.NotNull(controller.GetCustomAttribute<AuthorizeAttribute>());
            Assert.Null(controller.GetCustomAttribute<AllowAnonymousAttribute>());
            Assert.Equal(ParishFeature.StoreShopping, access.Feature);
            Assert.Equal(124, (int)access.Feature);
            Assert.False(access.WriteRequired);
            Assert.False(access.ReadIsEnough);
        }

        /// <summary>No action carries its own feature or is anonymous, and each carries the action name of its method.</summary>
        /// <param name="action">The action name.</param>
        [Theory]
        [MemberData(nameof(Actions))]
        public void Actions_UseTheClassFeatureAreNotAnonymousAndCarryTheirNames(string action)
        {
            Assert.Empty(ActionResults.AttributesOf<FeatureAccessAttribute>(typeof(StoreShopController), action));
            Assert.Empty(ActionResults.AttributesOf<AllowAnonymousAttribute>(typeof(StoreShopController), action));
            Assert.Equal(action, Assert.Single(ActionResults.AttributesOf<ActionNameAttribute>(typeof(StoreShopController), action)).Name);
        }

        /// <summary>The controller declares exactly the sixteen actions (the member payment actions of Phase D included).</summary>
        [Fact]
        public void Class_DeclaresOnlyTheSeventeenActions()
        {
            string[] actions = [.. typeof(StoreShopController).GetMethods(BindingFlags.Public | BindingFlags.Instance | BindingFlags.DeclaredOnly).Select(method => method.Name)];

            Assert.Equal(_gets.Concat(_posts).Order(), actions.Order());
            Assert.Equal(17, actions.Length);
        }

        /// <summary>The reads carry the GET verb and the changes the POST verb, so the right is decided by the verb.</summary>
        [Fact]
        public void Actions_CarryTheirVerbs()
        {
            foreach (string action in _gets)
            {
                Assert.Single(ActionResults.AttributesOf<HttpGetAttribute>(typeof(StoreShopController), action));
            }

            foreach (string action in _posts)
            {
                Assert.Single(ActionResults.AttributesOf<HttpPostAttribute>(typeof(StoreShopController), action));
            }
        }

        /// <summary>The reads bind the query string and the writes the JSON body; the reads and the clear of the cart that take nothing have no parameter.</summary>
        [Fact]
        public void Parameters_AreBoundFromTheBodyOrTheQuery()
        {
            var controller = typeof(StoreShopController);
            string[] noParameter = [nameof(StoreShopController.GetShopOptions), nameof(StoreShopController.GetCart), nameof(StoreShopController.ClearCart), nameof(StoreShopController.GetMyDeliveryZones)];

            foreach (string action in _gets.Where(action => !noParameter.Contains(action)))
            {
                Assert.NotNull(controller.GetMethod(action)!.GetParameters().Single().GetCustomAttribute<FromQueryAttribute>());
            }

            foreach (string action in _posts.Where(action => !noParameter.Contains(action)))
            {
                Assert.NotNull(controller.GetMethod(action)!.GetParameters().Single().GetCustomAttribute<FromBodyAttribute>());
            }

            foreach (string action in noParameter)
            {
                Assert.Empty(controller.GetMethod(action)!.GetParameters());
            }
        }

        /// <summary>No request carries a parish, a user, a member, a role, an audit value, a price or a total, and no action takes one.</summary>
        [Fact]
        public void Requests_DoNotCarryAParishAMemberARoleAnAuditValueOrAServerValue()
        {
            Type[] requests =
            [
                typeof(StoreCartLineDTO), typeof(StoreOrderPlaceDTO), typeof(StoreMyOrderCancelDTO), typeof(StoreOrderIdDTO), typeof(StoreMyOrderQueryDTO), typeof(StoreMyReceiptQueryDTO),
                typeof(StoreMyReturnQueryDTO), typeof(StoreSaleLookupDTO), typeof(StoreDeliveryFeeQueryDTO), typeof(StoreDeliveryAddressDTO)
            ];
            string[] names = [.. requests.SelectMany(type => type.GetProperties()).Select(property => property.Name)];

            foreach (string forbidden in new[] { "ParishId", "UserId", "MemberId", "RoleId", "CreatedBy", "CreatedAt", "UnitPrice", "Price", "Total", "TaxAmount" })
            {
                Assert.DoesNotContain(forbidden, names);
            }

            Assert.All(
                typeof(StoreShopController).GetMethods(BindingFlags.Public | BindingFlags.Instance | BindingFlags.DeclaredOnly).SelectMany(method => method.GetParameters()),
                parameter => Assert.False(parameter.Name is "parishId" or "userId" or "memberId" or "roleId"));
        }

        /// <summary>Every action passes the request values to its service method, once and in order.</summary>
        /// <returns>A task.</returns>
        [Fact]
        public async Task EveryAction_PassesTheValues()
        {
            var controller = Create();
            var orders = new StoreMyOrderQueryDTO { Search = "O-0", OrderStatus = StoreLimits.OrderStatusNew };
            var order = new StoreOrderIdDTO { OrderId = 7 };
            var receipts = new StoreMyReceiptQueryDTO { Search = "R-0" };
            var receipt = new StoreSaleLookupDTO { SaleId = 3 };
            var returns = new StoreMyReturnQueryDTO { Search = "RT" };
            var line = new StoreCartLineDTO { ItemId = 5, Quantity = 2 };
            var place = new StoreOrderPlaceDTO { IdempotencyKey = "k1", Notes = "After Mass" };
            var cancel = new StoreMyOrderCancelDTO { OrderId = 7, Reason = "Changed My Mind" };
            var fee = new StoreDeliveryFeeQueryDTO { Zip = "77001" };

            await controller.GetShopOptions();
            Assert.Null(_service.LastArgument);
            await controller.GetCart();
            Assert.Null(_service.LastArgument);
            await controller.GetMyOrders(orders);
            Assert.Same(orders, _service.LastArgument);
            await controller.GetMyOrder(order);
            Assert.Same(order, _service.LastArgument);
            await controller.GetMyReceipts(receipts);
            Assert.Same(receipts, _service.LastArgument);
            await controller.GetMyReceipt(receipt);
            Assert.Same(receipt, _service.LastArgument);
            await controller.GetMyReturns(returns);
            Assert.Same(returns, _service.LastArgument);
            await controller.SaveCartLine(line);
            Assert.Same(line, _service.LastArgument);
            await controller.ClearCart();
            Assert.Null(_service.LastArgument);
            await controller.PlaceOrder(place);
            Assert.Same(place, _service.LastArgument);
            await controller.CancelMyOrder(cancel);
            Assert.Same(cancel, _service.LastArgument);
            await controller.GetDeliveryFee(fee);
            Assert.Same(fee, _service.LastArgument);
            await controller.GetMyDeliveryZones();
            Assert.Null(_service.LastArgument);

            Assert.Equal(
                [
                    nameof(FakeStoreShopService.GetShopOptionsAsync), nameof(FakeStoreShopService.GetCartAsync), nameof(FakeStoreShopService.GetMyOrdersAsync), nameof(FakeStoreShopService.GetMyOrderAsync),
                    nameof(FakeStoreShopService.GetMyReceiptsAsync), nameof(FakeStoreShopService.GetMyReceiptAsync), nameof(FakeStoreShopService.GetMyReturnsAsync), nameof(FakeStoreShopService.SaveCartLineAsync),
                    nameof(FakeStoreShopService.ClearCartAsync), nameof(FakeStoreShopService.PlaceOrderAsync), nameof(FakeStoreShopService.CancelMyOrderAsync), nameof(FakeStoreShopService.GetDeliveryFeeAsync),
                    nameof(FakeStoreShopService.GetDeliveryZonesAsync)
                ],
                _service.Calls);
        }

        /// <summary>The status of the ResultArgs becomes the HTTP status and the envelope is returned unchanged.</summary>
        /// <param name="statusCode">The status of the service answer.</param>
        /// <returns>A task.</returns>
        [Theory]
        [InlineData(ErrorCodes.Success)]
        [InlineData(ErrorCodes.NotFound)]
        [InlineData(ErrorCodes.Conflict)]
        [InlineData(ErrorCodes.UnprocessableEntity)]
        [InlineData(ErrorCodes.Forbidden)]
        public async Task Reads_MapTheStatusAndKeepTheEnvelope(int statusCode)
        {
            _service.Answer = new ResultArgs { StatusCode = statusCode, StatusMessage = "Any Message." };
            var controller = Create();

            var result = await controller.GetMyOrders(new StoreMyOrderQueryDTO());

            Assert.Equal(statusCode, ActionResults.StatusOf(result));
            Assert.Same(_service.Answer, Assert.IsAssignableFrom<ObjectResult>(result).Value);
        }

        /// <summary>Placing an order answers 201 when the service answers Created, and 422 when ordering is off, and keeps the envelope.</summary>
        /// <returns>A task.</returns>
        [Fact]
        public async Task PlaceOrder_AnswersCreatedOrTheRefusal()
        {
            _service.Answer = new ResultArgs { StatusCode = ErrorCodes.Created, StatusMessage = ParishMessages.StoreOrderPlaced };
            var controller = Create();

            var created = await controller.PlaceOrder(new StoreOrderPlaceDTO());
            Assert.Equal(StatusCodes.Status201Created, ActionResults.StatusOf(created));
            Assert.Equal(ParishMessages.StoreOrderPlaced, Assert.IsType<ResultArgs>(Assert.IsAssignableFrom<ObjectResult>(created).Value).StatusMessage);

            _service.Answer = new ResultArgs { StatusCode = ErrorCodes.UnprocessableEntity, StatusMessage = ParishMessages.StoreOrderingDisabled };
            var refused = await controller.PlaceOrder(new StoreOrderPlaceDTO());
            Assert.Equal(StatusCodes.Status422UnprocessableEntity, ActionResults.StatusOf(refused));
        }

        /// <summary>The cart changes and the cancellation answer 200 when done and keep the refusal envelope.</summary>
        /// <returns>A task.</returns>
        [Fact]
        public async Task CartAndCancel_AnswerOkOrTheRefusal()
        {
            _service.Answer = new ResultArgs { StatusCode = ErrorCodes.Success, StatusMessage = ParishMessages.StoreCartUpdated };
            var controller = Create();

            Assert.Equal(StatusCodes.Status200OK, ActionResults.StatusOf(await controller.SaveCartLine(new StoreCartLineDTO())));
            Assert.Equal(StatusCodes.Status200OK, ActionResults.StatusOf(await controller.ClearCart()));

            _service.Answer = new ResultArgs { StatusCode = ErrorCodes.Conflict, StatusMessage = ParishMessages.StoreOrderStatusMoveInvalid };
            var refused = await controller.CancelMyOrder(new StoreMyOrderCancelDTO());
            Assert.Equal(StatusCodes.Status409Conflict, ActionResults.StatusOf(refused));
            Assert.Same(_service.Answer, Assert.IsAssignableFrom<ObjectResult>(refused).Value);
        }
    }
}
