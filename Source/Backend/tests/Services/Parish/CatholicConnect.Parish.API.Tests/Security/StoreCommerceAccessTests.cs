namespace CatholicConnect.Parish.API.Tests.Security
{
    /// <summary>
    /// End-to-end tests of the server-side rights of the commerce controllers of the Virtual Store (sales, sale settings, returns, sales reports, orders, order settings, shopping and delivery): the real
    /// FeatureAccessFilter and AuthenticationService run against the attributes of the real controllers. Every action of every controller is found by reflection, so a new action is covered
    /// the day it is added: the controller is signed in, it checks its own feature, a read needs Read Only or Read/Write, a write needs Read/Write, Deny, a right on another feature and no user
    /// are refused.
    /// </summary>
    public class StoreCommerceAccessTests
    {
        private static readonly (Type Controller, ParishFeature Feature)[] _controllers =
        [
            (typeof(global::CatholicConnect.Parish.API.Controllers.StoreSale.StoreSaleController), ParishFeature.StoreSales),
            (typeof(global::CatholicConnect.Parish.API.Controllers.StoreSaleSetting.StoreSaleSettingController), ParishFeature.StoreSettings),
            (typeof(global::CatholicConnect.Parish.API.Controllers.StoreReturn.StoreReturnController), ParishFeature.StoreReturns),
            (typeof(global::CatholicConnect.Parish.API.Controllers.StoreSalesReport.StoreSalesReportController), ParishFeature.StoreFinancialReports),
            (typeof(global::CatholicConnect.Parish.API.Controllers.StoreOrder.StoreOrderController), ParishFeature.StoreOrders),
            (typeof(global::CatholicConnect.Parish.API.Controllers.StoreOrderSetting.StoreOrderSettingController), ParishFeature.StoreSettings),
            (typeof(global::CatholicConnect.Parish.API.Controllers.StoreShop.StoreShopController), ParishFeature.StoreShopping),
            (typeof(global::CatholicConnect.Parish.API.Controllers.StoreDelivery.StoreDeliveryController), ParishFeature.StoreDelivery),
            (typeof(global::CatholicConnect.Parish.API.Controllers.StorePaymentOffice.StorePaymentOfficeController), ParishFeature.StoreOnlinePayment)
        ];

        /// <summary>Gets the actions that only read, as (controller, action).</summary>
        public static TheoryData<string, string> Reads { get; } = ActionsOf(isRead: true);

        /// <summary>Gets the actions that write, as (controller, action).</summary>
        public static TheoryData<string, string> Writes { get; } = ActionsOf(isRead: false);

        /// <summary>Gets every action, as (controller, action).</summary>
        public static TheoryData<string, string> All { get; } = ActionsOf(isRead: null);

        /// <summary>Gets the features a user may hold a right on instead of the commerce one.</summary>
        public static TheoryData<ParishFeature> OtherFeatures { get; } = [ParishFeature.VirtualStore, ParishFeature.Announcements, ParishFeature.ConnectCards, ParishFeature.StoreOrders, ParishFeature.StoreShopping, ParishFeature.StoreDelivery, ParishFeature.StoreOnlinePayment];

        /// <summary>Finds the actions of the commerce controllers: a public method with an HTTP verb attribute.</summary>
        /// <param name="isRead">True for the GET actions, false for the others, null for all.</param>
        /// <returns>The controller and action names.</returns>
        private static TheoryData<string, string> ActionsOf(bool? isRead)
        {
            var data = new TheoryData<string, string>();

            foreach (var (controller, _) in _controllers)
            {
                foreach (var method in controller.GetMethods(System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.DeclaredOnly))
                {
                    bool isGet = method.GetCustomAttributes(true).Any(attribute => attribute is HttpGetAttribute);
                    bool isHttp = isGet || method.GetCustomAttributes(true).Any(attribute => attribute is HttpPostAttribute or HttpPutAttribute or HttpDeleteAttribute);

                    if (isHttp && (isRead is null || isRead == isGet))
                    {
                        data.Add(controller.Name, method.Name);
                    }
                }
            }

            return data;
        }

        /// <summary>Gets a controller and the feature it must check.</summary>
        /// <param name="name">The controller name.</param>
        /// <returns>The controller type and its feature.</returns>
        private static (Type Controller, ParishFeature Feature) Find(string name)
        {
            return _controllers.Single(item => item.Controller.Name == name);
        }

        /// <summary>Runs the real feature filter for one action with a user holding one right on one feature.</summary>
        /// <param name="controllerName">The controller name.</param>
        /// <param name="action">The action name.</param>
        /// <param name="feature">The feature the user has a right on.</param>
        /// <param name="accessRight">The right.</param>
        /// <param name="userId">The user, 0 for none.</param>
        /// <returns>Whether the action ran, the refusal and the feature checked.</returns>
        private static async Task<(bool Ran, ObjectResult? Refusal, int? Checked)> Run(string controllerName, string action, ParishFeature feature, int accessRight, int userId = 7)
        {
            var controller = Find(controllerName).Controller;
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

        /// <summary>Every commerce controller needs a signed-in user and has actions to test.</summary>
        [Fact]
        public void Controllers_AreAuthorizedAndHaveActions()
        {
            foreach (var (controller, _) in _controllers)
            {
                Assert.True(controller.GetCustomAttributes(true).Any(attribute => attribute is Microsoft.AspNetCore.Authorization.AuthorizeAttribute), controller.Name);
                Assert.Contains(All, row => (string)row[0] == controller.Name);
            }
        }

        /// <summary>Every read runs with Read Only on its feature, and that feature is the one checked.</summary>
        /// <param name="controller">The controller name.</param>
        /// <param name="action">The action name.</param>
        /// <returns>A task.</returns>
        [Theory]
        [MemberData(nameof(Reads))]
        public async Task Reads_ReadOnly_RunAndCheckTheirFeature(string controller, string action)
        {
            var feature = Find(controller).Feature;
            var (ran, refusal, checkedFeature) = await Run(controller, action, feature, (int)AccessRight.ReadOnly);

            Assert.True(ran);
            Assert.Null(refusal);
            Assert.Equal((int)feature, checkedFeature);
        }

        /// <summary>Every write is refused with Read Only: a Read Only role looks and never changes.</summary>
        /// <param name="controller">The controller name.</param>
        /// <param name="action">The action name.</param>
        /// <returns>A task.</returns>
        [Theory]
        [MemberData(nameof(Writes))]
        public async Task Writes_ReadOnly_Get403(string controller, string action)
        {
            var feature = Find(controller).Feature;
            var (ran, refusal, checkedFeature) = await Run(controller, action, feature, (int)AccessRight.ReadOnly);

            Assert.False(ran);
            Assert.Equal(StatusCodes.Status403Forbidden, refusal!.StatusCode);
            Assert.Equal(ErrorMessages.Forbidden, Assert.IsType<ResultArgs>(refusal.Value).StatusMessage);
            Assert.Equal((int)feature, checkedFeature);
        }

        /// <summary>Every action runs with Read/Write on its feature.</summary>
        /// <param name="controller">The controller name.</param>
        /// <param name="action">The action name.</param>
        /// <returns>A task.</returns>
        [Theory]
        [MemberData(nameof(All))]
        public async Task Every_ReadWrite_RunsAndChecksItsFeature(string controller, string action)
        {
            var feature = Find(controller).Feature;
            var (ran, refusal, checkedFeature) = await Run(controller, action, feature, (int)AccessRight.ReadWrite);

            Assert.True(ran);
            Assert.Null(refusal);
            Assert.Equal((int)feature, checkedFeature);
        }

        /// <summary>Every action is refused when the user holds a right on another feature only: the Virtual Store, an unrelated feature, or any other commerce feature.</summary>
        /// <param name="other">The feature the user has a right on.</param>
        /// <returns>A task.</returns>
        [Theory]
        [MemberData(nameof(OtherFeatures))]
        public async Task Every_RightOnAnotherFeatureOnly_Gets403(ParishFeature other)
        {
            foreach (object[] row in All)
            {
                string controller = (string)row[0];
                string action = (string)row[1];
                var feature = Find(controller).Feature;

                if (feature == other)
                {
                    continue;
                }

                var (ran, refusal, checkedFeature) = await Run(controller, action, other, (int)AccessRight.ReadWrite);

                Assert.False(ran);
                Assert.Equal(StatusCodes.Status403Forbidden, refusal!.StatusCode);
                Assert.Equal((int)feature, checkedFeature);
            }
        }

        /// <summary>A member who holds the shopping right does not get the office commerce rights, and the office rights do not open the shopping area.</summary>
        /// <returns>A task.</returns>
        [Fact]
        public async Task Shopping_AndOfficeRights_AreSeparate()
        {
            foreach (string controller in new[] { nameof(global::CatholicConnect.Parish.API.Controllers.StoreOrder.StoreOrderController), nameof(global::CatholicConnect.Parish.API.Controllers.StoreSale.StoreSaleController), nameof(global::CatholicConnect.Parish.API.Controllers.StoreReturn.StoreReturnController), nameof(global::CatholicConnect.Parish.API.Controllers.StoreDelivery.StoreDeliveryController), nameof(global::CatholicConnect.Parish.API.Controllers.StorePaymentOffice.StorePaymentOfficeController) })
            {
                foreach (object[] row in All.Where(item => (string)item[0] == controller))
                {
                    var (ran, refusal, _) = await Run(controller, (string)row[1], ParishFeature.StoreShopping, (int)AccessRight.ReadWrite);

                    Assert.False(ran);
                    Assert.Equal(StatusCodes.Status403Forbidden, refusal!.StatusCode);
                }
            }

            foreach (object[] row in All.Where(item => (string)item[0] == nameof(global::CatholicConnect.Parish.API.Controllers.StoreShop.StoreShopController)))
            {
                var (ran, refusal, _) = await Run(nameof(global::CatholicConnect.Parish.API.Controllers.StoreShop.StoreShopController), (string)row[1], ParishFeature.StoreOrders, (int)AccessRight.ReadWrite);

                Assert.False(ran);
                Assert.Equal(StatusCodes.Status403Forbidden, refusal!.StatusCode);
            }
        }

        /// <summary>Deny is refused for every action.</summary>
        /// <param name="controller">The controller name.</param>
        /// <param name="action">The action name.</param>
        /// <returns>A task.</returns>
        [Theory]
        [MemberData(nameof(All))]
        public async Task Every_Deny_Gets403(string controller, string action)
        {
            var (ran, refusal, _) = await Run(controller, action, Find(controller).Feature, (int)AccessRight.Deny);

            Assert.False(ran);
            Assert.Equal(StatusCodes.Status403Forbidden, refusal!.StatusCode);
        }

        /// <summary>A request with no user is refused for every action.</summary>
        /// <param name="controller">The controller name.</param>
        /// <param name="action">The action name.</param>
        /// <returns>A task.</returns>
        [Theory]
        [MemberData(nameof(All))]
        public async Task Every_NoUser_IsRefused(string controller, string action)
        {
            var (ran, refusal, _) = await Run(controller, action, Find(controller).Feature, (int)AccessRight.ReadWrite, 0);

            Assert.False(ran);
            Assert.Equal(StatusCodes.Status401Unauthorized, refusal!.StatusCode);
        }
    }
}
