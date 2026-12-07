namespace CatholicConnect.Event.API.Tests.Controllers.User
{
    /// <summary>
    /// Tests for <see cref="UserController"/>: the class needs a token and the Users right, each action has its verb, calls its service method once with the bound arguments and
    /// maps the status of the ResultArgs to the HTTP answer; no DTO carries the organisation, a role, an access flag or an audit field, and no result carries a password.
    /// </summary>
    public class UserControllerTests
    {
        private readonly FakeUserService _service = new();

        private UserController Controller()
        {
            return new UserController(_service) { ControllerContext = new ControllerContext { HttpContext = new DefaultHttpContext() } };
        }

        [Fact]
        public void Class_RequiresATokenAndTheUsersRight()
        {
            Assert.NotNull(typeof(UserController).GetCustomAttribute<AuthorizeAttribute>());
            Assert.Null(typeof(UserController).GetCustomAttribute<AllowAnonymousAttribute>());
            Assert.Equal(EventFeature.Users, typeof(UserController).GetCustomAttribute<FeatureAccessAttribute>()!.Feature);
            Assert.Equal(41, (int)EventFeature.Users);
        }

        [Fact]
        public void Actions_HaveTheExpectedVerbs()
        {
            Assert.Single(ActionResults.AttributesOf<HttpGetAttribute>(typeof(UserController), nameof(UserController.GetUsers)));
            Assert.Single(ActionResults.AttributesOf<HttpGetAttribute>(typeof(UserController), nameof(UserController.GetUserById)));
            Assert.Single(ActionResults.AttributesOf<HttpPostAttribute>(typeof(UserController), nameof(UserController.SaveUser)));
            Assert.Single(ActionResults.AttributesOf<HttpPutAttribute>(typeof(UserController), nameof(UserController.UpdateUser)));
            Assert.Single(ActionResults.AttributesOf<HttpPutAttribute>(typeof(UserController), nameof(UserController.SetUserPassword)));
            Assert.Single(ActionResults.AttributesOf<HttpDeleteAttribute>(typeof(UserController), nameof(UserController.DeleteUser)));
        }

        [Fact]
        public void Dtos_CarryNoOrganizationNoAccessFlagAndNoAuditField_AndOnlyTheUserFormsCarryTheRole()
        {
            Assert.Contains("RoleId", typeof(UserBaseDTO).GetProperties().Select(property => property.Name));
            Assert.Contains("RoleId", typeof(UserDTO).GetProperties().Select(property => property.Name));
            Assert.DoesNotContain("RoleId", typeof(UserPasswordDTO).GetProperties().Select(property => property.Name));
            Assert.DoesNotContain("RoleId", typeof(UserQueryDTO).GetProperties().Select(property => property.Name));

            foreach (var type in new[] { typeof(UserBaseDTO), typeof(UserDTO), typeof(UserPasswordDTO), typeof(UserQueryDTO) })
            {
                string[] names = [.. type.GetProperties().Select(property => property.Name)];

                Assert.DoesNotContain("ParishId", names);
                Assert.DoesNotContain("OrgId", names);
                Assert.DoesNotContain("EMSRoleId", names);
                Assert.DoesNotContain("IsEMSAccess", names);
                Assert.DoesNotContain("IsDeleted", names);
                Assert.DoesNotContain("CreatedBy", names);
                Assert.DoesNotContain("UpdatedBy", names);
            }
        }

        [Fact]
        public void UserResult_CarriesNoPassword()
        {
            string[] names = [.. typeof(UserResult).GetProperties().Select(property => property.Name)];

            Assert.DoesNotContain(names, name => name.Contains("Password", StringComparison.OrdinalIgnoreCase));
        }

        /// <summary>
        /// The Users list shows the organization name (QA defect D15), so the result carries it, empty by default.
        /// </summary>
        [Fact]
        public void UserResult_CarriesTheOrganizationName()
        {
            Assert.Equal(string.Empty, new UserResult().OrganizationName);
        }

        [Fact]
        public async Task GetUsers_ServiceSucceeds_ReturnsOkAndPassesTheQuery()
        {
            var query = new UserQueryDTO { Search = "an" };

            var result = await Controller().GetUsers(query);

            Assert.Equal(StatusCodes.Status200OK, ActionResults.StatusOf(result));
            Assert.Equal([nameof(IUserService.GetUserListAsync)], _service.Calls);
            Assert.Same(query, _service.LastArgument);
        }

        [Fact]
        public async Task GetUserById_ServiceSucceeds_ReturnsOkAndPassesTheId()
        {
            var result = await Controller().GetUserById(4);

            Assert.Equal(StatusCodes.Status200OK, ActionResults.StatusOf(result));
            Assert.Equal([nameof(IUserService.GetUserByIdAsync)], _service.Calls);
            Assert.Equal(4, _service.LastId);
        }

        [Theory]
        [InlineData(ErrorCodes.NotFound, StatusCodes.Status404NotFound)]
        [InlineData(ErrorCodes.BadRequest, StatusCodes.Status400BadRequest)]
        public async Task GetUserById_ServiceRefuses_MapsTheStatus(int code, int http)
        {
            _service.Answer = new ResultArgs { StatusCode = code, StatusMessage = ErrorMessages.NoRecordFound };

            var result = await Controller().GetUserById(4);

            Assert.Equal(http, ActionResults.StatusOf(result));
        }

        [Fact]
        public async Task SaveUser_ServiceCreates_Returns201AndPassesTheBody()
        {
            _service.Answer = new ResultArgs { StatusCode = ErrorCodes.Created, StatusMessage = ErrorMessages.SavedSuccessfully, ResultData = 9 };
            var input = new UserDTO { FirstName = "Ann" };

            var result = await Controller().SaveUser(input);

            Assert.Equal(StatusCodes.Status201Created, ActionResults.StatusOf(result));
            Assert.Equal([nameof(IUserService.AddUserAsync)], _service.Calls);
            Assert.Same(input, _service.LastArgument);
        }

        [Theory]
        [InlineData(ErrorCodes.Conflict, StatusCodes.Status409Conflict)]
        [InlineData(ErrorCodes.UnprocessableEntity, StatusCodes.Status422UnprocessableEntity)]
        [InlineData(ErrorCodes.InternalServerError, StatusCodes.Status500InternalServerError)]
        public async Task SaveUser_ServiceRefuses_MapsTheStatus(int code, int http)
        {
            _service.Answer = new ResultArgs { StatusCode = code, StatusMessage = EventMessages.UserEmailExists };

            var result = await Controller().SaveUser(new UserDTO());

            Assert.Equal(http, ActionResults.StatusOf(result));
        }

        [Fact]
        public async Task UpdateUser_ServiceSucceeds_ReturnsOkAndPassesTheIdAndBody()
        {
            var input = new UserBaseDTO { FirstName = "Ann" };

            var result = await Controller().UpdateUser(4, input);

            Assert.Equal(StatusCodes.Status200OK, ActionResults.StatusOf(result));
            Assert.Equal([nameof(IUserService.UpdateUserAsync)], _service.Calls);
            Assert.Equal(4, _service.LastId);
            Assert.Same(input, _service.LastArgument);
        }

        [Fact]
        public async Task UpdateUser_ServiceAnswersForbidden_Returns403()
        {
            _service.Answer = new ResultArgs { StatusCode = ErrorCodes.Forbidden, StatusMessage = EventMessages.UserOtherOrganization };

            var result = await Controller().UpdateUser(4, new UserBaseDTO());

            Assert.Equal(StatusCodes.Status403Forbidden, ActionResults.StatusOf(result));
        }

        [Fact]
        public async Task SetUserPassword_ServiceSucceeds_ReturnsOkAndPassesTheIdAndBody()
        {
            var input = new UserPasswordDTO { Password = "Abcdef1!x" };

            var result = await Controller().SetUserPassword(4, input);

            Assert.Equal(StatusCodes.Status200OK, ActionResults.StatusOf(result));
            Assert.Equal([nameof(IUserService.SetUserPasswordAsync)], _service.Calls);
            Assert.Equal(4, _service.LastId);
            Assert.Same(input, _service.LastArgument);
        }

        [Fact]
        public async Task SetUserPassword_ServiceAnswersNotFound_Returns404()
        {
            _service.Answer = new ResultArgs { StatusCode = ErrorCodes.NotFound, StatusMessage = ErrorMessages.NoRecordFound };

            var result = await Controller().SetUserPassword(4, new UserPasswordDTO());

            Assert.Equal(StatusCodes.Status404NotFound, ActionResults.StatusOf(result));
        }

        [Fact]
        public async Task DeleteUser_ServiceSucceeds_ReturnsOkAndPassesTheId()
        {
            var result = await Controller().DeleteUser(4);

            Assert.Equal(StatusCodes.Status200OK, ActionResults.StatusOf(result));
            Assert.Equal([nameof(IUserService.DeleteUserAsync)], _service.Calls);
            Assert.Equal(4, _service.LastId);
        }

        [Fact]
        public async Task DeleteUser_ServiceAnswersConflict_Returns409()
        {
            _service.Answer = new ResultArgs { StatusCode = ErrorCodes.Conflict, StatusMessage = EventMessages.UserCannotDeleteSelf };

            var result = await Controller().DeleteUser(4);

            Assert.Equal(StatusCodes.Status409Conflict, ActionResults.StatusOf(result));
        }
    }
}
