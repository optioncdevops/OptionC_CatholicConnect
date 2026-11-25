namespace CatholicConnect.Congregation.API.Tests.Controllers
{
    /// <summary>
    /// Tests for the controllers of the Congregation portal (<see cref="AuthenticationController"/>, <see cref="DashboardController"/>,
    /// <see cref="PresenceController"/>, <see cref="HouseController"/>, <see cref="UserController"/>): every class names the Congregation scheme and no staff
    /// feature, only SignIn, ForgotPassword and ResetPassword are anonymous, the portal classes carry the access check (Provincial for the users), the actions carry their verbs
    /// and bodies, no request carries a scope, and each action calls its service method once and maps the status.
    /// </summary>
    public class CongregationControllerTests
    {
        /// <summary>The feature each controller names (Congregation.ModuleFeature).</summary>
        private static readonly Dictionary<Type, CongregationFeature> _features = new()
        {
            [typeof(DashboardController)] = CongregationFeature.Dashboard,
            [typeof(PresenceController)] = CongregationFeature.Dioceses,
            [typeof(HouseController)] = CongregationFeature.Houses,
            [typeof(UserController)] = CongregationFeature.Users
        };

        private readonly FakeCongregationAuthenticationService _authentication = new();
        private readonly FakePortalReadService _read = new();
        private readonly FakePortalUserService _users = new();

        /// <summary>Gets every controller of the portal.</summary>
        public static TheoryData<Type> Controllers { get; } = new() { typeof(AuthenticationController), typeof(DashboardController), typeof(PresenceController), typeof(HouseController), typeof(UserController), typeof(ReportController) };

        private static T WithContext<T>(T controller)
            where T : ControllerBase
        {
            controller.ControllerContext = new ControllerContext { HttpContext = new DefaultHttpContext() };
            return controller;
        }

        [Theory]
        [MemberData(nameof(Controllers))]
        public void Class_IsAuthorizedWithTheDefaultSchemeOfTheService(Type controller)
        {
            var authorize = controller.GetCustomAttribute<AuthorizeAttribute>();

            Assert.NotNull(authorize);
            Assert.Null(authorize.AuthenticationSchemes);
            Assert.Null(controller.GetCustomAttribute<AllowAnonymousAttribute>());
        }

        [Fact]
        public void Authentication_OnlySignInForgotAndResetAreAnonymous()
        {
            var type = typeof(AuthenticationController);
            string[] anonymous = [nameof(AuthenticationController.SignIn), nameof(AuthenticationController.ForgotPassword), nameof(AuthenticationController.ResetPassword)];
            foreach (var method in type.GetMethods(BindingFlags.Public | BindingFlags.Instance | BindingFlags.DeclaredOnly))
            {
                Assert.Equal(anonymous.Contains(method.Name), method.GetCustomAttribute<AllowAnonymousAttribute>() is not null);
            }

            Assert.Null(type.GetCustomAttribute<FeatureAccessAttribute>());
            Assert.Equal(CongregationFeature.MyProfile, type.GetMethod(nameof(AuthenticationController.GetProfile))!.GetCustomAttribute<FeatureAccessAttribute>()!.Feature);
            Assert.Equal(CongregationFeature.MyProfile, type.GetMethod(nameof(AuthenticationController.ChangePassword))!.GetCustomAttribute<FeatureAccessAttribute>()!.Feature);
            Assert.Null(type.GetMethod(nameof(AuthenticationController.GetSession))!.GetCustomAttribute<FeatureAccessAttribute>());
            Assert.Single(ActionResults.AttributesOf<HttpGetAttribute>(type, nameof(AuthenticationController.GetSession)));
            Assert.Single(ActionResults.AttributesOf<HttpGetAttribute>(type, nameof(AuthenticationController.GetProfile)));
            Assert.Single(ActionResults.AttributesOf<HttpPostAttribute>(type, nameof(AuthenticationController.SignIn)));
            Assert.Single(ActionResults.AttributesOf<HttpPostAttribute>(type, nameof(AuthenticationController.ForgotPassword)));
            Assert.Single(ActionResults.AttributesOf<HttpPostAttribute>(type, nameof(AuthenticationController.ResetPassword)));
            Assert.Single(ActionResults.AttributesOf<HttpPostAttribute>(type, nameof(AuthenticationController.ChangePassword)));
        }

        [Fact]
        public void Classes_NameTheirFeature_TheUsersOnlyForAProvincial()
        {
            foreach (var (controller, feature) in _features)
            {
                var access = controller.GetCustomAttribute<FeatureAccessAttribute>()!;
                Assert.Equal(feature, access.Feature);
                Assert.Equal(controller == typeof(UserController), access.ProvincialOnly);
            }

            Assert.Equal(CongregationFeature.Dashboard, typeof(PresenceController).GetMethod(nameof(PresenceController.GetPresences))!.GetCustomAttribute<FeatureAccessAttribute>()!.Feature);
            foreach (var method in typeof(UserController).GetMethods(BindingFlags.Public | BindingFlags.Instance | BindingFlags.DeclaredOnly))
            {
                Assert.Null(method.GetCustomAttribute<AllowAnonymousAttribute>());
                Assert.Null(method.GetCustomAttribute<FeatureAccessAttribute>());
            }
        }

        [Fact]
        public void User_ActionsCarryTheirVerbsAndBodies()
        {
            var type = typeof(UserController);
            Assert.Single(ActionResults.AttributesOf<HttpGetAttribute>(type, nameof(UserController.GetUsers)));
            Assert.Single(ActionResults.AttributesOf<HttpGetAttribute>(type, nameof(UserController.GetUser)));
            Assert.Single(ActionResults.AttributesOf<HttpPostAttribute>(type, nameof(UserController.SaveUser)));
            Assert.Single(ActionResults.AttributesOf<HttpPutAttribute>(type, nameof(UserController.UpdateUser)));
            Assert.Single(ActionResults.AttributesOf<HttpPutAttribute>(type, nameof(UserController.DeactivateUser)));
            Assert.Single(ActionResults.AttributesOf<HttpPutAttribute>(type, nameof(UserController.ResetUserPassword)));
            foreach (string action in new[] { nameof(UserController.SaveUser), nameof(UserController.UpdateUser), nameof(UserController.DeactivateUser), nameof(UserController.ResetUserPassword) })
            {
                Assert.NotNull(type.GetMethod(action)!.GetParameters().Single().GetCustomAttribute<FromBodyAttribute>());
            }

            Assert.Single(ActionResults.AttributesOf<HttpGetAttribute>(typeof(DashboardController), nameof(DashboardController.GetDashboard)));
            Assert.Single(ActionResults.AttributesOf<HttpGetAttribute>(typeof(PresenceController), nameof(PresenceController.GetPresences)));
            Assert.Single(ActionResults.AttributesOf<HttpGetAttribute>(typeof(PresenceController), nameof(PresenceController.GetPresence)));
            Assert.Single(ActionResults.AttributesOf<HttpGetAttribute>(typeof(HouseController), nameof(HouseController.GetHouseOptions)));
        }

        [Fact]
        public void Requests_DoNotCarryAScopeOrAnAuditColumn()
        {
            foreach (var type in new[] { typeof(UserBaseDTO), typeof(UserDTO), typeof(UserIdDTO), typeof(UserQueryDTO), typeof(PresenceQueryDTO), typeof(HouseOptionQueryDTO) })
            {
                string[] names = [.. type.GetProperties().Select(property => property.Name)];

                Assert.DoesNotContain("CongregationId", names);
                Assert.DoesNotContain("ProvinceId", names);
                Assert.DoesNotContain("PortalRole", names);
                Assert.DoesNotContain("CreatedBy", names);
                Assert.DoesNotContain("UpdatedBy", names);
                Assert.DoesNotContain("Password", names);
            }
        }

        [Fact]
        public async Task SignIn_ServiceSucceeds_ReturnsOkWithTheBody()
        {
            var input = new SignInDTO { Email = "provincial@example.org", Password = "Secret!1" };

            var result = await WithContext(new AuthenticationController(_authentication)).SignIn(input);

            Assert.Equal(StatusCodes.Status200OK, ActionResults.StatusOf(result));
            Assert.Equal([nameof(IAuthenticationService.SignInAsync)], _authentication.Calls);
            Assert.Same(input, _authentication.LastArgument);
        }

        [Fact]
        public async Task SignIn_ServiceRefuses_Returns401()
        {
            _authentication.Answer = new ResultArgs { StatusCode = ErrorCodes.UnAuthorized, StatusMessage = CongregationMessages.SignInFailed };

            var result = await WithContext(new AuthenticationController(_authentication)).SignIn(new SignInDTO());

            Assert.Equal(StatusCodes.Status401Unauthorized, ActionResults.StatusOf(result));
        }

        [Fact]
        public async Task AuthenticationActions_CallTheirServiceMethods()
        {
            var controller = WithContext(new AuthenticationController(_authentication));

            await controller.GetProfile();
            await controller.ChangePassword(new ChangePasswordDTO());
            await controller.ForgotPassword(new ForgotPasswordDTO());
            await controller.ResetPassword(new ResetPasswordDTO());

            Assert.Equal([nameof(IAuthenticationService.GetProfileAsync), nameof(IAuthenticationService.ChangePasswordAsync), nameof(IAuthenticationService.ForgotPasswordAsync), nameof(IAuthenticationService.ResetPasswordAsync)], _authentication.Calls);
        }

        [Fact]
        public async Task ChangePassword_ServiceAnswers422_Returns422()
        {
            _authentication.Answer = new ResultArgs { StatusCode = ErrorCodes.UnprocessableEntity, StatusMessage = CongregationMessages.CurrentPasswordIncorrect };

            var result = await WithContext(new AuthenticationController(_authentication)).ChangePassword(new ChangePasswordDTO());

            Assert.Equal(StatusCodes.Status422UnprocessableEntity, ActionResults.StatusOf(result));
        }

        [Fact]
        public async Task ReadActions_CallTheirServiceMethodsWithTheArguments()
        {
            var presenceQuery = new PresenceQueryDTO { Status = 1 };
            var houseQuery = new HouseOptionQueryDTO { PresenceId = 5 };

            await WithContext(new DashboardController(_read)).GetDashboard();
            await WithContext(new PresenceController(_read)).GetPresences(presenceQuery);
            Assert.Same(presenceQuery, _read.LastArgument);
            await WithContext(new PresenceController(_read)).GetPresence(9);
            Assert.Equal(9, _read.LastArgument);
            await WithContext(new HouseController(_read)).GetHouseOptions(houseQuery);
            Assert.Same(houseQuery, _read.LastArgument);

            Assert.Equal([nameof(IDashboardService.GetDashboardAsync), nameof(IPresenceService.GetPresenceListAsync), nameof(IPresenceService.GetPresenceByIdAsync), nameof(IHouseService.GetHouseOptionsAsync)], _read.Calls);
        }

        [Fact]
        public async Task GetPresence_ServiceAnswersNotFound_Returns404()
        {
            _read.Answer = new ResultArgs { StatusCode = ErrorCodes.NotFound, StatusMessage = ErrorMessages.NoRecordFound };

            var result = await WithContext(new PresenceController(_read)).GetPresence(9);

            Assert.Equal(StatusCodes.Status404NotFound, ActionResults.StatusOf(result));
        }

        [Fact]
        public async Task UserActions_CallTheirServiceMethodsWithTheArguments()
        {
            var controller = WithContext(new UserController(_users));
            var query = new UserQueryDTO { Role = 2 };
            var invite = new UserBaseDTO { FirstName = "Anna", LastName = "Lee", Email = "anna@example.org", HouseId = 3 };
            var update = new UserDTO { Id = 7, FirstName = "Anna", LastName = "Lee", Email = "anna@example.org", HouseId = 3 };
            var key = new UserIdDTO { Id = 7 };

            await controller.GetUsers(query);
            Assert.Same(query, _users.LastArgument);
            await controller.GetUser(7);
            Assert.Equal(7, _users.LastArgument);
            await controller.SaveUser(invite);
            Assert.Same(invite, _users.LastArgument);
            await controller.UpdateUser(update);
            Assert.Same(update, _users.LastArgument);
            await controller.DeactivateUser(key);
            Assert.Same(key, _users.LastArgument);
            await controller.ResetUserPassword(key);

            Assert.Equal([nameof(IUserService.GetUserListAsync), nameof(IUserService.GetUserByIdAsync), nameof(IUserService.AddUserAsync), nameof(IUserService.UpdateUserAsync), nameof(IUserService.DeactivateUserAsync), nameof(IUserService.ResetUserPasswordAsync)], _users.Calls);
        }

        [Theory]
        [InlineData(201)]
        [InlineData(409)]
        [InlineData(422)]
        [InlineData(403)]
        public async Task SaveUser_MapsTheServiceStatus(int status)
        {
            _users.Answer = new ResultArgs { StatusCode = status, StatusMessage = ErrorMessages.Success };

            var result = await WithContext(new UserController(_users)).SaveUser(new UserBaseDTO());

            Assert.Equal(status, ActionResults.StatusOf(result));
        }
    }
}
