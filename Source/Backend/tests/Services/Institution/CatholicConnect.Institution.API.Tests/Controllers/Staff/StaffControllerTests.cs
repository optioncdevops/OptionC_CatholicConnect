namespace CatholicConnect.Institution.API.Tests.Controllers.Staff
{
    /// <summary>
    /// Tests for <see cref="StaffController"/>: authorized, guarded by the Staff right (FeatureAccessFilter: GET needs View, every other verb Manage, and the person search
    /// Manage although it is a GET), the verbs and bodies, and each action calls its service method once and maps the status of every refusal.
    /// </summary>
    public class StaffControllerTests
    {
        private readonly FakeStaffService _service = new();

        private static ActionExecutingContext FilterContext(string action)
        {
            var type = typeof(StaffController);
            var method = type.GetMethod(action)!;
            var http = new DefaultHttpContext();
            http.Request.Method = method.GetCustomAttributes<HttpMethodAttribute>().Single().HttpMethods.Single();
            var metadata = type.GetCustomAttributes(true).Concat(method.GetCustomAttributes(true)).ToList();
            var actionContext = new ActionContext(http, new RouteData(), new ActionDescriptor { EndpointMetadata = metadata });
            return new ActionExecutingContext(actionContext, [], new Dictionary<string, object?>(), new object());
        }

        [Fact]
        public void Class_Attributes_AreAuthorizedAndGuardedByStaff()
        {
            var type = typeof(StaffController);

            Assert.NotNull(type.GetCustomAttribute<AuthorizeAttribute>());
            Assert.Equal(InstitutionFeature.Staff, type.GetCustomAttribute<FeatureAccessAttribute>()!.Feature);
            foreach (string action in new[] { nameof(StaffController.GetStaffList), nameof(StaffController.GetStaff), nameof(StaffController.GetStaffPeople) })
            {
                Assert.Single(ActionResults.AttributesOf<HttpGetAttribute>(type, action));
            }

            Assert.Single(ActionResults.AttributesOf<HttpPostAttribute>(type, nameof(StaffController.SaveStaff)));
            foreach (string action in new[] { nameof(StaffController.UpdateStaff), nameof(StaffController.EndStaff), nameof(StaffController.SetStaffSignIn), nameof(StaffController.SetStaffAdmin) })
            {
                Assert.Single(ActionResults.AttributesOf<HttpPutAttribute>(type, action));
                Assert.NotNull(type.GetMethod(action)!.GetParameters().Single().GetCustomAttribute<FromBodyAttribute>());
            }

            Assert.Single(ActionResults.AttributesOf<HttpDeleteAttribute>(type, nameof(StaffController.DeleteStaff)));
            foreach (var method in type.GetMethods(BindingFlags.Public | BindingFlags.Instance | BindingFlags.DeclaredOnly))
            {
                Assert.Null(method.GetCustomAttribute<AllowAnonymousAttribute>());
            }
        }

        [Theory]
        [InlineData(nameof(StaffController.GetStaffPeople), true)]
        [InlineData(nameof(StaffController.GetStaffList), false)]
        [InlineData(nameof(StaffController.SaveStaff), true)]
        public async Task FeatureAccessFilter_StaffAction_AsksForStaffAndManageOnTheSearchAndTheWrites(string action, bool write)
        {
            var authentication = new FakeAuthenticationService();

            await new FeatureAccessFilter(authentication).OnActionExecutionAsync(FilterContext(action), () => Task.FromResult<ActionExecutedContext>(null!));

            var request = Assert.Single(authentication.CheckedRequests);
            Assert.Equal(InstitutionFeature.Staff, request.Feature);
            Assert.Equal(write, request.RequiresWrite);
        }

        [Fact]
        public async Task FeatureAccessFilter_ViewOnlyOnThePersonSearch_IsRefusedWithoutRunningTheAction()
        {
            var authentication = new FakeAuthenticationService { Answer = new ResultArgs { StatusCode = ErrorCodes.Forbidden, StatusMessage = ErrorMessages.Forbidden } };
            var context = FilterContext(nameof(StaffController.GetStaffPeople));
            bool ran = false;

            await new FeatureAccessFilter(authentication).OnActionExecutionAsync(context, () =>
            {
                ran = true;
                return Task.FromResult<ActionExecutedContext>(null!);
            });

            Assert.False(ran);
            Assert.Equal(StatusCodes.Status403Forbidden, Assert.IsType<ObjectResult>(context.Result).StatusCode);
        }

        [Fact]
        public async Task GetStaffList_Query_PassesItAndAnswersOk()
        {
            var query = new StaffQueryDTO { Status = 1 };

            var result = await ActionResults.WithContext(new StaffController(_service)).GetStaffList(query);

            Assert.Equal(StatusCodes.Status200OK, ActionResults.StatusOf(result));
            Assert.Same(query, _service.LastArgument);
        }

        [Fact]
        public async Task GetStaff_OtherInstitution_MapsNotFound()
        {
            _service.Answer = new ResultArgs { StatusCode = ErrorCodes.NotFound, StatusMessage = ErrorMessages.NoRecordFound };

            var result = await ActionResults.WithContext(new StaffController(_service)).GetStaff(99);

            Assert.Equal(StatusCodes.Status404NotFound, ActionResults.StatusOf(result));
            Assert.Equal(99, _service.LastArgument);
        }

        [Fact]
        public async Task GetStaffPeople_Query_CallsTheService()
        {
            var result = await ActionResults.WithContext(new StaffController(_service)).GetStaffPeople(new StaffPersonQueryDTO());

            Assert.Equal(StatusCodes.Status200OK, ActionResults.StatusOf(result));
            Assert.Equal([nameof(IStaffService.SearchPeopleAsync)], _service.Calls);
        }

        [Fact]
        public async Task SaveStaff_Saved_MapsCreated()
        {
            _service.Answer = new ResultArgs { StatusCode = ErrorCodes.Created, StatusMessage = ErrorMessages.SavedSuccessfully, ResultData = 5 };
            var input = new StaffDTO();

            var result = await ActionResults.WithContext(new StaffController(_service)).SaveStaff(input);

            Assert.Equal(StatusCodes.Status201Created, ActionResults.StatusOf(result));
            Assert.Same(input, _service.LastArgument);
        }

        [Theory]
        [InlineData(ErrorCodes.Conflict, StatusCodes.Status409Conflict)]
        [InlineData(ErrorCodes.UnprocessableEntity, StatusCodes.Status422UnprocessableEntity)]
        public async Task SaveStaff_Refusal_MapsTheStatus(int code, int status)
        {
            _service.Answer = new ResultArgs { StatusCode = code, StatusMessage = StaffMessages.Duplicate };

            var result = await ActionResults.WithContext(new StaffController(_service)).SaveStaff(new StaffDTO());

            Assert.Equal(status, ActionResults.StatusOf(result));
        }

        [Fact]
        public async Task UpdateStaff_CongregationRow_MapsConflict()
        {
            _service.Answer = new ResultArgs { StatusCode = ErrorCodes.Conflict, StatusMessage = StaffMessages.CongregationRow };

            var result = await ActionResults.WithContext(new StaffController(_service)).UpdateStaff(new StaffUpdateDTO());

            Assert.Equal(StatusCodes.Status409Conflict, ActionResults.StatusOf(result));
        }

        [Fact]
        public async Task EndStaff_Input_CallsTheService()
        {
            var input = new StaffEndDTO { Id = 3 };

            await ActionResults.WithContext(new StaffController(_service)).EndStaff(input);

            Assert.Same(input, _service.LastArgument);
        }

        [Theory]
        [InlineData(ErrorCodes.Forbidden, StatusCodes.Status403Forbidden)]
        [InlineData(ErrorCodes.Conflict, StatusCodes.Status409Conflict)]
        [InlineData(ErrorCodes.NotFound, StatusCodes.Status404NotFound)]
        public async Task EndStaff_Refusal_MapsTheStatus(int code, int status)
        {
            _service.Answer = new ResultArgs { StatusCode = code, StatusMessage = StaffMessages.AdminOnly };

            var result = await ActionResults.WithContext(new StaffController(_service)).EndStaff(new StaffEndDTO { Id = 3 });

            Assert.Equal(status, ActionResults.StatusOf(result));
        }

        [Fact]
        public async Task SetStaffSignIn_StaffRole_MapsForbidden()
        {
            _service.Answer = new ResultArgs { StatusCode = ErrorCodes.Forbidden, StatusMessage = StaffMessages.AdminOnly };

            var result = await ActionResults.WithContext(new StaffController(_service)).SetStaffSignIn(new StaffSignInDTO());

            Assert.Equal(StatusCodes.Status403Forbidden, ActionResults.StatusOf(result));
        }

        [Fact]
        public async Task SetStaffAdmin_Input_CallsTheService()
        {
            var input = new StaffAdminDTO { Id = 3, IsPortalAdmin = true };

            await ActionResults.WithContext(new StaffController(_service)).SetStaffAdmin(input);

            Assert.Same(input, _service.LastArgument);
        }

        [Theory]
        [InlineData(ErrorCodes.Forbidden, StatusCodes.Status403Forbidden)]
        [InlineData(ErrorCodes.Conflict, StatusCodes.Status409Conflict)]
        public async Task SetStaffAdmin_Refusal_MapsTheStatus(int code, int status)
        {
            _service.Answer = new ResultArgs { StatusCode = code, StatusMessage = StaffMessages.LastAdmin };

            var result = await ActionResults.WithContext(new StaffController(_service)).SetStaffAdmin(new StaffAdminDTO { Id = 3 });

            Assert.Equal(status, ActionResults.StatusOf(result));
        }

        [Fact]
        public async Task DeleteStaff_Id_PassesIt()
        {
            await ActionResults.WithContext(new StaffController(_service)).DeleteStaff(8);

            Assert.Equal(8, _service.LastArgument);
            Assert.Equal([nameof(IStaffService.DeleteStaffAsync)], _service.Calls);
        }

        [Theory]
        [InlineData(ErrorCodes.Forbidden, StatusCodes.Status403Forbidden)]
        [InlineData(ErrorCodes.Conflict, StatusCodes.Status409Conflict)]
        [InlineData(ErrorCodes.NotFound, StatusCodes.Status404NotFound)]
        public async Task DeleteStaff_Refusal_MapsTheStatus(int code, int status)
        {
            _service.Answer = new ResultArgs { StatusCode = code, StatusMessage = StaffMessages.AdminOnly };

            var result = await ActionResults.WithContext(new StaffController(_service)).DeleteStaff(8);

            Assert.Equal(status, ActionResults.StatusOf(result));
        }
    }
}
