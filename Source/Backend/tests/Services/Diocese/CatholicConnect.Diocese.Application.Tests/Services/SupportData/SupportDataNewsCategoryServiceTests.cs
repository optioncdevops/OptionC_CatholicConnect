namespace CatholicConnect.Diocese.Application.Tests.Services.SupportData
{
    /// <summary>
    /// Tests for the News Category list (node 6, script 159) of <see cref="SupportDataService"/>: the list is writable like the User Role list, and the duplicate name,
    /// the system category and the category in use answer with their own catalog messages.
    /// </summary>
    public class SupportDataNewsCategoryServiceTests
    {
        private const int Node = (int)SupportDataNode.NewsCategory;

        private readonly FakeSupportDataRepository _repository = new();

        private SupportDataService Service()
        {
            return new SupportDataService(_repository, TestUsers.SignedIn(), NullLogger<SupportDataService>.Instance);
        }

        [Fact]
        public async Task GetSupportDataListAsync_NewsCategories_AreReadable()
        {
            var result = await Service().GetSupportDataListAsync(new SupportDataQueryDTO { SupportDataId = Node });

            Assert.Equal(ErrorCodes.Success, result.StatusCode);
            Assert.Equal(1, _repository.Calls);
        }

        [Fact]
        public async Task AddSupportDataAsync_NewCategory_ReturnsCreatedWithTheNewId()
        {
            _repository.Outcome = new SupportDataSaveResult { Result = 15 };

            var result = await Service().AddSupportDataAsync(new SupportDataDTO { SupportDataId = Node, Name = "Parish Life" });

            Assert.Equal(ErrorCodes.Created, result.StatusCode);
            Assert.Equal(ErrorMessages.SavedSuccessfully, result.StatusMessage);
            Assert.Equal(15, result.ResultData);
        }

        [Fact]
        public async Task AddSupportDataAsync_NameExists_ReturnsConflictWithTheCategoryMessage()
        {
            _repository.Outcome = new SupportDataSaveResult { Result = (int)SupportDataSaveStatus.NameExists };

            var result = await Service().AddSupportDataAsync(new SupportDataDTO { SupportDataId = Node, Name = "Conferences" });

            Assert.Equal(ErrorCodes.Conflict, result.StatusCode);
            Assert.Equal("A News Category With This Name Already Exists.", result.StatusMessage);
        }

        [Theory]
        [InlineData(SupportDataSaveStatus.Done, ErrorCodes.Success, ErrorMessages.UpdatedSuccessfully)]
        [InlineData(SupportDataSaveStatus.NotFound, ErrorCodes.NotFound, ErrorMessages.NoRecordFound)]
        [InlineData(SupportDataSaveStatus.NameExists, ErrorCodes.Conflict, DioceseMessages.NewsCategoryNameExists)]
        [InlineData(SupportDataSaveStatus.SystemRole, ErrorCodes.Forbidden, DioceseMessages.SystemNewsCategoryReadOnly)]
        public async Task UpdateSupportDataAsync_Outcome_ReturnsTheMappedAnswer(SupportDataSaveStatus status, int code, string message)
        {
            _repository.Outcome = new SupportDataSaveResult { Result = (int)status };

            var result = await Service().UpdateSupportDataAsync(new SupportDataUpdateDTO { SupportDataId = Node, Id = 9, Name = "Renamed" });

            Assert.Equal(code, result.StatusCode);
            Assert.Equal(message, result.StatusMessage);
        }

        [Theory]
        [InlineData(SupportDataSaveStatus.Done, ErrorCodes.Success, ErrorMessages.DeleteSuccess)]
        [InlineData(SupportDataSaveStatus.SystemRole, ErrorCodes.Forbidden, "A System Category Is Read Only And Cannot Be Renamed Or Deleted.")]
        [InlineData(SupportDataSaveStatus.InUse, ErrorCodes.Conflict, "This Category Is Used By A News Item And Cannot Be Deleted.")]
        public async Task DeleteSupportDataAsync_Outcome_ReturnsTheMappedAnswer(SupportDataSaveStatus status, int code, string message)
        {
            _repository.Outcome = new SupportDataSaveResult { Result = (int)status };

            var result = await Service().DeleteSupportDataAsync(new SupportDataKeyDTO { SupportDataId = Node, Id = 9 });

            Assert.Equal(code, result.StatusCode);
            Assert.Equal(message, result.StatusMessage);
        }
    }
}
