namespace CatholicConnect.Parish.API.Tests.Controllers.StoreReturn
{
    /// <summary>
    /// Tests for <see cref="StoreReturnController"/>: the class is protected by the token and the Store Returns And Refunds feature (121, Admin and Pastor by default), no action
    /// overrides it or is anonymous, each action carries its verb and action name, the reads take the query string and the return a JSON body, no request carries a parish, a user,
    /// an audit value or a computed refund, each action calls its service method once and maps the status of the ResultArgs to the HTTP answer with the envelope unchanged (the
    /// return answers 201), and the export answers the file itself.
    /// </summary>
    public class StoreReturnControllerTests
    {
        private static readonly string[] _gets =
        [
            nameof(StoreReturnController.GetReturns), nameof(StoreReturnController.GetReturn), nameof(StoreReturnController.GetSaleForReturn), nameof(StoreReturnController.ExportReturns)
        ];

        private readonly FakeStoreReturnService _service = new();

        /// <summary>Gets every action of the controller.</summary>
        public static TheoryData<string> Actions { get; } = [.. _gets, nameof(StoreReturnController.SaveReturn)];

        /// <summary>Creates the controller over the fake service with an HTTP context.</summary>
        /// <returns>The controller.</returns>
        private StoreReturnController Create()
        {
            return new StoreReturnController(_service) { ControllerContext = new ControllerContext { HttpContext = new DefaultHttpContext() } };
        }

        /// <summary>The controller requires a token and the Store Returns And Refunds feature, with the right decided by the verb.</summary>
        [Fact]
        public void Class_RequiresATokenAndTheStoreReturnsFeature()
        {
            var controller = typeof(StoreReturnController);
            var access = controller.GetCustomAttribute<FeatureAccessAttribute>()!;

            Assert.NotNull(controller.GetCustomAttribute<AuthorizeAttribute>());
            Assert.Null(controller.GetCustomAttribute<AllowAnonymousAttribute>());
            Assert.Equal(ParishFeature.StoreReturns, access.Feature);
            Assert.Equal(121, (int)access.Feature);
            Assert.False(access.WriteRequired);
            Assert.False(access.ReadIsEnough);
        }

        /// <summary>No action carries its own feature or is anonymous, and each carries the action name of its method.</summary>
        /// <param name="action">The action name.</param>
        [Theory]
        [MemberData(nameof(Actions))]
        public void Actions_UseTheClassFeatureAreNotAnonymousAndCarryTheirNames(string action)
        {
            Assert.Empty(ActionResults.AttributesOf<FeatureAccessAttribute>(typeof(StoreReturnController), action));
            Assert.Empty(ActionResults.AttributesOf<AllowAnonymousAttribute>(typeof(StoreReturnController), action));
            Assert.Equal(action, Assert.Single(ActionResults.AttributesOf<ActionNameAttribute>(typeof(StoreReturnController), action)).Name);
        }

        /// <summary>The controller declares exactly the five actions, the reads as GET and the return as POST with a body.</summary>
        [Fact]
        public void Class_DeclaresTheFiveActionsWithTheirVerbs()
        {
            string[] actions = [.. typeof(StoreReturnController).GetMethods(BindingFlags.Public | BindingFlags.Instance | BindingFlags.DeclaredOnly).Select(method => method.Name)];

            Assert.Equal(_gets.Append(nameof(StoreReturnController.SaveReturn)).Order(), actions.Order());
            foreach (string action in _gets)
            {
                Assert.Single(ActionResults.AttributesOf<HttpGetAttribute>(typeof(StoreReturnController), action));
                Assert.NotNull(typeof(StoreReturnController).GetMethod(action)!.GetParameters().Single().GetCustomAttribute<FromQueryAttribute>());
            }

            Assert.Single(ActionResults.AttributesOf<HttpPostAttribute>(typeof(StoreReturnController), nameof(StoreReturnController.SaveReturn)));
            Assert.NotNull(typeof(StoreReturnController).GetMethod(nameof(StoreReturnController.SaveReturn))!.GetParameters().Single().GetCustomAttribute<FromBodyAttribute>());
        }

