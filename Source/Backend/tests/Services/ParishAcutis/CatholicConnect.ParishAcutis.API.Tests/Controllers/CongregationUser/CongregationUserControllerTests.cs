namespace CatholicConnect.ParishAcutis.API.Tests.Controllers.CongregationUser
{
    /// <summary>
    /// Tests for <see cref="CongregationUserController"/>: the class is protected by the staff token and the Congregations right (feature 10), each action has its verb and catalog
    /// name and reads a JSON body for the writes, no request carries an audit value or a role, and each action calls its service method once and maps the status.
    /// </summary>
    public class CongregationUserControllerTests
    {
        private readonly FakeCongregationUserService _service = new();

        private CongregationUserController Controller()
        {
            return new CongregationUserController(_service) { ControllerContext = new ControllerContext { HttpContext = new DefaultHttpContext() } };
        }

        [Fact]
        public void Class_RequiresTheStaffTokenAndTheCongregationsRight()
        {
            var authorize = typeof(CongregationUserController).GetCustomAttribute<AuthorizeAttribute>();
            Assert.NotNull(authorize);
            Assert.Null(authorize.AuthenticationSchemes);
            Assert.Equal(ParishAcutisFeature.Congregations, typeof(CongregationUserController).GetCustomAttribute<FeatureAccessAttribute>()!.Feature);
            Assert.Null(typeof(CongregationUserController).GetCustomAttribute<AllowAnonymousAttribute>());
        }

        [Fact]
        public void Actions_HaveTheExpectedVerbsCatalogNamesAndBodies()
        {
            var type = typeof(CongregationUserController);
            Assert.Single(ActionResults.AttributesOf<HttpGetAttribute>(type, nameof(CongregationUserController.GetUsers)));
            Assert.Single(ActionResults.AttributesOf<HttpPostAttribute>(type, nameof(CongregationUserController.SaveUser)));
            Assert.Single(ActionResults.AttributesOf<HttpPutAttribute>(type, nameof(CongregationUserController.UpdateUser)));
            Assert.Single(ActionResults.AttributesOf<HttpPutAttribute>(type, nameof(CongregationUserController.DeactivateUser)));
            Assert.Single(ActionResults.AttributesOf<HttpPutAttribute>(type, nameof(CongregationUserController.ResetUserPassword)));
            foreach (string action in new[] { nameof(CongregationUserController.GetUsers), nameof(CongregationUserController.SaveUser), nameof(CongregationUserController.UpdateUser), nameof(CongregationUserController.DeactivateUser), nameof(CongregationUserController.ResetUserPassword) })
            {
                Assert.Equal(action, Assert.Single(ActionResults.AttributesOf<ActionNameAttribute>(type, action)).Name);
                Assert.Empty(ActionResults.AttributesOf<AllowAnonymousAttribute>(type, action));
            }

            foreach (string action in new[] { nameof(CongregationUserController.SaveUser), nameof(CongregationUserController.UpdateUser), nameof(CongregationUserController.DeactivateUser), nameof(CongregationUserController.ResetUserPassword) })
            {
                Assert.NotNull(type.GetMethod(action)!.GetParameters().Single().GetCustomAttribute<FromBodyAttribute>());
            }
        }

        [Fact]
        public void Inputs_DoNotAcceptAnAuditValueOrARole()
        {
            foreach (var type in new[] { typeof(CongregationUserDTO), typeof(CongregationUserUpdateDTO), typeof(CongregationUserKeyDTO), typeof(CongregationUserPasswordDTO) })
            {
                string[] names = [.. type.GetProperties().Select(property => property.Name)];

                Assert.DoesNotContain("CreatedBy", names);
                Assert.DoesNotContain("UpdatedBy", names);
                Assert.DoesNotContain("PortalRole", names);
                Assert.DoesNotContain("HouseId", names);
            }
        }

        [Fact]
        public async Task Actions_CallTheirServiceMethodsWithTheArguments()
        {
            var controller = Controller();
            var query = new CongregationUserQueryDTO { CongregationId = 3 };
            var add = new CongregationUserDTO { CongregationId = 3 };
            var update = new CongregationUserUpdateDTO { Id = 7, CongregationId = 3 };
            var key = new CongregationUserKeyDTO { Id = 7, CongregationId = 3 };
            var reset = new CongregationUserPasswordDTO { Id = 7, CongregationId = 3 };

            await controller.GetUsers(query);
            Assert.Same(query, _service.LastArgument);
            await controller.SaveUser(add);
            Assert.Same(add, _service.LastArgument);
            await controller.UpdateUser(update);
            Assert.Same(update, _service.LastArgument);
            await controller.DeactivateUser(key);
            Assert.Same(key, _service.LastArgument);
            await controller.ResetUserPassword(reset);
            Assert.Same(reset, _service.LastArgument);

            Assert.Equal([nameof(ICongregationUserService.GetUserListAsync), nameof(ICongregationUserService.AddUserAsync), nameof(ICongregationUserService.UpdateUserAsync), nameof(ICongregationUserService.DeactivateUserAsync), nameof(ICongregationUserService.ResetUserPasswordAsync)], _service.Calls);
        }

        [Theory]
        [InlineData(201)]
        [InlineData(404)]
        [InlineData(409)]
        [InlineData(422)]
        public async Task SaveUser_MapsTheServiceStatus(int status)
        {
            _service.Answer = new ResultArgs { StatusCode = status, StatusMessage = ErrorMessages.Success };

            var result = await Controller().SaveUser(new CongregationUserDTO());

            Assert.Equal(status, ActionResults.StatusOf(result));
        }

        [Fact]
        public async Task DeactivateUser_ServiceAnswersNotFound_Returns404WithTheBody()
        {
            _service.Answer = new ResultArgs { StatusCode = ErrorCodes.NotFound, StatusMessage = ErrorMessages.NoRecordFound };

            var result = await Controller().DeactivateUser(new CongregationUserKeyDTO { Id = 7, CongregationId = 3 });

            Assert.Equal(StatusCodes.Status404NotFound, ActionResults.StatusOf(result));
            Assert.Same(_service.Answer, Assert.IsType<NotFoundObjectResult>(result).Value);
        }

        [Theory]
        [InlineData(401)]
        [InlineData(500)]
        public async Task GetUsers_ServiceRefuses_ReturnsTheMappedStatus(int status)
        {
            _service.Answer = new ResultArgs { StatusCode = status, StatusMessage = ErrorMessages.UnAuthorized };

            var result = await Controller().GetUsers(new CongregationUserQueryDTO { CongregationId = 3 });

            Assert.Equal(status, ActionResults.StatusOf(result));
            Assert.Same(_service.Answer, Assert.IsAssignableFrom<ObjectResult>(result).Value);
        }

        [Theory]
        [InlineData(401)]
        [InlineData(500)]
        public async Task SaveUser_ServiceRefuses_ReturnsTheMappedStatus(int status)
        {
            _service.Answer = new ResultArgs { StatusCode = status, StatusMessage = ErrorMessages.UnAuthorized };

            var result = await Controller().SaveUser(new CongregationUserDTO { CongregationId = 3 });

            Assert.Equal(status, ActionResults.StatusOf(result));
            Assert.Same(_service.Answer, Assert.IsAssignableFrom<ObjectResult>(result).Value);
        }

        [Theory]
        [InlineData(404)]
        [InlineData(409)]
        [InlineData(422)]
        public async Task UpdateUser_ServiceRefuses_ReturnsTheMappedStatus(int status)
        {
            _service.Answer = new ResultArgs { StatusCode = status, StatusMessage = ErrorMessages.NoRecordFound };

            var result = await Controller().UpdateUser(new CongregationUserUpdateDTO { Id = 7, CongregationId = 3 });

            Assert.Equal(status, ActionResults.StatusOf(result));
            Assert.Same(_service.Answer, Assert.IsAssignableFrom<ObjectResult>(result).Value);
        }

        [Theory]
        [InlineData(401)]
        [InlineData(404)]
        [InlineData(500)]
        public async Task DeactivateUser_ServiceRefuses_ReturnsTheMappedStatus(int status)
        {
            _service.Answer = new ResultArgs { StatusCode = status, StatusMessage = ErrorMessages.NoRecordFound };

            var result = await Controller().DeactivateUser(new CongregationUserKeyDTO { Id = 7, CongregationId = 3 });

            Assert.Equal(status, ActionResults.StatusOf(result));
            Assert.Same(_service.Answer, Assert.IsAssignableFrom<ObjectResult>(result).Value);
        }

        [Theory]
        [InlineData(401)]
        [InlineData(404)]
        [InlineData(500)]
        public async Task ResetUserPassword_ServiceRefuses_ReturnsTheMappedStatus(int status)
        {
            _service.Answer = new ResultArgs { StatusCode = status, StatusMessage = ErrorMessages.NoRecordFound };

            var result = await Controller().ResetUserPassword(new CongregationUserPasswordDTO { Id = 7, CongregationId = 3 });

            Assert.Equal(status, ActionResults.StatusOf(result));
            Assert.Same(_service.Answer, Assert.IsAssignableFrom<ObjectResult>(result).Value);
        }
    }
}
