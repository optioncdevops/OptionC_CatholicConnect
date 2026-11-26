namespace CatholicConnect.Parish.API.Tests.Security
{
    /// <summary>
    /// End-to-end tests of the server-side rights of the Virtual Store controllers: the real FeatureAccessFilter and AuthenticationService run against the attributes of the real
    /// controllers. The member catalogue (feature 117) is read with Read Only; every action of the staff controllers (categories and items, feature 117) needs Read/Write,
    /// even the reads, so a Read Only role never gets the notes for the office or an unpublished item; the settings (feature 118) are a right of their own, so Read/Write on the
    /// Virtual Store does not open them; a right on another feature, Deny and no user are refused.
    /// </summary>
    public class StoreAccessTests
    {
        private static readonly string[] _staffReads =
        [
            nameof(StoreCategoryController.GetStoreCategories), nameof(StoreCategoryController.GetStoreCategory), nameof(StoreCategoryController.GetStoreCategoryOptions),
            nameof(StoreItemController.GetStoreItems), nameof(StoreItemController.GetStoreItem), nameof(StoreItemController.GetStoreItemOptions), nameof(StoreItemController.GetStoreItemOverview), nameof(StoreItemController.GetStoreItemImage),
            nameof(StoreItemController.GetStoreItemHistory), nameof(StoreItemController.GetStoreItemAnnouncement), nameof(StoreItemController.PrintStoreItems), nameof(StoreItemController.ExportStoreItems)
        ];

        private static readonly string[] _staffWrites =
        [
            nameof(StoreCategoryController.SaveStoreCategory), nameof(StoreCategoryController.UpdateStoreCategory), nameof(StoreCategoryController.DeleteStoreCategory),
            nameof(StoreItemController.SaveStoreItem), nameof(StoreItemController.SaveStoreItemImage), nameof(StoreItemController.UpdateStoreItem), nameof(StoreItemController.UpdateStoreItemStatus),
            nameof(StoreItemController.UpdateStoreItemQuantity), nameof(StoreItemController.UpdateStoreItemQuantities), nameof(StoreItemController.UpdateStoreItemMainImage),
            nameof(StoreItemController.DeleteStoreItem), nameof(StoreItemController.DeleteStoreItemImage)
        ];

        private static readonly string[] _catalogReads =
        [
            nameof(StoreCatalogController.GetCatalogBanner), nameof(StoreCatalogController.GetCatalogItems), nameof(StoreCatalogController.GetCatalogItem),
            nameof(StoreCatalogController.GetCatalogHighlights), nameof(StoreCatalogController.GetCatalogOptions), nameof(StoreCatalogController.GetCatalogImage)
        ];

        /// <summary>Gets every action of the staff controllers.</summary>
        public static TheoryData<string> Staff { get; } = [.. _staffReads, .. _staffWrites];

        /// <summary>Gets every read action of the staff controllers.</summary>
        public static TheoryData<string> StaffReads { get; } = [.. _staffReads];

        /// <summary>Gets every action of the member catalogue.</summary>
        public static TheoryData<string> Catalog { get; } = [.. _catalogReads];

        /// <summary>Gets the features near the Virtual Store a user may hold a right on instead.</summary>
        public static TheoryData<ParishFeature> OtherFeatures { get; } = [ParishFeature.Announcements, ParishFeature.ConnectCards, ParishFeature.Newsletters];

        /// <summary>Finds the controller that declares an action.</summary>
        /// <param name="action">The action name.</param>
        /// <returns>The controller type.</returns>
        private static Type ControllerOf(string action)
        {
            Type[] controllers = [typeof(StoreCategoryController), typeof(StoreItemController), typeof(StoreCatalogController), typeof(StoreSettingController)];
            return controllers.Single(type => type.GetMethod(action, BindingFlags.Public | BindingFlags.Instance | BindingFlags.DeclaredOnly) is not null);
        }

        /// <summary>Runs the real feature filter for one action with a user holding one right on one feature.</summary>
        /// <param name="action">The action name.</param>
        /// <param name="feature">The feature the user has a right on.</param>
        /// <param name="accessRight">The right.</param>
        /// <param name="userId">The user, 0 for none.</param>
        /// <returns>Whether the action ran, the refusal and the feature checked.</returns>
        private static async Task<(bool Ran, ObjectResult? Refusal, int? Checked)> Run(string action, ParishFeature feature, int accessRight, int userId = 7)
        {
            var controller = ControllerOf(action);
            var method = controller.GetMethod(action)!;
            object[] metadata = [.. controller.GetCustomAttributes(true), .. method.GetCustomAttributes(true)];
            var http = new DefaultHttpContext();
            http.Request.Method = method.GetCustomAttributes(true).Any(attribute => attribute is HttpGetAttribute) ? HttpMethods.Get
                : method.GetCustomAttributes(true).Any(attribute => attribute is HttpPutAttribute) ? HttpMethods.Put
                : method.GetCustomAttributes(true).Any(attribute => attribute is HttpDeleteAttribute) ? HttpMethods.Delete : HttpMethods.Post;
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

        /// <summary>Every member catalogue action runs with Read Only on the Virtual Store, and the Virtual Store is the feature checked.</summary>
        /// <param name="action">The action name.</param>
        /// <returns>A task.</returns>
        [Theory]
        [MemberData(nameof(Catalog))]
        public async Task Catalog_ReadOnly_RunsAndChecksTheVirtualStore(string action)
        {
            var (ran, refusal, checkedFeature) = await Run(action, ParishFeature.VirtualStore, (int)AccessRight.ReadOnly);

            Assert.True(ran);
            Assert.Null(refusal);
            Assert.Equal((int)ParishFeature.VirtualStore, checkedFeature);
        }

        /// <summary>Every staff action, the reads too, is refused with Read Only on the Virtual Store: the notes for the office are the staff's.</summary>
        /// <param name="action">The action name.</param>
        /// <returns>A task.</returns>
        [Theory]
        [MemberData(nameof(Staff))]
        public async Task Staff_ReadOnly_Gets403(string action)
        {
            var (ran, refusal, checkedFeature) = await Run(action, ParishFeature.VirtualStore, (int)AccessRight.ReadOnly);

            Assert.False(ran);
            Assert.Equal(StatusCodes.Status403Forbidden, refusal!.StatusCode);
            Assert.Equal(ErrorMessages.Forbidden, Assert.IsType<ResultArgs>(refusal.Value).StatusMessage);
            Assert.Equal((int)ParishFeature.VirtualStore, checkedFeature);
        }

        /// <summary>Every staff action and every catalogue action runs with Read/Write on the Virtual Store.</summary>
        /// <param name="action">The action name.</param>
        /// <returns>A task.</returns>
        [Theory]
        [MemberData(nameof(Staff))]
        public async Task Staff_ReadWrite_RunsAndChecksTheVirtualStore(string action)
        {
            var (ran, refusal, checkedFeature) = await Run(action, ParishFeature.VirtualStore, (int)AccessRight.ReadWrite);

            Assert.True(ran);
            Assert.Null(refusal);
            Assert.Equal((int)ParishFeature.VirtualStore, checkedFeature);
        }

        /// <summary>Every action is refused when the user has a right on another feature only, and the Virtual Store is still the feature checked.</summary>
        /// <param name="other">The feature the user has a right on.</param>
        /// <returns>A task.</returns>
        [Theory]
        [MemberData(nameof(OtherFeatures))]
        public async Task Any_RightOnAnotherFeatureOnly_Gets403(ParishFeature other)
        {
            foreach (string action in _staffReads.Concat(_staffWrites).Concat(_catalogReads))
            {
                var (ran, refusal, checkedFeature) = await Run(action, other, (int)AccessRight.ReadWrite);

                Assert.False(ran);
                Assert.Equal(StatusCodes.Status403Forbidden, refusal!.StatusCode);
                Assert.Equal((int)ParishFeature.VirtualStore, checkedFeature);
            }
        }

        /// <summary>Every staff and catalogue action is refused with Deny on the Virtual Store.</summary>
        /// <param name="action">The action name.</param>
        /// <returns>A task.</returns>
        [Theory]
        [MemberData(nameof(Staff))]
        public async Task Any_Deny_Gets403(string action)
        {
            var (ran, refusal, _) = await Run(action, ParishFeature.VirtualStore, (int)AccessRight.Deny);

            Assert.False(ran);
            Assert.Equal(StatusCodes.Status403Forbidden, refusal!.StatusCode);
        }

        /// <summary>The catalogue is refused with Deny on the Virtual Store.</summary>
        /// <param name="action">The action name.</param>
        /// <returns>A task.</returns>
        [Theory]
        [MemberData(nameof(Catalog))]
        public async Task Catalog_Deny_Gets403(string action)
        {
            var (ran, refusal, _) = await Run(action, ParishFeature.VirtualStore, (int)AccessRight.Deny);

            Assert.False(ran);
            Assert.Equal(StatusCodes.Status403Forbidden, refusal!.StatusCode);
        }

        /// <summary>Every action is refused without a user.</summary>
        /// <param name="action">The action name.</param>
        /// <returns>A task.</returns>
        [Theory]
        [MemberData(nameof(Staff))]
        public async Task Staff_NoUser_Gets401(string action)
        {
            var (ran, refusal, _) = await Run(action, ParishFeature.VirtualStore, (int)AccessRight.ReadWrite, userId: 0);

            Assert.False(ran);
            Assert.Equal(StatusCodes.Status401Unauthorized, refusal!.StatusCode);
        }

        /// <summary>The catalogue is refused without a user.</summary>
        /// <param name="action">The action name.</param>
        /// <returns>A task.</returns>
        [Theory]
        [MemberData(nameof(Catalog))]
        public async Task Catalog_NoUser_Gets401(string action)
        {
            var (ran, refusal, _) = await Run(action, ParishFeature.VirtualStore, (int)AccessRight.ReadOnly, userId: 0);

            Assert.False(ran);
            Assert.Equal(StatusCodes.Status401Unauthorized, refusal!.StatusCode);
        }

        /// <summary>The settings are a right of their own: Read/Write on the Virtual Store does not open them, and Store Settings is the feature checked.</summary>
        /// <param name="action">The action name.</param>
        /// <returns>A task.</returns>
        [Theory]
        [InlineData(nameof(StoreSettingController.GetStoreSetting))]
        [InlineData(nameof(StoreSettingController.SaveStoreSetting))]
        public async Task Settings_RightOnTheVirtualStoreOnly_Gets403(string action)
        {
            var (ran, refusal, checkedFeature) = await Run(action, ParishFeature.VirtualStore, (int)AccessRight.ReadWrite);

            Assert.False(ran);
            Assert.Equal(StatusCodes.Status403Forbidden, refusal!.StatusCode);
            Assert.Equal((int)ParishFeature.StoreSettings, checkedFeature);
        }

        /// <summary>The settings are read with Read Only, saved only with Read/Write, on the Store Settings feature.</summary>
        /// <returns>A task.</returns>
        [Fact]
        public async Task Settings_ReadOnlyReadsAndReadWriteSaves()
        {
            var (readRan, _, readFeature) = await Run(nameof(StoreSettingController.GetStoreSetting), ParishFeature.StoreSettings, (int)AccessRight.ReadOnly);
            var (saveReadOnlyRan, saveReadOnlyRefusal, saveReadOnlyFeature) = await Run(nameof(StoreSettingController.SaveStoreSetting), ParishFeature.StoreSettings, (int)AccessRight.ReadOnly);
            var (saveRan, _, saveFeature) = await Run(nameof(StoreSettingController.SaveStoreSetting), ParishFeature.StoreSettings, (int)AccessRight.ReadWrite);

            Assert.True(readRan);
            Assert.False(saveReadOnlyRan);
            Assert.Equal(StatusCodes.Status403Forbidden, saveReadOnlyRefusal!.StatusCode);
            Assert.True(saveRan);
            Assert.All([readFeature, saveReadOnlyFeature, saveFeature], feature => Assert.Equal((int)ParishFeature.StoreSettings, feature));
        }

        /// <summary>The settings are refused without a user, and a right on another feature does not open them.</summary>
        /// <returns>A task.</returns>
        [Fact]
        public async Task Settings_NoUserOrAnotherFeature_IsRefused()
        {
            var (_, anonymousRefusal, _) = await Run(nameof(StoreSettingController.GetStoreSetting), ParishFeature.StoreSettings, (int)AccessRight.ReadWrite, userId: 0);
            var (_, otherRefusal, _) = await Run(nameof(StoreSettingController.GetStoreSetting), ParishFeature.Announcements, (int)AccessRight.ReadWrite);

            Assert.Equal(StatusCodes.Status401Unauthorized, anonymousRefusal!.StatusCode);
            Assert.Equal(StatusCodes.Status403Forbidden, otherRefusal!.StatusCode);
        }

        /// <summary>The staff controllers need Read/Write for every action and the catalogue controller does not, every public action is covered and none is anonymous.</summary>
        [Fact]
        public void Controllers_EveryPublicActionIsCoveredAndNoneIsAnonymous()
        {
            string[] expected = [.. _staffReads, .. _staffWrites, .. _catalogReads, nameof(StoreSettingController.GetStoreSetting), nameof(StoreSettingController.SaveStoreSetting)];
            Type[] controllers = [typeof(StoreCategoryController), typeof(StoreItemController), typeof(StoreCatalogController), typeof(StoreSettingController)];
            string[] actions = [.. controllers.SelectMany(type => type.GetMethods(BindingFlags.Public | BindingFlags.Instance | BindingFlags.DeclaredOnly)).Select(method => method.Name)];

            Assert.Equal(expected.Order(), actions.Order());
            Assert.True(typeof(StoreCategoryController).GetCustomAttribute<FeatureAccessAttribute>()!.WriteRequired);
            Assert.True(typeof(StoreItemController).GetCustomAttribute<FeatureAccessAttribute>()!.WriteRequired);
            Assert.False(typeof(StoreCatalogController).GetCustomAttribute<FeatureAccessAttribute>()!.WriteRequired);
            Assert.All(controllers, type => Assert.NotNull(type.GetCustomAttribute<AuthorizeAttribute>()));
            Assert.All(controllers, type => Assert.Null(type.GetCustomAttribute<AllowAnonymousAttribute>()));
            Assert.All(controllers.SelectMany(type => type.GetMethods(BindingFlags.Public | BindingFlags.Instance | BindingFlags.DeclaredOnly)), method => Assert.Empty(method.GetCustomAttributes<AllowAnonymousAttribute>(true)));
        }

        /// <summary>The WriteRequired flag changes only the actions that set it: a read with Read Only still runs on a controller that does not set it.</summary>
        /// <param name="action">The staff read.</param>
        [Theory]
        [MemberData(nameof(StaffReads))]
        public void StaffReads_AreGetsThatWriteRequiredProtects(string action)
        {
            Assert.NotNull(ControllerOf(action).GetMethod(action)!.GetCustomAttribute<HttpGetAttribute>());
            Assert.True(ControllerOf(action).GetCustomAttribute<FeatureAccessAttribute>()!.WriteRequired);
        }
    }
}
