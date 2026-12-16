namespace CatholicConnect.ParishAcutis.API.Tests.Controllers.CfrSync
{
    /// <summary>
    /// Tests for <see cref="CfrSyncDioceseController"/> and <see cref="CfrSyncParishController"/>: each class is protected by the token and its own menu right, each action has its verb and its catalog
    /// name, calls the service once with its own kind and the bound argument, and maps the status of the ResultArgs to the HTTP answer; no body carries an identity, a caller or a password.
    /// </summary>
    public class CfrSyncControllerTests
    {
        private readonly FakeCfrSyncService _service = new();

        private CfrSyncDioceseController DioceseController()
        {
            return new CfrSyncDioceseController(_service) { ControllerContext = new ControllerContext { HttpContext = new DefaultHttpContext() } };
        }

        private CfrSyncParishController ParishController()
        {
            return new CfrSyncParishController(_service) { ControllerContext = new ControllerContext { HttpContext = new DefaultHttpContext() } };
        }

        [Fact]
        public void Classes_RequireATokenAndTheirOwnRight()
        {
            Assert.NotNull(typeof(CfrSyncDioceseController).GetCustomAttribute<AuthorizeAttribute>());
            Assert.NotNull(typeof(CfrSyncParishController).GetCustomAttribute<AuthorizeAttribute>());
            Assert.Equal(ParishAcutisFeature.CfrSync, typeof(CfrSyncDioceseController).GetCustomAttribute<FeatureAccessAttribute>()!.Feature);
            Assert.Equal(ParishAcutisFeature.CfrSync, typeof(CfrSyncParishController).GetCustomAttribute<FeatureAccessAttribute>()!.Feature);
            Assert.Equal(10, (int)ParishAcutisFeature.CfrSync);
        }

        [Theory]
        [InlineData(typeof(CfrSyncDioceseController))]
        [InlineData(typeof(CfrSyncParishController))]
        public void Actions_HaveTheExpectedVerbsAndCatalogNames(Type controller)
        {
            ArgumentNullException.ThrowIfNull(controller);
            Assert.Single(ActionResults.AttributesOf<HttpGetAttribute>(controller, "GetCfrSyncStatus"));
            Assert.Single(ActionResults.AttributesOf<HttpGetAttribute>(controller, "GetCfrSyncList"));
            Assert.Single(ActionResults.AttributesOf<HttpGetAttribute>(controller, "GetCfrSyncAudit"));
            Assert.Single(ActionResults.AttributesOf<HttpPostAttribute>(controller, "RunCfrSync"));
            Assert.Single(ActionResults.AttributesOf<HttpPostAttribute>(controller, "RetryCfrSyncRow"));
            Assert.Equal(ApiActionName.ParishAcutis.GetCfrSyncStatus, Assert.Single(ActionResults.AttributesOf<ActionNameAttribute>(controller, "GetCfrSyncStatus")).Name);
            Assert.Equal(ApiActionName.ParishAcutis.GetCfrSyncList, Assert.Single(ActionResults.AttributesOf<ActionNameAttribute>(controller, "GetCfrSyncList")).Name);
            Assert.Equal(ApiActionName.ParishAcutis.GetCfrSyncAudit, Assert.Single(ActionResults.AttributesOf<ActionNameAttribute>(controller, "GetCfrSyncAudit")).Name);
            Assert.Equal(ApiActionName.ParishAcutis.RunCfrSync, Assert.Single(ActionResults.AttributesOf<ActionNameAttribute>(controller, "RunCfrSync")).Name);
            Assert.Equal(ApiActionName.ParishAcutis.RetryCfrSyncRow, Assert.Single(ActionResults.AttributesOf<ActionNameAttribute>(controller, "RetryCfrSyncRow")).Name);
        }

        [Theory]
        [InlineData(typeof(CfrSyncDioceseController))]
        [InlineData(typeof(CfrSyncParishController))]
        public void Actions_BindTheirArgumentFromTheQueryOrTheBody(Type controller)
        {
            ArgumentNullException.ThrowIfNull(controller);
            Assert.NotNull(controller.GetMethod("GetCfrSyncList")!.GetParameters().Single().GetCustomAttribute<FromQueryAttribute>());
            Assert.NotNull(controller.GetMethod("GetCfrSyncAudit")!.GetParameters().Single().GetCustomAttribute<FromQueryAttribute>());
            Assert.NotNull(controller.GetMethod("RunCfrSync")!.GetParameters().First().GetCustomAttribute<FromBodyAttribute>());
            Assert.NotNull(controller.GetMethod("RetryCfrSyncRow")!.GetParameters().First().GetCustomAttribute<FromBodyAttribute>());
            Assert.Empty(controller.GetMethod("GetCfrSyncStatus")!.GetParameters());
        }

        [Theory]
        [InlineData(typeof(CfrSyncDioceseController), CfrSyncKind.Diocese)]
        [InlineData(typeof(CfrSyncParishController), CfrSyncKind.Parish)]
        public async Task GetCfrSyncHistory_IsAQueryBoundGetThatCallsTheServiceWithItsKind(Type controllerType, CfrSyncKind kind)
        {
            ArgumentNullException.ThrowIfNull(controllerType);
            Assert.Single(ActionResults.AttributesOf<HttpGetAttribute>(controllerType, "GetCfrSyncHistory"));
            Assert.Equal(ApiActionName.ParishAcutis.GetCfrSyncHistory, Assert.Single(ActionResults.AttributesOf<ActionNameAttribute>(controllerType, "GetCfrSyncHistory")).Name);
            Assert.NotNull(controllerType.GetMethod("GetCfrSyncHistory")!.GetParameters().Single().GetCustomAttribute<FromQueryAttribute>());
            var query = new CfrSyncHistoryQueryDTO { PageNumber = 2, PageSize = 25, Status = CfrSyncStatus.Failed };

            var result = kind == CfrSyncKind.Diocese ? await DioceseController().GetCfrSyncHistory(query) : await ParishController().GetCfrSyncHistory(query);

            Assert.Equal(StatusCodes.Status200OK, ActionResults.StatusOf(result));
            Assert.Equal(kind, _service.LastKind);
            Assert.Same(query, _service.LastArgument);
            Assert.Equal([nameof(ICfrSyncService.GetCfrSyncHistoryAsync)], _service.Calls);
        }

        [Fact]
        public void RequestBodies_DoNotCarryAKindACallerAnAuditValueOrAPassword()
        {
            foreach (var type in new[] { typeof(CfrSyncRunDTO), typeof(CfrSyncRetryDTO), typeof(CfrSyncAuditQueryDTO), typeof(CfrSyncQueryDTO), typeof(CfrSyncHistoryQueryDTO) })
            {
                string[] names = [.. type.GetProperties().Select(property => property.Name)];

                Assert.DoesNotContain("Kind", names);
                Assert.DoesNotContain("TriggeredBy", names);
                Assert.DoesNotContain("CreatedBy", names);
                Assert.DoesNotContain("UpdatedBy", names);
                Assert.DoesNotContain("UserId", names);
                Assert.DoesNotContain(names, name => name.Contains("Password", StringComparison.OrdinalIgnoreCase));
                Assert.DoesNotContain(names, name => name.Contains("Secret", StringComparison.OrdinalIgnoreCase));
            }
        }

        [Fact]
        public void Results_ReturnedToTheClientNeverCarryAPasswordOrASecret()
        {
            foreach (var type in new[] { typeof(CfrSyncStatusResult), typeof(CfrSyncEntityCountResult), typeof(CfrSyncListResult), typeof(CfrSyncAuditResult), typeof(CfrSyncRunResult), typeof(CfrSyncRowResult) })
            {
                string[] names = [.. type.GetProperties().Select(property => property.Name)];

                Assert.DoesNotContain(names, name => name.Contains("Password", StringComparison.OrdinalIgnoreCase));
                Assert.DoesNotContain(names, name => name.Contains("Secret", StringComparison.OrdinalIgnoreCase));
                Assert.DoesNotContain(names, name => name.Contains("Token", StringComparison.OrdinalIgnoreCase));
            }
        }

        [Fact]
        public void SourceRow_ItsPasswordIsNeverSerialized()
        {
            var row = new CfrSyncSourceResult { EntityId = 1, Password = "S3cret!Pw" };

            string json = System.Text.Json.JsonSerializer.Serialize(row);

            Assert.DoesNotContain("S3cret!Pw", json, StringComparison.Ordinal);
            Assert.NotNull(typeof(CfrSyncSourceResult).GetProperty(nameof(CfrSyncSourceResult.Password))!.GetCustomAttribute<System.Text.Json.Serialization.JsonIgnoreAttribute>());
        }

        [Fact]
        public async Task DioceseController_EveryAction_CallsTheServiceOnceWithTheDioceseKind()
        {
            var list = new CfrSyncQueryDTO { PageNumber = 2, PageSize = 5, Search = "ab", EntityType = CfrSyncEntityType.DioceseUser, Status = CfrSyncStatus.Failed };
            var audit = new CfrSyncAuditQueryDTO { EntityType = CfrSyncEntityType.DioceseUser, EntityId = 9 };
            var run = new CfrSyncRunDTO { Scope = CfrSyncScope.One, EntityId = 5, DryRun = true };
            var retry = new CfrSyncRetryDTO { EntityType = CfrSyncEntityType.Diocese, EntityId = 12 };
            var controller = DioceseController();

            Assert.Equal(StatusCodes.Status200OK, ActionResults.StatusOf(await controller.GetCfrSyncStatus()));
            Assert.Equal(CfrSyncKind.Diocese, _service.LastKind);
            Assert.Equal(StatusCodes.Status200OK, ActionResults.StatusOf(await controller.GetCfrSyncList(list)));
            Assert.Same(list, _service.LastArgument);
            Assert.Equal(StatusCodes.Status200OK, ActionResults.StatusOf(await controller.GetCfrSyncAudit(audit)));
            Assert.Same(audit, _service.LastArgument);
            Assert.Equal(StatusCodes.Status200OK, ActionResults.StatusOf(await controller.RunCfrSync(run)));
            Assert.Same(run, _service.LastArgument);
            Assert.Equal(StatusCodes.Status200OK, ActionResults.StatusOf(await controller.RetryCfrSyncRow(retry)));
            Assert.Same(retry, _service.LastArgument);
            Assert.Equal([nameof(ICfrSyncService.GetCfrSyncStatusAsync), nameof(ICfrSyncService.GetCfrSyncListAsync), nameof(ICfrSyncService.GetCfrSyncAuditAsync), nameof(ICfrSyncService.RunCfrSyncAsync), nameof(ICfrSyncService.RetryCfrSyncRowAsync)], _service.Calls);
            Assert.Equal(CfrSyncKind.Diocese, _service.LastKind);
        }

        [Fact]
        public async Task DioceseController_RunAndRetry_PassTheRequestAbortedTokenToTheService()
        {
            using var source = new CancellationTokenSource();
            var controller = DioceseController();

            await controller.RunCfrSync(new CfrSyncRunDTO { Scope = CfrSyncScope.All }, source.Token);
            Assert.Equal(source.Token, _service.LastToken);

            using var second = new CancellationTokenSource();
            await controller.RetryCfrSyncRow(new CfrSyncRetryDTO { EntityType = CfrSyncEntityType.Diocese, EntityId = 12 }, second.Token);
            Assert.Equal(second.Token, _service.LastToken);
        }

        [Fact]
        public async Task ParishController_EveryAction_CallsTheServiceOnceWithTheParishKind()
        {
            var list = new CfrSyncQueryDTO { EntityType = CfrSyncEntityType.Mission };
            var audit = new CfrSyncAuditQueryDTO { EntityType = CfrSyncEntityType.ParishUser, EntityId = 9 };
            var run = new CfrSyncRunDTO { Scope = CfrSyncScope.FailedOnly };
            var retry = new CfrSyncRetryDTO { EntityType = CfrSyncEntityType.Parish, EntityId = 12 };
            var controller = ParishController();

            await controller.GetCfrSyncStatus();
            Assert.Equal(CfrSyncKind.Parish, _service.LastKind);
            await controller.GetCfrSyncList(list);
            Assert.Same(list, _service.LastArgument);
            Assert.Equal(CfrSyncKind.Parish, _service.LastKind);
            await controller.GetCfrSyncAudit(audit);
            Assert.Equal(CfrSyncKind.Parish, _service.LastKind);
            await controller.RunCfrSync(run);
            Assert.Same(run, _service.LastArgument);
            Assert.Equal(CfrSyncKind.Parish, _service.LastKind);
            await controller.RetryCfrSyncRow(retry);
            Assert.Same(retry, _service.LastArgument);
            Assert.Equal(CfrSyncKind.Parish, _service.LastKind);
            Assert.Equal(5, _service.Calls.Count);
        }

        [Theory]
        [InlineData(ErrorCodes.UnAuthorized, StatusCodes.Status401Unauthorized)]
        [InlineData(ErrorCodes.BadRequest, StatusCodes.Status400BadRequest)]
        [InlineData(ErrorCodes.NotFound, StatusCodes.Status404NotFound)]
        [InlineData(ErrorCodes.PreconditionFailed, StatusCodes.Status412PreconditionFailed)]
        [InlineData(ErrorCodes.InternalServerError, StatusCodes.Status500InternalServerError)]
        public async Task EveryAction_ServiceRefuses_ReturnsTheMatchingStatus(int code, int http)
        {
            _service.Answer = new ResultArgs { StatusCode = code, StatusMessage = ErrorMessages.NoRecordFound };

            Assert.Equal(http, ActionResults.StatusOf(await DioceseController().GetCfrSyncStatus()));
            Assert.Equal(http, ActionResults.StatusOf(await DioceseController().GetCfrSyncList(new CfrSyncQueryDTO())));
            Assert.Equal(http, ActionResults.StatusOf(await DioceseController().RunCfrSync(new CfrSyncRunDTO { Scope = CfrSyncScope.All })));
            Assert.Equal(http, ActionResults.StatusOf(await ParishController().GetCfrSyncAudit(new CfrSyncAuditQueryDTO())));
            Assert.Equal(http, ActionResults.StatusOf(await ParishController().RetryCfrSyncRow(new CfrSyncRetryDTO { EntityType = CfrSyncEntityType.Parish, EntityId = 1 })));
        }
    }
}
