namespace CatholicConnect.Parish.API.Tests.Controllers.StoreOrder
{
    /// <summary>
    /// Tests for <see cref="StoreOrderController"/>: the class is protected by the token and the Store Orders feature (123) (Read for the GETs, Read/Write for the POSTs, decided by the
    /// verb), no action overrides it or is anonymous, each action carries its verb and action name, the reads take the query string and the changes a JSON body, no request carries a
    /// parish, a user, a member, a role, an audit value or a computed value (a price, a total), each action calls its service method once with the request values and maps the status
    /// of the ResultArgs to the HTTP answer with the envelope unchanged (the completion answers 201), and the export answers the file itself.
    /// </summary>
    public class StoreOrderControllerTests
    {
        private static readonly string[] _gets =
        [
            nameof(StoreOrderController.GetOrders), nameof(StoreOrderController.GetOrder), nameof(StoreOrderController.GetOrderSummary), nameof(StoreOrderController.ExportOrders)
        ];

        private static readonly string[] _posts =
        [
            nameof(StoreOrderController.ChangeOrderStatus), nameof(StoreOrderController.CompleteOrder), nameof(StoreOrderController.CancelOrder), nameof(StoreOrderController.ExtendOrder)
        ];

        private readonly FakeStoreOrderService _service = new();

        /// <summary>Gets every action of the controller.</summary>
        public static TheoryData<string> Actions { get; } = [.. _gets, .. _posts];

        /// <summary>Creates the controller over the fake service with an HTTP context.</summary>
        /// <returns>The controller.</returns>
        private StoreOrderController Create()
        {
            return new StoreOrderController(_service) { ControllerContext = new ControllerContext { HttpContext = new DefaultHttpContext() } };
        }

        /// <summary>The controller requires a token and the Store Orders feature, with the right decided by the verb.</summary>
        [Fact]
        public void Class_RequiresATokenAndTheStoreOrdersFeature()
        {
            var controller = typeof(StoreOrderController);
            var access = controller.GetCustomAttribute<FeatureAccessAttribute>()!;

            Assert.NotNull(controller.GetCustomAttribute<AuthorizeAttribute>());
            Assert.Null(controller.GetCustomAttribute<AllowAnonymousAttribute>());
            Assert.Equal(ParishFeature.StoreOrders, access.Feature);
            Assert.Equal(123, (int)access.Feature);
            Assert.False(access.WriteRequired);
            Assert.False(access.ReadIsEnough);
        }

        /// <summary>No action carries its own feature or is anonymous, and each carries the action name of its method.</summary>
        /// <param name="action">The action name.</param>
        [Theory]
        [MemberData(nameof(Actions))]
        public void Actions_UseTheClassFeatureAreNotAnonymousAndCarryTheirNames(string action)
        {
            Assert.Empty(ActionResults.AttributesOf<FeatureAccessAttribute>(typeof(StoreOrderController), action));
            Assert.Empty(ActionResults.AttributesOf<AllowAnonymousAttribute>(typeof(StoreOrderController), action));
            Assert.Equal(action, Assert.Single(ActionResults.AttributesOf<ActionNameAttribute>(typeof(StoreOrderController), action)).Name);
        }

        /// <summary>The controller declares exactly the eight actions.</summary>
        [Fact]
        public void Class_DeclaresOnlyTheEightActions()
        {
            string[] actions = [.. typeof(StoreOrderController).GetMethods(BindingFlags.Public | BindingFlags.Instance | BindingFlags.DeclaredOnly).Select(method => method.Name)];

            Assert.Equal(_gets.Concat(_posts).Order(), actions.Order());
            Assert.Equal(8, actions.Length);
        }

        /// <summary>The reads carry the GET verb and the changes the POST verb: a change is never a GET, so the right is decided by the verb.</summary>
        [Fact]
        public void Actions_CarryTheirVerbs()
        {
            foreach (string action in _gets)
            {
                Assert.Single(ActionResults.AttributesOf<HttpGetAttribute>(typeof(StoreOrderController), action));
            }

            foreach (string action in _posts)
            {
                Assert.Single(ActionResults.AttributesOf<HttpPostAttribute>(typeof(StoreOrderController), action));
            }
        }

