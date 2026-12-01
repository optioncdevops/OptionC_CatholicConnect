namespace CatholicConnect.ParishAcutis.Application.Tests.Services.Role
{
    /// <summary>
    /// Tests for <see cref="RoleService"/>: every outcome of the list, read, add, update and delete operations with its exact status code and message, the unauthenticated
    /// refusal and the exception path.
    /// </summary>
    public class RoleServiceTests
    {
        private readonly FakeRoleRepository _repository = new();

        private RoleService Service(UserContextData? user = null)
        {
            return new RoleService(_repository, user ?? TestUsers.SignedIn(), NullLogger<RoleService>.Instance);
        }

        private static RoleSaveResult Outcome(RoleSaveStatus status)
        {
            return new RoleSaveResult { Result = (int)status };
        }

        /// <summary>
        /// The list returns the page of the repository.
        /// </summary>
        /// <returns>A task that completes when the check is done.</returns>
        [Fact]
        public async Task GetRoleListAsync_Page_ReturnsSuccessWithThePage()
        {
            _repository.Page = new PagedResult<RoleItemResult> { Items = [new RoleItemResult { Id = 1, Name = "Acutis Admin", IsSystem = true, UserCount = 2 }], TotalCount = 1 };
            var query = new RoleQueryDTO { SortBy = "users" };

            var result = await Service().GetRoleListAsync(query);

            Assert.Equal(ErrorCodes.Success, result.StatusCode);
            Assert.Equal(ErrorMessages.DataRetrievedSuccessfully, result.StatusMessage);
            Assert.Same(_repository.Page, result.ResultData);
            Assert.Same(query, _repository.ReceivedArgument);
        }

        /// <summary>
        /// A request without a user is refused before any data is read.
        /// </summary>
        /// <returns>A task that completes when the check is done.</returns>
        [Fact]
        public async Task GetRoleListAsync_NoUser_ReturnsUnAuthorizedWithoutReadingData()
        {
            var result = await Service(TestUsers.Anonymous()).GetRoleListAsync(new RoleQueryDTO());

            Assert.Equal(ErrorCodes.UnAuthorized, result.StatusCode);
            Assert.Equal(ErrorMessages.UnAuthorized, result.StatusMessage);
            Assert.Equal(0, _repository.Calls);
        }

        /// <summary>
        /// A repository failure answers 500 with the standard message.
        /// </summary>
        /// <returns>A task that completes when the check is done.</returns>
        [Fact]
        public async Task GetRoleListAsync_RepositoryThrows_ReturnsInternalServerError()
        {
            _repository.Throws = true;

            var result = await Service().GetRoleListAsync(new RoleQueryDTO());

            Assert.Equal(ErrorCodes.InternalServerError, result.StatusCode);
            Assert.Equal(ErrorMessages.InternalServerError, result.StatusMessage);
        }

        /// <summary>
        /// An existing role is returned.
        /// </summary>
        /// <returns>A task that completes when the check is done.</returns>
        [Fact]
        public async Task GetRoleByIdAsync_Found_ReturnsSuccessWithTheRole()
        {
            _repository.Row = new RoleItemResult { Id = 6, Name = "Auditor" };
            var key = new RoleKeyDTO { Id = 6 };

            var result = await Service().GetRoleByIdAsync(key);

            Assert.Equal(ErrorCodes.Success, result.StatusCode);
            Assert.Equal(ErrorMessages.DataRetrievedSuccessfully, result.StatusMessage);
            Assert.Same(_repository.Row, result.ResultData);
            Assert.Same(key, _repository.ReceivedArgument);
        }

        /// <summary>
        /// A role that does not exist answers NotFound.
        /// </summary>
        /// <returns>A task that completes when the check is done.</returns>
        [Fact]
        public async Task GetRoleByIdAsync_Missing_ReturnsNotFound()
        {
            var result = await Service().GetRoleByIdAsync(new RoleKeyDTO { Id = 99 });

            Assert.Equal(ErrorCodes.NotFound, result.StatusCode);
            Assert.Equal(ErrorMessages.NoRecordFound, result.StatusMessage);
            Assert.Null(result.ResultData);
        }

        /// <summary>
        /// A request without a user is refused.
        /// </summary>
        /// <returns>A task that completes when the check is done.</returns>
        [Fact]
        public async Task GetRoleByIdAsync_NoUser_ReturnsUnAuthorized()
        {
            var result = await Service(TestUsers.Anonymous()).GetRoleByIdAsync(new RoleKeyDTO { Id = 6 });

            Assert.Equal(ErrorCodes.UnAuthorized, result.StatusCode);
            Assert.Equal(0, _repository.Calls);
        }

        /// <summary>
        /// A repository failure on the read answers 500.
        /// </summary>
        /// <returns>A task that completes when the check is done.</returns>
        [Fact]
        public async Task GetRoleByIdAsync_RepositoryThrows_ReturnsInternalServerError()
        {
            _repository.Throws = true;

            var result = await Service().GetRoleByIdAsync(new RoleKeyDTO { Id = 6 });

            Assert.Equal(ErrorCodes.InternalServerError, result.StatusCode);
            Assert.Equal(ErrorMessages.InternalServerError, result.StatusMessage);
        }

        /// <summary>
        /// A new role answers Created with the new id and the standard text.
        /// </summary>
        /// <returns>A task that completes when the check is done.</returns>
        [Fact]
        public async Task AddRoleAsync_Created_ReturnsCreatedWithTheNewId()
        {
            _repository.Outcome = new RoleSaveResult { Result = 12 };
            var input = new RoleDTO { Name = "Auditor" };

            var result = await Service().AddRoleAsync(input);

            Assert.Equal(ErrorCodes.Created, result.StatusCode);
            Assert.Equal(ErrorMessages.SavedSuccessfully, result.StatusMessage);
            Assert.Equal(12, result.ResultData);
            Assert.Same(input, _repository.ReceivedArgument);
        }

        /// <summary>
        /// A duplicate name answers Conflict with the role message.
        /// </summary>
        /// <returns>A task that completes when the check is done.</returns>
        [Fact]
        public async Task AddRoleAsync_NameExists_ReturnsConflict()
        {
            _repository.Outcome = Outcome(RoleSaveStatus.NameExists);

            var result = await Service().AddRoleAsync(new RoleDTO { Name = "Developer" });

            Assert.Equal(ErrorCodes.Conflict, result.StatusCode);
            Assert.Equal(RoleMessages.NameExists, result.StatusMessage);
            Assert.Null(result.ResultData);
        }

        /// <summary>
        /// A request without a user is refused.
        /// </summary>
        /// <returns>A task that completes when the check is done.</returns>
        [Fact]
        public async Task AddRoleAsync_NoUser_ReturnsUnAuthorizedWithoutSaving()
        {
            var result = await Service(TestUsers.Anonymous()).AddRoleAsync(new RoleDTO { Name = "Auditor" });

            Assert.Equal(ErrorCodes.UnAuthorized, result.StatusCode);
            Assert.Equal(0, _repository.Calls);
        }

        /// <summary>
        /// A repository failure on the add answers 500.
        /// </summary>
        /// <returns>A task that completes when the check is done.</returns>
        [Fact]
        public async Task AddRoleAsync_RepositoryThrows_ReturnsInternalServerError()
        {
            _repository.Throws = true;

            var result = await Service().AddRoleAsync(new RoleDTO { Name = "Auditor" });

            Assert.Equal(ErrorCodes.InternalServerError, result.StatusCode);
            Assert.Equal(ErrorMessages.InternalServerError, result.StatusMessage);
        }

        /// <summary>
        /// A rename answers Success with the standard text.
        /// </summary>
        /// <returns>A task that completes when the check is done.</returns>
        [Fact]
        public async Task UpdateRoleAsync_Done_ReturnsSuccessWithUpdatedSuccessfully()
        {
            var input = new RoleUpdateDTO { Id = 6, Name = "Auditor" };

            var result = await Service().UpdateRoleAsync(input);

            Assert.Equal(ErrorCodes.Success, result.StatusCode);
            Assert.Equal(ErrorMessages.UpdatedSuccessfully, result.StatusMessage);
            Assert.Same(input, _repository.ReceivedArgument);
        }

        /// <summary>
        /// Each refused update answers its own code and message.
        /// </summary>
        /// <param name="status">The procedure outcome.</param>
        /// <param name="code">The expected status code.</param>
        /// <param name="message">The expected message.</param>
        /// <returns>A task that completes when the check is done.</returns>
        [Theory]
        [InlineData(RoleSaveStatus.NotFound, ErrorCodes.NotFound, ErrorMessages.NoRecordFound)]
        [InlineData(RoleSaveStatus.NameExists, ErrorCodes.Conflict, RoleMessages.NameExists)]
        [InlineData(RoleSaveStatus.SystemRole, ErrorCodes.Forbidden, RoleMessages.SystemRoleReadOnly)]
        public async Task UpdateRoleAsync_Refused_ReturnsTheMappedCodeAndMessage(RoleSaveStatus status, int code, string message)
        {
            _repository.Outcome = Outcome(status);

            var result = await Service().UpdateRoleAsync(new RoleUpdateDTO { Id = 6, Name = "x" });

            Assert.Equal(code, result.StatusCode);
            Assert.Equal(message, result.StatusMessage);
        }

        /// <summary>
        /// An outcome the update cannot give answers 500 with the save failure text.
        /// </summary>
        /// <returns>A task that completes when the check is done.</returns>
        [Fact]
        public async Task UpdateRoleAsync_UnexpectedOutcome_ReturnsInternalServerError()
        {
            _repository.Outcome = Outcome(RoleSaveStatus.InUse);

            var result = await Service().UpdateRoleAsync(new RoleUpdateDTO { Id = 6, Name = "x" });

            Assert.Equal(ErrorCodes.InternalServerError, result.StatusCode);
            Assert.Equal(ErrorMessages.SaveFailed, result.StatusMessage);
        }

        /// <summary>
        /// A request without a user is refused.
        /// </summary>
        /// <returns>A task that completes when the check is done.</returns>
        [Fact]
        public async Task UpdateRoleAsync_NoUser_ReturnsUnAuthorized()
        {
            var result = await Service(TestUsers.Anonymous()).UpdateRoleAsync(new RoleUpdateDTO { Id = 6, Name = "x" });

            Assert.Equal(ErrorCodes.UnAuthorized, result.StatusCode);
            Assert.Equal(0, _repository.Calls);
        }

        /// <summary>
        /// A repository failure on the update answers 500.
        /// </summary>
        /// <returns>A task that completes when the check is done.</returns>
        [Fact]
        public async Task UpdateRoleAsync_RepositoryThrows_ReturnsInternalServerError()
        {
            _repository.Throws = true;

            var result = await Service().UpdateRoleAsync(new RoleUpdateDTO { Id = 6, Name = "x" });

            Assert.Equal(ErrorCodes.InternalServerError, result.StatusCode);
            Assert.Equal(ErrorMessages.InternalServerError, result.StatusMessage);
        }

        /// <summary>
        /// A delete answers Success with the standard text.
        /// </summary>
        /// <returns>A task that completes when the check is done.</returns>
        [Fact]
        public async Task DeleteRoleAsync_Done_ReturnsSuccessWithDeletedSuccessfully()
        {
            var key = new RoleKeyDTO { Id = 6 };

            var result = await Service().DeleteRoleAsync(key);

            Assert.Equal(ErrorCodes.Success, result.StatusCode);
            Assert.Equal(ErrorMessages.DeleteSuccess, result.StatusMessage);
            Assert.Same(key, _repository.ReceivedArgument);
        }

        /// <summary>
        /// Each refused delete answers its own code and message.
        /// </summary>
        /// <param name="status">The procedure outcome.</param>
        /// <param name="code">The expected status code.</param>
        /// <param name="message">The expected message.</param>
        /// <returns>A task that completes when the check is done.</returns>
        [Theory]
        [InlineData(RoleSaveStatus.NotFound, ErrorCodes.NotFound, ErrorMessages.NoRecordFound)]
        [InlineData(RoleSaveStatus.SystemRole, ErrorCodes.Forbidden, RoleMessages.SystemRoleReadOnly)]
        [InlineData(RoleSaveStatus.InUse, ErrorCodes.Conflict, RoleMessages.InUse)]
        [InlineData(RoleSaveStatus.NameExists, ErrorCodes.InternalServerError, ErrorMessages.DeleteFailed)]
        public async Task DeleteRoleAsync_Refused_ReturnsTheMappedCodeAndMessage(RoleSaveStatus status, int code, string message)
        {
            _repository.Outcome = Outcome(status);

            var result = await Service().DeleteRoleAsync(new RoleKeyDTO { Id = 6 });

            Assert.Equal(code, result.StatusCode);
            Assert.Equal(message, result.StatusMessage);
        }

        /// <summary>
        /// A request without a user is refused.
        /// </summary>
        /// <returns>A task that completes when the check is done.</returns>
        [Fact]
        public async Task DeleteRoleAsync_NoUser_ReturnsUnAuthorized()
        {
            var result = await Service(TestUsers.Anonymous()).DeleteRoleAsync(new RoleKeyDTO { Id = 6 });

            Assert.Equal(ErrorCodes.UnAuthorized, result.StatusCode);
            Assert.Equal(0, _repository.Calls);
        }

        /// <summary>
        /// A repository failure on the delete answers 500.
        /// </summary>
        /// <returns>A task that completes when the check is done.</returns>
        [Fact]
        public async Task DeleteRoleAsync_RepositoryThrows_ReturnsInternalServerError()
        {
            _repository.Throws = true;

            var result = await Service().DeleteRoleAsync(new RoleKeyDTO { Id = 6 });

            Assert.Equal(ErrorCodes.InternalServerError, result.StatusCode);
            Assert.Equal(ErrorMessages.InternalServerError, result.StatusMessage);
        }
    }
}
