namespace CatholicConnect.Parish.API.Tests.Controllers.StoreCategory
{
    /// <summary>
    /// Tests for <see cref="StoreCategoryController"/>: the class is protected by the token and the Virtual Store feature (117) with Read/Write required for every action
    /// (a staff controller), no action overrides it or is anonymous, each action carries its verb and action name, the saves read a JSON body and the other actions the
    /// query string, no request carries a parish, a user or an audit value, each action calls its service method once with the request values, and maps the status of the
    /// ResultArgs to the HTTP answer with the envelope unchanged (the add answers 201).
    /// </summary>
    public class StoreCategoryControllerTests
    {
        private static readonly string[] _actions =
        [
            nameof(StoreCategoryController.GetStoreCategories), nameof(StoreCategoryController.GetStoreCategory), nameof(StoreCategoryController.GetStoreCategoryOptions),
            nameof(StoreCategoryController.SaveStoreCategory), nameof(StoreCategoryController.UpdateStoreCategory), nameof(StoreCategoryController.DeleteStoreCategory)
        ];

        private readonly FakeStoreCategoryService _service = new();

        /// <summary>Gets every action of the controller.</summary>
        public static TheoryData<string> Actions { get; } = [.. _actions];

        /// <summary>Creates the controller over the fake service with an HTTP context.</summary>
        /// <returns>The controller.</returns>
        private StoreCategoryController Create()
        {
            return new StoreCategoryController(_service) { ControllerContext = new ControllerContext { HttpContext = new DefaultHttpContext() } };
        }

        /// <summary>The controller requires a token and Read/Write on the Virtual Store feature for every action.</summary>
        [Fact]
        public void Class_RequiresATokenAndWriteOnTheVirtualStoreFeature()
        {
            var controller = typeof(StoreCategoryController);
            var access = controller.GetCustomAttribute<FeatureAccessAttribute>()!;

            Assert.NotNull(controller.GetCustomAttribute<AuthorizeAttribute>());
            Assert.Null(controller.GetCustomAttribute<AllowAnonymousAttribute>());
            Assert.Equal(ParishFeature.VirtualStore, access.Feature);
            Assert.True(access.WriteRequired);
            Assert.False(access.ReadIsEnough);
            Assert.Equal(117, (int)ParishFeature.VirtualStore);
        }

        /// <summary>No action carries its own feature or is anonymous.</summary>
        /// <param name="action">The action name.</param>
        [Theory]
        [MemberData(nameof(Actions))]
        public void Actions_UseTheClassFeatureAndAreNotAnonymous(string action)
        {
            Assert.Empty(ActionResults.AttributesOf<FeatureAccessAttribute>(typeof(StoreCategoryController), action));
            Assert.Empty(ActionResults.AttributesOf<AllowAnonymousAttribute>(typeof(StoreCategoryController), action));
        }

        /// <summary>Each action carries the action name of its method.</summary>
        /// <param name="action">The action name.</param>
        [Theory]
        [MemberData(nameof(Actions))]
        public void Actions_CarryTheirActionNames(string action)
        {
            Assert.Equal(action, Assert.Single(ActionResults.AttributesOf<ActionNameAttribute>(typeof(StoreCategoryController), action)).Name);
        }

        /// <summary>The controller declares exactly the six actions.</summary>
        [Fact]
        public void Class_DeclaresOnlyTheSixActions()
        {
            string[] actions = [.. typeof(StoreCategoryController).GetMethods(BindingFlags.Public | BindingFlags.Instance | BindingFlags.DeclaredOnly).Select(method => method.Name)];

            Assert.Equal(_actions.Order(), actions.Order());
        }

        /// <summary>Each action carries its verb.</summary>
        [Fact]
        public void Actions_CarryTheirVerbs()
        {
            foreach (string action in _actions.Where(name => name.StartsWith("Get", StringComparison.Ordinal)))
            {
                Assert.Single(ActionResults.AttributesOf<HttpGetAttribute>(typeof(StoreCategoryController), action));
            }

            Assert.Single(ActionResults.AttributesOf<HttpPostAttribute>(typeof(StoreCategoryController), nameof(StoreCategoryController.SaveStoreCategory)));
            Assert.Single(ActionResults.AttributesOf<HttpPutAttribute>(typeof(StoreCategoryController), nameof(StoreCategoryController.UpdateStoreCategory)));
            Assert.Single(ActionResults.AttributesOf<HttpDeleteAttribute>(typeof(StoreCategoryController), nameof(StoreCategoryController.DeleteStoreCategory)));
        }

        /// <summary>The saves read a JSON body, the others the query string.</summary>
        [Fact]
        public void Parameters_AreBoundFromTheBodyOrTheQuery()
        {
            Assert.NotNull(typeof(StoreCategoryController).GetMethod(nameof(StoreCategoryController.SaveStoreCategory))!.GetParameters().Single().GetCustomAttribute<FromBodyAttribute>());
            Assert.NotNull(typeof(StoreCategoryController).GetMethod(nameof(StoreCategoryController.UpdateStoreCategory))!.GetParameters().Single().GetCustomAttribute<FromBodyAttribute>());
            foreach (string action in new[] { nameof(StoreCategoryController.GetStoreCategories), nameof(StoreCategoryController.GetStoreCategory), nameof(StoreCategoryController.DeleteStoreCategory) })
            {
                Assert.All(typeof(StoreCategoryController).GetMethod(action)!.GetParameters(), parameter => Assert.NotNull(parameter.GetCustomAttribute<FromQueryAttribute>()));
            }

            Assert.Empty(typeof(StoreCategoryController).GetMethod(nameof(StoreCategoryController.GetStoreCategoryOptions))!.GetParameters());
        }

