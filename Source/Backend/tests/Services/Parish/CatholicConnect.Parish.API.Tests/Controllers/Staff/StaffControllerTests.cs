namespace CatholicConnect.Parish.API.Tests.Controllers.Staff
{
    /// <summary>
    /// Tests for <see cref="StaffController"/>: the class is protected by the token and the Staff feature, the archived list and the restore carry the
    /// Archive Users feature on the action, the save and update read the multipart form, each action calls its service method once with the request values
    /// and maps the status of the ResultArgs to the HTTP answer.
    /// </summary>
    public class StaffControllerTests
    {
        private readonly FakeStaffService _service = new();

        private readonly FakeUserSignatureService _signatures = new();

        private StaffController Controller()
        {
            return new StaffController(_service, _signatures) { ControllerContext = new ControllerContext { HttpContext = new DefaultHttpContext() } };
        }

        [Fact]
        public void Class_RequiresATokenAndTheStaffFeature()
        {
            Assert.NotNull(typeof(StaffController).GetCustomAttribute<AuthorizeAttribute>());
            Assert.Equal(ParishFeature.Staff, typeof(StaffController).GetCustomAttribute<FeatureAccessAttribute>()!.Feature);
        }

        [Fact]
        public void ArchivedActions_CarryTheArchiveUsersFeature()
        {
            Assert.Equal(ParishFeature.ArchivedMembers, Assert.Single(ActionResults.AttributesOf<FeatureAccessAttribute>(typeof(StaffController), nameof(StaffController.GetArchivedStaff))).Feature);
            Assert.Equal(ParishFeature.ArchivedMembers, Assert.Single(ActionResults.AttributesOf<FeatureAccessAttribute>(typeof(StaffController), nameof(StaffController.RestoreStaff))).Feature);
        }

        [Fact]
        public void Actions_CarryTheirVerbs()
        {
            Assert.Single(ActionResults.AttributesOf<HttpGetAttribute>(typeof(StaffController), nameof(StaffController.GetStaffList)));
            Assert.Single(ActionResults.AttributesOf<HttpGetAttribute>(typeof(StaffController), nameof(StaffController.GetStaff)));
            Assert.Single(ActionResults.AttributesOf<HttpGetAttribute>(typeof(StaffController), nameof(StaffController.GetStaffOptions)));
            Assert.Single(ActionResults.AttributesOf<HttpGetAttribute>(typeof(StaffController), nameof(StaffController.GetStaffPhoto)));
            Assert.Single(ActionResults.AttributesOf<HttpGetAttribute>(typeof(StaffController), nameof(StaffController.GetArchivedStaff)));
            Assert.Single(ActionResults.AttributesOf<HttpPostAttribute>(typeof(StaffController), nameof(StaffController.SaveStaff)));
            Assert.Single(ActionResults.AttributesOf<HttpPutAttribute>(typeof(StaffController), nameof(StaffController.UpdateStaff)));
            Assert.Single(ActionResults.AttributesOf<HttpPutAttribute>(typeof(StaffController), nameof(StaffController.ArchiveStaff)));
            Assert.Single(ActionResults.AttributesOf<HttpPutAttribute>(typeof(StaffController), nameof(StaffController.RestoreStaff)));
            Assert.Single(ActionResults.AttributesOf<HttpDeleteAttribute>(typeof(StaffController), nameof(StaffController.DeleteStaff)));
            Assert.Single(ActionResults.AttributesOf<HttpGetAttribute>(typeof(StaffController), nameof(StaffController.GetStaffSignature)));
            Assert.Single(ActionResults.AttributesOf<HttpPutAttribute>(typeof(StaffController), nameof(StaffController.SaveStaffSignature)));
            Assert.Single(ActionResults.AttributesOf<HttpDeleteAttribute>(typeof(StaffController), nameof(StaffController.DeleteStaffSignature)));
        }

        [Theory]
        [InlineData(nameof(StaffController.SaveStaff))]
        [InlineData(nameof(StaffController.UpdateStaff))]
        [InlineData(nameof(StaffController.SaveStaffSignature))]
        public void SaveAndUpdate_ReadTheirBodiesAsForms(string action)
        {
            var parameter = typeof(StaffController).GetMethod(action)!.GetParameters().Single();

            Assert.NotNull(parameter.GetCustomAttribute<FromFormAttribute>());
        }

        [Fact]
        public async Task GetStaffList_ServiceSucceeds_ReturnsOkAndPassesTheQuery()
        {
            var query = new StaffQueryDTO();

            var result = await Controller().GetStaffList(query);

            Assert.Equal(StatusCodes.Status200OK, ActionResults.StatusOf(result));
            Assert.Equal([nameof(IStaffService.GetStaffListAsync)], _service.Calls);
            Assert.Same(query, _service.LastArgument);
        }

        [Fact]
        public async Task GetArchivedStaff_ServiceSucceeds_ReturnsOkAndPassesTheQuery()
        {
            var query = new StaffQueryDTO();

            var result = await Controller().GetArchivedStaff(query);

            Assert.Equal(StatusCodes.Status200OK, ActionResults.StatusOf(result));
            Assert.Equal([nameof(IStaffService.GetArchivedListAsync)], _service.Calls);
            Assert.Same(query, _service.LastArgument);
        }

        [Fact]
        public async Task GetStaff_ServiceAnswersNotFound_Returns404()
        {
            _service.Answer = new ResultArgs { StatusCode = ErrorCodes.NotFound, StatusMessage = ErrorMessages.NoRecordFound };

            var result = await Controller().GetStaff(9);

            Assert.Equal(StatusCodes.Status404NotFound, ActionResults.StatusOf(result));
            Assert.Equal(9, _service.LastArgument);
        }

        [Fact]
        public async Task GetStaffOptions_ServiceSucceeds_ReturnsOk()
        {
            var result = await Controller().GetStaffOptions();

            Assert.Equal(StatusCodes.Status200OK, ActionResults.StatusOf(result));
            Assert.Equal([nameof(IStaffService.GetOptionsAsync)], _service.Calls);
        }

        [Fact]
        public async Task GetStaffPhoto_ServiceReturnsAFile_ReturnsTheImageFile()
        {
            byte[] content = [1, 2, 3];
            _service.Answer = new ResultArgs { StatusCode = ErrorCodes.Success, ResultData = new FileDownloadResult { Content = content, ContentType = "image/jpeg" } };

            var result = await Controller().GetStaffPhoto(3);

            var file = Assert.IsType<FileContentResult>(result);
            Assert.Equal("image/jpeg", file.ContentType);
            Assert.Equal(content, file.FileContents);
        }

        [Fact]
        public async Task GetStaffPhoto_ServiceAnswersNotFound_Returns404()
        {
            _service.Answer = new ResultArgs { StatusCode = ErrorCodes.NotFound, StatusMessage = ErrorMessages.NoRecordFound };

            var result = await Controller().GetStaffPhoto(3);

            Assert.Equal(StatusCodes.Status404NotFound, ActionResults.StatusOf(result));
        }

        [Fact]
        public async Task SaveStaff_ServiceCreates_Returns201AndPassesTheBody()
        {
            _service.Answer = new ResultArgs { StatusCode = ErrorCodes.Created, StatusMessage = ErrorMessages.SavedSuccessfully, ResultData = 8 };
            var input = new StaffDTO { FirstName = "Ann" };

            var result = await Controller().SaveStaff(input);

            Assert.Equal(StatusCodes.Status201Created, ActionResults.StatusOf(result));
            Assert.Equal([nameof(IStaffService.AddStaffAsync)], _service.Calls);
            Assert.Same(input, _service.LastArgument);
        }

        [Fact]
        public async Task UpdateStaff_ServiceSucceeds_ReturnsOkAndPassesTheBody()
        {
            var input = new StaffUpdateDTO { Id = 8 };

            var result = await Controller().UpdateStaff(input);

            Assert.Equal(StatusCodes.Status200OK, ActionResults.StatusOf(result));
            Assert.Equal([nameof(IStaffService.UpdateStaffAsync)], _service.Calls);
            Assert.Same(input, _service.LastArgument);
        }

        [Fact]
        public async Task ArchiveStaff_ServiceRefusesTheOwnAccount_Returns422WithTheBody()
        {
            _service.Answer = new ResultArgs { StatusCode = ErrorCodes.UnprocessableEntity, StatusMessage = ParishMessages.StaffOwnAccount };

            var result = await Controller().ArchiveStaff(8);

            Assert.Equal(StatusCodes.Status422UnprocessableEntity, ActionResults.StatusOf(result));
            Assert.Same(_service.Answer, Assert.IsType<UnprocessableEntityObjectResult>(result).Value);
            Assert.Equal(8, _service.LastArgument);
        }

        [Fact]
        public async Task RestoreStaff_ServiceSucceeds_ReturnsOk()
        {
            var result = await Controller().RestoreStaff(8);

            Assert.Equal(StatusCodes.Status200OK, ActionResults.StatusOf(result));
            Assert.Equal([nameof(IStaffService.RestoreStaffAsync)], _service.Calls);
            Assert.Equal(8, _service.LastArgument);
        }

        [Fact]
        public async Task DeleteStaff_ServiceSucceeds_ReturnsOk()
        {
            var result = await Controller().DeleteStaff(8);

            Assert.Equal(StatusCodes.Status200OK, ActionResults.StatusOf(result));
            Assert.Equal([nameof(IStaffService.DeleteStaffAsync)], _service.Calls);
            Assert.Equal(8, _service.LastArgument);
        }

        [Theory]
        [InlineData(ErrorCodes.NotFound, StatusCodes.Status404NotFound, ErrorMessages.NoRecordFound)]
        [InlineData(ErrorCodes.Conflict, StatusCodes.Status409Conflict, ParishMessages.StaffCodeExists)]
        [InlineData(ErrorCodes.UnprocessableEntity, StatusCodes.Status422UnprocessableEntity, ParishMessages.StaffRoleNotAllowed)]
        public async Task UpdateStaff_ServiceRefuses_ReturnsTheStatusWithTheBody(int code, int status, string message)
        {
            _service.Answer = new ResultArgs { StatusCode = code, StatusMessage = message };

            var result = await Controller().UpdateStaff(new StaffUpdateDTO { Id = 8 });

            Assert.Equal(status, ActionResults.StatusOf(result));
            Assert.Same(_service.Answer, Assert.IsAssignableFrom<ObjectResult>(result).Value);
        }

        [Theory]
        [InlineData(ErrorCodes.NotFound, StatusCodes.Status404NotFound, ErrorMessages.NoRecordFound)]
        [InlineData(ErrorCodes.UnprocessableEntity, StatusCodes.Status422UnprocessableEntity, ParishMessages.StaffOwnAccount)]
        public async Task DeleteStaff_ServiceRefuses_ReturnsTheStatusWithTheBody(int code, int status, string message)
        {
            _service.Answer = new ResultArgs { StatusCode = code, StatusMessage = message };

            var result = await Controller().DeleteStaff(8);

            Assert.Equal(status, ActionResults.StatusOf(result));
            Assert.Same(_service.Answer, Assert.IsAssignableFrom<ObjectResult>(result).Value);
            Assert.Equal(8, _service.LastArgument);
        }

        [Fact]
        public async Task GetStaffSignature_ServiceAnswersAFile_ReturnsTheFileOfTheParishScope()
        {
            byte[] content = [1, 2, 3];
            _signatures.Answer = new ResultArgs { StatusCode = ErrorCodes.Success, ResultData = new FileDownloadResult { Content = content, ContentType = "image/jpeg" } };

            var result = await Controller().GetStaffSignature(7);

            var file = Assert.IsType<FileContentResult>(result);
            Assert.Equal("image/jpeg", file.ContentType);
            Assert.Equal(content, file.FileContents);
            Assert.Equal([nameof(IUserSignatureService.GetSignatureAsync)], _signatures.Calls);
            Assert.Equal(UserSignatureScope.Parish, _signatures.LastScope);
            Assert.Equal(7, _signatures.LastId);
            Assert.Empty(_service.Calls);
        }

        [Fact]
        public async Task GetStaffSignature_ServiceAnswersNotFound_Returns404()
        {
            _signatures.Answer = new ResultArgs { StatusCode = ErrorCodes.NotFound, StatusMessage = ErrorMessages.NoRecordFound };

            var result = await Controller().GetStaffSignature(7);

            Assert.Equal(StatusCodes.Status404NotFound, ActionResults.StatusOf(result));
        }

        [Fact]
        public async Task SaveStaffSignature_ServiceSucceeds_ReturnsOkAndPassesTheParishScopeTheAccountAndTheBody()
        {
            var input = new UserSignatureDTO { Id = 9 };

            var result = await Controller().SaveStaffSignature(input);

            Assert.Equal(StatusCodes.Status200OK, ActionResults.StatusOf(result));
            Assert.Equal([nameof(IUserSignatureService.SaveSignatureAsync)], _signatures.Calls);
            Assert.Equal(UserSignatureScope.Parish, _signatures.LastScope);
            Assert.Equal(9, _signatures.LastId);
            Assert.Same(input, _signatures.LastInput);
        }

        [Theory]
        [InlineData(ErrorCodes.BadRequest, StatusCodes.Status400BadRequest)]
        [InlineData(ErrorCodes.NotFound, StatusCodes.Status404NotFound)]
        [InlineData(ErrorCodes.InternalServerError, StatusCodes.Status500InternalServerError)]
        public async Task SaveStaffSignature_ServiceRefuses_ReturnsTheMappedStatus(int code, int http)
        {
            _signatures.Answer = new ResultArgs { StatusCode = code, StatusMessage = "x" };

            var result = await Controller().SaveStaffSignature(new UserSignatureDTO { Id = 9 });

            Assert.Equal(http, ActionResults.StatusOf(result));
        }

        [Fact]
        public async Task SaveStaffSignature_NullInput_Throws()
        {
            await Assert.ThrowsAsync<ArgumentNullException>(() => Controller().SaveStaffSignature(null!));
        }

        [Fact]
        public async Task DeleteStaffSignature_ServiceSucceeds_ReturnsOkAndPassesTheParishScopeAndTheId()
        {
            var result = await Controller().DeleteStaffSignature(9);

            Assert.Equal(StatusCodes.Status200OK, ActionResults.StatusOf(result));
            Assert.Equal([nameof(IUserSignatureService.DeleteSignatureAsync)], _signatures.Calls);
            Assert.Equal(UserSignatureScope.Parish, _signatures.LastScope);
            Assert.Equal(9, _signatures.LastId);
        }

        [Fact]
        public async Task DeleteStaffSignature_ServiceAnswersNotFound_Returns404()
        {
            _signatures.Answer = new ResultArgs { StatusCode = ErrorCodes.NotFound, StatusMessage = ErrorMessages.NoRecordFound };

            var result = await Controller().DeleteStaffSignature(9);

            Assert.Equal(StatusCodes.Status404NotFound, ActionResults.StatusOf(result));
        }
    }
}