        /// <summary>The reads bind the query string and the changes the JSON body.</summary>
        [Fact]
        public void Parameters_AreBoundFromTheBodyOrTheQuery()
        {
            var controller = typeof(StoreOrderController);

            foreach (string action in _gets.Where(action => action != nameof(StoreOrderController.GetOrderSummary)))
            {
                Assert.NotNull(controller.GetMethod(action)!.GetParameters().Single().GetCustomAttribute<FromQueryAttribute>());
            }

            foreach (string action in _posts)
            {
                Assert.NotNull(controller.GetMethod(action)!.GetParameters().Single().GetCustomAttribute<FromBodyAttribute>());
            }

            Assert.Empty(controller.GetMethod(nameof(StoreOrderController.GetOrderSummary))!.GetParameters());
        }

        /// <summary>No request carries a parish, a user, a member id of the caller, a role, an audit value, a price or a total, and no action takes one.</summary>
        [Fact]
        public void Requests_DoNotCarryAParishARoleAnAuditValueOrAServerValue()
        {
            Type[] requests = [typeof(StoreOrderIdDTO), typeof(StoreOrderQueryDTO), typeof(StoreOrderStatusDTO), typeof(StoreOrderCompleteDTO), typeof(StoreOrderCancelDTO), typeof(StoreOrderExtendDTO)];
            string[] names = [.. requests.SelectMany(type => type.GetProperties()).Select(property => property.Name)];

            foreach (string forbidden in new[] { "ParishId", "UserId", "RoleId", "CreatedBy", "CreatedAt", "UpdatedBy", "UnitPrice", "Total", "TaxAmount", "ChangeDue", "SaleId", "ExpiresAt" })
            {
                Assert.DoesNotContain(forbidden, names);
            }

            Assert.All(
                typeof(StoreOrderController).GetMethods(BindingFlags.Public | BindingFlags.Instance | BindingFlags.DeclaredOnly).SelectMany(method => method.GetParameters()),
                parameter => Assert.False(parameter.Name is "parishId" or "userId" or "roleId"));
        }

