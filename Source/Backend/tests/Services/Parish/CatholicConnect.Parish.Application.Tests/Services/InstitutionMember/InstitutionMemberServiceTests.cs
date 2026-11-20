namespace CatholicConnect.Parish.Application.Tests.Services.InstitutionMember
{
    /// <summary>
    /// Tests for <see cref="InstitutionMemberService"/>: every outcome of the list, the read, the person search, the add, the update and the delete with its
    /// exact status code and message, the unauthenticated refusal and the exception path.
    /// </summary>
    public class InstitutionMemberServiceTests
    {
        private readonly FakeInstitutionMemberRepository _repository = new();

        private InstitutionMemberService Service(UserContextData? user = null)
        {
            return new InstitutionMemberService(_repository, user ?? TestUsers.SignedIn(), NullLogger<InstitutionMemberService>.Instance);
        }

        private static InstitutionMemberSaveResult Outcome(InstitutionMemberSaveStatus status)
        {
            return new InstitutionMemberSaveResult { Result = (int)status };
        }

        [Fact]
        public async Task GetMembersAsync_Rows_ReturnsSuccessWithTheRows()
        {
            _repository.Members = [new InstitutionMemberResult { Id = 2 }];

            var result = await Service().GetMembersAsync(5);

            Assert.Equal(ErrorCodes.Success, result.StatusCode);
            Assert.Equal(ErrorMessages.DataRetrievedSuccessfully, result.StatusMessage);
            Assert.Same(_repository.Members, result.ResultData);
            Assert.Equal(5, _repository.ReceivedArgument);
        }

        [Fact]
        public async Task GetMembersAsync_NoUser_ReturnsUnAuthorized()
        {
            var result = await Service(TestUsers.Anonymous()).GetMembersAsync(5);

            Assert.Equal(ErrorCodes.UnAuthorized, result.StatusCode);
            Assert.Equal(0, _repository.Calls);
        }

        [Fact]
        public async Task GetMembersAsync_RepositoryThrows_ReturnsInternalServerError()
        {
            _repository.Throws = true;

            var result = await Service().GetMembersAsync(5);

            Assert.Equal(ErrorCodes.InternalServerError, result.StatusCode);
        }

        [Fact]
        public async Task GetMemberByIdAsync_Found_ReturnsSuccess()
        {
            _repository.Member = new InstitutionMemberResult { Id = 2 };

            var result = await Service().GetMemberByIdAsync(2);

            Assert.Equal(ErrorCodes.Success, result.StatusCode);
            Assert.Same(_repository.Member, result.ResultData);
        }

        [Fact]
        public async Task GetMemberByIdAsync_Missing_ReturnsNotFound()
        {
            var result = await Service().GetMemberByIdAsync(2);

            Assert.Equal(ErrorCodes.NotFound, result.StatusCode);
            Assert.Equal(ErrorMessages.NoRecordFound, result.StatusMessage);
        }

        [Fact]
        public async Task GetMemberByIdAsync_NoUser_ReturnsUnAuthorized()
        {
            var result = await Service(TestUsers.Anonymous()).GetMemberByIdAsync(2);

            Assert.Equal(ErrorCodes.UnAuthorized, result.StatusCode);
            Assert.Equal(0, _repository.Calls);
        }

        [Fact]
        public async Task GetMemberByIdAsync_RepositoryThrows_ReturnsInternalServerError()
        {
            _repository.Throws = true;

            var result = await Service().GetMemberByIdAsync(2);

            Assert.Equal(ErrorCodes.InternalServerError, result.StatusCode);
        }

        [Fact]
        public async Task SearchPeopleAsync_Page_ReturnsSuccessWithThePage()
        {
            _repository.People = new PagedResult<PersonSearchResult> { Items = [new PersonSearchResult { Id = 9, Name = "Smith, Ann" }], TotalCount = 1 };
            var query = new PersonSearchQueryDTO { PersonType = InstitutionPersonType.Member };

            var result = await Service().SearchPeopleAsync(query);

            Assert.Equal(ErrorCodes.Success, result.StatusCode);
            Assert.Same(_repository.People, result.ResultData);
            Assert.Same(query, _repository.ReceivedArgument);
        }

        [Fact]
        public async Task SearchPeopleAsync_Parishioner_ReturnsForbiddenWithoutSearching()
        {
            var parishioner = new UserContextData { UserId = 9, DioceseId = 1, ParishId = 12, RoleId = ParishRoleIds.Member };

            var result = await Service(parishioner).SearchPeopleAsync(new PersonSearchQueryDTO());

            Assert.Equal(ErrorCodes.Forbidden, result.StatusCode);
            Assert.Equal(ErrorMessages.Forbidden, result.StatusMessage);
            Assert.Equal(0, _repository.Calls);
        }

        [Fact]
        public async Task SearchPeopleAsync_NoUser_ReturnsUnAuthorized()
        {
            var result = await Service(TestUsers.Anonymous()).SearchPeopleAsync(new PersonSearchQueryDTO());

            Assert.Equal(ErrorCodes.UnAuthorized, result.StatusCode);
            Assert.Equal(0, _repository.Calls);
        }

        [Fact]
        public async Task SearchPeopleAsync_RepositoryThrows_ReturnsInternalServerError()
        {
            _repository.Throws = true;

            var result = await Service().SearchPeopleAsync(new PersonSearchQueryDTO());

            Assert.Equal(ErrorCodes.InternalServerError, result.StatusCode);
        }

        [Fact]
        public async Task SearchPeopleAsync_NullQuery_Throws()
        {
            await Assert.ThrowsAsync<ArgumentNullException>(() => Service().SearchPeopleAsync(null!));
        }

        [Fact]
        public async Task AddMemberAsync_Saved_ReturnsCreatedWithTheNewId()
        {
            _repository.Outcome = new InstitutionMemberSaveResult { Result = 12 };
            var input = new InstitutionMemberDTO { InstitutionId = 5 };

            var result = await Service().AddMemberAsync(input);

            Assert.Equal(ErrorCodes.Created, result.StatusCode);
            Assert.Equal(ErrorMessages.SavedSuccessfully, result.StatusMessage);
            Assert.Equal(12, result.ResultData);
            Assert.Same(input, _repository.ReceivedArgument);
        }

        [Theory]
        [InlineData(InstitutionMemberSaveStatus.RoleTaken, ErrorCodes.Conflict, ParishMessages.InstitutionRoleTaken)]
        [InlineData(InstitutionMemberSaveStatus.DateToBeforeDateFrom, ErrorCodes.UnprocessableEntity, ParishMessages.DateToBeforeDateFrom)]
        [InlineData(InstitutionMemberSaveStatus.DateFromBeforeEstablishment, ErrorCodes.UnprocessableEntity, ParishMessages.DateFromBeforeEstablishment)]
        [InlineData(InstitutionMemberSaveStatus.RoleInvalid, ErrorCodes.UnprocessableEntity, ParishMessages.ManagementRoleInvalid)]
        [InlineData(InstitutionMemberSaveStatus.PersonInvalid, ErrorCodes.UnprocessableEntity, ParishMessages.InstitutionPersonInvalid)]
        [InlineData(InstitutionMemberSaveStatus.NotFound, ErrorCodes.NotFound, ErrorMessages.NoRecordFound)]
        [InlineData((InstitutionMemberSaveStatus)(-50), ErrorCodes.InternalServerError, ErrorMessages.SaveFailed)]
        public async Task AddMemberAsync_Refused_ReturnsTheMappedStatusAndMessage(InstitutionMemberSaveStatus status, int code, string message)
        {
            _repository.Outcome = Outcome(status);

            var result = await Service().AddMemberAsync(new InstitutionMemberDTO());

            Assert.Equal(code, result.StatusCode);
            Assert.Equal(message, result.StatusMessage);
        }

        [Fact]
        public async Task AddMemberAsync_NoUser_ReturnsUnAuthorized()
        {
            var result = await Service(TestUsers.Anonymous()).AddMemberAsync(new InstitutionMemberDTO());

            Assert.Equal(ErrorCodes.UnAuthorized, result.StatusCode);
            Assert.Equal(0, _repository.Calls);
        }

        [Fact]
        public async Task AddMemberAsync_RepositoryThrows_ReturnsInternalServerError()
        {
            _repository.Throws = true;

            var result = await Service().AddMemberAsync(new InstitutionMemberDTO());

            Assert.Equal(ErrorCodes.InternalServerError, result.StatusCode);
        }

        [Fact]
        public async Task AddMemberAsync_NullInput_Throws()
        {
            await Assert.ThrowsAsync<ArgumentNullException>(() => Service().AddMemberAsync(null!));
        }

        [Fact]
        public async Task UpdateMemberAsync_Done_ReturnsUpdated()
        {
            var input = new InstitutionMemberUpdateDTO { Id = 2 };

            var result = await Service().UpdateMemberAsync(input);

            Assert.Equal(ErrorCodes.Success, result.StatusCode);
            Assert.Equal(ErrorMessages.UpdatedSuccessfully, result.StatusMessage);
            Assert.Same(input, _repository.ReceivedArgument);
        }

        [Theory]
        [InlineData(InstitutionMemberSaveStatus.NotFound, ErrorCodes.NotFound, ErrorMessages.NoRecordFound)]
        [InlineData(InstitutionMemberSaveStatus.RoleTaken, ErrorCodes.Conflict, ParishMessages.InstitutionRoleTaken)]
        [InlineData(InstitutionMemberSaveStatus.PersonInvalid, ErrorCodes.UnprocessableEntity, ParishMessages.InstitutionPersonInvalid)]
        public async Task UpdateMemberAsync_Refused_ReturnsTheMappedStatusAndMessage(InstitutionMemberSaveStatus status, int code, string message)
        {
            _repository.Outcome = Outcome(status);

            var result = await Service().UpdateMemberAsync(new InstitutionMemberUpdateDTO { Id = 2 });

            Assert.Equal(code, result.StatusCode);
            Assert.Equal(message, result.StatusMessage);
        }

        [Fact]
        public async Task UpdateMemberAsync_NoUser_ReturnsUnAuthorized()
        {
            var result = await Service(TestUsers.Anonymous()).UpdateMemberAsync(new InstitutionMemberUpdateDTO { Id = 2 });

            Assert.Equal(ErrorCodes.UnAuthorized, result.StatusCode);
            Assert.Equal(0, _repository.Calls);
        }

        [Fact]
        public async Task UpdateMemberAsync_RepositoryThrows_ReturnsInternalServerError()
        {
            _repository.Throws = true;

            var result = await Service().UpdateMemberAsync(new InstitutionMemberUpdateDTO { Id = 2 });

            Assert.Equal(ErrorCodes.InternalServerError, result.StatusCode);
        }

        [Fact]
        public async Task UpdateMemberAsync_NullInput_Throws()
        {
            await Assert.ThrowsAsync<ArgumentNullException>(() => Service().UpdateMemberAsync(null!));
        }

        [Fact]
        public async Task DeleteMemberAsync_Done_ReturnsDeleted()
        {
            var result = await Service().DeleteMemberAsync(2);

            Assert.Equal(ErrorCodes.Success, result.StatusCode);
            Assert.Equal(ErrorMessages.DeleteSuccess, result.StatusMessage);
        }

        [Fact]
        public async Task DeleteMemberAsync_Missing_ReturnsNotFound()
        {
            _repository.Outcome = Outcome(InstitutionMemberSaveStatus.NotFound);

            var result = await Service().DeleteMemberAsync(2);

            Assert.Equal(ErrorCodes.NotFound, result.StatusCode);
        }

        [Fact]
        public async Task DeleteMemberAsync_NoUser_ReturnsUnAuthorized()
        {
            var result = await Service(TestUsers.Anonymous()).DeleteMemberAsync(2);

            Assert.Equal(ErrorCodes.UnAuthorized, result.StatusCode);
            Assert.Equal(0, _repository.Calls);
        }

        [Fact]
        public async Task DeleteMemberAsync_RepositoryThrows_ReturnsInternalServerError()
        {
            _repository.Throws = true;

            var result = await Service().DeleteMemberAsync(2);

            Assert.Equal(ErrorCodes.InternalServerError, result.StatusCode);
        }

        [Fact]
        public void MapRefusal_Done_ReturnsTheFallback()
        {
            var (code, message) = InstitutionMemberService.MapRefusal(InstitutionMemberSaveStatus.Done, ErrorMessages.SaveFailed);

            Assert.Equal(ErrorCodes.InternalServerError, code);
            Assert.Equal(ErrorMessages.SaveFailed, message);
        }
    }
}
