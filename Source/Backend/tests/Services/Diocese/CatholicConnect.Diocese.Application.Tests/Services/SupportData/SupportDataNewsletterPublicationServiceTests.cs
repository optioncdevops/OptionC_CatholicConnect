namespace CatholicConnect.Diocese.Application.Tests.Services.SupportData
{
    /// <summary>
    /// Tests for the Newsletter Publication list (node 8, script 164) of <see cref="SupportDataService"/>: the list is writable like the News and Event Category lists, and the
    /// duplicate name, the system publication and the publication in use answer with their own catalog messages.
    /// </summary>
    public class SupportDataNewsletterPublicationServiceTests
    {
        private const int Node = (int)SupportDataNode.NewsletterPublication;

        private readonly FakeSupportDataRepository _repository = new();

        private SupportDataService Service()
        {
            return new SupportDataService(_repository, TestUsers.SignedIn(), NullLogger<SupportDataService>.Instance);
        }

        [Fact]
        public async Task GetSupportDataListAsync_NewsletterPublications_AreReadable()
        {
            var result = await Service().GetSupportDataListAsync(new SupportDataQueryDTO { SupportDataId = Node });

            Assert.Equal(ErrorCodes.Success, result.StatusCode);
            Assert.Equal(1, _repository.Calls);
        }

        [Fact]
        public async Task AddSupportDataAsync_NewPublication_ReturnsCreatedWithTheNewId()
        {
            _repository.Outcome = new SupportDataSaveResult { Result = 15 };

            var result = await Service().AddSupportDataAsync(new SupportDataDTO { SupportDataId = Node, Name = "Annual Report" });

            Assert.Equal(ErrorCodes.Created, result.StatusCode);
            Assert.Equal(ErrorMessages.SavedSuccessfully, result.StatusMessage);
            Assert.Equal(15, result.ResultData);
        }

        [Fact]
        public async Task AddSupportDataAsync_NameExists_ReturnsConflictWithThePublicationMessage()
        {
            _repository.Outcome = new SupportDataSaveResult { Result = (int)SupportDataSaveStatus.NameExists };

            var result = await Service().AddSupportDataAsync(new SupportDataDTO { SupportDataId = Node, Name = "Magazine" });

            Assert.Equal(ErrorCodes.Conflict, result.StatusCode);
            Assert.Equal("A Newsletter Publication With This Name Already Exists.", result.StatusMessage);
        }

        [Theory]
        [InlineData(SupportDataSaveStatus.Done, ErrorCodes.Success, ErrorMessages.UpdatedSuccessfully)]
        [InlineData(SupportDataSaveStatus.NotFound, ErrorCodes.NotFound, ErrorMessages.NoRecordFound)]
        [InlineData(SupportDataSaveStatus.NameExists, ErrorCodes.Conflict, DioceseMessages.NewsletterPublicationNameExists)]
        [InlineData(SupportDataSaveStatus.SystemRole, ErrorCodes.Forbidden, DioceseMessages.SystemNewsletterPublicationReadOnly)]
        public async Task UpdateSupportDataAsync_Outcome_ReturnsTheMappedAnswer(SupportDataSaveStatus status, int code, string message)
        {
            _repository.Outcome = new SupportDataSaveResult { Result = (int)status };

            var result = await Service().UpdateSupportDataAsync(new SupportDataUpdateDTO { SupportDataId = Node, Id = 9, Name = "Renamed" });

            Assert.Equal(code, result.StatusCode);
            Assert.Equal(message, result.StatusMessage);
        }

        [Theory]
        [InlineData(SupportDataSaveStatus.Done, ErrorCodes.Success, ErrorMessages.DeleteSuccess)]
        [InlineData(SupportDataSaveStatus.SystemRole, ErrorCodes.Forbidden, "A System Publication Is Read Only And Cannot Be Renamed Or Deleted.")]
        [InlineData(SupportDataSaveStatus.InUse, ErrorCodes.Conflict, "This Publication Is Used By A Newsletter And Cannot Be Deleted.")]
        public async Task DeleteSupportDataAsync_Outcome_ReturnsTheMappedAnswer(SupportDataSaveStatus status, int code, string message)
        {
            _repository.Outcome = new SupportDataSaveResult { Result = (int)status };

            var result = await Service().DeleteSupportDataAsync(new SupportDataKeyDTO { SupportDataId = Node, Id = 9 });

            Assert.Equal(code, result.StatusCode);
            Assert.Equal(message, result.StatusMessage);
        }
    }
}