        /// <summary>Every action passes the request values to its service method, once and in order.</summary>
        /// <returns>A task.</returns>
        [Fact]
        public async Task EveryAction_PassesTheValues()
        {
            var controller = Create();
            var list = new StoreOrderQueryDTO { Search = "O-0", OrderStatus = StoreLimits.OrderStatusReady, ExpiringHours = 24 };
            var order = new StoreOrderIdDTO { OrderId = 7 };
            var status = new StoreOrderStatusDTO { OrderId = 7, ToStatus = StoreLimits.OrderStatusConfirmed, Note = "Seen" };
            var complete = new StoreOrderCompleteDTO { OrderId = 7, IdempotencyKey = "k1", Payments = [new StoreSalePaymentDTO { Method = StoreLimits.PaymentMethodCash, Amount = 20m }] };
            var cancel = new StoreOrderCancelDTO { OrderId = 7, Reason = "Out Of Stock" };
            var extend = new StoreOrderExtendDTO { OrderId = 7, Hours = 24 };

            await controller.GetOrders(list);
            Assert.Same(list, _service.LastArgument);
            await controller.GetOrder(order);
            Assert.Same(order, _service.LastArgument);
            await controller.GetOrderSummary();
            Assert.Null(_service.LastArgument);
            await controller.ExportOrders(list);
            Assert.Same(list, _service.LastArgument);
            await controller.ChangeOrderStatus(status);
            Assert.Same(status, _service.LastArgument);
            await controller.CompleteOrder(complete);
            Assert.Same(complete, _service.LastArgument);
            await controller.CancelOrder(cancel);
            Assert.Same(cancel, _service.LastArgument);
            await controller.ExtendOrder(extend);
            Assert.Same(extend, _service.LastArgument);

            Assert.Equal(
                [
                    nameof(FakeStoreOrderService.GetOrdersAsync), nameof(FakeStoreOrderService.GetOrderAsync), nameof(FakeStoreOrderService.GetOrderSummaryAsync), nameof(FakeStoreOrderService.ExportOrdersAsync),
                    nameof(FakeStoreOrderService.ChangeOrderStatusAsync), nameof(FakeStoreOrderService.CompleteOrderAsync), nameof(FakeStoreOrderService.CancelOrderAsync), nameof(FakeStoreOrderService.ExtendOrderAsync)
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

            var result = await controller.GetOrders(new StoreOrderQueryDTO());

            Assert.Equal(statusCode, ActionResults.StatusOf(result));
            Assert.Same(_service.Answer, Assert.IsAssignableFrom<ObjectResult>(result).Value);
        }

        /// <summary>The completion answers 201 when the service answers Created, and 422 for a refused payment, and keeps the envelope.</summary>
        /// <returns>A task.</returns>
        [Fact]
        public async Task CompleteOrder_AnswersCreatedOrTheRefusal()
        {
            _service.Answer = new ResultArgs { StatusCode = ErrorCodes.Created, StatusMessage = ParishMessages.StoreOrderCompleted };
            var controller = Create();

            var created = await controller.CompleteOrder(new StoreOrderCompleteDTO());
            Assert.Equal(StatusCodes.Status201Created, ActionResults.StatusOf(created));
            Assert.Equal(ParishMessages.StoreOrderCompleted, Assert.IsType<ResultArgs>(Assert.IsAssignableFrom<ObjectResult>(created).Value).StatusMessage);

            _service.Answer = new ResultArgs { StatusCode = ErrorCodes.UnprocessableEntity, StatusMessage = ParishMessages.StorePaymentInsufficient };
            var refused = await controller.CompleteOrder(new StoreOrderCompleteDTO());
            Assert.Equal(StatusCodes.Status422UnprocessableEntity, ActionResults.StatusOf(refused));
        }

        /// <summary>The status change, the cancellation and the extension answer 200 when done and 409 when the order is closed.</summary>
        /// <returns>A task.</returns>
        [Fact]
        public async Task Changes_AnswerOkOrTheConflict()
        {
            _service.Answer = new ResultArgs { StatusCode = ErrorCodes.Success, StatusMessage = ParishMessages.StoreOrderStatusChanged };
            var controller = Create();

            Assert.Equal(StatusCodes.Status200OK, ActionResults.StatusOf(await controller.ChangeOrderStatus(new StoreOrderStatusDTO())));
            Assert.Equal(StatusCodes.Status200OK, ActionResults.StatusOf(await controller.CancelOrder(new StoreOrderCancelDTO())));
            Assert.Equal(StatusCodes.Status200OK, ActionResults.StatusOf(await controller.ExtendOrder(new StoreOrderExtendDTO())));

            _service.Answer = new ResultArgs { StatusCode = ErrorCodes.Conflict, StatusMessage = ParishMessages.StoreOrderClosed };
            var refused = await controller.ExtendOrder(new StoreOrderExtendDTO());
            Assert.Equal(StatusCodes.Status409Conflict, ActionResults.StatusOf(refused));
            Assert.Same(_service.Answer, Assert.IsAssignableFrom<ObjectResult>(refused).Value);
        }

        /// <summary>The export answers the file itself, and the envelope when the service refuses.</summary>
        /// <returns>A task.</returns>
        [Fact]
        public async Task ExportOrders_AnswersTheFileOrTheEnvelope()
        {
            _service.Answer = new ResultArgs { StatusCode = ErrorCodes.Success, StatusMessage = ErrorMessages.DataRetrievedSuccessfully, ResultData = new FileDownloadResult { Content = [1, 2, 3], ContentType = "application/test" } };
            var controller = Create();

            var file = await controller.ExportOrders(new StoreOrderQueryDTO());
            Assert.IsType<FileContentResult>(file);

            _service.Answer = new ResultArgs { StatusCode = ErrorCodes.UnprocessableEntity, StatusMessage = ParishMessages.ReportTooManyRowsToExport };
            var refused = await controller.ExportOrders(new StoreOrderQueryDTO());
            Assert.Equal(StatusCodes.Status422UnprocessableEntity, ActionResults.StatusOf(refused));
            Assert.IsType<ResultArgs>(Assert.IsAssignableFrom<ObjectResult>(refused).Value);
        }
    }
}
