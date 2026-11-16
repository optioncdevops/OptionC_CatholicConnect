namespace CatholicConnect.Diocese.API.Tests.Controllers.UserRight
{
    /// <summary>
    /// Tests for <see cref="UserRightController"/>: the class is protected by the token and the UserRights right, each action has its verb, calls its service
    /// method once with the bound argument and maps the status of the ResultArgs to the HTTP answer.
    /// </summary>
    public class UserRightControllerTests
    {
        private readonly FakeUserRightService _service = new();

        private UserRightController Controller()
        {
            return new UserRightController(_service) { ControllerContext = new ControllerContext { HttpContext = new DefaultHttpContext() } };
        }

        [Fact]
        public void Class_RequiresATokenAndTheUserRightsRight()
        {
            Assert.NotNull(typeof(UserRightController).GetCustomAttribute<AuthorizeAttribute>());
            Assert.Equal(DioceseFeature.UserRights, typeof(UserRightController).GetCustomAttribute<FeatureAccessAttribute>()!.Feature);
        }

        [Fact]
        public void Actions_HaveTheExpectedVerbs()
        {
            Assert.Single(ActionResults.AttributesOf<HttpGetAttribute>(typeof(UserRightController), nameof(UserRightController.GetRightRoles)));
            Assert.Single(ActionResults.AttributesOf<HttpGetAttribute>(typeof(UserRightController), nameof(UserRightController.GetRights)));
            Assert.Single(ActionResults.AttributesOf<HttpPutAttribute>(typeof(UserRightController), nameof(UserRightController.SaveRights)));
        }

        [Fact]
        public void Actions_DoNotAcceptADioceseAuditOrUserValueFromTheRequest()
        {
            foreach (var type in new[] { typeof(UserRightScopeDTO), typeof(UserRightItemDTO), typeof(UserRightDTO) })
            {
                string[] names = [.. type.GetProperties().Select(property => property.Name)];

                Assert.DoesNotContain("DioceseId", names);
                Assert.DoesNotContain("CreatedBy", names);
                Assert.DoesNotContain("UpdatedBy", names);
                Assert.DoesNotContain("UserId", names);
            }
        }

        [Fact]
        public async Task GetRightRoles_ServiceSucceeds_ReturnsOk()
        {
            var result = await Controller().GetRightRoles();

            Assert.Equal(StatusCodes.Status200OK, ActionResults.StatusOf(result));
            Assert.Equal([nameof(IUserRightService.GetRightRoleListAsync)], _service.Calls);
        }

        [Fact]
        public async Task GetRightRoles_ServiceAnswersUnAuthorized_Returns401()
        {
            _service.Answer = new ResultArgs { StatusCode = ErrorCodes.UnAuthorized, StatusMessage = ErrorMessages.UnAuthorized };

            var result = await Controller().GetRightRoles();

            Assert.Equal(StatusCodes.Status401Unauthorized, ActionResults.StatusOf(result));
        }

        [Fact]
        public async Task GetRights_ServiceSucceeds_ReturnsOkAndPassesTheQuery()
        {
            var query = new UserRightScopeDTO { RoleId = 7 };

            var result = await Controller().GetRights(query);

            Assert.Equal(StatusCodes.Status200OK, ActionResults.StatusOf(result));
            Assert.Equal([nameof(IUserRightService.GetRightsAsync)], _service.Calls);
            Assert.Same(query, _service.LastArgument);
        }

        [Fact]
        public async Task GetRights_ServiceAnswersUnprocessableEntity_Returns422WithTheBody()
        {
            _service.Answer = new ResultArgs { StatusCode = ErrorCodes.UnprocessableEntity, StatusMessage = DioceseMessages.RightRoleInvalid };

            var result = await Controller().GetRights(new UserRightScopeDTO { RoleId = 4 });

            Assert.Equal(StatusCodes.Status422UnprocessableEntity, ActionResults.StatusOf(result));
            Assert.Same(_service.Answer, Assert.IsType<UnprocessableEntityObjectResult>(result).Value);
        }

        [Fact]
        public async Task SaveRights_ServiceSucceeds_ReturnsOkAndPassesTheBody()
        {
            _service.Answer = new ResultArgs { StatusCode = ErrorCodes.Success, StatusMessage = ErrorMessages.UpdatedSuccessfully, ResultData = 2 };
            var input = new UserRightDTO { RoleId = 7, Rights = [new UserRightItemDTO { FeatureId = 5, AccessRight = 2 }] };

            var result = await Controller().SaveRights(input);

            Assert.Equal(StatusCodes.Status200OK, ActionResults.StatusOf(result));
            Assert.Equal([nameof(IUserRightService.SaveRightsAsync)], _service.Calls);
            Assert.Same(input, _service.LastArgument);
        }

        [Theory]
        [InlineData(ErrorCodes.Conflict, StatusCodes.Status409Conflict)]
        [InlineData(ErrorCodes.UnprocessableEntity, StatusCodes.Status422UnprocessableEntity)]
        [InlineData(ErrorCodes.UnAuthorized, StatusCodes.Status401Unauthorized)]
        [InlineData(ErrorCodes.InternalServerError, StatusCodes.Status500InternalServerError)]
        public async Task SaveRights_ServiceRefuses_ReturnsTheMappedStatus(int code, int http)
        {
            _service.Answer = new ResultArgs { StatusCode = code, StatusMessage = "x" };

            var result = await Controller().SaveRights(new UserRightDTO());

            Assert.Equal(http, ActionResults.StatusOf(result));
        }
    }
}
