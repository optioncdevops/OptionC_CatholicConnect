namespace CatholicConnect.ParishAcutis.API.Tests.Controllers.Role
{
    /// <summary>
    /// Tests for <see cref="RoleController"/>: the class is protected by the token and the Roles right, each action has its verb, calls its service method once with the
    /// bound argument and maps the status of the ResultArgs to the HTTP answer.
    /// </summary>
    public class RoleControllerTests
    {
        private readonly FakeRoleService _service = new();

        private RoleController Controller()
        {
            return new RoleController(_service) { ControllerContext = new ControllerContext { HttpContext = new DefaultHttpContext() } };
        }

        /// <summary>
        /// The controller needs a signed-in user and the right on the Roles feature.
        /// </summary>
        [Fact]
        public void Class_RequiresATokenAndTheRolesRight()
        {
            Assert.NotNull(typeof(RoleController).GetCustomAttribute<AuthorizeAttribute>());
            Assert.Equal(ParishAcutisFeature.Roles, typeof(RoleController).GetCustomAttribute<FeatureAccessAttribute>()!.Feature);
            Assert.Equal(17, (int)ParishAcutisFeature.Roles);
        }

        /// <summary>
        /// Each action answers to its HTTP verb.
        /// </summary>
        [Fact]
        public void Actions_HaveTheExpectedVerbs()
        {
            Assert.Single(ActionResults.AttributesOf<HttpGetAttribute>(typeof(RoleController), nameof(RoleController.GetRoleList)));
            Assert.Single(ActionResults.AttributesOf<HttpGetAttribute>(typeof(RoleController), nameof(RoleController.GetRoleById)));
            Assert.Single(ActionResults.AttributesOf<HttpPostAttribute>(typeof(RoleController), nameof(RoleController.SaveRole)));
            Assert.Single(ActionResults.AttributesOf<HttpPutAttribute>(typeof(RoleController), nameof(RoleController.UpdateRole)));
            Assert.Single(ActionResults.AttributesOf<HttpDeleteAttribute>(typeof(RoleController), nameof(RoleController.DeleteRole)));
        }

        /// <summary>
        /// No input type carries an audit column or the system flag: the signed-in user and the system flag are never taken from the request.
        /// </summary>
        [Fact]
        public void Actions_DoNotAcceptAnAuditValueFromTheRequest()
        {
            foreach (var type in new[] { typeof(RoleDTO), typeof(RoleUpdateDTO), typeof(RoleKeyDTO), typeof(RoleQueryDTO) })
            {
                string[] names = [.. type.GetProperties().Select(property => property.Name)];

                Assert.DoesNotContain("CreatedBy", names);
                Assert.DoesNotContain("UpdatedBy", names);
                Assert.DoesNotContain("IsSystem", names);
            }
        }

        /// <summary>
        /// A successful list answers 200 and passes the query on.
        /// </summary>
        /// <returns>A task that completes when the check is done.</returns>
        [Fact]
        public async Task GetRoleList_ServiceSucceeds_ReturnsOkAndPassesTheQuery()
        {
            var query = new RoleQueryDTO { PageNumber = 2, PageSize = 5, Search = "dev", SortBy = "users" };

            var result = await Controller().GetRoleList(query);

            Assert.Equal(StatusCodes.Status200OK, ActionResults.StatusOf(result));
            Assert.Equal([nameof(IRoleService.GetRoleListAsync)], _service.Calls);
            Assert.Same(query, _service.LastArgument);
        }

        /// <summary>
        /// A request without a user answers 401.
        /// </summary>
        /// <returns>A task that completes when the check is done.</returns>
        [Fact]
        public async Task GetRoleList_ServiceAnswersUnAuthorized_Returns401()
        {
            _service.Answer = new ResultArgs { StatusCode = ErrorCodes.UnAuthorized, StatusMessage = ErrorMessages.UnAuthorized };

            var result = await Controller().GetRoleList(new RoleQueryDTO());

            Assert.Equal(StatusCodes.Status401Unauthorized, ActionResults.StatusOf(result));
        }

        /// <summary>
        /// A successful read answers 200 and passes the key on.
        /// </summary>
        /// <returns>A task that completes when the check is done.</returns>
        [Fact]
        public async Task GetRoleById_ServiceSucceeds_ReturnsOkAndPassesTheKey()
        {
            var key = new RoleKeyDTO { Id = 4 };

            var result = await Controller().GetRoleById(key);

            Assert.Equal(StatusCodes.Status200OK, ActionResults.StatusOf(result));
            Assert.Equal([nameof(IRoleService.GetRoleByIdAsync)], _service.Calls);
            Assert.Same(key, _service.LastArgument);
        }

        /// <summary>
        /// A role that does not exist answers 404 with the service body.
        /// </summary>
        /// <returns>A task that completes when the check is done.</returns>
        [Fact]
        public async Task GetRoleById_ServiceAnswersNotFound_Returns404WithTheBody()
        {
            _service.Answer = new ResultArgs { StatusCode = ErrorCodes.NotFound, StatusMessage = ErrorMessages.NoRecordFound };

            var result = await Controller().GetRoleById(new RoleKeyDTO { Id = 4 });

            Assert.Equal(StatusCodes.Status404NotFound, ActionResults.StatusOf(result));
            Assert.Same(_service.Answer, Assert.IsType<NotFoundObjectResult>(result).Value);
        }

        /// <summary>
        /// A created role answers 201 and passes the body on.
        /// </summary>
        /// <returns>A task that completes when the check is done.</returns>
        [Fact]
        public async Task SaveRole_ServiceCreates_Returns201AndPassesTheBody()
        {
            _service.Answer = new ResultArgs { StatusCode = ErrorCodes.Created, StatusMessage = ErrorMessages.SavedSuccessfully, ResultData = 12 };
            var input = new RoleDTO { Name = "Auditor" };

            var result = await Controller().SaveRole(input);

            Assert.Equal(StatusCodes.Status201Created, ActionResults.StatusOf(result));
            Assert.Equal([nameof(IRoleService.AddRoleAsync)], _service.Calls);
            Assert.Same(input, _service.LastArgument);
        }

        /// <summary>
        /// A refused add maps the status of the service.
        /// </summary>
        /// <param name="code">The service status code.</param>
        /// <param name="http">The expected HTTP status.</param>
        /// <returns>A task that completes when the check is done.</returns>
        [Theory]
        [InlineData(ErrorCodes.Conflict, StatusCodes.Status409Conflict)]
        [InlineData(ErrorCodes.InternalServerError, StatusCodes.Status500InternalServerError)]
        public async Task SaveRole_ServiceRefuses_ReturnsTheMappedStatus(int code, int http)
        {
            _service.Answer = new ResultArgs { StatusCode = code, StatusMessage = "x" };

            var result = await Controller().SaveRole(new RoleDTO());

            Assert.Equal(http, ActionResults.StatusOf(result));
        }

        /// <summary>
        /// A successful update answers 200 and passes the body on.
        /// </summary>
        /// <returns>A task that completes when the check is done.</returns>
        [Fact]
        public async Task UpdateRole_ServiceSucceeds_ReturnsOkAndPassesTheBody()
        {
            var input = new RoleUpdateDTO { Id = 4, Name = "Auditor" };

            var result = await Controller().UpdateRole(input);

            Assert.Equal(StatusCodes.Status200OK, ActionResults.StatusOf(result));
            Assert.Equal([nameof(IRoleService.UpdateRoleAsync)], _service.Calls);
            Assert.Same(input, _service.LastArgument);
        }

        /// <summary>
        /// A refused update maps the status of the service.
        /// </summary>
        /// <param name="code">The service status code.</param>
        /// <param name="http">The expected HTTP status.</param>
        /// <returns>A task that completes when the check is done.</returns>
        [Theory]
        [InlineData(ErrorCodes.NotFound, StatusCodes.Status404NotFound)]
        [InlineData(ErrorCodes.Forbidden, StatusCodes.Status403Forbidden)]
        [InlineData(ErrorCodes.Conflict, StatusCodes.Status409Conflict)]
        public async Task UpdateRole_ServiceRefuses_ReturnsTheMappedStatus(int code, int http)
        {
            _service.Answer = new ResultArgs { StatusCode = code, StatusMessage = "x" };

            var result = await Controller().UpdateRole(new RoleUpdateDTO { Id = 4, Name = "x" });

            Assert.Equal(http, ActionResults.StatusOf(result));
        }

        /// <summary>
        /// A successful delete answers 200 and passes the key on.
        /// </summary>
        /// <returns>A task that completes when the check is done.</returns>
        [Fact]
        public async Task DeleteRole_ServiceSucceeds_ReturnsOkAndPassesTheKey()
        {
            var key = new RoleKeyDTO { Id = 4 };

            var result = await Controller().DeleteRole(key);

            Assert.Equal(StatusCodes.Status200OK, ActionResults.StatusOf(result));
            Assert.Equal([nameof(IRoleService.DeleteRoleAsync)], _service.Calls);
            Assert.Same(key, _service.LastArgument);
        }

        /// <summary>
        /// A refused delete maps the status of the service.
        /// </summary>
        /// <param name="code">The service status code.</param>
        /// <param name="http">The expected HTTP status.</param>
        /// <returns>A task that completes when the check is done.</returns>
        [Theory]
        [InlineData(ErrorCodes.NotFound, StatusCodes.Status404NotFound)]
        [InlineData(ErrorCodes.Forbidden, StatusCodes.Status403Forbidden)]
        [InlineData(ErrorCodes.Conflict, StatusCodes.Status409Conflict)]
        public async Task DeleteRole_ServiceRefuses_ReturnsTheMappedStatus(int code, int http)
        {
            _service.Answer = new ResultArgs { StatusCode = code, StatusMessage = "x" };

            var result = await Controller().DeleteRole(new RoleKeyDTO { Id = 4 });

            Assert.Equal(http, ActionResults.StatusOf(result));
        }
    }
}