        /// <summary>No request carries a parish, a user (the approver), an audit value or a refund the server computes.</summary>
        [Fact]
        public void Requests_DoNotCarryAParishAnApproverOrARefund()
        {
            Type[] requests = [typeof(StoreReturnDTO), typeof(StoreReturnLineDTO), typeof(StoreReturnQueryDTO), typeof(StoreReturnIdDTO)];
            string[] names = [.. requests.SelectMany(type => type.GetProperties()).Select(property => property.Name)];

            foreach (string forbidden in new[] { "ParishId", "UserId", "ApprovedBy", "CreatedBy", "CreatedAt", "RefundAmount", "ReturnNumber" })
            {
                Assert.DoesNotContain(forbidden, names);
            }

            Assert.Equal(
                [nameof(StoreReturnDTO.IdempotencyKey), nameof(StoreReturnDTO.Lines), nameof(StoreReturnDTO.Notes), nameof(StoreReturnDTO.Reason), nameof(StoreReturnDTO.RefundMethod), nameof(StoreReturnDTO.SaleId)],
                typeof(StoreReturnDTO).GetProperties().Select(property => property.Name).Order());
        }

        /// <summary>Every action passes the request values to its service method, once and in order.</summary>
        /// <returns>A task.</returns>
        [Fact]
        public async Task EveryAction_PassesTheValues()
        {
            var controller = Create();
            var list = new StoreReturnQueryDTO { Search = "RT-0", SaleId = 4 };
            var id = new StoreReturnIdDTO { ReturnId = 9 };
            var lookup = new StoreSaleLookupDTO { ReceiptNumber = "R-000001" };
            var form = new StoreReturnDTO { SaleId = 4, Reason = "Wrong item", RefundMethod = StoreLimits.PaymentMethodCash, IdempotencyKey = "k1", Lines = [new StoreReturnLineDTO { SaleLineId = 2, Quantity = 1, Restock = true }] };

            await controller.GetReturns(list);
            Assert.Same(list, _service.LastArgument);
            await controller.GetReturn(id);
            Assert.Same(id, _service.LastArgument);
            await controller.GetSaleForReturn(lookup);
            Assert.Same(lookup, _service.LastArgument);
            await controller.ExportReturns(list);
            Assert.Same(list, _service.LastArgument);
            await controller.SaveReturn(form);
            Assert.Same(form, _service.LastArgument);

            Assert.Equal(
                [
                    nameof(FakeStoreReturnService.GetReturnsAsync), nameof(FakeStoreReturnService.GetReturnAsync), nameof(FakeStoreReturnService.GetSaleForReturnAsync),
                    nameof(FakeStoreReturnService.ExportReturnsAsync), nameof(FakeStoreReturnService.SaveReturnAsync)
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

            var result = await controller.GetReturns(new StoreReturnQueryDTO());

            Assert.Equal(statusCode, ActionResults.StatusOf(result));
            Assert.Same(_service.Answer, Assert.IsAssignableFrom<ObjectResult>(result).Value);
        }

        /// <summary>The return answers 201 when the service answers Created, and keeps the envelope.</summary>
        /// <returns>A task.</returns>
        [Fact]
        public async Task SaveReturn_AnswersCreatedWhenTheServiceDoes()
        {
            _service.Answer = new ResultArgs { StatusCode = ErrorCodes.Created, StatusMessage = ParishMessages.StoreReturnSaved };
            var controller = Create();

            var result = await controller.SaveReturn(new StoreReturnDTO());

            Assert.Equal(StatusCodes.Status201Created, ActionResults.StatusOf(result));
            Assert.Equal(ParishMessages.StoreReturnSaved, Assert.IsType<ResultArgs>(Assert.IsAssignableFrom<ObjectResult>(result).Value).StatusMessage);
        }

        /// <summary>The export answers the file itself, and the envelope when the service refuses.</summary>
        /// <returns>A task.</returns>
        [Fact]
        public async Task ExportReturns_AnswersTheFileOrTheEnvelope()
        {
            _service.Answer = new ResultArgs { StatusCode = ErrorCodes.Success, StatusMessage = ErrorMessages.DataRetrievedSuccessfully, ResultData = new FileDownloadResult { Content = [1, 2, 3], ContentType = "application/test" } };
            var controller = Create();

            Assert.IsType<FileContentResult>(await controller.ExportReturns(new StoreReturnQueryDTO()));

            _service.Answer = new ResultArgs { StatusCode = ErrorCodes.UnprocessableEntity, StatusMessage = ParishMessages.ReportTooManyRowsToExport };
            var refused = await controller.ExportReturns(new StoreReturnQueryDTO());
            Assert.Equal(StatusCodes.Status422UnprocessableEntity, ActionResults.StatusOf(refused));
        }
    }
}
