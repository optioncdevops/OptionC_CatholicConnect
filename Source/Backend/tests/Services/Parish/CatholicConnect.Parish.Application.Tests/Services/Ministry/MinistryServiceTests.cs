namespace CatholicConnect.Parish.Application.Tests.Services.Ministry
{
    /// <summary>
    /// Tests for <see cref="MinistryService"/>: the reads (found, not found, an id 0 without a database call), the person search through the institution repository,
    /// the ministry and member writes with the kind passed on, every outcome of MapRefusal (a duplicate named by the kind for a ministry, the held role for a member),
    /// the unauthenticated refusal, the exception paths and the null inputs.
    /// </summary>
    public class MinistryServiceTests
    {
        private readonly FakeMinistryRepository _repository = new();
        private readonly FakeInstitutionMemberRepository _people = new();

        private MinistryService Service(UserContextData? user = null)
        {
            return new MinistryService(_repository, _people, user ?? TestUsers.SignedIn(), NullLogger<MinistryService>.Instance);
        }

        [Fact]
        public async Task GetMinistriesAsync_Page_ReturnsSuccessAndPassesTheKind()
        {
            var query = new MinistryQueryDTO { Search = "Pa" };

            var result = await Service().GetMinistriesAsync(MinistryKind.Community, query);

            Assert.Equal(ErrorCodes.Success, result.StatusCode);
            Assert.Same(_repository.Page, result.ResultData);
            Assert.Equal(MinistryKind.Community, _repository.ReceivedKind);
            Assert.Same(query, _repository.ReceivedArgument);
        }

        [Fact]
        public async Task GetMinistryAsync_FoundAndNotFound_ReturnTheirStatus()
        {
            var found = await Service().GetMinistryAsync(MinistryKind.Council, 3);
            _repository.Ministry = null;
            var missing = await Service().GetMinistryAsync(MinistryKind.Council, 3);

            Assert.Equal(ErrorCodes.Success, found.StatusCode);
            Assert.Equal(ErrorCodes.NotFound, missing.StatusCode);
            Assert.Equal(ErrorMessages.NoRecordFound, missing.StatusMessage);
        }

        [Fact]
        public async Task GetByIds_IdZero_ReturnNotFoundWithoutReading()
        {
            var ministry = await Service().GetMinistryAsync(MinistryKind.Council, 0);
            var member = await Service().GetMemberAsync(MinistryKind.Council, 0);

            Assert.Equal(ErrorCodes.NotFound, ministry.StatusCode);
            Assert.Equal(ErrorCodes.NotFound, member.StatusCode);
            Assert.Empty(_repository.Calls);
        }

        [Fact]
        public async Task OptionsMembersAndMember_ReturnSuccessWithTheData()
        {
            var options = await Service().GetOptionsAsync(MinistryKind.Association);
            var membersQuery = new MinistryMemberQueryDTO { MinistryId = 4 };
            var members = await Service().GetMembersAsync(MinistryKind.Association, membersQuery);
            var member = await Service().GetMemberAsync(MinistryKind.Association, 9);

            Assert.Same(_repository.Options, options.ResultData);
            Assert.Same(_repository.Members, members.ResultData);
            Assert.Same(_repository.Member, member.ResultData);
            Assert.Equal(MinistryKind.Association, _repository.ReceivedKind);
            await Assert.ThrowsAsync<ArgumentNullException>(() => Service().GetMembersAsync(MinistryKind.Association, null!));
        }

        [Fact]
        public async Task GetMemberAsync_OtherKind_ReturnsNotFound()
        {
            _repository.Member = null;

            var result = await Service().GetMemberAsync(MinistryKind.Council, 9);

            Assert.Equal(ErrorCodes.NotFound, result.StatusCode);
        }

        [Fact]
        public async Task SearchPeopleAsync_UsesThePersonSearch()
        {
            var query = new PersonSearchQueryDTO { PersonType = 10, Search = "Pl" };

            var result = await Service().SearchPeopleAsync(query);

            Assert.Equal(ErrorCodes.Success, result.StatusCode);
            Assert.Same(_people.People, result.ResultData);
            Assert.Same(query, _people.ReceivedArgument);
            Assert.Empty(_repository.Calls);
        }

        [Fact]
        public async Task AddMinistryAsync_Saved_ReturnsCreatedWithTheId()
        {
            _repository.Outcome = new MinistrySaveResult { Result = 12 };
            var input = new MinistryDTO { Name = "Pastoral Council" };

            var result = await Service().AddMinistryAsync(MinistryKind.Council, input);

            Assert.Equal(ErrorCodes.Created, result.StatusCode);
            Assert.Equal(ErrorMessages.SavedSuccessfully, result.StatusMessage);
            Assert.Equal(12, result.ResultData);
            Assert.Same(input, _repository.ReceivedArgument);
        }

        [Theory]
        [InlineData(MinistryKind.Council, ParishMessages.CouncilNameExists)]
        [InlineData(MinistryKind.Association, ParishMessages.AssociationNameExists)]
        [InlineData(MinistryKind.Community, ParishMessages.CommunityNameExists)]
        public async Task AddMinistryAsync_NameExists_ReturnsConflictNamingTheKind(MinistryKind kind, string message)
        {
            _repository.Outcome = new MinistrySaveResult { Result = (int)MinistrySaveStatus.Exists };

            var result = await Service().AddMinistryAsync(kind, new MinistryDTO());

            Assert.Equal(ErrorCodes.Conflict, result.StatusCode);
            Assert.Equal(message, result.StatusMessage);
        }

        [Fact]
        public async Task UpdateAndDeleteMinistry_DoneAndNotFound_ReturnTheirStatus()
        {
            var updated = await Service().UpdateMinistryAsync(MinistryKind.Council, new MinistryUpdateDTO { Id = 3 });
            var deleted = await Service().DeleteMinistryAsync(MinistryKind.Council, 3);
            _repository.Outcome = new MinistrySaveResult { Result = (int)MinistrySaveStatus.NotFound };
            var missing = await Service().DeleteMinistryAsync(MinistryKind.Council, 3);

            Assert.Equal(ErrorMessages.UpdatedSuccessfully, updated.StatusMessage);
            Assert.Equal(ErrorMessages.DeleteSuccess, deleted.StatusMessage);
            Assert.Equal(ErrorCodes.NotFound, missing.StatusCode);
        }

        [Fact]
        public async Task AddMemberAsync_Saved_ReturnsCreatedWithTheId()
        {
            _repository.Outcome = new MinistrySaveResult { Result = 30 };
            var input = new MinistryMemberDTO { MinistryId = 3 };

            var result = await Service().AddMemberAsync(MinistryKind.Community, input);

            Assert.Equal(ErrorCodes.Created, result.StatusCode);
            Assert.Equal(30, result.ResultData);
            Assert.Equal(MinistryKind.Community, _repository.ReceivedKind);
        }

        [Fact]
        public async Task AddMemberAsync_RoleHeld_ReturnsConflictWithTheRoleMessage()
        {
            _repository.Outcome = new MinistrySaveResult { Result = (int)MinistrySaveStatus.Exists };

            var result = await Service().AddMemberAsync(MinistryKind.Council, new MinistryMemberDTO());

            Assert.Equal(ErrorCodes.Conflict, result.StatusCode);
            Assert.Equal(ParishMessages.InstitutionRoleTaken, result.StatusMessage);
        }

        [Fact]
        public async Task UpdateAndDeleteMember_InactiveMinistry_ReturnConflict()
        {
            _repository.Outcome = new MinistrySaveResult { Result = (int)MinistrySaveStatus.MinistryInactive };

            var updated = await Service().UpdateMemberAsync(MinistryKind.Council, new MinistryMemberUpdateDTO { Id = 9 });
            var deleted = await Service().DeleteMemberAsync(MinistryKind.Council, 9);

            Assert.Equal(ErrorCodes.Conflict, updated.StatusCode);
            Assert.Equal(ParishMessages.MinistryInactive, deleted.StatusMessage);
        }

        [Fact]
        public async Task UpdateAndDeleteMember_Done_ReturnTheirMessages()
        {
            var updated = await Service().UpdateMemberAsync(MinistryKind.Council, new MinistryMemberUpdateDTO { Id = 9 });
            var deleted = await Service().DeleteMemberAsync(MinistryKind.Council, 9);

            Assert.Equal(ErrorMessages.UpdatedSuccessfully, updated.StatusMessage);
            Assert.Equal(ErrorMessages.DeleteSuccess, deleted.StatusMessage);
        }

        [Fact]
        public async Task EveryMethod_NoUser_ReturnsUnAuthorizedWithoutReading()
        {
            var service = Service(TestUsers.Anonymous());

            ResultArgs[] results =
            [
                await service.GetMinistriesAsync(MinistryKind.Council, new MinistryQueryDTO()), await service.GetMinistryAsync(MinistryKind.Council, 3),
                await service.GetOptionsAsync(MinistryKind.Council), await service.GetMembersAsync(MinistryKind.Council, new MinistryMemberQueryDTO { MinistryId = 3 }), await service.GetMemberAsync(MinistryKind.Council, 3),
                await service.SearchPeopleAsync(new PersonSearchQueryDTO()), await service.AddMinistryAsync(MinistryKind.Council, new MinistryDTO()),
                await service.UpdateMinistryAsync(MinistryKind.Council, new MinistryUpdateDTO()), await service.DeleteMinistryAsync(MinistryKind.Council, 3),
                await service.AddMemberAsync(MinistryKind.Council, new MinistryMemberDTO()), await service.UpdateMemberAsync(MinistryKind.Council, new MinistryMemberUpdateDTO()),
                await service.DeleteMemberAsync(MinistryKind.Council, 3)
            ];

            Assert.All(results, result => Assert.Equal(ErrorCodes.UnAuthorized, result.StatusCode));
            Assert.Empty(_repository.Calls);
            Assert.Equal(0, _people.Calls);
        }

        [Fact]
        public async Task EveryMethod_RepositoryThrows_ReturnsInternalServerError()
        {
            _repository.Throws = true;
            _people.Throws = true;
            var service = Service();

            ResultArgs[] results =
            [
                await service.GetMinistriesAsync(MinistryKind.Council, new MinistryQueryDTO()), await service.GetMinistryAsync(MinistryKind.Council, 3),
                await service.GetOptionsAsync(MinistryKind.Council), await service.GetMembersAsync(MinistryKind.Council, new MinistryMemberQueryDTO { MinistryId = 3 }), await service.GetMemberAsync(MinistryKind.Council, 3),
                await service.SearchPeopleAsync(new PersonSearchQueryDTO()), await service.AddMinistryAsync(MinistryKind.Council, new MinistryDTO()),
                await service.UpdateMinistryAsync(MinistryKind.Council, new MinistryUpdateDTO()), await service.DeleteMinistryAsync(MinistryKind.Council, 3),
                await service.AddMemberAsync(MinistryKind.Council, new MinistryMemberDTO()), await service.UpdateMemberAsync(MinistryKind.Council, new MinistryMemberUpdateDTO()),
                await service.DeleteMemberAsync(MinistryKind.Council, 3)
            ];

            Assert.All(results, result => Assert.Equal(ErrorCodes.InternalServerError, result.StatusCode));
        }

        [Fact]
        public async Task Methods_NullInput_Throw()
        {
            await Assert.ThrowsAsync<ArgumentNullException>(() => Service().GetMinistriesAsync(MinistryKind.Council, null!));
            await Assert.ThrowsAsync<ArgumentNullException>(() => Service().SearchPeopleAsync(null!));
            await Assert.ThrowsAsync<ArgumentNullException>(() => Service().AddMinistryAsync(MinistryKind.Council, null!));
            await Assert.ThrowsAsync<ArgumentNullException>(() => Service().UpdateMinistryAsync(MinistryKind.Council, null!));
            await Assert.ThrowsAsync<ArgumentNullException>(() => Service().AddMemberAsync(MinistryKind.Council, null!));
            await Assert.ThrowsAsync<ArgumentNullException>(() => Service().UpdateMemberAsync(MinistryKind.Council, null!));
        }

        [Theory]
        [InlineData(MinistrySaveStatus.NotFound, false, ErrorCodes.NotFound, ErrorMessages.NoRecordFound)]
        [InlineData(MinistrySaveStatus.Exists, false, ErrorCodes.Conflict, ParishMessages.CouncilNameExists)]
        [InlineData(MinistrySaveStatus.Exists, true, ErrorCodes.Conflict, ParishMessages.InstitutionRoleTaken)]
        [InlineData(MinistrySaveStatus.MinistryInactive, true, ErrorCodes.Conflict, ParishMessages.MinistryInactive)]
        [InlineData(MinistrySaveStatus.PersonInvalid, true, ErrorCodes.UnprocessableEntity, ParishMessages.InstitutionPersonInvalid)]
        [InlineData(MinistrySaveStatus.RoleInvalid, true, ErrorCodes.UnprocessableEntity, ParishMessages.ManagementRoleInvalid)]
        [InlineData(MinistrySaveStatus.DateFromBeforeEstablishment, true, ErrorCodes.UnprocessableEntity, ParishMessages.JoiningBeforeEstablishment)]
        [InlineData(MinistrySaveStatus.DateToBeforeDateFrom, true, ErrorCodes.UnprocessableEntity, ParishMessages.ExitBeforeJoining)]
        [InlineData(MinistrySaveStatus.ExitMismatch, true, ErrorCodes.UnprocessableEntity, ParishMessages.ExitDateRequired)]
        [InlineData(MinistrySaveStatus.Done, false, ErrorCodes.InternalServerError, ErrorMessages.SaveFailed)]
        [InlineData((MinistrySaveStatus)(-50), true, ErrorCodes.InternalServerError, ErrorMessages.SaveFailed)]
        public void MapRefusal_EveryOutcome_MapsToItsStatusAndMessage(MinistrySaveStatus status, bool member, int code, string message)
        {
            var (statusCode, statusMessage) = MinistryService.MapRefusal(MinistryKind.Council, status, member);

            Assert.Equal(code, statusCode);
            Assert.Equal(message, statusMessage);
        }

        [Fact]
        public void NameExistsMessage_AnUnknownKind_FallsBackToTheCouncilText()
        {
            Assert.Equal(ParishMessages.CouncilNameExists, MinistryService.NameExistsMessage((MinistryKind)9));
        }
    }
}
