namespace CatholicConnect.Diocese.API.Tests.Controllers.Staff
{
    /// <summary>
    /// Tests for <see cref="StaffController"/>: token and feature right required, each action has its verb, calls its service method
    /// once with the bound value and maps the status of the ResultArgs to the HTTP answer.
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
            Assert.Equal(DioceseFeature.Staff, typeof(StaffController).GetCustomAttribute<FeatureAccessAttribute>()!.Feature);
            Assert.Equal(17, (int)DioceseFeature.Staff);
        }

        [Theory]
        [InlineData(nameof(StaffController.GetStaffMembers), typeof(HttpGetAttribute))]
        [InlineData(nameof(StaffController.GetStaff), typeof(HttpGetAttribute))]
        [InlineData(nameof(StaffController.GetStaffOptions), typeof(HttpGetAttribute))]
        [InlineData(nameof(StaffController.GetStaffPhoto), typeof(HttpGetAttribute))]
        [InlineData(nameof(StaffController.SaveStaff), typeof(HttpPostAttribute))]
        [InlineData(nameof(StaffController.UpdateStaff), typeof(HttpPutAttribute))]
        [InlineData(nameof(StaffController.SaveStaffPhoto), typeof(HttpPutAttribute))]
        [InlineData(nameof(StaffController.DeleteStaff), typeof(HttpDeleteAttribute))]
        [InlineData(nameof(StaffController.DeleteStaffPhoto), typeof(HttpDeleteAttribute))]
        [InlineData(nameof(StaffController.GetStaffSignature), typeof(HttpGetAttribute))]
        [InlineData(nameof(StaffController.SaveStaffSignature), typeof(HttpPutAttribute))]
        [InlineData(nameof(StaffController.DeleteStaffSignature), typeof(HttpDeleteAttribute))]
        public void Action_HasItsVerb(string action, Type verb)
        {
            Assert.Contains(typeof(StaffController).GetMethod(action)!.GetCustomAttributes(), attribute => attribute.GetType() == verb);
        }

        [Fact]
        public void Controller_PublicActionsAreExactlyTheTwelveStaffActions()
        {
            string[] actions = [.. typeof(StaffController).GetMethods(BindingFlags.Public | BindingFlags.Instance | BindingFlags.DeclaredOnly).Select(method => method.Name)];

            Assert.Equal(12, actions.Length);
            string[] expected =
            [
                nameof(StaffController.DeleteStaff), nameof(StaffController.DeleteStaffPhoto), nameof(StaffController.GetStaff), nameof(StaffController.GetStaffMembers),
                nameof(StaffController.GetStaffOptions), nameof(StaffController.GetStaffPhoto), nameof(StaffController.SaveStaff), nameof(StaffController.SaveStaffPhoto), nameof(StaffController.UpdateStaff),
                nameof(StaffController.GetStaffSignature), nameof(StaffController.SaveStaffSignature), nameof(StaffController.DeleteStaffSignature)
            ];
            Assert.Equal(expected.Order(), actions.Order());
        }

        [Fact]
        public async Task GetStaffMembers_ServiceSucceeds_ReturnsOkAndPassesTheQuery()
        {
            var query = new StaffQueryDTO { PageNumber = 2 };

            var result = await Controller().GetStaffMembers(query);

            Assert.Equal(StatusCodes.Status200OK, ActionResults.StatusOf(result));
            Assert.Equal([nameof(IStaffService.GetStaffListAsync)], _service.Calls);
            Assert.Same(query, _service.LastArgument);
        }

        [Fact]
        public async Task GetStaff_ServiceAnswersNotFound_Returns404()
        {
            _service.Answer = new ResultArgs { StatusCode = ErrorCodes.NotFound, StatusMessage = ErrorMessages.NoRecordFound };

            var result = await Controller().GetStaff(5);

            Assert.Equal(StatusCodes.Status404NotFound, ActionResults.StatusOf(result));
            Assert.Equal([nameof(IStaffService.GetStaffByIdAsync)], _service.Calls);
            Assert.Equal(5, _service.LastArgument);
        }

        [Fact]
        public async Task GetStaffOptions_ServiceSucceeds_ReturnsOk()
        {
            var result = await Controller().GetStaffOptions();

            Assert.Equal(StatusCodes.Status200OK, ActionResults.StatusOf(result));
            Assert.Equal([nameof(IStaffService.GetStaffOptionsAsync)], _service.Calls);
        }

        [Fact]
        public async Task GetStaffPhoto_ServiceAnswersNotFound_Returns404AndPassesTheId()
        {
            _service.Answer = new ResultArgs { StatusCode = ErrorCodes.NotFound, StatusMessage = ErrorMessages.NoRecordFound };

            var result = await Controller().GetStaffPhoto(7);

            Assert.Equal(StatusCodes.Status404NotFound, ActionResults.StatusOf(result));
            Assert.Equal([nameof(IStaffService.GetPhotoAsync)], _service.Calls);
            Assert.Equal(7, _service.LastArgument);
        }

        [Fact]
        public async Task GetStaffPhoto_ServiceAnswersAFile_ReturnsTheFile()
        {
            _service.Answer = new ResultArgs { StatusCode = ErrorCodes.Success, StatusMessage = ErrorMessages.DataRetrievedSuccessfully, ResultData = new FileDownloadResult { Content = [1, 2, 3], ContentType = "image/png" } };

            var result = await Controller().GetStaffPhoto(7);

            var file = Assert.IsType<FileContentResult>(result);
            Assert.Equal("image/png", file.ContentType);
            Assert.Equal([nameof(IStaffService.GetPhotoAsync)], _service.Calls);
        }

        [Fact]
        public async Task SaveStaff_ServiceCreates_Returns201AndPassesTheBody()
        {
            _service.Answer = new ResultArgs { StatusCode = ErrorCodes.Created, StatusMessage = ErrorMessages.SavedSuccessfully, ResultData = 12 };
            var input = new StaffDTO { FirstName = "Ann" };

            var result = await Controller().SaveStaff(input);

            Assert.Equal(StatusCodes.Status201Created, ActionResults.StatusOf(result));
            Assert.Equal([nameof(IStaffService.AddStaffAsync)], _service.Calls);
            Assert.Same(input, _service.LastArgument);
        }

        [Fact]
        public async Task SaveStaff_ServiceAnswersConflict_Returns409()
        {
            _service.Answer = new ResultArgs { StatusCode = ErrorCodes.Conflict, StatusMessage = DioceseMessages.StaffLoginEmailExists };

            var result = await Controller().SaveStaff(new StaffDTO());

            Assert.Equal(StatusCodes.Status409Conflict, ActionResults.StatusOf(result));
        }

        [Fact]
        public async Task UpdateStaff_ServiceSucceeds_ReturnsOkAndPassesTheBody()
        {
            var input = new StaffUpdateDTO { Id = 3 };

            var result = await Controller().UpdateStaff(input);

            Assert.Equal(StatusCodes.Status200OK, ActionResults.StatusOf(result));
            Assert.Equal([nameof(IStaffService.UpdateStaffAsync)], _service.Calls);
            Assert.Same(input, _service.LastArgument);
        }

        [Fact]
        public async Task SaveStaffPhoto_ServiceSucceeds_ReturnsOkAndPassesTheForm()
        {
            var input = new StaffPhotoDTO { Id = 3 };

            var result = await Controller().SaveStaffPhoto(input);

            Assert.Equal(StatusCodes.Status200OK, ActionResults.StatusOf(result));
            Assert.Equal([nameof(IStaffService.SavePhotoAsync)], _service.Calls);
            Assert.Same(input, _service.LastArgument);
        }

        [Fact]
        public async Task DeleteStaff_ServiceAnswersConflict_Returns409AndPassesTheId()
        {
            _service.Answer = new ResultArgs { StatusCode = ErrorCodes.Conflict, StatusMessage = DioceseMessages.StaffOwnAccount };

            var result = await Controller().DeleteStaff(9);

            Assert.Equal(StatusCodes.Status409Conflict, ActionResults.StatusOf(result));
            Assert.Equal([nameof(IStaffService.DeleteStaffAsync)], _service.Calls);
            Assert.Equal(9, _service.LastArgument);
        }

        [Fact]
        public async Task DeleteStaffPhoto_ServiceSucceeds_ReturnsOkAndPassesTheId()
        {
            var result = await Controller().DeleteStaffPhoto(9);

            Assert.Equal(StatusCodes.Status200OK, ActionResults.StatusOf(result));
            Assert.Equal([nameof(IStaffService.DeletePhotoAsync)], _service.Calls);
            Assert.Equal(9, _service.LastArgument);
        }

        [Fact]
        public void SaveStaffSignature_ReadsItsBodyAsAForm()
        {
            var parameter = typeof(StaffController).GetMethod(nameof(StaffController.SaveStaffSignature))!.GetParameters().Single();

            Assert.NotNull(parameter.GetCustomAttribute<FromFormAttribute>());
        }

        [Fact]
        public async Task GetStaffSignature_ServiceAnswersAFile_ReturnsTheFileOfTheDioceseScope()
        {
            byte[] content = [1, 2, 3];
            _signatures.Answer = new ResultArgs { StatusCode = ErrorCodes.Success, ResultData = new FileDownloadResult { Content = content, ContentType = "image/jpeg" } };

            var result = await Controller().GetStaffSignature(7);

            var file = Assert.IsType<FileContentResult>(result);
            Assert.Equal("image/jpeg", file.ContentType);
            Assert.Equal(content, file.FileContents);
            Assert.Equal([nameof(IUserSignatureService.GetSignatureAsync)], _signatures.Calls);
            Assert.Equal(UserSignatureScope.Diocese, _signatures.LastScope);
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
        public async Task SaveStaffSignature_ServiceSucceeds_ReturnsOkAndPassesTheDioceseScopeTheAccountAndTheBody()
        {
            var input = new UserSignatureDTO { Id = 9 };

            var result = await Controller().SaveStaffSignature(input);

            Assert.Equal(StatusCodes.Status200OK, ActionResults.StatusOf(result));
            Assert.Equal([nameof(IUserSignatureService.SaveSignatureAsync)], _signatures.Calls);
            Assert.Equal(UserSignatureScope.Diocese, _signatures.LastScope);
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
        public async Task DeleteStaffSignature_ServiceSucceeds_ReturnsOkAndPassesTheDioceseScopeAndTheId()
        {
            var result = await Controller().DeleteStaffSignature(9);

            Assert.Equal(StatusCodes.Status200OK, ActionResults.StatusOf(result));
            Assert.Equal([nameof(IUserSignatureService.DeleteSignatureAsync)], _signatures.Calls);
            Assert.Equal(UserSignatureScope.Diocese, _signatures.LastScope);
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
