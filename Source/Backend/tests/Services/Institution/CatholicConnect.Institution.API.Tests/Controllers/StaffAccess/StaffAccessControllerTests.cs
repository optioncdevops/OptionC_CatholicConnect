namespace CatholicConnect.Institution.API.Tests.Controllers.StaffAccess
{
    /// <summary>
    /// Tests for <see cref="StaffAccessController"/>: authorized, guarded by the Staff right, GET and PUT with a body, and the status mapping.
    /// </summary>
    public class StaffAccessControllerTests
    {
        private readonly FakeStaffAccessService _service = new();

        [Fact]
        public void Class_IsAuthorizedAndGuardedByStaff()
        {
            var type = typeof(StaffAccessController);

            Assert.NotNull(type.GetCustomAttribute<AuthorizeAttribute>());
            Assert.Equal(InstitutionFeature.Staff, type.GetCustomAttribute<FeatureAccessAttribute>()!.Feature);
            Assert.Single(ActionResults.AttributesOf<HttpGetAttribute>(type, nameof(StaffAccessController.GetStaffAccess)));
            Assert.Single(ActionResults.AttributesOf<HttpPutAttribute>(type, nameof(StaffAccessController.SaveStaffAccess)));
            Assert.NotNull(type.GetMethod(nameof(StaffAccessController.SaveStaffAccess))!.GetParameters().Single().GetCustomAttribute<FromBodyAttribute>());
        }

        [Fact]
        public async Task GetStaffAccess_NotAdmin_MapsForbidden()
        {
            _service.Answer = new ResultArgs { StatusCode = ErrorCodes.Forbidden, StatusMessage = StaffMessages.AdminOnly };

            var result = await ActionResults.WithContext(new StaffAccessController(_service)).GetStaffAccess(new StaffAccessQueryDTO { StaffId = 5 });

            Assert.Equal(StatusCodes.Status403Forbidden, ActionResults.StatusOf(result));
        }

        [Fact]
        public async Task SaveStaffAccess_PassesTheBody()
        {
            var input = new StaffAccessDTO { StaffId = 5 };

            var result = await ActionResults.WithContext(new StaffAccessController(_service)).SaveStaffAccess(input);

            Assert.Equal(StatusCodes.Status200OK, ActionResults.StatusOf(result));
            Assert.Same(input, _service.LastArgument);
        }
    }
}
