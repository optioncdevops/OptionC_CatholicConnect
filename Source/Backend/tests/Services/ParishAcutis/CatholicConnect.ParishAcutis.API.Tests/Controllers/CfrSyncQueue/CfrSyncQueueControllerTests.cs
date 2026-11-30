namespace CatholicConnect.ParishAcutis.API.Tests.Controllers.CfrSyncQueue
{
    /// <summary>
    /// Tests for <see cref="CfrSyncQueueController"/>: the class is protected by the token and its own menu right (feature 14), each action has its verb and its catalog name, calls the service once with the
    /// bound argument, and maps the status of the ResultArgs to the HTTP answer; no body carries a caller, an audit value or a password.
    /// </summary>
    public class CfrSyncQueueControllerTests
    {
        private readonly FakeCfrSyncQueueService _service = new();

        private CfrSyncQueueController Controller()
        {
            return new CfrSyncQueueController(_service) { ControllerContext = new ControllerContext { HttpContext = new DefaultHttpContext() } };
        }

        [Fact]
        public void Class_RequiresATokenAndItsOwnRight()
        {
            Assert.NotNull(typeof(CfrSyncQueueController).GetCustomAttribute<AuthorizeAttribute>());
            Assert.Equal(ParishAcutisFeature.CfrSyncQueue, typeof(CfrSyncQueueController).GetCustomAttribute<FeatureAccessAttribute>()!.Feature);
            Assert.Equal(14, (int)ParishAcutisFeature.CfrSyncQueue);
        }

        [Fact]
        public void Actions_HaveTheExpectedVerbsAndCatalogNames()
        {
            var controller = typeof(CfrSyncQueueController);

            Assert.Single(ActionResults.AttributesOf<HttpGetAttribute>(controller, "GetCfrSyncQueue"));
            Assert.Single(ActionResults.AttributesOf<HttpPostAttribute>(controller, "QueueCfrSyncParish"));
            Assert.Single(ActionResults.AttributesOf<HttpPostAttribute>(controller, "QueueCfrSyncPending"));
            Assert.Single(ActionResults.AttributesOf<HttpPostAttribute>(controller, "RetryCfrSyncQueueItem"));
            Assert.Equal(ApiActionName.ParishAcutis.GetCfrSyncQueue, Assert.Single(ActionResults.AttributesOf<ActionNameAttribute>(controller, "GetCfrSyncQueue")).Name);
            Assert.Equal(ApiActionName.ParishAcutis.QueueCfrSyncParish, Assert.Single(ActionResults.AttributesOf<ActionNameAttribute>(controller, "QueueCfrSyncParish")).Name);
            Assert.Equal(ApiActionName.ParishAcutis.QueueCfrSyncPending, Assert.Single(ActionResults.AttributesOf<ActionNameAttribute>(controller, "QueueCfrSyncPending")).Name);
            Assert.Equal(ApiActionName.ParishAcutis.RetryCfrSyncQueueItem, Assert.Single(ActionResults.AttributesOf<ActionNameAttribute>(controller, "RetryCfrSyncQueueItem")).Name);
        }

        [Fact]
        public void Actions_BindTheirArgumentFromTheQueryOrTheBody()
        {
            var controller = typeof(CfrSyncQueueController);

            Assert.NotNull(controller.GetMethod("GetCfrSyncQueue")!.GetParameters().Single().GetCustomAttribute<FromQueryAttribute>());
            Assert.NotNull(controller.GetMethod("QueueCfrSyncParish")!.GetParameters().Single().GetCustomAttribute<FromBodyAttribute>());
            Assert.NotNull(controller.GetMethod("RetryCfrSyncQueueItem")!.GetParameters().Single().GetCustomAttribute<FromBodyAttribute>());
            Assert.Empty(controller.GetMethod("QueueCfrSyncPending")!.GetParameters());
        }

        [Fact]
        public void RequestBodies_DoNotCarryACallerAnAuditValueOrAPassword()
        {
            foreach (var type in new[] { typeof(CfrSyncQueueQueryDTO), typeof(CfrSyncQueueParishDTO), typeof(CfrSyncQueueRetryDTO) })
            {
                string[] names = [.. type.GetProperties().Select(property => property.Name)];

                Assert.DoesNotContain("RequestedBy", names);
                Assert.DoesNotContain("UserId", names);
                Assert.DoesNotContain("CreatedBy", names);
                Assert.DoesNotContain("UpdatedBy", names);
                Assert.DoesNotContain(names, name => name.Contains("Password", StringComparison.OrdinalIgnoreCase));
                Assert.DoesNotContain(names, name => name.Contains("Secret", StringComparison.OrdinalIgnoreCase));
            }
        }

        [Fact]
        public void Results_ReturnedToTheClientNeverCarryAPasswordOrASecret()
        {
            foreach (var type in new[] { typeof(CfrSyncQueueBaseResult), typeof(CfrSyncQueueResult) })
            {
                string[] names = [.. type.GetProperties().Select(property => property.Name)];

                Assert.DoesNotContain(names, name => name.Contains("Password", StringComparison.OrdinalIgnoreCase));
                Assert.DoesNotContain(names, name => name.Contains("Secret", StringComparison.OrdinalIgnoreCase));
                Assert.DoesNotContain(names, name => name.Contains("Token", StringComparison.OrdinalIgnoreCase));
            }
        }

        [Fact]
        public async Task EveryAction_CallsTheServiceOnceWithTheBoundArgument()
        {
            var query = new CfrSyncQueueQueryDTO { PageNumber = 2, PageSize = 5, Search = "St", Status = CfrSyncQueueStatus.GivenUp };
            var parish = new CfrSyncQueueParishDTO { ParishId = 12 };
            var retry = new CfrSyncQueueRetryDTO { Id = 9 };
            var controller = Controller();

            Assert.Equal(StatusCodes.Status200OK, ActionResults.StatusOf(await controller.GetCfrSyncQueue(query)));
            Assert.Same(query, _service.LastArgument);
            Assert.Equal(StatusCodes.Status200OK, ActionResults.StatusOf(await controller.QueueCfrSyncParish(parish)));
            Assert.Same(parish, _service.LastArgument);
            Assert.Equal(StatusCodes.Status200OK, ActionResults.StatusOf(await controller.QueueCfrSyncPending()));
            Assert.Equal(StatusCodes.Status200OK, ActionResults.StatusOf(await controller.RetryCfrSyncQueueItem(retry)));
            Assert.Same(retry, _service.LastArgument);
            Assert.Equal([nameof(ICfrSyncQueueService.GetCfrSyncQueueAsync), nameof(ICfrSyncQueueService.QueueCfrSyncParishAsync), nameof(ICfrSyncQueueService.QueueCfrSyncPendingAsync), nameof(ICfrSyncQueueService.RetryCfrSyncQueueItemAsync)], _service.Calls);
        }

        [Theory]
        [InlineData(ErrorCodes.UnAuthorized, StatusCodes.Status401Unauthorized)]
        [InlineData(ErrorCodes.BadRequest, StatusCodes.Status400BadRequest)]
        [InlineData(ErrorCodes.NotFound, StatusCodes.Status404NotFound)]
        [InlineData(ErrorCodes.Conflict, StatusCodes.Status409Conflict)]
        [InlineData(ErrorCodes.InternalServerError, StatusCodes.Status500InternalServerError)]
        public async Task EveryAction_ServiceRefuses_ReturnsTheMatchingStatus(int code, int http)
        {
            _service.Answer = new ResultArgs { StatusCode = code, StatusMessage = ErrorMessages.NoRecordFound };

            Assert.Equal(http, ActionResults.StatusOf(await Controller().GetCfrSyncQueue(new CfrSyncQueueQueryDTO())));
            Assert.Equal(http, ActionResults.StatusOf(await Controller().QueueCfrSyncParish(new CfrSyncQueueParishDTO { ParishId = 1 })));
            Assert.Equal(http, ActionResults.StatusOf(await Controller().QueueCfrSyncPending()));
            Assert.Equal(http, ActionResults.StatusOf(await Controller().RetryCfrSyncQueueItem(new CfrSyncQueueRetryDTO { Id = 1 })));
        }
    }
}
