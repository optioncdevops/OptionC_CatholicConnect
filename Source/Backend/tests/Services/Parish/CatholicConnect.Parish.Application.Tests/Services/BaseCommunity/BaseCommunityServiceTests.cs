namespace CatholicConnect.Parish.Application.Tests.Services.BaseCommunity
{
    /// <summary>
    /// Tests for <see cref="BaseCommunityService"/>: the reads (found, not found, an id 0 without a database call), the families, members and presidents, the
    /// writes with the new id or the done outcome, every outcome of MapRefusal, the unauthenticated refusal, the exception paths and the null inputs.
    /// </summary>
    public class BaseCommunityServiceTests
    {
        private readonly FakeBaseCommunityRepository _repository = new();

        private BaseCommunityService Service(UserContextData? user = null)
        {
            return new BaseCommunityService(_repository, user ?? TestUsers.SignedIn(), NullLogger<BaseCommunityService>.Instance);
        }

        [Fact]
        public async Task GetBaseCommunitiesAsync_Page_ReturnsSuccessAndPassesTheQuery()
        {
            var query = new BaseCommunityQueryDTO { Search = "St" };

            var result = await Service().GetBaseCommunitiesAsync(query);

            Assert.Equal(ErrorCodes.Success, result.StatusCode);
            Assert.Equal(ErrorMessages.DataRetrievedSuccessfully, result.StatusMessage);
            Assert.Same(_repository.Page, result.ResultData);
            Assert.Same(query, _repository.ReceivedArgument);
        }

        [Fact]
        public async Task GetBaseCommunityAsync_FoundAndNotFound_ReturnTheirStatus()
        {
            var found = await Service().GetBaseCommunityAsync(3);
            _repository.Community = null;
            var missing = await Service().GetBaseCommunityAsync(3);

            Assert.Equal(ErrorCodes.Success, found.StatusCode);
            Assert.Equal(ErrorMessages.DataRetrievedSuccessfully, found.StatusMessage);
            Assert.NotNull(found.ResultData);
            Assert.Equal(ErrorCodes.NotFound, missing.StatusCode);
            Assert.Equal(ErrorMessages.NoRecordFound, missing.StatusMessage);
            Assert.Equal(3, _repository.ReceivedArgument);
        }

        [Fact]
        public async Task GetBaseCommunityAndDelete_IdZero_ReturnNotFoundWithoutReading()
        {
            var community = await Service().GetBaseCommunityAsync(0);
            var deleted = await Service().DeleteBaseCommunityAsync(0);

            Assert.Equal(ErrorCodes.NotFound, community.StatusCode);
            Assert.Equal(ErrorCodes.NotFound, deleted.StatusCode);
            Assert.Equal(ErrorMessages.NoRecordFound, deleted.StatusMessage);
            Assert.Empty(_repository.Calls);
        }

        [Fact]
        public async Task FamiliesMembersAndPresidents_ReturnSuccessWithTheData()
        {
            var query = new BaseCommunityMemberQueryDTO { BaseCommunityId = 3 };
            var familyQuery = new BaseCommunityFamilyQueryDTO { BaseCommunityId = 3 };

            var families = await Service().GetFamiliesAsync(familyQuery);
            Assert.Same(familyQuery, _repository.ReceivedArgument);
            var members = await Service().GetMembersAsync(query);
            Assert.Same(query, _repository.ReceivedArgument);
            var presidents = await Service().GetPresidentsAsync(4);

            Assert.Same(_repository.Families, families.ResultData);
            Assert.Same(_repository.Members, members.ResultData);
            Assert.Same(_repository.Presidents, presidents.ResultData);
            Assert.All([families, members, presidents], result => Assert.Equal(ErrorCodes.Success, result.StatusCode));
            Assert.Equal(4, _repository.ReceivedArgument);
            Assert.Equal([nameof(IBaseCommunityRepository.GetFamiliesAsync), nameof(IBaseCommunityRepository.GetMembersAsync), nameof(IBaseCommunityRepository.GetPresidentsAsync)], _repository.Calls);
        }

        [Fact]
        public async Task AddBaseCommunityAsync_Saved_ReturnsCreatedWithTheId()
        {
            _repository.Outcome = new BaseCommunitySaveResult { Result = 12 };
            var input = new BaseCommunityDTO { Name = "St Jude" };

            var result = await Service().AddBaseCommunityAsync(input);

            Assert.Equal(ErrorCodes.Created, result.StatusCode);
            Assert.Equal(ErrorMessages.SavedSuccessfully, result.StatusMessage);
            Assert.Equal(12, result.ResultData);
            Assert.Same(input, _repository.ReceivedArgument);
        }

        [Theory]
        [InlineData(BaseCommunitySaveStatus.Exists, ErrorCodes.Conflict, ParishMessages.BaseCommunityNameExists)]
        [InlineData(BaseCommunitySaveStatus.NotFound, ErrorCodes.NotFound, ErrorMessages.NoRecordFound)]
        public async Task AddBaseCommunityAsync_Refused_ReturnsTheStatusAndMessage(BaseCommunitySaveStatus status, int code, string message)
        {
            _repository.Outcome = new BaseCommunitySaveResult { Result = (int)status };

            var result = await Service().AddBaseCommunityAsync(new BaseCommunityDTO());

            Assert.Equal(code, result.StatusCode);
            Assert.Equal(message, result.StatusMessage);
            Assert.Null(result.ResultData);
        }

        [Theory]
        [InlineData(BaseCommunitySaveStatus.Done, ErrorCodes.Success, ErrorMessages.UpdatedSuccessfully)]
        [InlineData(BaseCommunitySaveStatus.NotFound, ErrorCodes.NotFound, ErrorMessages.NoRecordFound)]
        [InlineData(BaseCommunitySaveStatus.Exists, ErrorCodes.Conflict, ParishMessages.BaseCommunityNameExists)]
        [InlineData(BaseCommunitySaveStatus.PresidentInvalid, ErrorCodes.UnprocessableEntity, ParishMessages.BaseCommunityPresidentInvalid)]
        public async Task UpdateBaseCommunityAsync_Outcome_ReturnsTheStatusAndMessage(BaseCommunitySaveStatus status, int code, string message)
        {
            _repository.Outcome = new BaseCommunitySaveResult { Result = (int)status };
            var input = new BaseCommunityUpdateDTO { Id = 3, PresidentMemberId = 9 };

            var result = await Service().UpdateBaseCommunityAsync(input);

            Assert.Equal(code, result.StatusCode);
            Assert.Equal(message, result.StatusMessage);
            Assert.Same(input, _repository.ReceivedArgument);
        }

        [Theory]
        [InlineData(BaseCommunitySaveStatus.Done, ErrorCodes.Success, ErrorMessages.DeleteSuccess)]
        [InlineData(BaseCommunitySaveStatus.NotFound, ErrorCodes.NotFound, ErrorMessages.NoRecordFound)]
        [InlineData(BaseCommunitySaveStatus.HasFamilies, ErrorCodes.Conflict, ParishMessages.BaseCommunityHasFamilies)]
        public async Task DeleteBaseCommunityAsync_Outcome_ReturnsTheStatusAndMessage(BaseCommunitySaveStatus status, int code, string message)
        {
            _repository.Outcome = new BaseCommunitySaveResult { Result = (int)status };

            var result = await Service().DeleteBaseCommunityAsync(3);

            Assert.Equal(code, result.StatusCode);
            Assert.Equal(message, result.StatusMessage);
            Assert.Equal(3, _repository.ReceivedArgument);
        }

        [Fact]
        public async Task EveryMethod_NoUser_ReturnsUnAuthorizedWithoutReading()
        {
            var service = Service(TestUsers.Anonymous());

            ResultArgs[] results =
            [
                await service.GetBaseCommunitiesAsync(new BaseCommunityQueryDTO()), await service.GetBaseCommunityAsync(3), await service.GetFamiliesAsync(new BaseCommunityFamilyQueryDTO()),
                await service.GetMembersAsync(new BaseCommunityMemberQueryDTO()), await service.GetPresidentsAsync(3), await service.AddBaseCommunityAsync(new BaseCommunityDTO()),
                await service.UpdateBaseCommunityAsync(new BaseCommunityUpdateDTO()), await service.DeleteBaseCommunityAsync(3)
            ];

            Assert.All(results, result => Assert.Equal(ErrorCodes.UnAuthorized, result.StatusCode));
            Assert.All(results, result => Assert.Equal(ErrorMessages.UnAuthorized, result.StatusMessage));
            Assert.Empty(_repository.Calls);
        }

        [Fact]
        public async Task EveryMethod_RepositoryThrows_ReturnsInternalServerError()
        {
            _repository.Throws = true;
            var service = Service();

            ResultArgs[] results =
            [
                await service.GetBaseCommunitiesAsync(new BaseCommunityQueryDTO()), await service.GetBaseCommunityAsync(3), await service.GetFamiliesAsync(new BaseCommunityFamilyQueryDTO()),
                await service.GetMembersAsync(new BaseCommunityMemberQueryDTO()), await service.GetPresidentsAsync(3), await service.AddBaseCommunityAsync(new BaseCommunityDTO()),
                await service.UpdateBaseCommunityAsync(new BaseCommunityUpdateDTO()), await service.DeleteBaseCommunityAsync(3)
            ];

            Assert.All(results, result => Assert.Equal(ErrorCodes.InternalServerError, result.StatusCode));
            Assert.All(results, result => Assert.Equal(ErrorMessages.InternalServerError, result.StatusMessage));
        }

        [Fact]
        public async Task Methods_NullInput_Throw()
        {
            await Assert.ThrowsAsync<ArgumentNullException>(() => Service().GetBaseCommunitiesAsync(null!));
            await Assert.ThrowsAsync<ArgumentNullException>(() => Service().GetFamiliesAsync(null!));
            await Assert.ThrowsAsync<ArgumentNullException>(() => Service().GetMembersAsync(null!));
            await Assert.ThrowsAsync<ArgumentNullException>(() => Service().AddBaseCommunityAsync(null!));
            await Assert.ThrowsAsync<ArgumentNullException>(() => Service().UpdateBaseCommunityAsync(null!));
        }

        [Theory]
        [InlineData(BaseCommunitySaveStatus.NotFound, ErrorCodes.NotFound, ErrorMessages.NoRecordFound)]
        [InlineData(BaseCommunitySaveStatus.Exists, ErrorCodes.Conflict, ParishMessages.BaseCommunityNameExists)]
        [InlineData(BaseCommunitySaveStatus.HasFamilies, ErrorCodes.Conflict, ParishMessages.BaseCommunityHasFamilies)]
        [InlineData(BaseCommunitySaveStatus.PresidentInvalid, ErrorCodes.UnprocessableEntity, ParishMessages.BaseCommunityPresidentInvalid)]
        [InlineData(BaseCommunitySaveStatus.Done, ErrorCodes.InternalServerError, ErrorMessages.SaveFailed)]
        [InlineData((BaseCommunitySaveStatus)(-50), ErrorCodes.InternalServerError, ErrorMessages.SaveFailed)]
        public void MapRefusal_EveryOutcome_MapsToItsStatusAndMessage(BaseCommunitySaveStatus status, int code, string message)
        {
            var (statusCode, statusMessage) = BaseCommunityService.MapRefusal(status);

            Assert.Equal(code, statusCode);
            Assert.Equal(message, statusMessage);
        }
    }
}
