namespace CatholicConnect.Diocese.API.Tests.Controllers.Staff
{
    /// <summary>
    /// Tests for <see cref="StaffController"/>: token and feature right required, each action has its verb, calls its service method
    /// once with the bound value and maps the status of the ResultArgs to the HTTP answer.
    /// </summary>
    public class StaffControllerTests
    {
        private readonly FakeStaffService _service = new();

        private StaffController Controller()
        {
            return new StaffController(_service) { ControllerContext = new ControllerContext { HttpContext = new DefaultHttpContext() } };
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
        public void Action_HasItsVerb(string action, Type verb)
        {
            Assert.Contains(typeof(StaffController).GetMethod(action)!.GetCustomAttributes(), attribute => attribute.GetType() == verb);
        }

        [Fact]
        public void Controller_PublicActionsAreExactlyTheNineStaffActions()
        {
            string[] actions = [.. typeof(StaffController).GetMethods(BindingFlags.Public | BindingFlags.Instance | BindingFlags.DeclaredOnly).Select(method => method.Name)];

            Assert.Equal(9, actions.Length);
            string[] expected =
            [
                nameof(StaffController.DeleteStaff), nameof(StaffController.DeleteStaffPhoto), nameof(StaffController.GetStaff), nameof(StaffController.GetStaffMembers),
                nameof(StaffController.GetStaffOptions), nameof(StaffController.GetStaffPhoto), nameof(StaffController.SaveStaff), nameof(StaffController.SaveStaffPhoto), nameof(StaffController.UpdateStaff)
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
    }
}
