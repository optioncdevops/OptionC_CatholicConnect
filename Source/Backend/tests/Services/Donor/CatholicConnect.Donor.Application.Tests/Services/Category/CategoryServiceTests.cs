namespace CatholicConnect.Donor.Application.Tests.Services.Category
{
    /// <summary>
    /// Tests for <see cref="CategoryService"/>: every outcome of the category procedure with its exact status and message (the legacy "Could Not
    /// Save / Update, Category Already Exists." texts; the global category and another organisation's category answer NotFound on a change),
    /// and the exception paths.
    /// </summary>
    public class CategoryServiceTests
    {
        private readonly FakeCategoryRepository _repository = new();

        private CategoryService Service()
        {
            return new CategoryService(_repository, new UserContextData { UserId = 7, OrganizationId = 1047, RoleId = 2 }, NullLogger<CategoryService>.Instance);
        }

        [Fact]
        public async Task GetListAsync_Page_ReturnsIt()
        {
            var query = new CategoryQueryDTO { Search = "Books" };

            var result = await Service().GetListAsync(query);

            Assert.Equal(ErrorCodes.Success, result.StatusCode);
            Assert.True(Assert.Single(Assert.IsType<PagedResult<CategoryResult>>(result.ResultData).Items).IsGlobal);
            Assert.Same(query, _repository.LastInput);
        }

        [Fact]
        public async Task GetListAsync_RepositoryThrows_ReturnsInternalServerError()
        {
            _repository.Throws = true;

            var result = await Service().GetListAsync(new CategoryQueryDTO());

            Assert.Equal(ErrorCodes.InternalServerError, result.StatusCode);
            Assert.Equal(ErrorMessages.InternalServerError, result.StatusMessage);
        }

        [Fact]
        public async Task GetByIdAsync_Known_ReturnsIt()
        {
            _repository.Category = new CategoryResult { CategoryId = 28, CategoryName = "Books" };

            var result = await Service().GetByIdAsync(28);

            Assert.Equal(ErrorCodes.Success, result.StatusCode);
            Assert.Equal("Books", Assert.IsType<CategoryResult>(result.ResultData).CategoryName);
        }

        [Fact]
        public async Task GetByIdAsync_AnotherOrganizationsCategory_ReturnsNotFound()
        {
            var result = await Service().GetByIdAsync(28);

            Assert.Equal(ErrorCodes.NotFound, result.StatusCode);
            Assert.Equal(ErrorMessages.NoRecordFound, result.StatusMessage);
        }

        [Fact]
        public async Task GetPickerAsync_ReturnsTheRows()
        {
            var result = await Service().GetPickerAsync();

            Assert.Equal(ErrorCodes.Success, result.StatusCode);
            Assert.Single(Assert.IsType<List<CategoryPickerResult>>(result.ResultData));
        }

        [Theory]
        [InlineData(DonationOutcome.Done, ErrorCodes.Created, ErrorMessages.SavedSuccessfully)]
        [InlineData(DonationOutcome.NameInUse, ErrorCodes.Conflict, DonorMessages.CategorySaveExists)]
        [InlineData(DonationOutcome.NotFound, ErrorCodes.InternalServerError, ErrorMessages.SaveFailed)]
        public async Task CreateAsync_Outcome_MapsToStatusAndMessage(DonationOutcome outcome, int status, string message)
        {
            _repository.Outcome = (int)outcome;

            var result = await Service().CreateAsync(new CategoryCreateDTO { CategoryName = "Books" });

            Assert.Equal(status, result.StatusCode);
            Assert.Equal(message, result.StatusMessage);
        }

        [Fact]
        public async Task CreateAsync_Done_ReturnsTheId()
        {
            var result = await Service().CreateAsync(new CategoryCreateDTO { CategoryName = "Books" });

            Assert.Equal(60, Assert.IsType<CategorySaveResult>(result.ResultData).CategoryId);
        }

        [Theory]
        [InlineData(DonationOutcome.Done, ErrorCodes.Success, ErrorMessages.UpdatedSuccessfully)]
        [InlineData(DonationOutcome.NotFound, ErrorCodes.NotFound, ErrorMessages.NoRecordFound)]
        [InlineData(DonationOutcome.NameInUse, ErrorCodes.Conflict, DonorMessages.CategoryUpdateExists)]
        public async Task UpdateAsync_Outcome_MapsToStatusAndMessage(DonationOutcome outcome, int status, string message)
        {
            _repository.Outcome = (int)outcome;

            var result = await Service().UpdateAsync(new CategoryUpdateDTO { CategoryId = 28, CategoryName = "Books" });

            Assert.Equal(status, result.StatusCode);
            Assert.Equal(message, result.StatusMessage);
        }

        [Fact]
        public async Task UpdateAsync_GlobalCategory_ReturnsNotFound()
        {
            _repository.Outcome = (int)DonationOutcome.NotFound;

            var result = await Service().UpdateAsync(new CategoryUpdateDTO { CategoryId = 17, CategoryName = "General Fund" });

            Assert.Equal(ErrorCodes.NotFound, result.StatusCode);
        }

        [Theory]
        [InlineData(true, DonationOutcome.Done, ErrorCodes.Success, DonorMessages.CategoryActivated)]
        [InlineData(false, DonationOutcome.Done, ErrorCodes.Success, DonorMessages.CategoryDeactivated)]
        [InlineData(false, DonationOutcome.NotFound, ErrorCodes.NotFound, ErrorMessages.NoRecordFound)]
        [InlineData(true, DonationOutcome.NotFound, ErrorCodes.NotFound, ErrorMessages.NoRecordFound)]
        [InlineData(true, DonationOutcome.NameInUse, ErrorCodes.InternalServerError, ErrorMessages.SaveFailed)]
        [InlineData(true, DonationOutcome.Paid, ErrorCodes.InternalServerError, ErrorMessages.SaveFailed)]
        public async Task ChangeStatusAsync_Outcome_MapsToStatusAndMessage(bool isActive, DonationOutcome outcome, int status, string message)
        {
            _repository.Outcome = (int)outcome;
            var input = new CategoryStatusDTO { CategoryId = 17, IsActive = isActive };

            var result = await Service().ChangeStatusAsync(input);

            Assert.Equal(status, result.StatusCode);
            Assert.Equal(message, result.StatusMessage);
            Assert.Same(input, _repository.LastInput);
        }

        [Theory]
        [InlineData(DonationOutcome.Done, ErrorCodes.Success, ErrorMessages.DeleteSuccess)]
        [InlineData(DonationOutcome.NotFound, ErrorCodes.NotFound, ErrorMessages.NoRecordFound)]
        [InlineData(DonationOutcome.Paid, ErrorCodes.InternalServerError, ErrorMessages.DeleteFailed)]
        public async Task DeleteAsync_Outcome_MapsToStatusAndMessage(DonationOutcome outcome, int status, string message)
        {
            _repository.Outcome = (int)outcome;

            var result = await Service().DeleteAsync(17);

            Assert.Equal(status, result.StatusCode);
            Assert.Equal(message, result.StatusMessage);
            Assert.Equal(17, _repository.LastInput);
        }

        [Fact]
        public async Task Writes_RepositoryThrows_ReturnInternalServerError()
        {
            _repository.Throws = true;

            Assert.Equal(ErrorCodes.InternalServerError, (await Service().CreateAsync(new CategoryCreateDTO())).StatusCode);
            Assert.Equal(ErrorCodes.InternalServerError, (await Service().UpdateAsync(new CategoryUpdateDTO())).StatusCode);
            Assert.Equal(ErrorCodes.InternalServerError, (await Service().ChangeStatusAsync(new CategoryStatusDTO { CategoryId = 1 })).StatusCode);
            Assert.Equal(ErrorCodes.InternalServerError, (await Service().DeleteAsync(1)).StatusCode);
        }
    }
}
