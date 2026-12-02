namespace CatholicConnect.ParishAcutis.API.Tests.Controllers.User
{
    /// <summary>
    /// Tests for the status and password actions of <see cref="UserController"/>: each is a PUT that reads a JSON body, calls its service method once
    /// with the bound argument and maps the status of the ResultArgs to the HTTP answer; the bodies carry no audit or identity value.
    /// </summary>
    public class UserStatusPasswordControllerTests
    {
        private readonly FakeUserService _service = new();

        private UserController Controller()
        {
            return new UserController(_service) { ControllerContext = new ControllerContext { HttpContext = new DefaultHttpContext() } };
        }

        [Fact]
        public void Actions_ArePutsThatReadAJsonBody()
        {
            foreach (string action in new[] { nameof(UserController.UpdateUserStatus), nameof(UserController.ResetUserPassword) })
            {
                Assert.Single(ActionResults.AttributesOf<HttpPutAttribute>(typeof(UserController), action));
                Assert.NotNull(typeof(UserController).GetMethod(action)!.GetParameters().Single().GetCustomAttribute<FromBodyAttribute>());
            }
        }

        [Fact]
        public void Bodies_DoNotCarryAnAuditOrIdentityValue()
        {
            foreach (var type in new[] { typeof(UserStatusDTO), typeof(UserPasswordDTO) })
            {
                string[] names = [.. type.GetProperties().Select(property => property.Name)];

                Assert.DoesNotContain("UpdatedBy", names);
                Assert.DoesNotContain("CreatedBy", names);
                Assert.DoesNotContain("PasswordHash", names);
                Assert.DoesNotContain("PasswordEncrypted", names);
            }
        }

        [Fact]
        public async Task UpdateUserStatus_ServiceSucceeds_ReturnsOkAndPassesTheBody()
        {
            var input = new UserStatusDTO { Id = 4, IsActive = false };

            var result = await Controller().UpdateUserStatus(input);

            Assert.Equal(StatusCodes.Status200OK, ActionResults.StatusOf(result));
            Assert.Equal([nameof(IUserService.UpdateUserStatusAsync)], _service.Calls);
            Assert.Same(input, _service.LastArgument);
        }

        [Theory]
        [InlineData(ErrorCodes.Forbidden, StatusCodes.Status403Forbidden)]
        [InlineData(ErrorCodes.NotFound, StatusCodes.Status404NotFound)]
        [InlineData(ErrorCodes.Conflict, StatusCodes.Status409Conflict)]
        [InlineData(ErrorCodes.InternalServerError, StatusCodes.Status500InternalServerError)]
        public async Task UpdateUserStatus_ServiceRefuses_ReturnsTheMappedStatus(int code, int http)
        {
            _service.Answer = new ResultArgs { StatusCode = code, StatusMessage = "x" };

            var result = await Controller().UpdateUserStatus(new UserStatusDTO());

            Assert.Equal(http, ActionResults.StatusOf(result));
        }

        [Fact]
        public async Task ResetUserPassword_ServiceSucceeds_ReturnsOkAndPassesTheBody()
        {
            var input = new UserPasswordDTO { Id = 4 };

            var result = await Controller().ResetUserPassword(input);

            Assert.Equal(StatusCodes.Status200OK, ActionResults.StatusOf(result));
            Assert.Equal([nameof(IUserService.ResetUserPasswordAsync)], _service.Calls);
            Assert.Same(input, _service.LastArgument);
        }

        [Theory]
        [InlineData(ErrorCodes.Forbidden, StatusCodes.Status403Forbidden)]
        [InlineData(ErrorCodes.NotFound, StatusCodes.Status404NotFound)]
        [InlineData(ErrorCodes.Conflict, StatusCodes.Status409Conflict)]
        [InlineData(ErrorCodes.InternalServerError, StatusCodes.Status500InternalServerError)]
        public async Task ResetUserPassword_ServiceRefuses_ReturnsTheMappedStatus(int code, int http)
        {
            _service.Answer = new ResultArgs { StatusCode = code, StatusMessage = "x" };

            var result = await Controller().ResetUserPassword(new UserPasswordDTO());

            Assert.Equal(http, ActionResults.StatusOf(result));
        }
    }
}
