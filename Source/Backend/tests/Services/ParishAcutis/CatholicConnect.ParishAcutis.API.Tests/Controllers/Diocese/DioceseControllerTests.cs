namespace CatholicConnect.ParishAcutis.API.Tests.Controllers.Diocese
{
    /// <summary>
    /// Tests for <see cref="DioceseController"/>: the class is protected by the token and the Diocese right, each action has its verb, calls its
    /// service method once with the bound argument and maps the status of the ResultArgs to the HTTP answer; the logo is served as a file.
    /// </summary>
    public class DioceseControllerTests
    {
        private readonly FakeDioceseService _service = new();
        private readonly FakeLoginTransferService _transfers = new();

        private DioceseController Controller()
        {
            return new DioceseController(_service, _transfers) { ControllerContext = new ControllerContext { HttpContext = new DefaultHttpContext() } };
        }

        [Fact]
        public void CreateLoginTransfer_IsAPostWithTheCatalogNameAndAnIdFromTheQuery()
        {
            Assert.Single(ActionResults.AttributesOf<HttpPostAttribute>(typeof(DioceseController), nameof(DioceseController.CreateLoginTransfer)));
            Assert.Equal(ApiActionName.ParishAcutis.CreateLoginTransfer, Assert.Single(ActionResults.AttributesOf<ActionNameAttribute>(typeof(DioceseController), nameof(DioceseController.CreateLoginTransfer))).Name);
            Assert.NotNull(typeof(DioceseController).GetMethod(nameof(DioceseController.CreateLoginTransfer))!.GetParameters().Single().GetCustomAttribute<FromQueryAttribute>());
        }

        [Fact]
        public async Task CreateLoginTransfer_ServiceSucceeds_ReturnsOkAndAsksForTheDiocesePortalWithTheId()
        {
            var result = await Controller().CreateLoginTransfer(12);

            Assert.Equal(StatusCodes.Status200OK, ActionResults.StatusOf(result));
            Assert.Equal([nameof(ILoginTransferService.CreateTransferAsync)], _transfers.Calls);
            Assert.Equal(LoginTransferPortal.Diocese, _transfers.LastPortal);
            Assert.Equal(12, _transfers.LastTargetId);
        }

        [Theory]
        [InlineData(ErrorCodes.NotFound, StatusCodes.Status404NotFound)]
        [InlineData(ErrorCodes.Conflict, StatusCodes.Status409Conflict)]
        [InlineData(ErrorCodes.InternalServerError, StatusCodes.Status500InternalServerError)]
        public async Task CreateLoginTransfer_ServiceRefuses_ReturnsTheMatchingStatus(int code, int http)
        {
            _transfers.Answer = new ResultArgs { StatusCode = code, StatusMessage = ErrorMessages.NoRecordFound };

            var result = await Controller().CreateLoginTransfer(12);

            Assert.Equal(http, ActionResults.StatusOf(result));
        }

        [Fact]
        public void CreateUserLoginTransfer_IsAPostWithTheCatalogNameAndBothIdsFromTheQuery()
        {
            Assert.Single(ActionResults.AttributesOf<HttpPostAttribute>(typeof(DioceseController), nameof(DioceseController.CreateUserLoginTransfer)));
            Assert.Equal(ApiActionName.ParishAcutis.CreateUserLoginTransfer, Assert.Single(ActionResults.AttributesOf<ActionNameAttribute>(typeof(DioceseController), nameof(DioceseController.CreateUserLoginTransfer))).Name);
            Assert.All(typeof(DioceseController).GetMethod(nameof(DioceseController.CreateUserLoginTransfer))!.GetParameters(), parameter => Assert.NotNull(parameter.GetCustomAttribute<FromQueryAttribute>()));
        }

        [Fact]
        public async Task CreateUserLoginTransfer_ServiceSucceeds_ReturnsOkAndAsksForTheDiocesePortalWithBothIds()
        {
            var result = await Controller().CreateUserLoginTransfer(12, 345);

            Assert.Equal(StatusCodes.Status200OK, ActionResults.StatusOf(result));
            Assert.Equal([nameof(ILoginTransferService.CreateUserTransferAsync)], _transfers.Calls);
            Assert.Equal(LoginTransferPortal.Diocese, _transfers.LastPortal);
            Assert.Equal(12, _transfers.LastTargetId);
            Assert.Equal(345, _transfers.LastUserId);
        }

        [Theory]
        [InlineData(ErrorCodes.BadRequest, StatusCodes.Status400BadRequest)]
        [InlineData(ErrorCodes.NotFound, StatusCodes.Status404NotFound)]
        [InlineData(ErrorCodes.Conflict, StatusCodes.Status409Conflict)]
        [InlineData(ErrorCodes.InternalServerError, StatusCodes.Status500InternalServerError)]
        public async Task CreateUserLoginTransfer_ServiceRefuses_ReturnsTheMatchingStatus(int code, int http)
        {
            _transfers.Answer = new ResultArgs { StatusCode = code, StatusMessage = ErrorMessages.NoRecordFound };

            var result = await Controller().CreateUserLoginTransfer(12, 345);

            Assert.Equal(http, ActionResults.StatusOf(result));
        }

        [Fact]
        public void Class_RequiresATokenAndTheDioceseRight()
        {
            Assert.NotNull(typeof(DioceseController).GetCustomAttribute<AuthorizeAttribute>());
            Assert.Equal(ParishAcutisFeature.Diocese, typeof(DioceseController).GetCustomAttribute<FeatureAccessAttribute>()!.Feature);
        }

        [Fact]
        public void Actions_HaveTheExpectedVerbs()
        {
            Assert.Single(ActionResults.AttributesOf<HttpGetAttribute>(typeof(DioceseController), nameof(DioceseController.GetDioceses)));
            Assert.Single(ActionResults.AttributesOf<HttpGetAttribute>(typeof(DioceseController), nameof(DioceseController.GetDiocese)));
            Assert.Single(ActionResults.AttributesOf<HttpGetAttribute>(typeof(DioceseController), nameof(DioceseController.GetDioceseOptions)));
            Assert.Single(ActionResults.AttributesOf<HttpGetAttribute>(typeof(DioceseController), nameof(DioceseController.GetDioceseUsers)));
            Assert.Single(ActionResults.AttributesOf<HttpGetAttribute>(typeof(DioceseController), nameof(DioceseController.GetLogo)));
            Assert.Single(ActionResults.AttributesOf<HttpPostAttribute>(typeof(DioceseController), nameof(DioceseController.SaveDiocese)));
            Assert.Single(ActionResults.AttributesOf<HttpPutAttribute>(typeof(DioceseController), nameof(DioceseController.UpdateDiocese)));
            Assert.Single(ActionResults.AttributesOf<HttpDeleteAttribute>(typeof(DioceseController), nameof(DioceseController.DeleteDiocese)));
        }

        [Fact]
        public void Actions_ThatAcceptALogoReadTheirBodyAsAForm()
        {
            foreach (string action in new[] { nameof(DioceseController.SaveDiocese), nameof(DioceseController.UpdateDiocese) })
            {
                var parameter = typeof(DioceseController).GetMethod(action)!.GetParameters().Single();

                Assert.NotNull(parameter.GetCustomAttribute<FromFormAttribute>());
            }
        }

        [Fact]
        public void Actions_DoNotAcceptAnIdentityOrAuditValueFromTheRequest()
        {
            foreach (var type in new[] { typeof(DioceseDTO), typeof(DioceseUpdateDTO) })
            {
                string[] names = [.. type.GetProperties().Select(property => property.Name)];

                Assert.DoesNotContain("CreatedBy", names);
                Assert.DoesNotContain("UpdatedBy", names);
                Assert.DoesNotContain("PasswordHash", names);
                Assert.DoesNotContain("PasswordEncrypted", names);
                Assert.DoesNotContain("AdminUserId", names);
                Assert.DoesNotContain("UserId", names);
                Assert.DoesNotContain("DioceseId", names);
                Assert.DoesNotContain("HasDiocesePortalAccess", names);
                Assert.DoesNotContain("RoleId", names);
            }
        }

        [Fact]
        public void Results_NeverCarryAPasswordOrAccountId()
        {
            foreach (var type in new[] { typeof(DioceseListResult), typeof(DioceseResult), typeof(DioceseUserResult), typeof(DioceseUserPageResult), typeof(DioceseOptionsResult) })
            {
                string[] names = [.. type.GetProperties().Select(property => property.Name)];

                Assert.DoesNotContain(names, name => name.Contains("Password", StringComparison.OrdinalIgnoreCase));
                Assert.DoesNotContain(names, name => name.Contains("Hash", StringComparison.OrdinalIgnoreCase));
                Assert.DoesNotContain("AdminUserId", names);
                Assert.DoesNotContain("LogoFileName", names);
            }
        }

        [Fact]
        public async Task GetDioceses_ServiceSucceeds_ReturnsOkAndPassesTheQuery()
        {
            var query = new DioceseQueryDTO { PageNumber = 2, PageSize = 5, Search = "ab", IsClosed = false };

            var result = await Controller().GetDioceses(query);

            Assert.Equal(StatusCodes.Status200OK, ActionResults.StatusOf(result));
            Assert.Equal([nameof(IDioceseService.GetDioceseListAsync)], _service.Calls);
            Assert.Same(query, _service.LastArgument);
        }

        [Fact]
        public async Task GetDioceses_ServiceAnswersUnAuthorized_Returns401()
        {
            _service.Answer = new ResultArgs { StatusCode = ErrorCodes.UnAuthorized, StatusMessage = ErrorMessages.UnAuthorized };

            var result = await Controller().GetDioceses(new DioceseQueryDTO());

            Assert.Equal(StatusCodes.Status401Unauthorized, ActionResults.StatusOf(result));
        }

        [Fact]
        public async Task GetDiocese_ServiceSucceeds_ReturnsOkAndPassesTheId()
        {
            var result = await Controller().GetDiocese(4);

            Assert.Equal(StatusCodes.Status200OK, ActionResults.StatusOf(result));
            Assert.Equal([nameof(IDioceseService.GetDioceseByIdAsync)], _service.Calls);
            Assert.Equal(4, _service.LastArgument);
        }

        [Fact]
        public async Task GetDiocese_ServiceAnswersNotFound_Returns404WithTheBody()
        {
            _service.Answer = new ResultArgs { StatusCode = ErrorCodes.NotFound, StatusMessage = ErrorMessages.NoRecordFound };

            var result = await Controller().GetDiocese(4);

            Assert.Equal(StatusCodes.Status404NotFound, ActionResults.StatusOf(result));
            Assert.Same(_service.Answer, Assert.IsType<NotFoundObjectResult>(result).Value);
        }

        [Fact]
        public async Task GetDioceseOptions_ServiceSucceeds_ReturnsOk()
        {
            var result = await Controller().GetDioceseOptions();

            Assert.Equal(StatusCodes.Status200OK, ActionResults.StatusOf(result));
            Assert.Equal([nameof(IDioceseService.GetDioceseOptionsAsync)], _service.Calls);
        }

        [Fact]
        public async Task GetDioceseUsers_ServiceSucceeds_ReturnsOkAndPassesTheQuery()
        {
            var query = new DioceseUserQueryDTO { Id = 4, PageNumber = 2 };

            var result = await Controller().GetDioceseUsers(query);

            Assert.Equal(StatusCodes.Status200OK, ActionResults.StatusOf(result));
            Assert.Equal([nameof(IDioceseService.GetDioceseUsersAsync)], _service.Calls);
            Assert.Same(query, _service.LastArgument);
        }

        [Fact]
        public async Task GetDioceseUsers_ServiceAnswersNotFound_Returns404()
        {
            _service.Answer = new ResultArgs { StatusCode = ErrorCodes.NotFound, StatusMessage = ErrorMessages.NoRecordFound };

            var result = await Controller().GetDioceseUsers(new DioceseUserQueryDTO { Id = 4 });

            Assert.Equal(StatusCodes.Status404NotFound, ActionResults.StatusOf(result));
        }

        [Fact]
        public async Task GetLogo_ServiceReturnsAFile_ReturnsTheImageFile()
        {
            byte[] content = [1, 2, 3];
            _service.Answer = new ResultArgs { StatusCode = ErrorCodes.Success, ResultData = new FileDownloadResult { Content = content, ContentType = "image/png" } };

            var result = await Controller().GetLogo(4);

            var file = Assert.IsType<FileContentResult>(result);
            Assert.Equal("image/png", file.ContentType);
            Assert.Equal(content, file.FileContents);
            Assert.Equal(4, _service.LastArgument);
        }

        [Fact]
        public async Task GetLogo_ServiceAnswersNotFound_Returns404WithTheEnvelope()
        {
            _service.Answer = new ResultArgs { StatusCode = ErrorCodes.NotFound, StatusMessage = ErrorMessages.NoRecordFound };

            var result = await Controller().GetLogo(4);

            Assert.Equal(StatusCodes.Status404NotFound, ActionResults.StatusOf(result));
        }

        [Fact]
        public async Task SaveDiocese_ServiceCreates_Returns201AndPassesTheForm()
        {
            _service.Answer = new ResultArgs { StatusCode = ErrorCodes.Created, StatusMessage = ErrorMessages.SavedSuccessfully, ResultData = 12 };
            var input = new DioceseDTO { Code = "D-1" };

            var result = await Controller().SaveDiocese(input);

            Assert.Equal(StatusCodes.Status201Created, ActionResults.StatusOf(result));
            Assert.Equal([nameof(IDioceseService.AddDioceseAsync)], _service.Calls);
            Assert.Same(input, _service.LastArgument);
        }

        [Theory]
        [InlineData(ErrorCodes.Conflict, StatusCodes.Status409Conflict)]
        [InlineData(ErrorCodes.UnprocessableEntity, StatusCodes.Status422UnprocessableEntity)]
        [InlineData(ErrorCodes.InternalServerError, StatusCodes.Status500InternalServerError)]
        public async Task SaveDiocese_ServiceRefuses_ReturnsTheMappedStatus(int code, int http)
        {
            _service.Answer = new ResultArgs { StatusCode = code, StatusMessage = "x" };

            var result = await Controller().SaveDiocese(new DioceseDTO());

            Assert.Equal(http, ActionResults.StatusOf(result));
        }

        [Fact]
        public async Task UpdateDiocese_ServiceSucceeds_ReturnsOkAndPassesTheForm()
        {
            var input = new DioceseUpdateDTO { Id = 4 };

            var result = await Controller().UpdateDiocese(input);

            Assert.Equal(StatusCodes.Status200OK, ActionResults.StatusOf(result));
            Assert.Equal([nameof(IDioceseService.UpdateDioceseAsync)], _service.Calls);
            Assert.Same(input, _service.LastArgument);
        }

        [Theory]
        [InlineData(ErrorCodes.NotFound, StatusCodes.Status404NotFound)]
        [InlineData(ErrorCodes.Conflict, StatusCodes.Status409Conflict)]
        [InlineData(ErrorCodes.UnprocessableEntity, StatusCodes.Status422UnprocessableEntity)]
        public async Task UpdateDiocese_ServiceRefuses_ReturnsTheMappedStatus(int code, int http)
        {
            _service.Answer = new ResultArgs { StatusCode = code, StatusMessage = "x" };

            var result = await Controller().UpdateDiocese(new DioceseUpdateDTO());

            Assert.Equal(http, ActionResults.StatusOf(result));
        }

        [Fact]
        public async Task DeleteDiocese_ServiceSucceeds_ReturnsOkAndPassesTheId()
        {
            var result = await Controller().DeleteDiocese(4);

            Assert.Equal(StatusCodes.Status200OK, ActionResults.StatusOf(result));
            Assert.Equal([nameof(IDioceseService.DeleteDioceseAsync)], _service.Calls);
            Assert.Equal(4, _service.LastArgument);
        }

        [Theory]
        [InlineData(ErrorCodes.NotFound, StatusCodes.Status404NotFound)]
        [InlineData(ErrorCodes.Conflict, StatusCodes.Status409Conflict)]
        [InlineData(ErrorCodes.InternalServerError, StatusCodes.Status500InternalServerError)]
        public async Task DeleteDiocese_ServiceRefuses_ReturnsTheMappedStatus(int code, int http)
        {
            _service.Answer = new ResultArgs { StatusCode = code, StatusMessage = "x" };

            var result = await Controller().DeleteDiocese(4);

            Assert.Equal(http, ActionResults.StatusOf(result));
        }
    }
}
