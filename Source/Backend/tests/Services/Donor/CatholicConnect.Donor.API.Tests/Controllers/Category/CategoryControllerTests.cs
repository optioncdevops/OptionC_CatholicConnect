namespace CatholicConnect.Donor.API.Tests.Controllers.Category
{
    /// <summary>
    /// Tests for <see cref="CategoryController"/>: a token and the Admin role are required, no body or query carries a user or an organisation,
    /// each action has its verb, calls its service method once with the bound input and maps the status of the ResultArgs to the HTTP answer
    /// (404 the global or another organisation's category, 409 a name in use).
    /// </summary>
    public class CategoryControllerTests
    {
        private readonly FakeCategoryService _service = new();

        private CategoryController Controller()
        {
            return new CategoryController(_service) { ControllerContext = new ControllerContext { HttpContext = new DefaultHttpContext() } };
        }

        [Fact]
        public void Class_NeedsATokenAndTheAdminRole()
        {
            Assert.NotNull(typeof(CategoryController).GetCustomAttribute<AuthorizeAttribute>());
            Assert.Equal([DonorRole.Admin], typeof(CategoryController).GetCustomAttribute<DonorRoleAccessAttribute>()!.Roles);
        }

        [Fact]
        public void Inputs_CarryNoUserOrOrganization()
        {
            Type[] inputs = [typeof(CategoryCreateDTO), typeof(CategoryUpdateDTO), typeof(CategoryQueryDTO), typeof(CategoryStatusDTO)];

            Assert.DoesNotContain(inputs.SelectMany(type => type.GetProperties()), property => property.Name is "UserId" or "OrgId" or "OrganizationId" or "IsGlobal");
        }

        [Theory]
        [InlineData(nameof(CategoryController.GetList), typeof(HttpGetAttribute))]
        [InlineData(nameof(CategoryController.GetById), typeof(HttpGetAttribute))]
        [InlineData(nameof(CategoryController.GetPicker), typeof(HttpGetAttribute))]
        [InlineData(nameof(CategoryController.Create), typeof(HttpPostAttribute))]
        [InlineData(nameof(CategoryController.Update), typeof(HttpPutAttribute))]
        [InlineData(nameof(CategoryController.ChangeStatus), typeof(HttpPutAttribute))]
        [InlineData(nameof(CategoryController.Delete), typeof(HttpDeleteAttribute))]
        public void Actions_HaveTheirVerb(string action, Type verb)
        {
            Assert.Contains(ActionResults.AttributesOf<HttpMethodAttribute>(typeof(CategoryController), action), attribute => attribute.GetType() == verb);
        }

        [Fact]
        public async Task GetList_ServiceSucceeds_ReturnsOkAndPassesTheQuery()
        {
            var query = new CategoryQueryDTO { Search = "Books" };

            var result = await Controller().GetList(query);

            Assert.Equal(StatusCodes.Status200OK, ActionResults.StatusOf(result));
            Assert.Equal([nameof(ICategoryService.GetListAsync)], _service.Calls);
            Assert.Same(query, _service.LastArguments[0]);
        }

        [Theory]
        [InlineData(ErrorCodes.Success, StatusCodes.Status200OK)]
        [InlineData(ErrorCodes.NotFound, StatusCodes.Status404NotFound)]
        public async Task GetById_ServiceStatus_BecomesTheHttpStatus(int status, int http)
        {
            _service.Answer = new ResultArgs { StatusCode = status, StatusMessage = ErrorMessages.Success };

            var result = await Controller().GetById(28);

            Assert.Equal(http, ActionResults.StatusOf(result));
            Assert.Equal([28], _service.LastArguments);
        }

        [Fact]
        public async Task GetPicker_ServiceSucceeds_ReturnsOk()
        {
            var result = await Controller().GetPicker();

            Assert.Equal(StatusCodes.Status200OK, ActionResults.StatusOf(result));
            Assert.Equal([nameof(ICategoryService.GetPickerAsync)], _service.Calls);
        }

        [Theory]
        [InlineData(ErrorCodes.Created, StatusCodes.Status201Created)]
        [InlineData(ErrorCodes.Conflict, StatusCodes.Status409Conflict)]
        public async Task Create_ServiceStatus_BecomesTheHttpStatus(int status, int http)
        {
            _service.Answer = new ResultArgs { StatusCode = status, StatusMessage = ErrorMessages.Success };
            var input = new CategoryCreateDTO { CategoryName = "Books" };

            var result = await Controller().Create(input);

            Assert.Equal(http, ActionResults.StatusOf(result));
            Assert.Same(input, _service.LastArguments[0]);
        }

        [Theory]
        [InlineData(ErrorCodes.Success, StatusCodes.Status200OK)]
        [InlineData(ErrorCodes.NotFound, StatusCodes.Status404NotFound)]
        [InlineData(ErrorCodes.Conflict, StatusCodes.Status409Conflict)]
        public async Task Update_ServiceStatus_BecomesTheHttpStatus(int status, int http)
        {
            _service.Answer = new ResultArgs { StatusCode = status, StatusMessage = ErrorMessages.Success };

            var result = await Controller().Update(new CategoryUpdateDTO { CategoryId = 17, CategoryName = "General" });

            Assert.Equal(http, ActionResults.StatusOf(result));
            Assert.Equal([nameof(ICategoryService.UpdateAsync)], _service.Calls);
        }

        [Theory]
        [InlineData(ErrorCodes.Success, StatusCodes.Status200OK)]
        [InlineData(ErrorCodes.NotFound, StatusCodes.Status404NotFound)]
        public async Task ChangeStatus_ServiceStatus_BecomesTheHttpStatus(int status, int http)
        {
            _service.Answer = new ResultArgs { StatusCode = status, StatusMessage = ErrorMessages.Success };
            var input = new CategoryStatusDTO { CategoryId = 17, IsActive = true };

            var result = await Controller().ChangeStatus(input);

            Assert.Equal(http, ActionResults.StatusOf(result));
            Assert.Equal([nameof(ICategoryService.ChangeStatusAsync)], _service.Calls);
            Assert.Same(input, _service.LastArguments[0]);
        }

        [Theory]
        [InlineData(ErrorCodes.Success, StatusCodes.Status200OK)]
        [InlineData(ErrorCodes.NotFound, StatusCodes.Status404NotFound)]
        public async Task Delete_ServiceStatus_BecomesTheHttpStatus(int status, int http)
        {
            _service.Answer = new ResultArgs { StatusCode = status, StatusMessage = ErrorMessages.DeleteSuccess };

            var result = await Controller().Delete(17);

            Assert.Equal(http, ActionResults.StatusOf(result));
            Assert.Equal([nameof(ICategoryService.DeleteAsync)], _service.Calls);
            Assert.Equal(17, _service.LastArguments[0]);
        }
    }
}
