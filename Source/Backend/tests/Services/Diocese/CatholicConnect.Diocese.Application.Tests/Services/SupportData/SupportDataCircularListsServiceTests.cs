namespace CatholicConnect.Diocese.Application.Tests.Services.SupportData
{
    /// <summary>
    /// Tests for the Circular Issuer (node 9) and Circular Category (node 10) lists of <see cref="SupportDataService"/> (script 166): both lists are writable like the
    /// Newsletter Publication list, and the duplicate name, the system row and the row in use answer with their own catalog messages.
    /// </summary>
    public class SupportDataCircularListsServiceTests
    {
        private const int IssuerNode = (int)SupportDataNode.CircularIssuer;

        private const int CategoryNode = (int)SupportDataNode.CircularCategory;

        private readonly FakeSupportDataRepository _repository = new();

        private SupportDataService Service()
        {
            return new SupportDataService(_repository, TestUsers.SignedIn(), NullLogger<SupportDataService>.Instance);
        }

        [Theory]
        [InlineData(IssuerNode)]
        [InlineData(CategoryNode)]
        public async Task GetAndAdd_CircularLists_AreReadableAndWritable(int node)
        {
            _repository.Outcome = new SupportDataSaveResult { Result = 15 };

            var list = await Service().GetSupportDataListAsync(new SupportDataQueryDTO { SupportDataId = node });
            var added = await Service().AddSupportDataAsync(new SupportDataDTO { SupportDataId = node, Name = "Curia Office" });

            Assert.Equal(ErrorCodes.Success, list.StatusCode);
            Assert.Equal((ErrorCodes.Created, ErrorMessages.SavedSuccessfully, (object?)15), (added.StatusCode, added.StatusMessage, added.ResultData));
        }

        [Theory]
        [InlineData(IssuerNode, "A Circular Issuer With This Name Already Exists.")]
        [InlineData(CategoryNode, "A Circular Category With This Name Already Exists.")]
        public async Task AddSupportDataAsync_NameExists_ReturnsConflictWithTheListMessage(int node, string message)
        {
            _repository.Outcome = new SupportDataSaveResult { Result = (int)SupportDataSaveStatus.NameExists };

            var result = await Service().AddSupportDataAsync(new SupportDataDTO { SupportDataId = node, Name = "Bishop" });

            Assert.Equal((ErrorCodes.Conflict, message), (result.StatusCode, result.StatusMessage));
        }

        [Theory]
        [InlineData(IssuerNode, SupportDataSaveStatus.Done, ErrorCodes.Success, ErrorMessages.UpdatedSuccessfully)]
        [InlineData(IssuerNode, SupportDataSaveStatus.NameExists, ErrorCodes.Conflict, DioceseMessages.CircularIssuerNameExists)]
        [InlineData(IssuerNode, SupportDataSaveStatus.SystemRole, ErrorCodes.Forbidden, "A System Issuer Is Read Only And Cannot Be Renamed Or Deleted.")]
        [InlineData(CategoryNode, SupportDataSaveStatus.NotFound, ErrorCodes.NotFound, ErrorMessages.NoRecordFound)]
        [InlineData(CategoryNode, SupportDataSaveStatus.NameExists, ErrorCodes.Conflict, DioceseMessages.CircularCategoryNameExists)]
        [InlineData(CategoryNode, SupportDataSaveStatus.SystemRole, ErrorCodes.Forbidden, DioceseMessages.SystemNewsCategoryReadOnly)]
        public async Task UpdateSupportDataAsync_Outcome_ReturnsTheMappedAnswer(int node, SupportDataSaveStatus status, int code, string message)
        {
            _repository.Outcome = new SupportDataSaveResult { Result = (int)status };

            var result = await Service().UpdateSupportDataAsync(new SupportDataUpdateDTO { SupportDataId = node, Id = 9, Name = "Renamed" });

            Assert.Equal((code, message), (result.StatusCode, result.StatusMessage));
        }

        [Theory]
        [InlineData(IssuerNode, SupportDataSaveStatus.Done, ErrorCodes.Success, ErrorMessages.DeleteSuccess)]
        [InlineData(IssuerNode, SupportDataSaveStatus.InUse, ErrorCodes.Conflict, "This Issuer Is Used By A Circular And Cannot Be Deleted.")]
        [InlineData(IssuerNode, SupportDataSaveStatus.SystemRole, ErrorCodes.Forbidden, DioceseMessages.SystemCircularIssuerReadOnly)]
        [InlineData(CategoryNode, SupportDataSaveStatus.InUse, ErrorCodes.Conflict, "This Category Is Used By A Circular And Cannot Be Deleted.")]
        [InlineData(CategoryNode, SupportDataSaveStatus.SystemRole, ErrorCodes.Forbidden, "A System Category Is Read Only And Cannot Be Renamed Or Deleted.")]
        public async Task DeleteSupportDataAsync_Outcome_ReturnsTheMappedAnswer(int node, SupportDataSaveStatus status, int code, string message)
        {
            _repository.Outcome = new SupportDataSaveResult { Result = (int)status };

            var result = await Service().DeleteSupportDataAsync(new SupportDataKeyDTO { SupportDataId = node, Id = 9 });

            Assert.Equal((code, message), (result.StatusCode, result.StatusMessage));
        }
    }
}
