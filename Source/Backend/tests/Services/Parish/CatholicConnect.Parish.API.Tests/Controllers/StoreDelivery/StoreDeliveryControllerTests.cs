namespace CatholicConnect.Parish.API.Tests.Controllers.StoreDelivery
{
    /// <summary>
    /// Tests for <see cref="StoreDeliveryController"/>: the class is protected by the token and the Store Delivery feature (125) (Read for the GETs, Read/Write for the POSTs and the DELETE,
    /// decided by the verb), no action overrides it or is anonymous, each action carries its verb and action name, the reads and the delete take the query string and the changes a JSON body,
    /// no request carries a parish, a user, a role, an audit value or a computed value (a price, a total), each action calls its service method once with the request values and maps the
    /// status of the ResultArgs to the HTTP answer with the envelope unchanged (a new zone and the hand-over answer 201).
    /// </summary>
    public class StoreDeliveryControllerTests
    {
        private static readonly string[] _gets =
        [
            nameof(StoreDeliveryController.GetDeliveryZones), nameof(StoreDeliveryController.GetDeliveryZone), nameof(StoreDeliveryController.GetDeliveries), nameof(StoreDeliveryController.GetDelivery), nameof(StoreDeliveryController.GetDeliveryReport)
        ];

        private static readonly string[] _posts =
        [
            nameof(StoreDeliveryController.SaveDeliveryZone), nameof(StoreDeliveryController.PackDelivery), nameof(StoreDeliveryController.ShipDelivery), nameof(StoreDeliveryController.MarkOutForDelivery),
            nameof(StoreDeliveryController.MarkDelivered), nameof(StoreDeliveryController.MarkDeliveryFailed), nameof(StoreDeliveryController.ReturnDeliveryToParish)
        ];

        private static readonly string[] _deletes = [nameof(StoreDeliveryController.DeleteDeliveryZone)];

        private readonly FakeStoreDeliveryService _service = new();

        /// <summary>Gets every action of the controller.</summary>
        public static TheoryData<string> Actions { get; } = [.. _gets, .. _posts, .. _deletes];

        /// <summary>Creates the controller over the fake service with an HTTP context.</summary>
        /// <returns>The controller.</returns>
        private StoreDeliveryController Create()
        {
            return new StoreDeliveryController(_service) { ControllerContext = new ControllerContext { HttpContext = new DefaultHttpContext() } };
        }

        /// <summary>The controller requires a token and the Store Delivery feature, with the right decided by the verb.</summary>
        [Fact]
        public void Class_RequiresATokenAndTheStoreDeliveryFeature()
        {
            var controller = typeof(StoreDeliveryController);
            var access = controller.GetCustomAttribute<FeatureAccessAttribute>()!;

            Assert.NotNull(controller.GetCustomAttribute<AuthorizeAttribute>());
            Assert.Null(controller.GetCustomAttribute<AllowAnonymousAttribute>());
            Assert.Equal(ParishFeature.StoreDelivery, access.Feature);
            Assert.Equal(125, (int)access.Feature);
            Assert.False(access.WriteRequired);
            Assert.False(access.ReadIsEnough);
        }

        /// <summary>No action carries its own feature or is anonymous, and each carries the action name of its method.</summary>
        /// <param name="action">The action name.</param>
        [Theory]
        [MemberData(nameof(Actions))]
        public void Actions_UseTheClassFeatureAreNotAnonymousAndCarryTheirNames(string action)
        {
            Assert.Empty(ActionResults.AttributesOf<FeatureAccessAttribute>(typeof(StoreDeliveryController), action));
            Assert.Empty(ActionResults.AttributesOf<AllowAnonymousAttribute>(typeof(StoreDeliveryController), action));
            Assert.Equal(action, Assert.Single(ActionResults.AttributesOf<ActionNameAttribute>(typeof(StoreDeliveryController), action)).Name);
        }

        /// <summary>The controller declares exactly the thirteen actions.</summary>
        [Fact]
        public void Class_DeclaresOnlyTheThirteenActions()
        {
            string[] actions = [.. typeof(StoreDeliveryController).GetMethods(BindingFlags.Public | BindingFlags.Instance | BindingFlags.DeclaredOnly).Select(method => method.Name)];

            Assert.Equal(_gets.Concat(_posts).Concat(_deletes).Order(), actions.Order());
            Assert.Equal(13, actions.Length);
        }

        /// <summary>The reads carry the GET verb, the changes the POST verb and the zone delete the DELETE verb: a change is never a GET, so the right is decided by the verb.</summary>
        [Fact]
        public void Actions_CarryTheirVerbs()
        {
            foreach (string action in _gets)
            {
                Assert.Single(ActionResults.AttributesOf<HttpGetAttribute>(typeof(StoreDeliveryController), action));
            }

            foreach (string action in _posts)
            {
                Assert.Single(ActionResults.AttributesOf<HttpPostAttribute>(typeof(StoreDeliveryController), action));
            }

            foreach (string action in _deletes)
            {
                Assert.Single(ActionResults.AttributesOf<HttpDeleteAttribute>(typeof(StoreDeliveryController), action));
            }
        }

        /// <summary>The reads and the delete bind the query string and the changes the JSON body.</summary>
        [Fact]
        public void Parameters_AreBoundFromTheBodyOrTheQuery()
        {
            var controller = typeof(StoreDeliveryController);

            foreach (string action in _gets.Concat(_deletes))
            {
                Assert.NotNull(controller.GetMethod(action)!.GetParameters().Single().GetCustomAttribute<FromQueryAttribute>());
            }

            foreach (string action in _posts)
            {
                Assert.NotNull(controller.GetMethod(action)!.GetParameters().Single().GetCustomAttribute<FromBodyAttribute>());
            }
        }

        /// <summary>No request carries a parish, a user, a role, an audit value, a price or a total, and no action takes one.</summary>
        [Fact]
        public void Requests_DoNotCarryAParishARoleAnAuditValueOrAServerValue()
        {
            Type[] requests =
            [
                typeof(StoreDeliveryZoneIdDTO), typeof(StoreDeliveryZoneQueryDTO), typeof(StoreDeliveryZoneSaveDTO), typeof(StoreDeliveryQueryDTO), typeof(StoreDeliveryStepDTO), typeof(StoreDeliveryShipDTO),
                typeof(StoreDeliveryDeliveredDTO), typeof(StoreDeliveryFailedDTO), typeof(StoreDeliveryReturnDTO)
            ];
            string[] names = [.. requests.SelectMany(type => type.GetProperties()).Select(property => property.Name)];

            foreach (string forbidden in new[] { "ParishId", "UserId", "RoleId", "CreatedBy", "CreatedAt", "UpdatedBy", "UnitPrice", "Total", "TaxAmount", "ChangeDue", "SaleId", "DeliveryFee", "Status", "ShippedAt", "DeliveredAt" })
            {
                Assert.DoesNotContain(forbidden, names);
            }

            Assert.All(
                typeof(StoreDeliveryController).GetMethods(BindingFlags.Public | BindingFlags.Instance | BindingFlags.DeclaredOnly).SelectMany(method => method.GetParameters()),
                parameter => Assert.False(parameter.Name is "parishId" or "userId" or "roleId"));
        }

        /// <summary>Every action passes the request values to its service method, once and in order.</summary>
        /// <returns>A task.</returns>
        [Fact]
        public async Task EveryAction_PassesTheValues()
        {
            var controller = Create();
            var zones = new StoreDeliveryZoneQueryDTO { Search = "Lo", SortBy = "fee" };
            var zoneId = new StoreDeliveryZoneIdDTO { ZoneId = 3 };
            var queue = new StoreDeliveryQueryDTO { Search = "O-0", OrderStatus = StoreLimits.OrderStatusShipped };
            var order = new StoreOrderIdDTO { OrderId = 7 };
            var save = new StoreDeliveryZoneSaveDTO { Name = "Local", ZipPrefixes = "770,771", Fee = 5m };
            var step = new StoreDeliveryStepDTO { OrderId = 7, Note = "Boxed" };
            var ship = new StoreDeliveryShipDTO { OrderId = 7, Carrier = "Test Carrier", TrackingNumber = "TRK-1" };
            var outForDelivery = new StoreDeliveryStepDTO { OrderId = 7 };
            var delivered = new StoreDeliveryDeliveredDTO { OrderId = 7, IdempotencyKey = "k1", Payments = [new StoreSalePaymentDTO { Method = StoreLimits.PaymentMethodCash, Amount = 30m }] };
            var failed = new StoreDeliveryFailedDTO { OrderId = 7, Reason = "Nobody Home" };
            var returned = new StoreDeliveryReturnDTO { OrderId = 7, DamagedItemIds = [5], Note = "Crushed Box" };

            await controller.GetDeliveryZones(zones);
            Assert.Same(zones, _service.LastArgument);
            await controller.GetDeliveryZone(zoneId);
            Assert.Same(zoneId, _service.LastArgument);
            await controller.GetDeliveries(queue);
            Assert.Same(queue, _service.LastArgument);
            await controller.GetDelivery(order);
            Assert.Same(order, _service.LastArgument);
            await controller.SaveDeliveryZone(save);
            Assert.Same(save, _service.LastArgument);
            await controller.PackDelivery(step);
            Assert.Same(step, _service.LastArgument);
            await controller.ShipDelivery(ship);
            Assert.Same(ship, _service.LastArgument);
            await controller.MarkOutForDelivery(outForDelivery);
            Assert.Same(outForDelivery, _service.LastArgument);
            await controller.MarkDelivered(delivered);
            Assert.Same(delivered, _service.LastArgument);
            await controller.MarkDeliveryFailed(failed);
            Assert.Same(failed, _service.LastArgument);
            await controller.ReturnDeliveryToParish(returned);
            Assert.Same(returned, _service.LastArgument);
            await controller.DeleteDeliveryZone(zoneId);
            Assert.Same(zoneId, _service.LastArgument);

            Assert.Equal(
                [
                    nameof(FakeStoreDeliveryService.GetDeliveryZonesAsync), nameof(FakeStoreDeliveryService.GetDeliveryZoneAsync), nameof(FakeStoreDeliveryService.GetDeliveriesAsync), nameof(FakeStoreDeliveryService.GetDeliveryAsync),
                    nameof(FakeStoreDeliveryService.SaveDeliveryZoneAsync), nameof(FakeStoreDeliveryService.PackDeliveryAsync), nameof(FakeStoreDeliveryService.ShipDeliveryAsync), nameof(FakeStoreDeliveryService.MarkOutForDeliveryAsync),
                    nameof(FakeStoreDeliveryService.MarkDeliveredAsync), nameof(FakeStoreDeliveryService.MarkDeliveryFailedAsync), nameof(FakeStoreDeliveryService.ReturnDeliveryToParishAsync), nameof(FakeStoreDeliveryService.DeleteDeliveryZoneAsync)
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

            var result = await controller.GetDeliveries(new StoreDeliveryQueryDTO());

            Assert.Equal(statusCode, ActionResults.StatusOf(result));
            Assert.Same(_service.Answer, Assert.IsAssignableFrom<ObjectResult>(result).Value);
        }

        /// <summary>A zone and the hand-over answer 201 when the service answers Created, and the refusals keep their status and envelope.</summary>
        /// <returns>A task.</returns>
        [Fact]
        public async Task SaveZoneAndMarkDelivered_AnswerCreatedOrTheRefusal()
        {
            _service.Answer = new ResultArgs { StatusCode = ErrorCodes.Created, StatusMessage = ErrorMessages.SavedSuccessfully };
            var controller = Create();

            Assert.Equal(StatusCodes.Status201Created, ActionResults.StatusOf(await controller.SaveDeliveryZone(new StoreDeliveryZoneSaveDTO())));
            Assert.Equal(StatusCodes.Status201Created, ActionResults.StatusOf(await controller.MarkDelivered(new StoreDeliveryDeliveredDTO())));

            _service.Answer = new ResultArgs { StatusCode = ErrorCodes.Conflict, StatusMessage = ParishMessages.StoreZonePrefixConflict };
            var conflict = await controller.SaveDeliveryZone(new StoreDeliveryZoneSaveDTO());
            Assert.Equal(StatusCodes.Status409Conflict, ActionResults.StatusOf(conflict));
            Assert.Same(_service.Answer, Assert.IsAssignableFrom<ObjectResult>(conflict).Value);

            _service.Answer = new ResultArgs { StatusCode = ErrorCodes.UnprocessableEntity, StatusMessage = ParishMessages.StorePaymentInsufficient };
            Assert.Equal(StatusCodes.Status422UnprocessableEntity, ActionResults.StatusOf(await controller.MarkDelivered(new StoreDeliveryDeliveredDTO())));
        }

        /// <summary>The steps and the delete answer 200 when done and 409 when the move is not valid or the zone is in use.</summary>
        /// <returns>A task.</returns>
        [Fact]
        public async Task Changes_AnswerOkOrTheConflict()
        {
            _service.Answer = new ResultArgs { StatusCode = ErrorCodes.Success, StatusMessage = ParishMessages.StoreDeliveryPacked };
            var controller = Create();

            Assert.Equal(StatusCodes.Status200OK, ActionResults.StatusOf(await controller.PackDelivery(new StoreDeliveryStepDTO())));
            Assert.Equal(StatusCodes.Status200OK, ActionResults.StatusOf(await controller.ShipDelivery(new StoreDeliveryShipDTO())));
            Assert.Equal(StatusCodes.Status200OK, ActionResults.StatusOf(await controller.MarkOutForDelivery(new StoreDeliveryStepDTO())));
            Assert.Equal(StatusCodes.Status200OK, ActionResults.StatusOf(await controller.MarkDeliveryFailed(new StoreDeliveryFailedDTO())));
            Assert.Equal(StatusCodes.Status200OK, ActionResults.StatusOf(await controller.ReturnDeliveryToParish(new StoreDeliveryReturnDTO())));
            Assert.Equal(StatusCodes.Status200OK, ActionResults.StatusOf(await controller.DeleteDeliveryZone(new StoreDeliveryZoneIdDTO())));

            _service.Answer = new ResultArgs { StatusCode = ErrorCodes.Conflict, StatusMessage = ParishMessages.StoreZoneInUse };
            var refused = await controller.DeleteDeliveryZone(new StoreDeliveryZoneIdDTO());
            Assert.Equal(StatusCodes.Status409Conflict, ActionResults.StatusOf(refused));
            Assert.Same(_service.Answer, Assert.IsAssignableFrom<ObjectResult>(refused).Value);
        }

        /// <summary>The delivery report passes the days to the service as given.</summary>
        /// <returns>A task.</returns>
        [Fact]
        public async Task GetDeliveryReport_PassesTheDaysToTheService()
        {
            var controller = Create();
            var days = new StoreDeliveryReportQueryDTO { DateFrom = new DateTime(2026, 11, 1) };

            await controller.GetDeliveryReport(days);

            Assert.Same(days, _service.LastArgument);
            Assert.Equal([nameof(FakeStoreDeliveryService.GetDeliveryReportAsync)], _service.Calls);
        }
    }
}
