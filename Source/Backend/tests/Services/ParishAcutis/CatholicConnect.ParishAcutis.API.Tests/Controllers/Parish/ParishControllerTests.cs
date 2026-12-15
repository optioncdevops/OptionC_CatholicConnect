namespace CatholicConnect.ParishAcutis.API.Tests.Controllers.Parish
{
    /// <summary>
    /// Tests for <see cref="ParishController"/>: the class is protected by the token and the Parish right, each action has its verb, calls its
    /// service method once with the bound argument and maps the status of the ResultArgs to the HTTP answer; the logo is served as a file; no request
    /// can carry an identity, audit or role value and no result carries a password.
    /// </summary>
    public class ParishControllerTests
    {
        private readonly FakeParishService _service = new();
        private readonly FakeLoginTransferService _transfers = new();

        private ParishController Controller()
        {
            return new ParishController(_service, _transfers) { ControllerContext = new ControllerContext { HttpContext = new DefaultHttpContext() } };
        }

        [Fact]
        public void CreateLoginTransfer_IsAPostWithTheCatalogNameAndAnIdFromTheQuery()
        {
            Assert.Single(ActionResults.AttributesOf<HttpPostAttribute>(typeof(ParishController), nameof(ParishController.CreateLoginTransfer)));
            Assert.Equal(ApiActionName.ParishAcutis.CreateLoginTransfer, Assert.Single(ActionResults.AttributesOf<ActionNameAttribute>(typeof(ParishController), nameof(ParishController.CreateLoginTransfer))).Name);
            Assert.NotNull(typeof(ParishController).GetMethod(nameof(ParishController.CreateLoginTransfer))!.GetParameters().Single().GetCustomAttribute<FromQueryAttribute>());
        }

        [Fact]
        public async Task CreateLoginTransfer_ServiceSucceeds_ReturnsOkAndAsksForTheParishPortalWithTheId()
        {
            var result = await Controller().CreateLoginTransfer(12);

            Assert.Equal(StatusCodes.Status200OK, ActionResults.StatusOf(result));
            Assert.Equal([nameof(ILoginTransferService.CreateTransferAsync)], _transfers.Calls);
            Assert.Equal(LoginTransferPortal.Parish, _transfers.LastPortal);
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
            Assert.Single(ActionResults.AttributesOf<HttpPostAttribute>(typeof(ParishController), nameof(ParishController.CreateUserLoginTransfer)));
            Assert.Equal(ApiActionName.ParishAcutis.CreateUserLoginTransfer, Assert.Single(ActionResults.AttributesOf<ActionNameAttribute>(typeof(ParishController), nameof(ParishController.CreateUserLoginTransfer))).Name);
            Assert.All(typeof(ParishController).GetMethod(nameof(ParishController.CreateUserLoginTransfer))!.GetParameters(), parameter => Assert.NotNull(parameter.GetCustomAttribute<FromQueryAttribute>()));
        }

        [Fact]
        public async Task CreateUserLoginTransfer_ServiceSucceeds_ReturnsOkAndAsksForTheParishPortalWithBothIds()
        {
            var result = await Controller().CreateUserLoginTransfer(12, 345);

            Assert.Equal(StatusCodes.Status200OK, ActionResults.StatusOf(result));
            Assert.Equal([nameof(ILoginTransferService.CreateUserTransferAsync)], _transfers.Calls);
            Assert.Equal(LoginTransferPortal.Parish, _transfers.LastPortal);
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
        public void Class_RequiresATokenAndTheParishRight()
        {
            Assert.NotNull(typeof(ParishController).GetCustomAttribute<AuthorizeAttribute>());
            Assert.Equal(ParishAcutisFeature.Parish, typeof(ParishController).GetCustomAttribute<FeatureAccessAttribute>()!.Feature);
        }

        [Fact]
        public void Actions_HaveTheExpectedVerbs()
        {
            Assert.Single(ActionResults.AttributesOf<HttpGetAttribute>(typeof(ParishController), nameof(ParishController.GetParishes)));
            Assert.Single(ActionResults.AttributesOf<HttpGetAttribute>(typeof(ParishController), nameof(ParishController.GetParish)));
            Assert.Single(ActionResults.AttributesOf<HttpGetAttribute>(typeof(ParishController), nameof(ParishController.GetParishOptions)));
            Assert.Single(ActionResults.AttributesOf<HttpGetAttribute>(typeof(ParishController), nameof(ParishController.GetParishUsers)));
            Assert.Single(ActionResults.AttributesOf<HttpGetAttribute>(typeof(ParishController), nameof(ParishController.GetLogo)));
            Assert.Single(ActionResults.AttributesOf<HttpPostAttribute>(typeof(ParishController), nameof(ParishController.SaveParish)));
            Assert.Single(ActionResults.AttributesOf<HttpPutAttribute>(typeof(ParishController), nameof(ParishController.UpdateParish)));
            Assert.Single(ActionResults.AttributesOf<HttpDeleteAttribute>(typeof(ParishController), nameof(ParishController.DeleteParish)));
        }

        [Fact]
        public void Actions_ThatAcceptALogoReadTheirBodyAsAForm()
        {
            foreach (string action in new[] { nameof(ParishController.SaveParish), nameof(ParishController.UpdateParish) })
            {
                var parameter = typeof(ParishController).GetMethod(action)!.GetParameters().Single();

                Assert.NotNull(parameter.GetCustomAttribute<FromFormAttribute>());
            }
        }

        [Fact]
        public void Actions_DoNotAcceptAnIdentityOrAuditValueFromTheRequest()
        {
            foreach (var type in new[] { typeof(ParishDTO), typeof(ParishUpdateDTO) })
            {
                string[] names = [.. type.GetProperties().Select(property => property.Name)];

                Assert.DoesNotContain("CreatedBy", names);
                Assert.DoesNotContain("UpdatedBy", names);
                Assert.DoesNotContain("PasswordHash", names);
                Assert.DoesNotContain("PasswordEncrypted", names);
                Assert.DoesNotContain("AdminUserId", names);
                Assert.DoesNotContain("UserId", names);
                Assert.DoesNotContain("HasDiocesePortalAccess", names);
                Assert.DoesNotContain("RoleId", names);
                Assert.DoesNotContain("IsDeleted", names);
            }
        }

        [Fact]
        public void UpdateForm_CannotMoveAParishToAnotherDioceseOrChangeItsClergy()
        {
            string[] names = [.. typeof(ParishUpdateDTO).GetProperties().Select(property => property.Name)];

            Assert.DoesNotContain("DioceseId", names);
            Assert.DoesNotContain("PastorId", names);
            Assert.DoesNotContain("PastorIds", names);
            Assert.DoesNotContain("AssociatePastorIds", names);
            Assert.DoesNotContain("AssistantPastorIds", names);
        }

        [Fact]
        public void AddForm_CarriesTheParishPriestThePastorsAndTheClergy()
        {
            string[] names = [.. typeof(ParishDTO).GetProperties().Select(property => property.Name)];

            Assert.Contains("PastorId", names);
            Assert.Contains("PastorIds", names);
            Assert.Contains("AssociatePastorIds", names);
            Assert.Contains("AssistantPastorIds", names);
        }

        [Fact]
        public void UpdateForm_CarriesTheStateAndTheRegistrationSwitch()
        {
            string[] names = [.. typeof(ParishUpdateDTO).GetProperties().Select(property => property.Name)];

            Assert.Contains("StateId", names);
            Assert.Contains("IsMemberRegistrationEnabled", names);
        }

        [Fact]
        public void Results_NeverCarryAPasswordOrAccountId()
        {
            foreach (var type in new[] { typeof(ParishListResult), typeof(ParishResult), typeof(ParishUserResult), typeof(ParishUserPageResult), typeof(ParishOptionsResult), typeof(ParishPersonOptionResult), typeof(ParishDioceseOptionResult) })
            {
                string[] names = [.. type.GetProperties().Select(property => property.Name)];

                Assert.DoesNotContain(names, name => name.Contains("Password", StringComparison.OrdinalIgnoreCase));
                Assert.DoesNotContain(names, name => name.Contains("Hash", StringComparison.OrdinalIgnoreCase));
                Assert.DoesNotContain("AdminUserId", names);
                Assert.DoesNotContain("LogoFileName", names);
            }
        }

        [Fact]
        public async Task GetParishes_ServiceSucceeds_ReturnsOkAndPassesTheQuery()
        {
            var query = new ParishQueryDTO { PageNumber = 2, PageSize = 5, Search = "ab", DioceseId = 3 };

            var result = await Controller().GetParishes(query);

            Assert.Equal(StatusCodes.Status200OK, ActionResults.StatusOf(result));
            Assert.Equal([nameof(IParishService.GetParishListAsync)], _service.Calls);
            Assert.Same(query, _service.LastArgument);
        }

        [Fact]
        public async Task GetParishes_ServiceAnswersUnAuthorized_Returns401()
        {
            _service.Answer = new ResultArgs { StatusCode = ErrorCodes.UnAuthorized, StatusMessage = ErrorMessages.UnAuthorized };

            var result = await Controller().GetParishes(new ParishQueryDTO());

            Assert.Equal(StatusCodes.Status401Unauthorized, ActionResults.StatusOf(result));
        }

        [Fact]
        public async Task GetParish_ServiceSucceeds_ReturnsOkAndPassesTheId()
        {
            var result = await Controller().GetParish(4);

            Assert.Equal(StatusCodes.Status200OK, ActionResults.StatusOf(result));
            Assert.Equal([nameof(IParishService.GetParishByIdAsync)], _service.Calls);
            Assert.Equal(4, _service.LastArgument);
        }

        [Fact]
        public async Task GetParish_ServiceAnswersNotFound_Returns404WithTheBody()
        {
            _service.Answer = new ResultArgs { StatusCode = ErrorCodes.NotFound, StatusMessage = ErrorMessages.NoRecordFound };

            var result = await Controller().GetParish(4);

            Assert.Equal(StatusCodes.Status404NotFound, ActionResults.StatusOf(result));
            Assert.Same(_service.Answer, Assert.IsType<NotFoundObjectResult>(result).Value);
        }

        [Fact]
        public async Task GetParishOptions_ServiceSucceeds_ReturnsOkAndPassesTheDiocese()
        {
            var result = await Controller().GetParishOptions(6);

            Assert.Equal(StatusCodes.Status200OK, ActionResults.StatusOf(result));
            Assert.Equal([nameof(IParishService.GetParishOptionsAsync)], _service.Calls);
            Assert.Equal(6, _service.LastArgument);
        }

        [Fact]
        public async Task GetParishOptions_NoDiocese_PassesNull()
        {
            await Controller().GetParishOptions(null);

            Assert.Null(_service.LastArgument);
        }

        [Fact]
        public async Task GetParishUsers_ServiceSucceeds_ReturnsOkAndPassesTheQuery()
        {
            var query = new ParishUserQueryDTO { Id = 4, PageNumber = 2 };

            var result = await Controller().GetParishUsers(query);

            Assert.Equal(StatusCodes.Status200OK, ActionResults.StatusOf(result));
            Assert.Equal([nameof(IParishService.GetParishUsersAsync)], _service.Calls);
            Assert.Same(query, _service.LastArgument);
        }

        [Fact]
        public async Task GetParishUsers_ServiceAnswersNotFound_Returns404()
        {
            _service.Answer = new ResultArgs { StatusCode = ErrorCodes.NotFound, StatusMessage = ErrorMessages.NoRecordFound };

            var result = await Controller().GetParishUsers(new ParishUserQueryDTO { Id = 4 });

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
        public async Task SaveParish_ServiceCreates_Returns201AndPassesTheForm()
        {
            _service.Answer = new ResultArgs { StatusCode = ErrorCodes.Created, StatusMessage = ErrorMessages.SavedSuccessfully, ResultData = 12 };
            var input = new ParishDTO { Code = "P-1" };

            var result = await Controller().SaveParish(input);

            Assert.Equal(StatusCodes.Status201Created, ActionResults.StatusOf(result));
            Assert.Equal([nameof(IParishService.AddParishAsync)], _service.Calls);
            Assert.Same(input, _service.LastArgument);
        }

        [Theory]
        [InlineData(ErrorCodes.Conflict, StatusCodes.Status409Conflict)]
        [InlineData(ErrorCodes.UnprocessableEntity, StatusCodes.Status422UnprocessableEntity)]
        [InlineData(ErrorCodes.InternalServerError, StatusCodes.Status500InternalServerError)]
        public async Task SaveParish_ServiceRefuses_ReturnsTheMappedStatus(int code, int http)
        {
            _service.Answer = new ResultArgs { StatusCode = code, StatusMessage = "x" };

            var result = await Controller().SaveParish(new ParishDTO());

            Assert.Equal(http, ActionResults.StatusOf(result));
        }

        [Fact]
        public async Task UpdateParish_ServiceSucceeds_ReturnsOkAndPassesTheForm()
        {
            var input = new ParishUpdateDTO { Id = 4 };

            var result = await Controller().UpdateParish(input);

            Assert.Equal(StatusCodes.Status200OK, ActionResults.StatusOf(result));
            Assert.Equal([nameof(IParishService.UpdateParishAsync)], _service.Calls);
            Assert.Same(input, _service.LastArgument);
        }

        [Theory]
        [InlineData(ErrorCodes.NotFound, StatusCodes.Status404NotFound)]
        [InlineData(ErrorCodes.Conflict, StatusCodes.Status409Conflict)]
        [InlineData(ErrorCodes.UnprocessableEntity, StatusCodes.Status422UnprocessableEntity)]
        public async Task UpdateParish_ServiceRefuses_ReturnsTheMappedStatus(int code, int http)
        {
            _service.Answer = new ResultArgs { StatusCode = code, StatusMessage = "x" };

            var result = await Controller().UpdateParish(new ParishUpdateDTO());

            Assert.Equal(http, ActionResults.StatusOf(result));
        }

        [Fact]
        public async Task DeleteParish_ServiceSucceeds_ReturnsOkAndPassesTheId()
        {
            var result = await Controller().DeleteParish(4);

            Assert.Equal(StatusCodes.Status200OK, ActionResults.StatusOf(result));
            Assert.Equal([nameof(IParishService.DeleteParishAsync)], _service.Calls);
            Assert.Equal(4, _service.LastArgument);
        }

        [Theory]
        [InlineData(ErrorCodes.NotFound, StatusCodes.Status404NotFound)]
        [InlineData(ErrorCodes.Conflict, StatusCodes.Status409Conflict)]
        [InlineData(ErrorCodes.InternalServerError, StatusCodes.Status500InternalServerError)]
        public async Task DeleteParish_ServiceRefuses_ReturnsTheMappedStatus(int code, int http)
        {
            _service.Answer = new ResultArgs { StatusCode = code, StatusMessage = "x" };

            var result = await Controller().DeleteParish(4);

            Assert.Equal(http, ActionResults.StatusOf(result));
        }
    }
}
