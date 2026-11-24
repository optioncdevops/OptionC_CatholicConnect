namespace CatholicConnect.DPCommon.Application.Tests.Services.CongregationMember
{
    /// <summary>
    /// Tests for <see cref="CongregationMemberService"/>: every outcome of the list, the get, the person options, the add, the update and the delete with its exact status
    /// code and message, the type passed through, the refusal of a pastor on the Women menu before the database, the refusal of a request without a user or a diocese, and
    /// the exception path.
    /// </summary>
    public class CongregationMemberServiceTests
    {
        private readonly FakeCongregationMemberRepository _repository = new();

        private readonly FakeCongregationPortalGuard _guard = new();

        private CongregationMemberService Service(UserContextData? user = null)
        {
            return new CongregationMemberService(_repository, user ?? TestUsers.SignedIn(), NullLogger<CongregationMemberService>.Instance, _guard);
        }

        /// <summary>Gets the users the service must refuse: no user, and a user without a diocese.</summary>
        public static TheoryData<int, int> RefusedUsers { get; } = new() { { 0, 1 }, { 7, 0 } };

        private static async Task<ResultArgs[]> CallEveryMethodAsync(CongregationMemberService service)
        {
            return
            [
                await service.GetListAsync(CongregationType.Men, new CongregationMemberQueryDTO { PresenceId = 3 }),
                await service.GetByIdAsync(CongregationType.Men, 4),
                await service.GetPersonOptionsAsync(CongregationType.Men, new CongregationMemberPersonQueryDTO { Search = "Jo" }),
                await service.AddAsync(CongregationType.Men, new CongregationMemberDTO { PresenceId = 3, ReligiousPersonId = 5 }),
                await service.UpdateAsync(CongregationType.Men, new CongregationMemberUpdateDTO { Id = 4 }),
                await service.DeleteAsync(CongregationType.Men, 4)
            ];
        }

        [Theory]
        [MemberData(nameof(RefusedUsers))]
        public async Task EveryMethod_NoUserOrNoDiocese_ReturnsUnAuthorizedWithoutReadingData(int userId, int dioceseId)
        {
            var results = await CallEveryMethodAsync(Service(new UserContextData { UserId = userId, DioceseId = dioceseId }));

            Assert.All(results, result => Assert.Equal(ErrorCodes.UnAuthorized, result.StatusCode));
            Assert.All(results, result => Assert.Equal(ErrorMessages.UnAuthorized, result.StatusMessage));
            Assert.Equal(0, _repository.Calls);
        }

        [Fact]
        public async Task EveryMethod_RepositoryThrows_ReturnsInternalServerError()
        {
            _repository.Throws = true;

            var results = await CallEveryMethodAsync(Service());

            Assert.All(results, result => Assert.Equal(ErrorCodes.InternalServerError, result.StatusCode));
            Assert.All(results, result => Assert.Equal(ErrorMessages.InternalServerError, result.StatusMessage));
        }

        [Fact]
        public async Task NullArguments_Throw()
        {
            await Assert.ThrowsAsync<ArgumentNullException>(() => Service().GetListAsync(CongregationType.Men, null!));
            await Assert.ThrowsAsync<ArgumentNullException>(() => Service().GetPersonOptionsAsync(CongregationType.Men, null!));
            await Assert.ThrowsAsync<ArgumentNullException>(() => Service().AddAsync(CongregationType.Men, null!));
            await Assert.ThrowsAsync<ArgumentNullException>(() => Service().UpdateAsync(CongregationType.Men, null!));
        }

        [Fact]
        public async Task GetListAsync_Page_ReturnsSuccessAndPassesTheTypeAndQuery()
        {
            _repository.Page = new PagedResult<CongregationMemberListResult> { Items = [new CongregationMemberListResult { Id = 2, MemberKind = (byte)CongregationMemberKind.Sister }], TotalCount = 1 };
            var query = new CongregationMemberQueryDTO { PresenceId = 3, MemberStatus = 1 };

            var result = await Service().GetListAsync(CongregationType.Women, query);

            Assert.Equal(ErrorCodes.Success, result.StatusCode);
            Assert.Equal(ErrorMessages.DataRetrievedSuccessfully, result.StatusMessage);
            Assert.Same(_repository.Page, result.ResultData);
            Assert.Same(query, _repository.ReceivedArgument);
            Assert.Equal(CongregationType.Women, _repository.ReceivedType);
        }

        [Fact]
        public async Task GetByIdAsync_Found_ReturnsTheMember()
        {
            _repository.Detail = new CongregationMemberDetailResult { Id = 4, FirstName = "Mary", CongregationName = "Sisters of Charity" };

            var result = await Service().GetByIdAsync(CongregationType.Women, 4);

            Assert.Equal(ErrorCodes.Success, result.StatusCode);
            Assert.Same(_repository.Detail, result.ResultData);
            Assert.Equal(4, _repository.ReceivedArgument);
            Assert.Equal(CongregationType.Women, _repository.ReceivedType);
        }

        [Fact]
        public async Task GetByIdAsync_OtherDioceseOrType_ReturnsNotFound()
        {
            var result = await Service().GetByIdAsync(CongregationType.Men, 4);

            Assert.Equal(ErrorCodes.NotFound, result.StatusCode);
            Assert.Equal(ErrorMessages.NoRecordFound, result.StatusMessage);
            Assert.Null(result.ResultData);
        }

        [Fact]
        public async Task GetPersonOptionsAsync_ReturnsThePersonsAndPassesTheTypeAndSearch()
        {
            _repository.Persons = [new CongregationMemberPersonOptionResult { UserId = 8, FirstName = "John", MemberKind = (byte)CongregationMemberKind.Priest }];
            var query = new CongregationMemberPersonQueryDTO { Search = "Jo" };

            var result = await Service().GetPersonOptionsAsync(CongregationType.Men, query);

            Assert.Equal(ErrorCodes.Success, result.StatusCode);
            Assert.Same(_repository.Persons, result.ResultData);
            Assert.Same(query, _repository.ReceivedArgument);
            Assert.Equal(CongregationType.Men, _repository.ReceivedType);
        }

        [Theory]
        [InlineData(5, null)]
        [InlineData(null, 8)]
        public async Task AddAsync_NewIdentifierOnTheMenMenu_ReturnsCreated(int? religiousPersonId, int? userId)
        {
            _repository.Outcome = 51;
            var input = new CongregationMemberDTO { PresenceId = 3, ReligiousPersonId = religiousPersonId, UserId = userId };

            var result = await Service().AddAsync(CongregationType.Men, input);

            Assert.Equal(ErrorCodes.Created, result.StatusCode);
            Assert.Equal(ErrorMessages.SavedSuccessfully, result.StatusMessage);
            Assert.Equal(51, result.ResultData);
            Assert.Same(input, _repository.ReceivedArgument);
        }

        [Fact]
        public async Task AddAsync_PastorOnTheWomenMenu_IsRefusedBeforeTheDatabase()
        {
            var result = await Service().AddAsync(CongregationType.Women, new CongregationMemberDTO { PresenceId = 3, UserId = 8 });

            Assert.Equal(ErrorCodes.UnprocessableEntity, result.StatusCode);
            Assert.Equal(DPCommonMessages.MemberPersonTypeInvalid, result.StatusMessage);
            Assert.Equal(0, _repository.Calls);
        }

        [Theory]
        [InlineData(0, ErrorCodes.NotFound, ErrorMessages.NoRecordFound)]
        [InlineData(-5, ErrorCodes.UnprocessableEntity, DPCommonMessages.MemberPersonInvalid)]
        [InlineData(-6, ErrorCodes.UnprocessableEntity, DPCommonMessages.MemberPersonTypeInvalid)]
        [InlineData(-7, ErrorCodes.BadRequest, DPCommonMessages.MemberDatesInvalid)]
        [InlineData(-99, ErrorCodes.Conflict, DPCommonMessages.MemberAlreadyExists)]
        [InlineData(-50, ErrorCodes.InternalServerError, ErrorMessages.SaveFailed)]
        public async Task AddAsync_Refusal_MapsToItsCodeAndMessage(int outcome, int code, string message)
        {
            _repository.Outcome = outcome;

            var result = await Service().AddAsync(CongregationType.Women, new CongregationMemberDTO { PresenceId = 3, ReligiousPersonId = 5 });

            Assert.Equal(code, result.StatusCode);
            Assert.Equal(message, result.StatusMessage);
            Assert.Null(result.ResultData);
        }

        [Fact]
        public async Task UpdateAsync_Done_ReturnsUpdated()
        {
            var input = new CongregationMemberUpdateDTO { Id = 4, MemberStatus = 3 };

            var result = await Service().UpdateAsync(CongregationType.Women, input);

            Assert.Equal(ErrorCodes.Success, result.StatusCode);
            Assert.Equal(ErrorMessages.UpdatedSuccessfully, result.StatusMessage);
            Assert.Same(input, _repository.ReceivedArgument);
            Assert.Equal(CongregationType.Women, _repository.ReceivedType);
        }

        [Theory]
        [InlineData(0, ErrorCodes.NotFound)]
        [InlineData(-7, ErrorCodes.BadRequest)]
        public async Task UpdateAsync_Refusal_MapsToItsCode(int outcome, int code)
        {
            _repository.Outcome = outcome;

            var result = await Service().UpdateAsync(CongregationType.Men, new CongregationMemberUpdateDTO { Id = 4 });

            Assert.Equal(code, result.StatusCode);
        }

        [Fact]
        public async Task DeleteAsync_Done_ReturnsDeleted()
        {
            var result = await Service().DeleteAsync(CongregationType.Men, 4);

            Assert.Equal(ErrorCodes.Success, result.StatusCode);
            Assert.Equal(ErrorMessages.DeleteSuccess, result.StatusMessage);
            Assert.Equal(4, _repository.ReceivedArgument);
        }

        [Fact]
        public async Task DeleteAsync_NotFound_ReturnsNotFound()
        {
            _repository.Outcome = 0;

            var result = await Service().DeleteAsync(CongregationType.Men, 4);

            Assert.Equal(ErrorCodes.NotFound, result.StatusCode);
            Assert.Equal(ErrorMessages.NoRecordFound, result.StatusMessage);
        }

        [Fact]
        public void MapRefusal_Done_IsAnUnexpectedOutcome()
        {
            Assert.Equal((ErrorCodes.InternalServerError, ErrorMessages.SaveFailed), CongregationMemberService.MapRefusal(CongregationMemberOutcome.Done));
        }

        /// <summary>The read-only switch (RC8, RC20): every write of a presence managed in the portal answers 409 with the catalog message and never reaches the repository.</summary>
        /// <param name="method">The write method.</param>
        /// <returns>A task.</returns>
        [Theory]
        [InlineData("AddAsync")]
        [InlineData("UpdateAsync")]
        [InlineData("DeleteAsync")]
        public async Task Write_PortalManaged_ReturnsConflictWithoutRepositoryCall(string method)
        {
            _guard.Managed = true;
            var service = Service();
            var (result, kind, id) = method switch
            {
                "AddAsync" => (await service.AddAsync(CongregationType.Men, new CongregationMemberDTO { PresenceId = 3 }), CongregationPortalItemKind.Presence, 3),
                "UpdateAsync" => (await service.UpdateAsync(CongregationType.Men, new CongregationMemberUpdateDTO { Id = 4 }), CongregationPortalItemKind.Member, 4),
                "DeleteAsync" => (await service.DeleteAsync(CongregationType.Men, 4), CongregationPortalItemKind.Member, 4),
                _ => throw new ArgumentOutOfRangeException(nameof(method))
            };
            Assert.Equal(ErrorCodes.Conflict, result.StatusCode);
            Assert.Equal(DPCommonMessages.PortalManagesRecords, result.StatusMessage);
            Assert.Equal(0, _repository.Calls);
            Assert.Equal(kind, _guard.ReceivedKind);
            Assert.Equal(id, _guard.ReceivedId);
        }
    }
}
