namespace CatholicConnect.ParishAcutis.API.Tests.Controllers.User
{
    /// <summary>
    /// Tests for <see cref="UserController"/>: the class is protected by the token and the UserDetails right, each action has its verb, calls its
    /// service method once with the bound argument and maps the status of the ResultArgs to the HTTP answer; the photo is served as a file.
    /// </summary>
    public class UserControllerTests
    {
        private readonly FakeUserService _service = new();

        private UserController Controller()
        {
            return new UserController(_service) { ControllerContext = new ControllerContext { HttpContext = new DefaultHttpContext() } };
        }

        [Fact]
        public void Class_RequiresATokenAndTheUserDetailsRight()
        {
            Assert.NotNull(typeof(UserController).GetCustomAttribute<AuthorizeAttribute>());
            Assert.Equal(ParishAcutisFeature.UserDetails, typeof(UserController).GetCustomAttribute<FeatureAccessAttribute>()!.Feature);
        }

        [Fact]
        public void Actions_HaveTheExpectedVerbs()
        {
            Assert.Single(ActionResults.AttributesOf<HttpGetAttribute>(typeof(UserController), nameof(UserController.GetUsers)));
            Assert.Single(ActionResults.AttributesOf<HttpGetAttribute>(typeof(UserController), nameof(UserController.GetUser)));
            Assert.Single(ActionResults.AttributesOf<HttpGetAttribute>(typeof(UserController), nameof(UserController.GetRoles)));
            Assert.Single(ActionResults.AttributesOf<HttpGetAttribute>(typeof(UserController), nameof(UserController.GetPhoto)));
            Assert.Single(ActionResults.AttributesOf<HttpPostAttribute>(typeof(UserController), nameof(UserController.SaveUser)));
            Assert.Single(ActionResults.AttributesOf<HttpPutAttribute>(typeof(UserController), nameof(UserController.UpdateUser)));
            Assert.Single(ActionResults.AttributesOf<HttpDeleteAttribute>(typeof(UserController), nameof(UserController.DeleteUser)));
        }

        [Fact]
        public void Actions_ThatAcceptAPhotoReadTheirBodyAsAForm()
        {
            foreach (string action in new[] { nameof(UserController.SaveUser), nameof(UserController.UpdateUser) })
            {
                var parameter = typeof(UserController).GetMethod(action)!.GetParameters().Single();

                Assert.NotNull(parameter.GetCustomAttribute<FromFormAttribute>());
            }
        }

        [Fact]
        public void Actions_DoNotAcceptAnIdentityOrAuditValueFromTheRequest()
        {
            foreach (var type in new[] { typeof(UserDTO), typeof(UserUpdateDTO) })
            {
                string[] names = [.. type.GetProperties().Select(property => property.Name)];

                Assert.DoesNotContain("CreatedBy", names);
                Assert.DoesNotContain("UpdatedBy", names);
                Assert.DoesNotContain("PasswordHash", names);
                Assert.DoesNotContain("PasswordEncrypted", names);
                Assert.DoesNotContain("HasAcutisPortalAccess", names);
                Assert.DoesNotContain("DioceseId", names);
            }
        }

        [Fact]
        public async Task GetUsers_ServiceSucceeds_ReturnsOkAndPassesTheQuery()
        {
            var query = new UserQueryDTO { PageNumber = 2, PageSize = 5, Search = "ab" };

            var result = await Controller().GetUsers(query);

            Assert.Equal(StatusCodes.Status200OK, ActionResults.StatusOf(result));
            Assert.Equal([nameof(IUserService.GetUserListAsync)], _service.Calls);
            Assert.Same(query, _service.LastArgument);
        }

        [Fact]
        public async Task GetUsers_ServiceAnswersUnAuthorized_Returns401()
        {
            _service.Answer = new ResultArgs { StatusCode = ErrorCodes.UnAuthorized, StatusMessage = ErrorMessages.UnAuthorized };

            var result = await Controller().GetUsers(new UserQueryDTO());

            Assert.Equal(StatusCodes.Status401Unauthorized, ActionResults.StatusOf(result));
        }

        [Fact]
        public async Task GetUser_ServiceSucceeds_ReturnsOkAndPassesTheId()
        {
            var result = await Controller().GetUser(4);

            Assert.Equal(StatusCodes.Status200OK, ActionResults.StatusOf(result));
            Assert.Equal([nameof(IUserService.GetUserByIdAsync)], _service.Calls);
            Assert.Equal(4, _service.LastArgument);
        }

        [Fact]
        public async Task GetUser_ServiceAnswersNotFound_Returns404WithTheBody()
        {
            _service.Answer = new ResultArgs { StatusCode = ErrorCodes.NotFound, StatusMessage = ErrorMessages.NoRecordFound };

            var result = await Controller().GetUser(4);

            Assert.Equal(StatusCodes.Status404NotFound, ActionResults.StatusOf(result));
            Assert.Same(_service.Answer, Assert.IsType<NotFoundObjectResult>(result).Value);
        }