        /// <summary>No request carries a parish, a user or an audit value, and no action takes one.</summary>
        [Fact]
        public void Requests_DoNotCarryAParishOrAnAuditValue()
        {
            Type[] requests = [typeof(StoreCategoryBaseDTO), typeof(StoreCategoryDTO), typeof(StoreCategoryUpdateDTO), typeof(StoreCategoryQueryDTO)];
            string[] names = [.. requests.SelectMany(type => type.GetProperties()).Select(property => property.Name)];

            Assert.DoesNotContain("ParishId", names);
            Assert.DoesNotContain("UserId", names);
            Assert.DoesNotContain("CreatedBy", names);
            Assert.DoesNotContain("UpdatedBy", names);
            Assert.All(
                typeof(StoreCategoryController).GetMethods(BindingFlags.Public | BindingFlags.Instance | BindingFlags.DeclaredOnly).SelectMany(method => method.GetParameters()),
                parameter => Assert.False(parameter.Name is "parishId" or "userId"));
        }

        /// <summary>Every action passes the request values to its service method, once and in order.</summary>
        /// <returns>A task.</returns>
        [Fact]
        public async Task EveryAction_PassesTheValues()
        {
            var controller = Create();
            var query = new StoreCategoryQueryDTO { Search = "Bo", SortBy = StoreLimits.SortByOrder };
            var form = new StoreCategoryDTO { Name = "Books" };
            var update = new StoreCategoryUpdateDTO { Id = 5, Name = "Books" };

            await controller.GetStoreCategories(query);
            Assert.Same(query, _service.LastArgument);
            await controller.GetStoreCategory(7);
            Assert.Equal(7, _service.LastArgument);
            await controller.GetStoreCategoryOptions();
            Assert.Null(_service.LastArgument);
            await controller.SaveStoreCategory(form);
            Assert.Same(form, _service.LastArgument);
            await controller.UpdateStoreCategory(update);
            Assert.Same(update, _service.LastArgument);
            await controller.DeleteStoreCategory(5);
            Assert.Equal(5, _service.LastArgument);

            Assert.Equal(
                [
                    nameof(IStoreCategoryService.GetStoreCategoriesAsync), nameof(IStoreCategoryService.GetStoreCategoryAsync), nameof(IStoreCategoryService.GetStoreCategoryOptionsAsync),
                    nameof(IStoreCategoryService.AddStoreCategoryAsync), nameof(IStoreCategoryService.UpdateStoreCategoryAsync), nameof(IStoreCategoryService.DeleteStoreCategoryAsync)
                ],
                _service.Calls);
        }

        /// <summary>The add answers 201 with the envelope holding the new identifier.</summary>
        /// <returns>A task.</returns>
        [Fact]
        public async Task Add_Created_Returns201WithTheEnvelope()
        {
            _service.Answer = new ResultArgs { StatusCode = ErrorCodes.Created, StatusMessage = ErrorMessages.SavedSuccessfully, ResultData = 4 };

            var result = await Create().SaveStoreCategory(new StoreCategoryDTO { Name = "Books" });

            Assert.Equal(StatusCodes.Status201Created, ActionResults.StatusOf(result));
            Assert.Same(_service.Answer, Assert.IsAssignableFrom<ObjectResult>(result).Value);
        }

        /// <summary>Every action maps the service status to the HTTP answer and returns the envelope unchanged.</summary>
        /// <param name="code">The service status.</param>
        /// <param name="http">The expected HTTP status.</param>
        /// <returns>A task.</returns>
        [Theory]
        [InlineData(ErrorCodes.Success, StatusCodes.Status200OK)]
        [InlineData(ErrorCodes.BadRequest, StatusCodes.Status400BadRequest)]
        [InlineData(ErrorCodes.UnAuthorized, StatusCodes.Status401Unauthorized)]
        [InlineData(ErrorCodes.Forbidden, StatusCodes.Status403Forbidden)]
        [InlineData(ErrorCodes.NotFound, StatusCodes.Status404NotFound)]
        [InlineData(ErrorCodes.Conflict, StatusCodes.Status409Conflict)]
        [InlineData(ErrorCodes.InternalServerError, StatusCodes.Status500InternalServerError)]
        public async Task EveryAction_ServiceStatus_MapsToTheHttpStatus(int code, int http)
        {
            _service.Answer = new ResultArgs { StatusCode = code, StatusMessage = "x" };
            var controller = Create();

            IActionResult[] results =
            [
                await controller.GetStoreCategories(new StoreCategoryQueryDTO()), await controller.GetStoreCategory(7), await controller.GetStoreCategoryOptions(),
                await controller.SaveStoreCategory(new StoreCategoryDTO { Name = "Books" }), await controller.UpdateStoreCategory(new StoreCategoryUpdateDTO { Id = 5, Name = "Books" }),
                await controller.DeleteStoreCategory(5)
            ];

            Assert.All(results, result => Assert.Equal(http, ActionResults.StatusOf(result)));
            Assert.All(results, result => Assert.Same(_service.Answer, Assert.IsAssignableFrom<ObjectResult>(result).Value));
        }
    }
}
