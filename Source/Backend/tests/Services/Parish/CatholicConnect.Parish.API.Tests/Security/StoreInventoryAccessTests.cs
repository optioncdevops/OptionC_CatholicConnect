namespace CatholicConnect.Parish.API.Tests.Security
{
    /// <summary>
    /// End-to-end tests of the server-side rights of the stock ledger controller: the real FeatureAccessFilter and AuthenticationService run against the attributes of the real
    /// controller. The Store Inventory feature (119) is a right of its own: a read needs Read Only or Read/Write, a posting needs Read/Write, Read/Write on the Virtual Store
    /// (117) or on the settings (118) does not open it, Deny, a right on another feature and no user are refused.
    /// </summary>
    public class StoreInventoryAccessTests
    {
        private static readonly string[] _reads =
        [
            nameof(StoreInventoryController.GetStockBalance), nameof(StoreInventoryController.GetStockSummary), nameof(StoreInventoryController.GetStockMovements),
            nameof(StoreInventoryController.GetMovementReport), nameof(StoreInventoryController.GetLowStock), nameof(StoreInventoryController.GetStockItemOptions),
            nameof(StoreInventoryController.PrintStockBalance), nameof(StoreInventoryController.ExportStockBalance), nameof(StoreInventoryController.PrintStockMovements),
            nameof(StoreInventoryController.ExportStockMovements), nameof(StoreInventoryController.PrintLowStock), nameof(StoreInventoryController.ExportLowStock)
        ];

        private static readonly string[] _postings =
        [
            nameof(StoreInventoryController.SaveStockIn), nameof(StoreInventoryController.SaveStockOut), nameof(StoreInventoryController.SaveAdjustment),
            nameof(StoreInventoryController.SaveBulkStockIn), nameof(StoreInventoryController.SaveBulkAdjustment), nameof(StoreInventoryController.ReverseMovement)
        ];

        /// <summary>Gets every read action.</summary>
        public static TheoryData<string> Reads { get; } = [.. _reads];

        /// <summary>Gets every posting action.</summary>
        public static TheoryData<string> Postings { get; } = [.. _postings];

        /// <summary>Gets every action.</summary>
        public static TheoryData<string> All { get; } = [.. _reads, .. _postings];

        /// <summary>Gets the features a user may hold a right on instead of the inventory.</summary>
        public static TheoryData<ParishFeature> OtherFeatures { get; } = [ParishFeature.VirtualStore, ParishFeature.StoreSettings, ParishFeature.Announcements, ParishFeature.ConnectCards];

        /// <summary>Runs the real feature filter for one action with a user holding one right on one feature.</summary>
        /// <param name="action">The action name.</param>
        /// <param name="feature">The feature the user has a right on.</param>
        /// <param name="accessRight">The right.</param>
        /// <param name="userId">The user, 0 for none.</param>
        /// <returns>Whether the action ran, the refusal and the feature checked.</returns>
        private static async Task<(bool Ran, ObjectResult? Refusal, int? Checked)> Run(string action, ParishFeature feature, int accessRight, int userId = 7)
        {
            var controller = typeof(StoreInventoryController);
            var method = controller.GetMethod(action)!;
            object[] metadata = [.. controller.GetCustomAttributes(true), .. method.GetCustomAttributes(true)];
            var http = new DefaultHttpContext();
            http.Request.Method = method.GetCustomAttributes(true).Any(attribute => attribute is HttpGetAttribute) ? HttpMethods.Get : HttpMethods.Post;
            var context = new ActionExecutingContext(new ActionContext(http, new RouteData(), new ActionDescriptor { EndpointMetadata = metadata }), [], new Dictionary<string, object?>(), new object());
            var repository = new FakeFeatureAccessRepository((int)feature, accessRight);
            var service = new AuthenticationService(repository, new FakeTokenGenerator(), new UserContextData { UserId = userId, ParishId = 12, RoleId = 2 }, Microsoft.Extensions.Logging.Abstractions.NullLogger<AuthenticationService>.Instance);
            bool ran = false;

            await new FeatureAccessFilter(service).OnActionExecutionAsync(context, () =>
            {
                ran = true;
                return Task.FromResult<ActionExecutedContext>(null!);
            });

            return (ran, context.Result as ObjectResult, repository.CheckedFeatureId);
        }

        /// <summary>Every read runs with Read Only on the Store Inventory, and the Store Inventory is the feature checked.</summary>
        /// <param name="action">The action name.</param>
        /// <returns>A task.</returns>
        [Theory]
        [MemberData(nameof(Reads))]
        public async Task Reads_ReadOnly_RunAndCheckTheStoreInventory(string action)
        {
            var (ran, refusal, checkedFeature) = await Run(action, ParishFeature.StoreInventory, (int)AccessRight.ReadOnly);

            Assert.True(ran);
            Assert.Null(refusal);
            Assert.Equal((int)ParishFeature.StoreInventory, checkedFeature);
        }

        /// <summary>Every posting is refused with Read Only: a Read Only role looks at the stock and never changes it.</summary>
        /// <param name="action">The action name.</param>
        /// <returns>A task.</returns>
        [Theory]
        [MemberData(nameof(Postings))]
        public async Task Postings_ReadOnly_Get403(string action)
        {
            var (ran, refusal, checkedFeature) = await Run(action, ParishFeature.StoreInventory, (int)AccessRight.ReadOnly);

            Assert.False(ran);
            Assert.Equal(StatusCodes.Status403Forbidden, refusal!.StatusCode);
            Assert.Equal(ErrorMessages.Forbidden, Assert.IsType<ResultArgs>(refusal.Value).StatusMessage);
            Assert.Equal((int)ParishFeature.StoreInventory, checkedFeature);
        }

        /// <summary>Every action runs with Read/Write on the Store Inventory.</summary>
        /// <param name="action">The action name.</param>
        /// <returns>A task.</returns>
        [Theory]
        [MemberData(nameof(All))]
        public async Task Every_ReadWrite_RunsAndChecksTheStoreInventory(string action)
        {
            var (ran, refusal, checkedFeature) = await Run(action, ParishFeature.StoreInventory, (int)AccessRight.ReadWrite);

            Assert.True(ran);
            Assert.Null(refusal);
            Assert.Equal((int)ParishFeature.StoreInventory, checkedFeature);
        }

        /// <summary>Every action is refused with Deny, with no right, and when the user holds a right on another feature only (the Virtual Store and its settings included).</summary>
        /// <param name="other">The feature the user has a right on.</param>
        /// <returns>A task.</returns>
        [Theory]
        [MemberData(nameof(OtherFeatures))]
        public async Task Every_RightOnAnotherFeatureOnly_Gets403(ParishFeature other)
        {
            foreach (string action in _reads.Concat(_postings))
            {
                var (ran, refusal, checkedFeature) = await Run(action, other, (int)AccessRight.ReadWrite);

                Assert.False(ran);
                Assert.Equal(StatusCodes.Status403Forbidden, refusal!.StatusCode);
                Assert.Equal((int)ParishFeature.StoreInventory, checkedFeature);
            }
        }

        /// <summary>Deny is refused for every action.</summary>
        /// <param name="action">The action name.</param>
        /// <returns>A task.</returns>
        [Theory]
        [MemberData(nameof(All))]
        public async Task Every_Deny_Gets403(string action)
        {
            var (ran, refusal, _) = await Run(action, ParishFeature.StoreInventory, (int)AccessRight.Deny);

            Assert.False(ran);
            Assert.Equal(StatusCodes.Status403Forbidden, refusal!.StatusCode);
        }

        /// <summary>A request with no user is refused for every action.</summary>
        /// <param name="action">The action name.</param>
        /// <returns>A task.</returns>
        [Theory]
        [MemberData(nameof(All))]
        public async Task Every_NoUser_IsRefused(string action)
        {
            var (ran, refusal, _) = await Run(action, ParishFeature.StoreInventory, (int)AccessRight.ReadWrite, 0);

            Assert.False(ran);
            Assert.Equal(StatusCodes.Status401Unauthorized, refusal!.StatusCode);
        }
    }
}
