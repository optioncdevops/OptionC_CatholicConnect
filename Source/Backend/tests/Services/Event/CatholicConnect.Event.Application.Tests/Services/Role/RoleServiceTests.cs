namespace CatholicConnect.Event.Application.Tests.Services.Role
{
    /// <summary>
    /// Tests for <see cref="RoleService"/>: every outcome of every method to its exact status code and message, the id below 1, the unauthenticated refusal and the exception path.
    /// </summary>
    public class RoleServiceTests
    {
        private readonly FakeRoleRepository _repository = new();

        private RoleService Service(UserContextData? user = null)
        {
            return new RoleService(_repository, user ?? TestUsers.SignedIn(), NullLogger<RoleService>.Instance);
        }

        [Fact]
        public async Task GetRoleListAsync_Always_ReturnsThePage()
        {
            var query = new RoleQueryDTO { Search = "co" };

            var result = await Service().GetRoleListAsync(query);

            Assert.Equal(ErrorCodes.Success, result.StatusCode);
            Assert.Equal(ErrorMessages.DataRetrievedSuccessfully, result.StatusMessage);
            Assert.Same(_repository.Roles, result.ResultData);
            Assert.Same(query, _repository.ReceivedArgument);
        }

        [Fact]
        public async Task GetRoleListAsync_NoUser_ReturnsUnAuthorized()
        {
            var result = await Service(TestUsers.Anonymous()).GetRoleListAsync(new RoleQueryDTO());

            Assert.Equal(ErrorCodes.UnAuthorized, result.StatusCode);
            Assert.Equal(ErrorMessages.UnAuthorized, result.StatusMessage);
            Assert.Empty(_repository.CallNames);
        }

        [Fact]
        public async Task GetRoleListAsync_RepositoryThrows_ReturnsInternalServerError()
        {
            _repository.Throws = true;

            var result = await Service().GetRoleListAsync(new RoleQueryDTO());

            Assert.Equal(ErrorCodes.InternalServerError, result.StatusCode);
            Assert.Equal(ErrorMessages.InternalServerError, result.StatusMessage);
        }

        [Fact]
        public async Task GetRoleByIdAsync_Found_ReturnsTheRole()
        {
            var result = await Service().GetRoleByIdAsync(1001);

            Assert.Equal(ErrorCodes.Success, result.StatusCode);
            Assert.Equal(ErrorMessages.DataRetrievedSuccessfully, result.StatusMessage);
            Assert.Same(_repository.Role, result.ResultData);
            Assert.Equal(1001, _repository.ReceivedId);
        }

        [Fact]
        public async Task GetRoleByIdAsync_NotARoleOfTheOrganization_ReturnsNotFound()
        {
            _repository.Role = null;

            var result = await Service().GetRoleByIdAsync(1001);

            Assert.Equal(ErrorCodes.NotFound, result.StatusCode);
            Assert.Equal(ErrorMessages.NoRecordFound, result.StatusMessage);
            Assert.Null(result.ResultData);
        }

        [Fact]
        public async Task GetRoleByIdAsync_IdBelowOne_ReturnsBadRequest()
        {
            var result = await Service().GetRoleByIdAsync(0);

            Assert.Equal(ErrorCodes.BadRequest, result.StatusCode);
            Assert.Equal("Role Is Invalid.", result.StatusMessage);
            Assert.Empty(_repository.CallNames);
        }

        [Fact]
        public async Task GetRoleByIdAsync_NoUser_ReturnsUnAuthorized()
        {
            var result = await Service(TestUsers.Anonymous()).GetRoleByIdAsync(1001);

            Assert.Equal(ErrorCodes.UnAuthorized, result.StatusCode);
            Assert.Empty(_repository.CallNames);
        }

        [Fact]
        public async Task GetRoleByIdAsync_RepositoryThrows_ReturnsInternalServerError()
        {
            _repository.Throws = true;

            var result = await Service().GetRoleByIdAsync(1001);

            Assert.Equal(ErrorCodes.InternalServerError, result.StatusCode);
        }

        [Fact]
        public async Task GetRoleOptionsAsync_Always_ReturnsTheRoles()
        {
            var result = await Service().GetRoleOptionsAsync();

            Assert.Equal(ErrorCodes.Success, result.StatusCode);
            Assert.Equal(ErrorMessages.DataRetrievedSuccessfully, result.StatusMessage);
            Assert.Same(_repository.Options, result.ResultData);
        }

        [Fact]
        public async Task GetRoleOptionsAsync_NoUser_ReturnsUnAuthorized()
        {
            var result = await Service(TestUsers.Anonymous()).GetRoleOptionsAsync();

            Assert.Equal(ErrorCodes.UnAuthorized, result.StatusCode);
            Assert.Empty(_repository.CallNames);
        }

        [Fact]
        public async Task GetRoleOptionsAsync_RepositoryThrows_ReturnsInternalServerError()
        {
            _repository.Throws = true;

            var result = await Service().GetRoleOptionsAsync();

            Assert.Equal(ErrorCodes.InternalServerError, result.StatusCode);
        }

        [Fact]
        public async Task AddRoleAsync_Created_ReturnsTheNewId()
        {
            _repository.Outcome = new ContentSaveResult { Result = 1001 };
            var input = new RoleDTO { RoleName = "Coordinator" };

            var result = await Service().AddRoleAsync(input);

            Assert.Equal(ErrorCodes.Created, result.StatusCode);
            Assert.Equal(ErrorMessages.SavedSuccessfully, result.StatusMessage);
            Assert.Equal(1001, result.ResultData);
            Assert.Same(input, _repository.ReceivedArgument);
        }

        [Theory]
        [InlineData(RoleSaveStatus.NameExists, ErrorCodes.Conflict, "A Role With This Name Already Exists.")]
        [InlineData(RoleSaveStatus.ValueRejected, ErrorCodes.UnprocessableEntity, "Role Name Is Required And Must Be At Most 50 Characters.")]
        [InlineData(RoleSaveStatus.NotFound, ErrorCodes.NotFound, "No Record Found.")]
        public async Task AddRoleAsync_Refused_MapsTheOutcome(RoleSaveStatus status, int code, string message)
        {
            _repository.Outcome = new ContentSaveResult { Result = (int)status };

            var result = await Service().AddRoleAsync(new RoleDTO());

            Assert.Equal(code, result.StatusCode);
            Assert.Equal(message, result.StatusMessage);
            Assert.Null(result.ResultData);
        }

        [Fact]
        public async Task AddRoleAsync_NoUser_ReturnsUnAuthorized()
        {
            var result = await Service(TestUsers.Anonymous()).AddRoleAsync(new RoleDTO());

            Assert.Equal(ErrorCodes.UnAuthorized, result.StatusCode);
            Assert.Empty(_repository.CallNames);
        }

        [Fact]
        public async Task AddRoleAsync_RepositoryThrows_ReturnsInternalServerError()
        {
            _repository.Throws = true;

            var result = await Service().AddRoleAsync(new RoleDTO());

            Assert.Equal(ErrorCodes.InternalServerError, result.StatusCode);
            Assert.Equal(ErrorMessages.InternalServerError, result.StatusMessage);
        }

        [Fact]
        public async Task UpdateRoleAsync_Done_ReturnsUpdated()
        {
            var input = new RoleDTO { RoleName = "Coordinator" };

            var result = await Service().UpdateRoleAsync(1001, input);

            Assert.Equal(ErrorCodes.Success, result.StatusCode);
            Assert.Equal(ErrorMessages.UpdatedSuccessfully, result.StatusMessage);
            Assert.Equal(1001, _repository.ReceivedId);
            Assert.Same(input, _repository.ReceivedArgument);
        }

        [Theory]
        [InlineData(RoleSaveStatus.NotFound, ErrorCodes.NotFound, "No Record Found.")]
        [InlineData(RoleSaveStatus.BuiltIn, ErrorCodes.Forbidden, "The Event Manager Role Cannot Be Changed Or Deleted.")]
        [InlineData(RoleSaveStatus.NameExists, ErrorCodes.Conflict, "A Role With This Name Already Exists.")]
        [InlineData(RoleSaveStatus.ValueRejected, ErrorCodes.UnprocessableEntity, "Role Name Is Required And Must Be At Most 50 Characters.")]
        public async Task UpdateRoleAsync_Refused_MapsTheOutcome(RoleSaveStatus status, int code, string message)
        {
            _repository.Outcome = new ContentSaveResult { Result = (int)status };

            var result = await Service().UpdateRoleAsync(1001, new RoleDTO());

            Assert.Equal(code, result.StatusCode);
            Assert.Equal(message, result.StatusMessage);
        }

        [Fact]
        public async Task UpdateRoleAsync_IdBelowOne_ReturnsBadRequest()
        {
            var result = await Service().UpdateRoleAsync(0, new RoleDTO());

            Assert.Equal(ErrorCodes.BadRequest, result.StatusCode);
            Assert.Equal("Role Is Invalid.", result.StatusMessage);
            Assert.Empty(_repository.CallNames);
        }

        [Fact]
        public async Task UpdateRoleAsync_NoUser_ReturnsUnAuthorized()
        {
            var result = await Service(TestUsers.Anonymous()).UpdateRoleAsync(1001, new RoleDTO());

            Assert.Equal(ErrorCodes.UnAuthorized, result.StatusCode);
            Assert.Empty(_repository.CallNames);
        }

        [Fact]
        public async Task UpdateRoleAsync_RepositoryThrows_ReturnsInternalServerError()
        {
            _repository.Throws = true;

            var result = await Service().UpdateRoleAsync(1001, new RoleDTO());

            Assert.Equal(ErrorCodes.InternalServerError, result.StatusCode);
        }

        [Fact]
        public async Task DeleteRoleAsync_Done_ReturnsDeleted()
        {
            var result = await Service().DeleteRoleAsync(1001);

            Assert.Equal(ErrorCodes.Success, result.StatusCode);
            Assert.Equal(ErrorMessages.DeleteSuccess, result.StatusMessage);
            Assert.Equal(1001, _repository.ReceivedId);
        }

        [Theory]
        [InlineData(RoleSaveStatus.NotFound, ErrorCodes.NotFound, "No Record Found.")]
        [InlineData(RoleSaveStatus.BuiltIn, ErrorCodes.Forbidden, "The Event Manager Role Cannot Be Changed Or Deleted.")]
        [InlineData(RoleSaveStatus.InUse, ErrorCodes.Conflict, "This Role Is Assigned To Users And Cannot Be Deleted.")]
        public async Task DeleteRoleAsync_Refused_MapsTheOutcome(RoleSaveStatus status, int code, string message)
        {
            _repository.Outcome = new ContentSaveResult { Result = (int)status };

            var result = await Service().DeleteRoleAsync(1001);

            Assert.Equal(code, result.StatusCode);
            Assert.Equal(message, result.StatusMessage);
        }

        [Fact]
        public async Task DeleteRoleAsync_IdBelowOne_ReturnsBadRequest()
        {
            var result = await Service().DeleteRoleAsync(0);

            Assert.Equal(ErrorCodes.BadRequest, result.StatusCode);
            Assert.Empty(_repository.CallNames);
        }

        [Fact]
        public async Task DeleteRoleAsync_NoUser_ReturnsUnAuthorized()
        {
            var result = await Service(TestUsers.Anonymous()).DeleteRoleAsync(1001);

            Assert.Equal(ErrorCodes.UnAuthorized, result.StatusCode);
            Assert.Empty(_repository.CallNames);
        }

        [Fact]
        public async Task DeleteRoleAsync_RepositoryThrows_ReturnsInternalServerError()
        {
            _repository.Throws = true;

            var result = await Service().DeleteRoleAsync(1001);

            Assert.Equal(ErrorCodes.InternalServerError, result.StatusCode);
        }
    }
}
