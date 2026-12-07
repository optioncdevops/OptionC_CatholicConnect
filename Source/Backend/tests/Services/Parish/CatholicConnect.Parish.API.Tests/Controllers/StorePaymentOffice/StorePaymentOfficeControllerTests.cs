namespace CatholicConnect.Parish.API.Tests.Controllers.StorePaymentOffice
{
    /// <summary>
    /// Tests for <see cref="StorePaymentOfficeController"/>: the class is protected by the token and the Online Payment feature (126) (Read for the GET, Read/Write for the POST, decided
    /// by the verb), no action overrides it or is anonymous, each action carries its verb and action name, the reads bind the query string and the writes the JSON body, the write
    /// forms carry no parish, user, audit or passphrase value, each action calls its service method once with the request values and maps the status of the ResultArgs to the HTTP
    /// answer with the envelope unchanged.
    /// </summary>
    public class StorePaymentOfficeControllerTests
    {
        private readonly FakeStorePaymentOfficeService _service = new();

        /// <summary>Gets every GET action of the controller.</summary>
        public static string[] ReadActions { get; } = [nameof(StorePaymentOfficeController.GetPaymentSettings), nameof(StorePaymentOfficeController.GetPaymentAccount), nameof(StorePaymentOfficeController.GetPayments), nameof(StorePaymentOfficeController.GetPayment), nameof(StorePaymentOfficeController.GetPaymentReport), nameof(StorePaymentOfficeController.ExportPayments)];

        /// <summary>Gets every POST action of the controller.</summary>
        public static string[] WriteActions { get; } = [nameof(StorePaymentOfficeController.SavePaymentSettings), nameof(StorePaymentOfficeController.SavePaymentAccount), nameof(StorePaymentOfficeController.RequestRefund), nameof(StorePaymentOfficeController.RetryRefund), nameof(StorePaymentOfficeController.MarkRefundDone)];

        /// <summary>Gets every action of the controller.</summary>
        public static TheoryData<string> Actions { get; } = [.. ReadActions, .. WriteActions];

        /// <summary>Creates the controller over the fake service with an HTTP context.</summary>
        /// <returns>The controller.</returns>
        private StorePaymentOfficeController Create()
        {
            return new StorePaymentOfficeController(_service) { ControllerContext = new ControllerContext { HttpContext = new DefaultHttpContext() } };
        }

        /// <summary>The controller requires a token and the Online Payment feature 126, with the right decided by the verb.</summary>
        [Fact]
        public void Class_RequiresATokenAndTheOnlinePaymentFeature()
        {
            var controller = typeof(StorePaymentOfficeController);
            var access = controller.GetCustomAttribute<FeatureAccessAttribute>()!;

            Assert.NotNull(controller.GetCustomAttribute<AuthorizeAttribute>());
            Assert.Null(controller.GetCustomAttribute<AllowAnonymousAttribute>());
            Assert.Equal(ParishFeature.StoreOnlinePayment, access.Feature);
            Assert.Equal(126, (int)access.Feature);
            Assert.False(access.WriteRequired);
            Assert.False(access.ReadIsEnough);
        }

        /// <summary>No action carries its own feature or is anonymous, and each carries the action name of its method.</summary>
        /// <param name="action">The action name.</param>
        [Theory]
        [MemberData(nameof(Actions))]
        public void Actions_UseTheClassFeatureAreNotAnonymousAndCarryTheirNames(string action)
        {
            Assert.Empty(ActionResults.AttributesOf<FeatureAccessAttribute>(typeof(StorePaymentOfficeController), action));
            Assert.Empty(ActionResults.AttributesOf<AllowAnonymousAttribute>(typeof(StorePaymentOfficeController), action));
            Assert.Equal(action, Assert.Single(ActionResults.AttributesOf<ActionNameAttribute>(typeof(StorePaymentOfficeController), action)).Name);
        }

        /// <summary>The reads carry the GET verb and the writes the POST verb, and the writes bind the JSON body.</summary>
        [Fact]
        public void Actions_CarryTheirVerbsAndBinding()
        {
            foreach (string action in ReadActions)
            {
                Assert.Single(ActionResults.AttributesOf<HttpGetAttribute>(typeof(StorePaymentOfficeController), action));
            }

            foreach (string action in WriteActions)
            {
                Assert.Single(ActionResults.AttributesOf<HttpPostAttribute>(typeof(StorePaymentOfficeController), action));
                Assert.NotNull(typeof(StorePaymentOfficeController).GetMethod(action)!.GetParameters().Single().GetCustomAttribute<FromBodyAttribute>());
            }

            Assert.NotNull(typeof(StorePaymentOfficeController).GetMethod(nameof(StorePaymentOfficeController.GetPayments))!.GetParameters().Single().GetCustomAttribute<FromQueryAttribute>());
        }

        /// <summary>The write forms carry only their own columns: no parish, user, audit or passphrase value, and the account key is the only secret (write-only).</summary>
        [Fact]
        public void Requests_CarryOnlyTheirOwnColumns()
        {
            Assert.Equal(new[] { nameof(StorePaymentSettingDTO.OnlinePaymentEnabled), nameof(StorePaymentSettingDTO.AllowPayAtPickup), nameof(StorePaymentSettingDTO.PaymentHoldMinutes) }.Order(), typeof(StorePaymentSettingDTO).GetProperties().Select(property => property.Name).Order());
            Assert.Equal(new[] { nameof(StorePaymentAccountDTO.ProviderOrganizationId), nameof(StorePaymentAccountDTO.OrgKey), nameof(StorePaymentAccountDTO.AppKey), nameof(StorePaymentAccountDTO.IsCardEnabled), nameof(StorePaymentAccountDTO.IsAchEnabled) }.Order(), typeof(StorePaymentAccountDTO).GetProperties().Select(property => property.Name).Order());
            Assert.Equal(new[] { nameof(StorePaymentRefundRequestDTO.OrderId), nameof(StorePaymentRefundRequestDTO.ReturnId), nameof(StorePaymentRefundRequestDTO.Amount), nameof(StorePaymentRefundRequestDTO.Reason), nameof(StorePaymentRefundRequestDTO.IdempotencyKey) }.Order(), typeof(StorePaymentRefundRequestDTO).GetProperties().Select(property => property.Name).Order());
            Assert.Equal(new[] { nameof(StorePaymentRefundIdDTO.RefundId), nameof(StorePaymentRefundIdDTO.AttemptId) }.Order(), typeof(StorePaymentRefundIdDTO).GetProperties().Select(property => property.Name).Order());
            Assert.Equal(new[] { nameof(StorePaymentRefundDoneDTO.RefundId), nameof(StorePaymentRefundDoneDTO.GatewayRefundReference) }.Order(), typeof(StorePaymentRefundDoneDTO).GetProperties().Select(property => property.Name).Order());
        }

        /// <summary>No result of the office answers a merchant key: the settings result has only a boolean about it.</summary>
        [Fact]
        public void Results_NeverCarryTheMerchantKey()
        {
            Assert.DoesNotContain(typeof(StorePaymentSettingResult).GetProperties(), property => property.Name.Contains("OrgKey", StringComparison.OrdinalIgnoreCase));
            Assert.DoesNotContain(typeof(StorePaymentAccountOutcomeResult).GetProperties(), property => property.Name is "OrgKey" or "AppKey");
            Assert.DoesNotContain(typeof(StorePaymentAccountResult).GetProperties(), property => property.Name is "OrgKey" or "AppKey");
            Assert.All(typeof(StorePaymentAttemptResult).GetProperties().Where(property => property.Name is "OrgKey" or "MemberEmail" or "MemberFirstName" or "MemberLastName"), property => Assert.NotNull(property.GetCustomAttribute<System.Text.Json.Serialization.JsonIgnoreAttribute>()));
        }

        /// <summary>Each action passes the request values to its service method, once and in order.</summary>
        /// <returns>A task.</returns>
        [Fact]
        public async Task EveryAction_PassesTheValues()
        {
            var controller = Create();
            var query = new StorePaymentQueryDTO { PageNumber = 2 };
            var id = new StorePaymentIdDTO { AttemptId = 41 };
            var days = new StorePaymentReportQueryDTO();
            var settings = new StorePaymentSettingDTO { PaymentHoldMinutes = 30 };
            var account = new StorePaymentAccountDTO { ProviderOrganizationId = 5 };
            var request = new StorePaymentRefundRequestDTO { OrderId = 7, Reason = "x", IdempotencyKey = "K" };
            var retry = new StorePaymentRefundIdDTO { RefundId = 5, AttemptId = 41 };
            var done = new StorePaymentRefundDoneDTO { RefundId = 5, GatewayRefundReference = "R" };

            await controller.GetPaymentSettings();
            Assert.Null(_service.LastArgument);
            await controller.GetPaymentAccount();
            Assert.Null(_service.LastArgument);
            await controller.GetPayments(query);
            Assert.Same(query, _service.LastArgument);
            await controller.GetPayment(id);
            Assert.Same(id, _service.LastArgument);
            await controller.GetPaymentReport(days);
            Assert.Same(days, _service.LastArgument);
            await controller.SavePaymentSettings(settings);
            Assert.Same(settings, _service.LastArgument);
            await controller.SavePaymentAccount(account);
            Assert.Same(account, _service.LastArgument);
            await controller.RequestRefund(request);
            Assert.Same(request, _service.LastArgument);
            await controller.RetryRefund(retry);
            Assert.Same(retry, _service.LastArgument);
            await controller.MarkRefundDone(done);
            Assert.Same(done, _service.LastArgument);

            Assert.Equal(
                [
                    nameof(FakeStorePaymentOfficeService.GetPaymentSettingsAsync), nameof(FakeStorePaymentOfficeService.GetPaymentAccountAsync), nameof(FakeStorePaymentOfficeService.GetPaymentsAsync), nameof(FakeStorePaymentOfficeService.GetPaymentAsync), nameof(FakeStorePaymentOfficeService.GetPaymentReportAsync),
                    nameof(FakeStorePaymentOfficeService.SavePaymentSettingsAsync), nameof(FakeStorePaymentOfficeService.SavePaymentAccountAsync), nameof(FakeStorePaymentOfficeService.RequestRefundAsync), nameof(FakeStorePaymentOfficeService.RetryRefundAsync),
                    nameof(FakeStorePaymentOfficeService.MarkRefundDoneAsync)
                ],
                _service.Calls);
        }

        /// <summary>The status of the ResultArgs becomes the HTTP status and the envelope is returned unchanged.</summary>
        /// <param name="statusCode">The status of the service answer.</param>
        /// <returns>A task.</returns>
        [Theory]
        [InlineData(ErrorCodes.Success)]
        [InlineData(ErrorCodes.Created)]
        [InlineData(ErrorCodes.NotFound)]
        [InlineData(ErrorCodes.Conflict)]
        [InlineData(ErrorCodes.UnprocessableEntity)]
        [InlineData(ErrorCodes.Forbidden)]
        [InlineData(503)]
        public async Task Actions_MapTheStatusAndKeepTheEnvelope(int statusCode)
        {
            _service.Answer = new ResultArgs { StatusCode = statusCode, StatusMessage = "Any Message." };
            var controller = Create();

            var read = await controller.GetPayments(new StorePaymentQueryDTO());
            var refund = await controller.RequestRefund(new StorePaymentRefundRequestDTO());

            Assert.Equal(statusCode, ActionResults.StatusOf(read));
            Assert.Equal(statusCode, ActionResults.StatusOf(refund));
            Assert.Same(_service.Answer, Assert.IsAssignableFrom<ObjectResult>(refund).Value);
        }

        /// <summary>The export answers the file itself, and the envelope when the service refuses.</summary>
        /// <returns>A task.</returns>
        [Fact]
        public async Task ExportPayments_AnswersTheFileOrTheEnvelope()
        {
            _service.Answer = new ResultArgs { StatusCode = ErrorCodes.Success, StatusMessage = ErrorMessages.DataRetrievedSuccessfully, ResultData = new FileDownloadResult { Content = [1, 2, 3], ContentType = "application/octet-stream" } };
            var controller = Create();
            var query = new StorePaymentQueryDTO();

            var file = await controller.ExportPayments(query);
            Assert.IsType<FileContentResult>(file);
            Assert.Same(query, _service.LastArgument);

            _service.Answer = new ResultArgs { StatusCode = ErrorCodes.UnprocessableEntity, StatusMessage = ParishMessages.ReportTooManyRowsToExport };
            var refused = await controller.ExportPayments(new StorePaymentQueryDTO());
            Assert.Equal(StatusCodes.Status422UnprocessableEntity, ActionResults.StatusOf(refused));
            Assert.IsType<ResultArgs>(Assert.IsAssignableFrom<ObjectResult>(refused).Value);
        }
    }
}
