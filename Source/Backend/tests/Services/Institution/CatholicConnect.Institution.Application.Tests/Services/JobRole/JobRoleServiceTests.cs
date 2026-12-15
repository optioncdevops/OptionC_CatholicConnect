namespace CatholicConnect.Institution.Application.Tests.Services.JobRole
{
    /// <summary>
    /// Tests for <see cref="JobRoleService"/> (Job Roles, IN32): every outcome of every method with its exact status code and message, the token guard and the exception path.
    /// </summary>
    public class JobRoleServiceTests
    {
        private readonly FakeJobRoleRepository _repository = new();

        private JobRoleService Service(UserContextData? user = null)
        {
            return new JobRoleService(_repository, user ?? TestData.Token(14, 1), NullLogger<JobRoleService>.Instance);
        }

        [Fact]
        public async Task Reads_AnswerTheData()
        {
            var list = await Service().GetListAsync(new JobRoleQueryDTO());
            var options = await Service().GetOptionsAsync();
            var categories = await Service().GetCategoriesAsync();
            var one = await Service().GetByIdAsync(3);

            ResultArgs[] all = [list, options, categories, one];
            Assert.All(all, result => Assert.Equal(ErrorCodes.Success, result.StatusCode));
            Assert.All(all, result => Assert.Equal(ErrorMessages.DataRetrievedSuccessfully, result.StatusMessage));
            Assert.IsType<PagedResult<JobRoleResult>>(list.ResultData);
            Assert.IsType<List<JobRoleOptionResult>>(options.ResultData);
            Assert.Same(_repository.Role, one.ResultData);
        }

        [Fact]
        public async Task GetById_OtherInstitution_AnswersNotFound()
        {
            _repository.Role = null;

            var result = await Service().GetByIdAsync(99);

            Assert.Equal(ErrorCodes.NotFound, result.StatusCode);
            Assert.Equal(ErrorMessages.NoRecordFound, result.StatusMessage);
        }

        [Theory]
        [InlineData(0, 14)]
        [InlineData(52, 0)]
        public async Task EveryMethod_NoAccountOrChoiceToken_AnswersUnAuthorized(int userId, int institutionId)
        {
            var service = Service(new UserContextData { UserId = userId, InstitutionId = institutionId, PortalRole = 1 });

            var results = new[]
            {
                await service.GetListAsync(new JobRoleQueryDTO()), await service.GetByIdAsync(3), await service.GetOptionsAsync(), await service.GetCategoriesAsync(),
                await service.AddAsync(new JobRoleBaseDTO()), await service.UpdateAsync(new JobRoleDTO()), await service.DeleteAsync(3)
            };

            Assert.All(results, result => Assert.Equal(ErrorCodes.UnAuthorized, result.StatusCode));
            Assert.Equal(0, _repository.Calls);
        }

        [Theory]
        [InlineData(12, ErrorCodes.Created, ErrorMessages.SavedSuccessfully)]
        [InlineData(0, ErrorCodes.NotFound, ErrorMessages.NoRecordFound)]
        [InlineData(-2, ErrorCodes.Conflict, JobRoleMessages.NameExists)]
        [InlineData(-3, ErrorCodes.UnprocessableEntity, JobRoleMessages.CategoryInvalid)]
        [InlineData(-99, ErrorCodes.InternalServerError, ErrorMessages.SaveFailed)]
        public async Task Add_AnswersTheOutcome(int outcome, int status, string message)
        {
            _repository.Outcome = outcome;

            var result = await Service().AddAsync(new JobRoleBaseDTO { Name = "Librarian", RoleCategoryId = 9 });

            Assert.Equal(status, result.StatusCode);
            Assert.Equal(message, result.StatusMessage);
            Assert.Equal(outcome > 0 ? outcome : null, result.ResultData);
        }

        [Theory]
        [InlineData(1, ErrorCodes.Success, ErrorMessages.UpdatedSuccessfully)]
        [InlineData(0, ErrorCodes.NotFound, ErrorMessages.NoRecordFound)]
        [InlineData(-2, ErrorCodes.Conflict, JobRoleMessages.NameExists)]
        [InlineData(-3, ErrorCodes.UnprocessableEntity, JobRoleMessages.CategoryInvalid)]
        [InlineData(-8, ErrorCodes.Conflict, JobRoleMessages.HeadRoleShared)]
        [InlineData(-99, ErrorCodes.InternalServerError, ErrorMessages.SaveFailed)]
        public async Task Update_AnswersTheOutcome(int outcome, int status, string message)
        {
            _repository.Outcome = outcome;

            var result = await Service().UpdateAsync(new JobRoleDTO { Id = 3, Name = "Head Teacher", RoleCategoryId = 3 });

            Assert.Equal(status, result.StatusCode);
            Assert.Equal(message, result.StatusMessage);
        }

        [Theory]
        [InlineData(1, ErrorCodes.Success, ErrorMessages.DeleteSuccess)]
        [InlineData(0, ErrorCodes.NotFound, ErrorMessages.NoRecordFound)]
        [InlineData(-7, ErrorCodes.Conflict, JobRoleMessages.InUse)]
        [InlineData(-99, ErrorCodes.InternalServerError, ErrorMessages.DeleteFailed)]
        public async Task Delete_AnswersTheOutcome(int outcome, int status, string message)
        {
            _repository.Outcome = outcome;

            var result = await Service().DeleteAsync(3);

            Assert.Equal(status, result.StatusCode);
            Assert.Equal(message, result.StatusMessage);
        }

        [Fact]
        public async Task EveryMethod_RepositoryThrows_AnswersInternalServerError()
        {
            _repository.Throws = true;

            var results = new[]
            {
                await Service().GetListAsync(new JobRoleQueryDTO()), await Service().GetByIdAsync(3), await Service().GetOptionsAsync(), await Service().GetCategoriesAsync(),
                await Service().AddAsync(new JobRoleBaseDTO()), await Service().UpdateAsync(new JobRoleDTO()), await Service().DeleteAsync(3)
            };

            Assert.All(results, result => Assert.Equal(ErrorCodes.InternalServerError, result.StatusCode));
            Assert.All(results, result => Assert.Equal(ErrorMessages.InternalServerError, result.StatusMessage));
        }
    }
}
