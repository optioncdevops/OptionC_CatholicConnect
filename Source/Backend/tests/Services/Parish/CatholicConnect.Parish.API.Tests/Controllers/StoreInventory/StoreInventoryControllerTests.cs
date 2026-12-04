namespace CatholicConnect.Parish.API.Tests.Controllers.StoreInventory
{
    /// <summary>
    /// Tests for <see cref="StoreInventoryController"/>: the class is protected by the token and the Store Inventory feature (119) (Read for the lists, Read/Write for a posting,
    /// decided by the verb: ReadIsEnough and WriteRequired stay off), no action overrides it or is anonymous, each action carries its verb and action name, the reads take the query string and the postings a JSON
    /// body, no request carries a parish, a user, an audit value or a computed value, each action calls its service method once with the request values and maps the status
    /// of the ResultArgs to the HTTP answer with the envelope unchanged (the postings answer 201), and the exports answer the file itself.
    /// </summary>
    public class StoreInventoryControllerTests
    {
        private static readonly string[] _gets =
        [
            nameof(StoreInventoryController.GetStockBalance), nameof(StoreInventoryController.GetStockSummary), nameof(StoreInventoryController.GetStockMovements),
            nameof(StoreInventoryController.GetMovementReport), nameof(StoreInventoryController.GetLowStock), nameof(StoreInventoryController.GetStockItemOptions),
            nameof(StoreInventoryController.PrintStockBalance), nameof(StoreInventoryController.ExportStockBalance), nameof(StoreInventoryController.PrintStockMovements),
            nameof(StoreInventoryController.ExportStockMovements), nameof(StoreInventoryController.PrintLowStock), nameof(StoreInventoryController.ExportLowStock)
        ];

        private static readonly string[] _posts =
        [
            nameof(StoreInventoryController.SaveStockIn), nameof(StoreInventoryController.SaveStockOut), nameof(StoreInventoryController.SaveAdjustment),
            nameof(StoreInventoryController.SaveBulkStockIn), nameof(StoreInventoryController.SaveBulkAdjustment), nameof(StoreInventoryController.ReverseMovement)
        ];

        private readonly FakeStoreInventoryService _service = new();

        /// <summary>Gets every action of the controller.</summary>
        public static TheoryData<string> Actions { get; } = [.. _gets, .. _posts];

        /// <summary>Creates the controller over the fake service with an HTTP context.</summary>
        /// <returns>The controller.</returns>
        private StoreInventoryController Create()
        {
            return new StoreInventoryController(_service) { ControllerContext = new ControllerContext { HttpContext = new DefaultHttpContext() } };
        }

        /// <summary>The controller requires a token and the Store Inventory feature, with a Read right enough for the reads.</summary>
        [Fact]
        public void Class_RequiresATokenAndTheStoreInventoryFeature()
        {
            var controller = typeof(StoreInventoryController);
            var access = controller.GetCustomAttribute<FeatureAccessAttribute>()!;

            Assert.NotNull(controller.GetCustomAttribute<AuthorizeAttribute>());
            Assert.Null(controller.GetCustomAttribute<AllowAnonymousAttribute>());
            Assert.Equal(ParishFeature.StoreInventory, access.Feature);
            Assert.False(access.WriteRequired);
            Assert.False(access.ReadIsEnough);
        }

        /// <summary>No action carries its own feature or is anonymous, and each carries the action name of its method.</summary>
        /// <param name="action">The action name.</param>
        [Theory]
        [MemberData(nameof(Actions))]
        public void Actions_UseTheClassFeatureAreNotAnonymousAndCarryTheirNames(string action)
        {
            Assert.Empty(ActionResults.AttributesOf<FeatureAccessAttribute>(typeof(StoreInventoryController), action));
            Assert.Empty(ActionResults.AttributesOf<AllowAnonymousAttribute>(typeof(StoreInventoryController), action));
            Assert.Equal(action, Assert.Single(ActionResults.AttributesOf<ActionNameAttribute>(typeof(StoreInventoryController), action)).Name);
        }

        /// <summary>The controller declares exactly the eighteen actions.</summary>
        [Fact]
        public void Class_DeclaresOnlyTheEighteenActions()
        {
            string[] actions = [.. typeof(StoreInventoryController).GetMethods(BindingFlags.Public | BindingFlags.Instance | BindingFlags.DeclaredOnly).Select(method => method.Name)];

            Assert.Equal(_gets.Concat(_posts).Order(), actions.Order());
            Assert.Equal(18, actions.Length);
        }

        /// <summary>The reads carry the GET verb and the postings the POST verb: a posting is never a GET, so the right is decided by the verb.</summary>
        [Fact]
        public void Actions_CarryTheirVerbs()
        {
            foreach (string action in _gets)
            {
                Assert.Single(ActionResults.AttributesOf<HttpGetAttribute>(typeof(StoreInventoryController), action));
            }

            foreach (string action in _posts)
            {
                Assert.Single(ActionResults.AttributesOf<HttpPostAttribute>(typeof(StoreInventoryController), action));
            }
        }

        /// <summary>The reads bind the query string and the postings the JSON body.</summary>
        [Fact]
        public void Parameters_AreBoundFromTheBodyOrTheQuery()
        {
            var controller = typeof(StoreInventoryController);

            foreach (string action in _posts)
            {
                Assert.NotNull(controller.GetMethod(action)!.GetParameters().Single().GetCustomAttribute<FromBodyAttribute>());
            }

            foreach (string action in _gets.Where(action => action != nameof(StoreInventoryController.GetStockSummary)))
            {
                Assert.NotNull(controller.GetMethod(action)!.GetParameters().Single().GetCustomAttribute<FromQueryAttribute>());
            }

            Assert.Empty(controller.GetMethod(nameof(StoreInventoryController.GetStockSummary))!.GetParameters());
        }

        /// <summary>No request carries a parish, a user, an audit value or a value the server computes, and no action takes one.</summary>
        [Fact]
        public void Requests_DoNotCarryAParishAnAuditValueOrAServerValue()
        {
            Type[] requests =
            [
                typeof(StoreStockBaseDTO), typeof(StoreStockInDTO), typeof(StoreStockOutDTO), typeof(StoreAdjustmentDTO), typeof(StoreAdjustmentRowDTO), typeof(StoreBulkAdjustmentDTO), typeof(StoreStockInRowDTO), typeof(StoreBulkStockInDTO),
                typeof(StoreReversalDTO), typeof(StoreStockBalanceQueryDTO), typeof(StoreLowStockQueryDTO), typeof(StoreStockMovementQueryDTO), typeof(StoreMovementReportQueryDTO),
                typeof(StoreStockItemOptionsQueryDTO)
            ];
            string[] names = [.. requests.SelectMany(type => type.GetProperties()).Select(property => property.Name)];

            Assert.DoesNotContain("ParishId", names);
            Assert.DoesNotContain("UserId", names);
            Assert.DoesNotContain("CreatedBy", names);
            Assert.DoesNotContain("CreatedAt", names);
            Assert.DoesNotContain("QuantityBefore", names);
            Assert.DoesNotContain("QuantityAfter", names);
            Assert.DoesNotContain("QuantityChange", names);
            Assert.DoesNotContain("MovementType", typeof(StoreStockBaseDTO).GetProperties().Select(property => property.Name));
            Assert.All(
                typeof(StoreInventoryController).GetMethods(BindingFlags.Public | BindingFlags.Instance | BindingFlags.DeclaredOnly).SelectMany(method => method.GetParameters()),
                parameter => Assert.False(parameter.Name is "parishId" or "userId"));
        }

        /// <summary>The postings carry the shared columns of the base form and their own.</summary>
        [Fact]
        public void Forms_CarryTheSharedColumns()
        {
            string[] shared = [nameof(StoreStockBaseDTO.ItemId), nameof(StoreStockBaseDTO.MovementDate), nameof(StoreStockBaseDTO.Reference), nameof(StoreStockBaseDTO.Notes), nameof(StoreStockBaseDTO.IdempotencyKey)];

            Assert.Equal(
                shared.Concat([nameof(StoreStockInDTO.Quantity), nameof(StoreStockInDTO.SourceType)]).Order(),
                typeof(StoreStockInDTO).GetProperties().Select(property => property.Name).Order());
            Assert.Equal(
                shared.Concat([nameof(StoreStockOutDTO.Quantity), nameof(StoreStockOutDTO.ReasonCode)]).Order(),
                typeof(StoreStockOutDTO).GetProperties().Select(property => property.Name).Order());
            Assert.Equal(
                shared.Concat([nameof(StoreAdjustmentDTO.CountedQuantity), nameof(StoreAdjustmentDTO.Reason)]).Order(),
                typeof(StoreAdjustmentDTO).GetProperties().Select(property => property.Name).Order());
        }

        /// <summary>Every action passes the request values to its service method, once and in order.</summary>
        /// <returns>A task.</returns>
        [Fact]
        public async Task EveryAction_PassesTheValues()
        {
            var controller = Create();
            var balance = new StoreStockBalanceQueryDTO { Search = "ro", CategoryId = 3 };
            var movements = new StoreStockMovementQueryDTO { ItemId = 5, MovementType = StoreLimits.MovementStockOut };
            var report = new StoreMovementReportQueryDTO { CategoryId = 3 };
            var low = new StoreLowStockQueryDTO { Search = "cr" };
            var options = new StoreStockItemOptionsQueryDTO { Search = "ro" };
            var stockIn = new StoreStockInDTO { ItemId = 5, Quantity = 10, SourceType = StoreLimits.SourcePurchase, IdempotencyKey = "k1" };
            var stockOut = new StoreStockOutDTO { ItemId = 5, Quantity = 2, ReasonCode = StoreLimits.ReasonDamage };
            var adjustment = new StoreAdjustmentDTO { ItemId = 5, CountedQuantity = 20, Reason = "Annual count" };
            var bulkIn = new StoreBulkStockInDTO { Rows = [new StoreStockInRowDTO { ItemId = 5, Quantity = 4 }], SourceType = StoreLimits.SourcePurchase, IdempotencyKey = "k2" };
            var bulk = new StoreBulkAdjustmentDTO { Rows = [new StoreAdjustmentRowDTO { ItemId = 5, CountedQuantity = 2 }], Reason = "Count" };
            var reversal = new StoreReversalDTO { MovementId = 9, Reason = "Mistake" };

            await controller.GetStockBalance(balance);
            Assert.Same(balance, _service.LastArgument);
            await controller.GetStockSummary();
            Assert.Null(_service.LastArgument);
            await controller.GetStockMovements(movements);
            Assert.Same(movements, _service.LastArgument);
            await controller.GetMovementReport(report);
            Assert.Same(report, _service.LastArgument);
            await controller.GetLowStock(low);
            Assert.Same(low, _service.LastArgument);
            await controller.GetStockItemOptions(options);
            Assert.Same(options, _service.LastArgument);
            await controller.PrintStockBalance(balance);
            await controller.ExportStockBalance(balance);
            await controller.PrintStockMovements(movements);
            await controller.ExportStockMovements(movements);
            await controller.PrintLowStock(low);
            await controller.ExportLowStock(low);
            await controller.SaveStockIn(stockIn);
            Assert.Same(stockIn, _service.LastArgument);
            await controller.SaveStockOut(stockOut);
            Assert.Same(stockOut, _service.LastArgument);
            await controller.SaveAdjustment(adjustment);
            Assert.Same(adjustment, _service.LastArgument);
            await controller.SaveBulkStockIn(bulkIn);
            Assert.Same(bulkIn, _service.LastArgument);
            await controller.SaveBulkAdjustment(bulk);
            Assert.Same(bulk, _service.LastArgument);
            await controller.ReverseMovement(reversal);
            Assert.Same(reversal, _service.LastArgument);

            Assert.Equal(
                [
                    nameof(FakeStoreInventoryService.GetStockBalanceAsync), nameof(FakeStoreInventoryService.GetStockSummaryAsync), nameof(FakeStoreInventoryService.GetStockMovementsAsync),
                    nameof(FakeStoreInventoryService.GetMovementReportAsync), nameof(FakeStoreInventoryService.GetLowStockAsync), nameof(FakeStoreInventoryService.GetStockItemOptionsAsync),
                    nameof(FakeStoreInventoryService.PrintStockBalanceAsync), nameof(FakeStoreInventoryService.ExportStockBalanceAsync), nameof(FakeStoreInventoryService.PrintStockMovementsAsync),
                    nameof(FakeStoreInventoryService.ExportStockMovementsAsync), nameof(FakeStoreInventoryService.PrintLowStockAsync), nameof(FakeStoreInventoryService.ExportLowStockAsync),
                    nameof(FakeStoreInventoryService.SaveStockInAsync), nameof(FakeStoreInventoryService.SaveStockOutAsync), nameof(FakeStoreInventoryService.SaveAdjustmentAsync),
                    nameof(FakeStoreInventoryService.SaveBulkStockInAsync), nameof(FakeStoreInventoryService.SaveBulkAdjustmentAsync), nameof(FakeStoreInventoryService.ReverseMovementAsync)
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

            var result = await controller.GetStockBalance(new StoreStockBalanceQueryDTO());

            Assert.Equal(statusCode, ActionResults.StatusOf(result));
            Assert.Same(_service.Answer, Assert.IsAssignableFrom<ObjectResult>(result).Value);
        }

        /// <summary>The postings answer 201 when the service answers Created, and keep the envelope.</summary>
        /// <returns>A task.</returns>
        [Fact]
        public async Task Postings_AnswerCreatedWhenTheServiceDoes()
        {
            _service.Answer = new ResultArgs { StatusCode = ErrorCodes.Created, StatusMessage = ParishMessages.StoreStockAdded };
            var controller = Create();

            var result = await controller.SaveStockIn(new StoreStockInDTO { ItemId = 5, Quantity = 1, SourceType = 1 });

            Assert.Equal(StatusCodes.Status201Created, ActionResults.StatusOf(result));
            Assert.Equal(ParishMessages.StoreStockAdded, Assert.IsType<ResultArgs>(Assert.IsAssignableFrom<ObjectResult>(result).Value).StatusMessage);
        }

        /// <summary>The exports answer the file itself, and the envelope when the service refuses.</summary>
        /// <returns>A task.</returns>
        [Fact]
        public async Task Exports_AnswerTheFileOrTheEnvelope()
        {
            _service.Answer = new ResultArgs { StatusCode = ErrorCodes.Success, StatusMessage = ErrorMessages.DataRetrievedSuccessfully, ResultData = new FileDownloadResult { Content = [1, 2, 3], ContentType = "application/test" } };
            var controller = Create();

            var file = await controller.ExportStockBalance(new StoreStockBalanceQueryDTO());
            Assert.IsType<FileContentResult>(file);

            _service.Answer = new ResultArgs { StatusCode = ErrorCodes.UnprocessableEntity, StatusMessage = ParishMessages.ReportTooManyRowsToExport };
            var refused = await controller.ExportLowStock(new StoreLowStockQueryDTO());
            Assert.Equal(StatusCodes.Status422UnprocessableEntity, ActionResults.StatusOf(refused));
            Assert.IsType<ResultArgs>(Assert.IsAssignableFrom<ObjectResult>(refused).Value);
        }
    }
}