        [Fact]
        public async Task GetRoles_ServiceSucceeds_ReturnsOk()
        {
            var result = await Controller().GetRoles();

            Assert.Equal(StatusCodes.Status200OK, ActionResults.StatusOf(result));
            Assert.Equal([nameof(IUserService.GetRoleListAsync)], _service.Calls);
        }

        [Fact]
        public async Task GetPhoto_ServiceReturnsAFile_ReturnsTheImageFile()
        {
            byte[] content = [1, 2, 3];
            _service.Answer = new ResultArgs { StatusCode = ErrorCodes.Success, ResultData = new FileDownloadResult { Content = content, ContentType = "image/png" } };

            var result = await Controller().GetPhoto(4);

            var file = Assert.IsType<FileContentResult>(result);
            Assert.Equal("image/png", file.ContentType);
            Assert.Equal(content, file.FileContents);
            Assert.Equal(4, _service.LastArgument);
        }

        [Fact]
        public async Task GetPhoto_ServiceAnswersNotFound_Returns404WithTheEnvelope()
        {
            _service.Answer = new ResultArgs { StatusCode = ErrorCodes.NotFound, StatusMessage = ErrorMessages.NoRecordFound };

            var result = await Controller().GetPhoto(4);

            Assert.Equal(StatusCodes.Status404NotFound, ActionResults.StatusOf(result));
        }

        [Fact]
        public async Task SaveUser_ServiceCreates_Returns201AndPassesTheForm()
        {
            _service.Answer = new ResultArgs { StatusCode = ErrorCodes.Created, StatusMessage = ErrorMessages.SavedSuccessfully, ResultData = 12 };
            var input = new UserDTO { Email = "new@example.org" };

            var result = await Controller().SaveUser(input);

            Assert.Equal(StatusCodes.Status201Created, ActionResults.StatusOf(result));
            Assert.Equal([nameof(IUserService.AddUserAsync)], _service.Calls);
            Assert.Same(input, _service.LastArgument);
        }

        [Theory]
        [InlineData(ErrorCodes.Conflict, StatusCodes.Status409Conflict)]
        [InlineData(ErrorCodes.UnprocessableEntity, StatusCodes.Status422UnprocessableEntity)]
        [InlineData(ErrorCodes.InternalServerError, StatusCodes.Status500InternalServerError)]
        public async Task SaveUser_ServiceRefuses_ReturnsTheMappedStatus(int code, int http)
        {
            _service.Answer = new ResultArgs { StatusCode = code, StatusMessage = "x" };

            var result = await Controller().SaveUser(new UserDTO());

            Assert.Equal(http, ActionResults.StatusOf(result));
        }

        [Fact]
        public async Task UpdateUser_ServiceSucceeds_ReturnsOkAndPassesTheForm()
        {
            var input = new UserUpdateDTO { Id = 4 };

            var result = await Controller().UpdateUser(input);

            Assert.Equal(StatusCodes.Status200OK, ActionResults.StatusOf(result));
            Assert.Equal([nameof(IUserService.UpdateUserAsync)], _service.Calls);
            Assert.Same(input, _service.LastArgument);
        }

        [Theory]
        [InlineData(ErrorCodes.NotFound, StatusCodes.Status404NotFound)]
        [InlineData(ErrorCodes.Conflict, StatusCodes.Status409Conflict)]
        [InlineData(ErrorCodes.UnprocessableEntity, StatusCodes.Status422UnprocessableEntity)]
        public async Task UpdateUser_ServiceRefuses_ReturnsTheMappedStatus(int code, int http)
        {
            _service.Answer = new ResultArgs { StatusCode = code, StatusMessage = "x" };

            var result = await Controller().UpdateUser(new UserUpdateDTO());

            Assert.Equal(http, ActionResults.StatusOf(result));
        }

        [Fact]
        public async Task DeleteUser_ServiceSucceeds_ReturnsOkAndPassesTheId()
        {
            var result = await Controller().DeleteUser(4);

            Assert.Equal(StatusCodes.Status200OK, ActionResults.StatusOf(result));
            Assert.Equal([nameof(IUserService.DeleteUserAsync)], _service.Calls);
            Assert.Equal(4, _service.LastArgument);
        }

        [Theory]
        [InlineData(ErrorCodes.NotFound, StatusCodes.Status404NotFound)]
        [InlineData(ErrorCodes.Conflict, StatusCodes.Status409Conflict)]
        [InlineData(ErrorCodes.InternalServerError, StatusCodes.Status500InternalServerError)]
        public async Task DeleteUser_ServiceRefuses_ReturnsTheMappedStatus(int code, int http)
        {
            _service.Answer = new ResultArgs { StatusCode = code, StatusMessage = "x" };

            var result = await Controller().DeleteUser(4);

            Assert.Equal(http, ActionResults.StatusOf(result));
        }
    }
}
