namespace CatholicConnect.ParishAcutis.API.Tests.Controllers.UserRight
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
            Assert.Equal(ParishAcutisFeature.UserRights, typeof(UserRightController).GetCustomAttribute<FeatureAccessAttribute>()!.Feature);
        }

        [Fact]
        public void Actions_HaveTheExpectedVerbs()
        {
            Assert.Single(ActionResults.AttributesOf<HttpGetAttribute>(typeof(UserRightController), nameof(UserRightController.GetRightRoles)));
            Assert.Single(ActionResults.AttributesOf<HttpGetAttribute>(typeof(UserRightController), nameof(UserRightController.GetRightDioceses)));
            Assert.Single(ActionResults.AttributesOf<HttpGetAttribute>(typeof(UserRightController), nameof(UserRightController.GetRightParishes)));
            Assert.Single(ActionResults.AttributesOf<HttpGetAttribute>(typeof(UserRightController), nameof(UserRightController.GetRights)));
            Assert.Single(ActionResults.AttributesOf<HttpPutAttribute>(typeof(UserRightController), nameof(UserRightController.SaveRights)));
        }

        [Fact]
        public void Actions_DoNotAcceptAnAuditOrUserValueFromTheRequest()
        {
            foreach (var type in new[] { typeof(UserRightPortalDTO), typeof(UserRightScopeDTO), typeof(UserRightItemDTO), typeof(UserRightDTO), typeof(UserRightDioceseQueryDTO), typeof(UserRightParishQueryDTO) })
            {
                string[] names = [.. type.GetProperties().Select(property => property.Name)];

                Assert.DoesNotContain("CreatedBy", names);
                Assert.DoesNotContain("UpdatedBy", names);
                Assert.DoesNotContain("UserId", names);
                Assert.DoesNotContain("CurrentRoleId", names);
            }
        }

        [Fact]
        public async Task GetRightRoles_ServiceSucceeds_ReturnsOkAndPassesTheQuery()
        {
            var query = new UserRightPortalDTO { PortalId = 2, DioceseId = 5 };

            var result = await Controller().GetRightRoles(query);

            Assert.Equal(StatusCodes.Status200OK, ActionResults.StatusOf(result));
            Assert.Equal([nameof(IUserRightService.GetRightRoleListAsync)], _service.Calls);
            Assert.Same(query, _service.LastArgument);
        }

        [Fact]
        public async Task GetRightRoles_ServiceAnswersUnAuthorized_Returns401()
        {
            _service.Answer = new ResultArgs { StatusCode = ErrorCodes.UnAuthorized, StatusMessage = ErrorMessages.UnAuthorized };

            var result = await Controller().GetRightRoles(new UserRightPortalDTO { PortalId = 1 });

            Assert.Equal(StatusCodes.Status401Unauthorized, ActionResults.StatusOf(result));
        }

        [Fact]
        public async Task GetRightDioceses_ServiceSucceeds_ReturnsOkAndPassesTheQuery()
        {
            var query = new UserRightDioceseQueryDTO { PageNumber = 2, PageSize = 5, Search = "Al" };

            var result = await Controller().GetRightDioceses(query);

            Assert.Equal(StatusCodes.Status200OK, ActionResults.StatusOf(result));
            Assert.Equal([nameof(IUserRightService.GetRightDioceseListAsync)], _service.Calls);
            Assert.Same(query, _service.LastArgument);
        }

        [Fact]
        public async Task GetRightParishes_ServiceSucceeds_ReturnsOkAndPassesTheQuery()
        {
            var query = new UserRightParishQueryDTO { PageNumber = 2, PageSize = 5, Search = "St", DioceseId = 3 };

            var result = await Controller().GetRightParishes(query);

            Assert.Equal(StatusCodes.Status200OK, ActionResults.StatusOf(result));
            Assert.Equal([nameof(IUserRightService.GetRightParishListAsync)], _service.Calls);
            Assert.Same(query, _service.LastArgument);
        }

        [Fact]
        public async Task GetRightRoles_ParishPortal_PassesTheParishToTheService()
        {
            var query = new UserRightPortalDTO { PortalId = 3, ParishId = 11 };

            var result = await Controller().GetRightRoles(query);

            Assert.Equal(StatusCodes.Status200OK, ActionResults.StatusOf(result));
            Assert.Same(query, _service.LastArgument);
        }

        [Fact]
        public async Task SaveRights_ParishPortalAdminFloor_Returns409()
        {
            _service.Answer = new ResultArgs { StatusCode = ErrorCodes.Conflict, StatusMessage = ParishAcutisMessages.RightParishAdminFloor };

            var result = await Controller().SaveRights(new UserRightDTO { PortalId = 3, ParishId = 11, RoleId = 1 });

            Assert.Equal(StatusCodes.Status409Conflict, ActionResults.StatusOf(result));
        }

        [Fact]
        public async Task GetRights_ServiceSucceeds_ReturnsOkAndPassesTheQuery()
        {
            var query = new UserRightScopeDTO { PortalId = 1, RoleId = 37 };

            var result = await Controller().GetRights(query);

            Assert.Equal(StatusCodes.Status200OK, ActionResults.StatusOf(result));
            Assert.Equal([nameof(IUserRightService.GetRightsAsync)], _service.Calls);
            Assert.Same(query, _service.LastArgument);
        }

        [Fact]
        public async Task GetRights_ServiceAnswersUnprocessableEntity_Returns422WithTheBody()
        {
            _service.Answer = new ResultArgs { StatusCode = ErrorCodes.UnprocessableEntity, StatusMessage = ParishAcutisMessages.RightRoleInvalid };

            var result = await Controller().GetRights(new UserRightScopeDTO { PortalId = 1, RoleId = 4 });

            Assert.Equal(StatusCodes.Status422UnprocessableEntity, ActionResults.StatusOf(result));
            Assert.Same(_service.Answer, Assert.IsType<UnprocessableEntityObjectResult>(result).Value);
        }

        [Fact]
        public async Task SaveRights_ServiceSucceeds_ReturnsOkAndPassesTheBody()
        {
            _service.Answer = new ResultArgs { StatusCode = ErrorCodes.Success, StatusMessage = ErrorMessages.UpdatedSuccessfully, ResultData = 2 };
            var input = new UserRightDTO { PortalId = 1, RoleId = 37, Rights = [new UserRightItemDTO { FeatureId = 5, AccessRight = 2 }] };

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
