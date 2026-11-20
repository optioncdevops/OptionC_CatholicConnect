namespace CatholicConnect.Diocese.API.Tests.Controllers.CongregationPortal
{
    /// <summary>
    /// Tests for the controllers of the Congregation portal (<see cref="CongregationAuthenticationController"/>, <see cref="PortalDashboardController"/>,
    /// <see cref="PortalPresenceController"/>, <see cref="PortalHouseController"/>, <see cref="PortalUserController"/>): every class names the Congregation scheme and no staff
    /// feature, only SignIn, ForgotPassword and ResetPassword are anonymous, the portal classes carry the access check (Provincial for the users), the actions carry their verbs
    /// and bodies, no request carries a scope, and each action calls its service method once and maps the status.
    /// </summary>
    public class CongregationPortalControllerTests
    {
        private readonly FakeCongregationAuthenticationService _authentication = new();
        private readonly FakePortalReadService _read = new();
        private readonly FakePortalUserService _users = new();

        /// <summary>Gets every controller of the portal.</summary>
        public static TheoryData<Type> PortalControllers { get; } = new() { typeof(CongregationAuthenticationController), typeof(PortalDashboardController), typeof(PortalPresenceController), typeof(PortalHouseController), typeof(PortalUserController), typeof(PortalReportController) };

        private static T WithContext<T>(T controller)
            where T : ControllerBase
        {
            controller.ControllerContext = new ControllerContext { HttpContext = new DefaultHttpContext() };
            return controller;
        }

        [Theory]
        [MemberData(nameof(PortalControllers))]
        public void Class_NamesTheCongregationSchemeAndNoStaffFeature(Type controller)
        {
            var authorize = controller.GetCustomAttribute<AuthorizeAttribute>();

            Assert.NotNull(authorize);
            Assert.Equal(CongregationAuthentication.Scheme, authorize.AuthenticationSchemes);
            Assert.Null(controller.GetCustomAttribute<FeatureAccessAttribute>());
            Assert.Null(controller.GetCustomAttribute<AllowAnonymousAttribute>());
        }

        [Fact]
        public void Authentication_OnlySignInForgotAndResetAreAnonymous()
        {
            var type = typeof(CongregationAuthenticationController);
            string[] anonymous = [nameof(CongregationAuthenticationController.SignIn), nameof(CongregationAuthenticationController.ForgotPassword), nameof(CongregationAuthenticationController.ResetPassword)];
            foreach (var method in type.GetMethods(BindingFlags.Public | BindingFlags.Instance | BindingFlags.DeclaredOnly))
            {
                Assert.Equal(anonymous.Contains(method.Name), method.GetCustomAttribute<AllowAnonymousAttribute>() is not null);
            }

            Assert.Null(type.GetCustomAttribute<CongregationAccessAttribute>());
            Assert.Single(ActionResults.AttributesOf<HttpGetAttribute>(type, nameof(CongregationAuthenticationController.GetProfile)));
            Assert.Single(ActionResults.AttributesOf<HttpPostAttribute>(type, nameof(CongregationAuthenticationController.SignIn)));
            Assert.Single(ActionResults.AttributesOf<HttpPostAttribute>(type, nameof(CongregationAuthenticationController.ForgotPassword)));
            Assert.Single(ActionResults.AttributesOf<HttpPostAttribute>(type, nameof(CongregationAuthenticationController.ResetPassword)));
            Assert.Single(ActionResults.AttributesOf<HttpPostAttribute>(type, nameof(CongregationAuthenticationController.ChangePassword)));
        }

        [Fact]
        public void PortalClasses_CarryTheAccessCheck_TheUsersOnlyForAProvincial()
        {
            Assert.Null(typeof(PortalDashboardController).GetCustomAttribute<CongregationAccessAttribute>()!.Role);
            Assert.Null(typeof(PortalPresenceController).GetCustomAttribute<CongregationAccessAttribute>()!.Role);
            Assert.Null(typeof(PortalHouseController).GetCustomAttribute<CongregationAccessAttribute>()!.Role);
            Assert.Equal(CongregationPortalRole.Provincial, typeof(PortalUserController).GetCustomAttribute<CongregationAccessAttribute>()!.Role);
            foreach (var method in typeof(PortalUserController).GetMethods(BindingFlags.Public | BindingFlags.Instance | BindingFlags.DeclaredOnly))
            {
                Assert.Null(method.GetCustomAttribute<AllowAnonymousAttribute>());
                Assert.Null(method.GetCustomAttribute<CongregationAccessAttribute>());
            }
        }

        [Fact]
        public void PortalUser_ActionsCarryTheirVerbsAndBodies()
        {
            var type = typeof(PortalUserController);
            Assert.Single(ActionResults.AttributesOf<HttpGetAttribute>(type, nameof(PortalUserController.GetUsers)));
            Assert.Single(ActionResults.AttributesOf<HttpGetAttribute>(type, nameof(PortalUserController.GetUser)));
            Assert.Single(ActionResults.AttributesOf<HttpPostAttribute>(type, nameof(PortalUserController.SaveUser)));
            Assert.Single(ActionResults.AttributesOf<HttpPutAttribute>(type, nameof(PortalUserController.UpdateUser)));
            Assert.Single(ActionResults.AttributesOf<HttpPutAttribute>(type, nameof(PortalUserController.DeactivateUser)));
            Assert.Single(ActionResults.AttributesOf<HttpPutAttribute>(type, nameof(PortalUserController.ResetUserPassword)));
            foreach (string action in new[] { nameof(PortalUserController.SaveUser), nameof(PortalUserController.UpdateUser), nameof(PortalUserController.DeactivateUser), nameof(PortalUserController.ResetUserPassword) })
            {
                Assert.NotNull(type.GetMethod(action)!.GetParameters().Single().GetCustomAttribute<FromBodyAttribute>());
            }

            Assert.Single(ActionResults.AttributesOf<HttpGetAttribute>(typeof(PortalDashboardController), nameof(PortalDashboardController.GetDashboard)));
            Assert.Single(ActionResults.AttributesOf<HttpGetAttribute>(typeof(PortalPresenceController), nameof(PortalPresenceController.GetPresences)));
            Assert.Single(ActionResults.AttributesOf<HttpGetAttribute>(typeof(PortalPresenceController), nameof(PortalPresenceController.GetPresence)));
            Assert.Single(ActionResults.AttributesOf<HttpGetAttribute>(typeof(PortalHouseController), nameof(PortalHouseController.GetHouseOptions)));
        }

        [Fact]
        public void Requests_DoNotCarryAScopeOrAnAuditColumn()
        {
            foreach (var type in new[] { typeof(PortalUserBaseDTO), typeof(PortalUserDTO), typeof(PortalUserIdDTO), typeof(PortalUserQueryDTO), typeof(PortalPresenceQueryDTO), typeof(PortalHouseOptionQueryDTO) })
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

            var result = await WithContext(new CongregationAuthenticationController(_authentication)).SignIn(input);

            Assert.Equal(StatusCodes.Status200OK, ActionResults.StatusOf(result));
            Assert.Equal([nameof(ICongregationAuthenticationService.SignInAsync)], _authentication.Calls);
            Assert.Same(input, _authentication.LastArgument);
        }

        [Fact]
        public async Task SignIn_ServiceRefuses_Returns401()
        {
            _authentication.Answer = new ResultArgs { StatusCode = ErrorCodes.UnAuthorized, StatusMessage = DioceseMessages.SignInFailed };

            var result = await WithContext(new CongregationAuthenticationController(_authentication)).SignIn(new SignInDTO());

            Assert.Equal(StatusCodes.Status401Unauthorized, ActionResults.StatusOf(result));
        }

        [Fact]
        public async Task AuthenticationActions_CallTheirServiceMethods()
        {
            var controller = WithContext(new CongregationAuthenticationController(_authentication));

            await controller.GetProfile();
            await controller.ChangePassword(new ChangePasswordDTO());
            await controller.ForgotPassword(new ForgotPasswordDTO());
            await controller.ResetPassword(new ResetPasswordDTO());

            Assert.Equal([nameof(ICongregationAuthenticationService.GetProfileAsync), nameof(ICongregationAuthenticationService.ChangePasswordAsync), nameof(ICongregationAuthenticationService.ForgotPasswordAsync), nameof(ICongregationAuthenticationService.ResetPasswordAsync)], _authentication.Calls);
        }

        [Fact]
        public async Task ChangePassword_ServiceAnswers422_Returns422()
        {
            _authentication.Answer = new ResultArgs { StatusCode = ErrorCodes.UnprocessableEntity, StatusMessage = DioceseMessages.CurrentPasswordIncorrect };

            var result = await WithContext(new CongregationAuthenticationController(_authentication)).ChangePassword(new ChangePasswordDTO());

            Assert.Equal(StatusCodes.Status422UnprocessableEntity, ActionResults.StatusOf(result));
        }

        [Fact]
        public async Task ReadActions_CallTheirServiceMethodsWithTheArguments()
        {
            var presenceQuery = new PortalPresenceQueryDTO { Status = 1 };
            var houseQuery = new PortalHouseOptionQueryDTO { PresenceId = 5 };

            await WithContext(new PortalDashboardController(_read)).GetDashboard();
            await WithContext(new PortalPresenceController(_read)).GetPresences(presenceQuery);
            Assert.Same(presenceQuery, _read.LastArgument);
            await WithContext(new PortalPresenceController(_read)).GetPresence(9);
            Assert.Equal(9, _read.LastArgument);
            await WithContext(new PortalHouseController(_read)).GetHouseOptions(houseQuery);
            Assert.Same(houseQuery, _read.LastArgument);

            Assert.Equal([nameof(IPortalDashboardService.GetDashboardAsync), nameof(IPortalPresenceService.GetPresenceListAsync), nameof(IPortalPresenceService.GetPresenceByIdAsync), nameof(IPortalHouseService.GetHouseOptionsAsync)], _read.Calls);
        }

        [Fact]
        public async Task GetPresence_ServiceAnswersNotFound_Returns404()
        {
            _read.Answer = new ResultArgs { StatusCode = ErrorCodes.NotFound, StatusMessage = ErrorMessages.NoRecordFound };

            var result = await WithContext(new PortalPresenceController(_read)).GetPresence(9);

            Assert.Equal(StatusCodes.Status404NotFound, ActionResults.StatusOf(result));
        }

        [Fact]
        public async Task UserActions_CallTheirServiceMethodsWithTheArguments()
        {
            var controller = WithContext(new PortalUserController(_users));
            var query = new PortalUserQueryDTO { Role = 2 };
            var invite = new PortalUserBaseDTO { FirstName = "Anna", LastName = "Lee", Email = "anna@example.org", HouseId = 3 };
            var update = new PortalUserDTO { Id = 7, FirstName = "Anna", LastName = "Lee", Email = "anna@example.org", HouseId = 3 };
            var key = new PortalUserIdDTO { Id = 7 };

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

            Assert.Equal([nameof(IPortalUserService.GetUserListAsync), nameof(IPortalUserService.GetUserByIdAsync), nameof(IPortalUserService.AddUserAsync), nameof(IPortalUserService.UpdateUserAsync), nameof(IPortalUserService.DeactivateUserAsync), nameof(IPortalUserService.ResetUserPasswordAsync)], _users.Calls);
        }

        [Theory]
        [InlineData(201)]
        [InlineData(409)]
        [InlineData(422)]
        [InlineData(403)]
        public async Task SaveUser_MapsTheServiceStatus(int status)
        {
            _users.Answer = new ResultArgs { StatusCode = status, StatusMessage = ErrorMessages.Success };

            var result = await WithContext(new PortalUserController(_users)).SaveUser(new PortalUserBaseDTO());

            Assert.Equal(status, ActionResults.StatusOf(result));
        }
    }
}
