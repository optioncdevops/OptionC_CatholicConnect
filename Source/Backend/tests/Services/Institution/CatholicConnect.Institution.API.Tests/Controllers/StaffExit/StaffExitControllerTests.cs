namespace CatholicConnect.Institution.API.Tests.Controllers.StaffExit
{
    /// <summary>
    /// Tests for <see cref="StaffExitController"/> (Exit tab, IN5): authorized, guarded by the Staff right (feature 3), the verbs and bodies, each action calls its service
    /// method once and maps the status (Admin only 403, last Admin 409).
    /// </summary>
    public class StaffExitControllerTests
    {
        private readonly FakeStaffExitService _service = new();

        [Fact]
        public void Class_IsAuthorizedAndGuardedByStaff()
        {
            var type = typeof(StaffExitController);

            Assert.NotNull(type.GetCustomAttribute<AuthorizeAttribute>());
            Assert.Equal(InstitutionFeature.Staff, type.GetCustomAttribute<FeatureAccessAttribute>()!.Feature);
            Assert.Single(ActionResults.AttributesOf<HttpGetAttribute>(type, nameof(StaffExitController.GetStaffExit)));
            Assert.Single(ActionResults.AttributesOf<HttpGetAttribute>(type, nameof(StaffExitController.GetExitReasons)));
            Assert.Single(ActionResults.AttributesOf<HttpPostAttribute>(type, nameof(StaffExitController.SaveStaffExit)));
            Assert.Single(ActionResults.AttributesOf<HttpPutAttribute>(type, nameof(StaffExitController.UpdateStaffExit)));
            Assert.NotNull(type.GetMethod(nameof(StaffExitController.SaveStaffExit))!.GetParameters().Single().GetCustomAttribute<FromBodyAttribute>());
            Assert.NotNull(type.GetMethod(nameof(StaffExitController.UpdateStaffExit))!.GetParameters().Single().GetCustomAttribute<FromBodyAttribute>());
            foreach (var method in type.GetMethods(BindingFlags.Public | BindingFlags.Instance | BindingFlags.DeclaredOnly))
            {
                Assert.Null(method.GetCustomAttribute<AllowAnonymousAttribute>());
                Assert.Null(method.GetCustomAttribute<FeatureAccessAttribute>());
            }
        }

        [Fact]
        public async Task Reads_CallTheirServiceMethods()
        {
            var controller = ActionResults.WithContext(new StaffExitController(_service));

            var exit = await controller.GetStaffExit(12);
            await controller.GetExitReasons();

            Assert.Equal(StatusCodes.Status200OK, ActionResults.StatusOf(exit));
            Assert.Equal([nameof(IStaffExitService.GetAsync), nameof(IStaffExitService.GetReasonsAsync)], _service.Calls);
        }

        [Theory]
        [InlineData(ErrorCodes.Created, StatusCodes.Status201Created)]
        [InlineData(ErrorCodes.Forbidden, StatusCodes.Status403Forbidden)]
        [InlineData(ErrorCodes.Conflict, StatusCodes.Status409Conflict)]
        public async Task SaveStaffExit_MapsTheStatus(int code, int expected)
        {
            _service.Answer = new ResultArgs { StatusCode = code, StatusMessage = ErrorMessages.SavedSuccessfully };
            var input = new StaffExitDTO { StaffId = 12, ExitOn = new DateTime(2026, 6, 30, 0, 0, 0, DateTimeKind.Utc), ExitReasonId = 1 };

            var result = await ActionResults.WithContext(new StaffExitController(_service)).SaveStaffExit(input);

            Assert.Equal(expected, ActionResults.StatusOf(result));
            Assert.Same(input, _service.LastArgument);
        }

        [Fact]
        public async Task UpdateStaffExit_PassesTheBody()
        {
            var input = new StaffExitUpdateDTO { Id = 4, ExitReasonId = 2, EligibleToRehire = true };

            var result = await ActionResults.WithContext(new StaffExitController(_service)).UpdateStaffExit(input);

            Assert.Equal(StatusCodes.Status200OK, ActionResults.StatusOf(result));
            Assert.Same(input, _service.LastArgument);
        }
    }
}
