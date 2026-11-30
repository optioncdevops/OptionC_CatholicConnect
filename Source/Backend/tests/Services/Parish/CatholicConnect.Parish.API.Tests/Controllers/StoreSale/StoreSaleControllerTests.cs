namespace CatholicConnect.Parish.API.Tests.Controllers.StoreSale
{
    /// <summary>
    /// Tests for <see cref="StoreSaleController"/>: the class is protected by the token and the Store Sales feature (120) (Read for the GETs, Read/Write for the POST, decided by the
    /// verb), no action overrides it or is anonymous, each action carries its verb and action name, the reads take the query string and the sale a JSON body, no request carries a
    /// parish, a user, a role, an audit value or a computed value (a price, a total), each action calls its service method once with the request values and maps the status of the
    /// ResultArgs to the HTTP answer with the envelope unchanged (the sale answers 201), and the export answers the file itself.
    /// </summary>
    public class StoreSaleControllerTests
    {
        private static readonly string[] _gets =
        [
            nameof(StoreSaleController.GetSales), nameof(StoreSaleController.GetSale), nameof(StoreSaleController.GetSalesSummary), nameof(StoreSaleController.GetSaleOptions),
            nameof(StoreSaleController.SearchSaleItems), nameof(StoreSaleController.SearchSaleMembers), nameof(StoreSaleController.ExportSales)
        ];

        private readonly FakeStoreSaleService _service = new();

        /// <summary>Gets every action of the controller.</summary>
        public static TheoryData<string> Actions { get; } = [.. _gets, nameof(StoreSaleController.SaveSale)];

        /// <summary>Creates the controller over the fake service with an HTTP context.</summary>
        /// <returns>The controller.</returns>
        private StoreSaleController Create()
        {
            return new StoreSaleController(_service) { ControllerContext = new ControllerContext { HttpContext = new DefaultHttpContext() } };
        }

        /// <summary>The controller requires a token and the Store Sales feature, with the right decided by the verb.</summary>
        [Fact]
        public void Class_RequiresATokenAndTheStoreSalesFeature()
        {
            var controller = typeof(StoreSaleController);
            var access = controller.GetCustomAttribute<FeatureAccessAttribute>()!;

            Assert.NotNull(controller.GetCustomAttribute<AuthorizeAttribute>());
            Assert.Null(controller.GetCustomAttribute<AllowAnonymousAttribute>());
            Assert.Equal(ParishFeature.StoreSales, access.Feature);
            Assert.Equal(120, (int)access.Feature);
            Assert.False(access.WriteRequired);
            Assert.False(access.ReadIsEnough);
        }

        /// <summary>No action carries its own feature or is anonymous, and each carries the action name of its method.</summary>
        /// <param name="action">The action name.</param>
        [Theory]
        [MemberData(nameof(Actions))]
        public void Actions_UseTheClassFeatureAreNotAnonymousAndCarryTheirNames(string action)
        {
            Assert.Empty(ActionResults.AttributesOf<FeatureAccessAttribute>(typeof(StoreSaleController), action));
            Assert.Empty(ActionResults.AttributesOf<AllowAnonymousAttribute>(typeof(StoreSaleController), action));
            Assert.Equal(action, Assert.Single(ActionResults.AttributesOf<ActionNameAttribute>(typeof(StoreSaleController), action)).Name);
        }

        /// <summary>The controller declares exactly the eight actions.</summary>
        [Fact]
        public void Class_DeclaresOnlyTheEightActions()
        {
            string[] actions = [.. typeof(StoreSaleController).GetMethods(BindingFlags.Public | BindingFlags.Instance | BindingFlags.DeclaredOnly).Select(method => method.Name)];

            Assert.Equal(_gets.Append(nameof(StoreSaleController.SaveSale)).Order(), actions.Order());
            Assert.Equal(8, actions.Length);
        }

        /// <summary>The reads carry the GET verb and the sale the POST verb: a sale is never a GET, so the right is decided by the verb.</summary>
        [Fact]
        public void Actions_CarryTheirVerbs()
        {
            foreach (string action in _gets)
            {
                Assert.Single(ActionResults.AttributesOf<HttpGetAttribute>(typeof(StoreSaleController), action));
            }

            Assert.Single(ActionResults.AttributesOf<HttpPostAttribute>(typeof(StoreSaleController), nameof(StoreSaleController.SaveSale)));
        }

        /// <summary>The reads bind the query string and the sale the JSON body.</summary>
        [Fact]
        public void Parameters_AreBoundFromTheBodyOrTheQuery()
        {
            var controller = typeof(StoreSaleController);

            Assert.NotNull(controller.GetMethod(nameof(StoreSaleController.SaveSale))!.GetParameters().Single().GetCustomAttribute<FromBodyAttribute>());
            foreach (string action in _gets.Where(action => action != nameof(StoreSaleController.GetSaleOptions)))
            {
                Assert.NotNull(controller.GetMethod(action)!.GetParameters().Single().GetCustomAttribute<FromQueryAttribute>());
            }

            Assert.Empty(controller.GetMethod(nameof(StoreSaleController.GetSaleOptions))!.GetParameters());
        }

        /// <summary>No request carries a parish, a user, a role, an audit value, a price or a total, and no action takes one.</summary>
        [Fact]
        public void Requests_DoNotCarryAParishARoleAnAuditValueOrAServerValue()
        {
            Type[] requests =
            [
                typeof(StoreSaleBaseDTO), typeof(StoreSaleDTO), typeof(StoreSaleLineDTO), typeof(StoreSalePaymentDTO), typeof(StoreSaleQueryDTO), typeof(StoreSalesPeriodQueryDTO),
                typeof(StoreSaleItemQueryDTO), typeof(StoreSaleMemberQueryDTO), typeof(StoreSaleLookupDTO)
            ];
            string[] names = [.. requests.SelectMany(type => type.GetProperties()).Select(property => property.Name)];

            foreach (string forbidden in new[] { "ParishId", "UserId", "RoleId", "CreatedBy", "CreatedAt" })
            {
                Assert.DoesNotContain(forbidden, names);
            }

            Assert.DoesNotContain("UnitPrice", names);
            Assert.DoesNotContain("Total", names);
            Assert.DoesNotContain("TaxAmount", names);
            Assert.DoesNotContain("DiscountAmount", names);
            Assert.DoesNotContain("ChangeDue", names);
            Assert.All(
                typeof(StoreSaleController).GetMethods(BindingFlags.Public | BindingFlags.Instance | BindingFlags.DeclaredOnly).SelectMany(method => method.GetParameters()),
                parameter => Assert.False(parameter.Name is "parishId" or "userId" or "roleId"));
        }

        /// <summary>The sale carries the shared columns of the base form and its own.</summary>
        [Fact]
        public void Sale_CarriesTheSharedColumns()
        {
            string[] shared = [nameof(StoreSaleBaseDTO.Notes), nameof(StoreSaleBaseDTO.IdempotencyKey)];

            Assert.Equal(
                shared.Concat([nameof(StoreSaleDTO.MemberId), nameof(StoreSaleDTO.CustomerName), nameof(StoreSaleDTO.DiscountType), nameof(StoreSaleDTO.DiscountValue), nameof(StoreSaleDTO.Lines), nameof(StoreSaleDTO.Payments)]).Order(),
                typeof(StoreSaleDTO).GetProperties().Select(property => property.Name).Order());
        }

        /// <summary>Every action passes the request values to its service method, once and in order.</summary>
        /// <returns>A task.</returns>
        [Fact]
        public async Task EveryAction_PassesTheValues()
        {
            var controller = Create();
            var list = new StoreSaleQueryDTO { Search = "R-0", PaymentMethod = StoreLimits.PaymentMethodCash };
            var lookup = new StoreSaleLookupDTO { ReceiptNumber = "R-000001" };
            var period = new StoreSalesPeriodQueryDTO { DateFrom = new DateTime(2026, 11, 1) };
            var items = new StoreSaleItemQueryDTO { Search = "ro" };
            var members = new StoreSaleMemberQueryDTO { Search = "ma" };
            var sale = new StoreSaleDTO { IdempotencyKey = "k1", Lines = [new StoreSaleLineDTO { ItemId = 5, Quantity = 2 }], Payments = [new StoreSalePaymentDTO { Method = StoreLimits.PaymentMethodCash, Amount = 20m }] };

            await controller.GetSales(list);
            Assert.Same(list, _service.LastArgument);
            await controller.GetSale(lookup);
            Assert.Same(lookup, _service.LastArgument);
            await controller.GetSalesSummary(period);
            Assert.Same(period, _service.LastArgument);
            await controller.GetSaleOptions();
            Assert.Null(_service.LastArgument);
            await controller.SearchSaleItems(items);
            Assert.Same(items, _service.LastArgument);
            await controller.SearchSaleMembers(members);
            Assert.Same(members, _service.LastArgument);
            await controller.ExportSales(list);
            Assert.Same(list, _service.LastArgument);
            await controller.SaveSale(sale);
            Assert.Same(sale, _service.LastArgument);

            Assert.Equal(
                [
                    nameof(FakeStoreSaleService.GetSalesAsync), nameof(FakeStoreSaleService.GetSaleAsync), nameof(FakeStoreSaleService.GetSalesSummaryAsync), nameof(FakeStoreSaleService.GetSaleOptionsAsync),
                    nameof(FakeStoreSaleService.SearchSaleItemsAsync), nameof(FakeStoreSaleService.SearchSaleMembersAsync), nameof(FakeStoreSaleService.ExportSalesAsync), nameof(FakeStoreSaleService.SaveSaleAsync)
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

            var result = await controller.GetSales(new StoreSaleQueryDTO());

            Assert.Equal(statusCode, ActionResults.StatusOf(result));
            Assert.Same(_service.Answer, Assert.IsAssignableFrom<ObjectResult>(result).Value);
        }

        /// <summary>The sale answers 201 when the service answers Created, and 422 for a refused discount, and keeps the envelope.</summary>
        /// <returns>A task.</returns>
        [Fact]
        public async Task SaveSale_AnswersCreatedOrTheRefusal()
        {
            _service.Answer = new ResultArgs { StatusCode = ErrorCodes.Created, StatusMessage = ParishMessages.StoreSaleSaved };
            var controller = Create();

            var created = await controller.SaveSale(new StoreSaleDTO());
            Assert.Equal(StatusCodes.Status201Created, ActionResults.StatusOf(created));
            Assert.Equal(ParishMessages.StoreSaleSaved, Assert.IsType<ResultArgs>(Assert.IsAssignableFrom<ObjectResult>(created).Value).StatusMessage);

            _service.Answer = new ResultArgs { StatusCode = ErrorCodes.UnprocessableEntity, StatusMessage = ParishMessages.StoreDiscountNotAllowed };
            var refused = await controller.SaveSale(new StoreSaleDTO());
            Assert.Equal(StatusCodes.Status422UnprocessableEntity, ActionResults.StatusOf(refused));
        }

        /// <summary>The export answers the file itself, and the envelope when the service refuses.</summary>
        /// <returns>A task.</returns>
        [Fact]
        public async Task ExportSales_AnswersTheFileOrTheEnvelope()
        {
            _service.Answer = new ResultArgs { StatusCode = ErrorCodes.Success, StatusMessage = ErrorMessages.DataRetrievedSuccessfully, ResultData = new FileDownloadResult { Content = [1, 2, 3], ContentType = "application/test" } };
            var controller = Create();

            var file = await controller.ExportSales(new StoreSaleQueryDTO());
            Assert.IsType<FileContentResult>(file);

            _service.Answer = new ResultArgs { StatusCode = ErrorCodes.UnprocessableEntity, StatusMessage = ParishMessages.ReportTooManyRowsToExport };
            var refused = await controller.ExportSales(new StoreSaleQueryDTO());
            Assert.Equal(StatusCodes.Status422UnprocessableEntity, ActionResults.StatusOf(refused));
            Assert.IsType<ResultArgs>(Assert.IsAssignableFrom<ObjectResult>(refused).Value);
        }
    }
}
