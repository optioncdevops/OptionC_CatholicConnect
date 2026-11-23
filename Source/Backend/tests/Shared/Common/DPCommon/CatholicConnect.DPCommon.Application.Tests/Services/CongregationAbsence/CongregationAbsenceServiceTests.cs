namespace CatholicConnect.DPCommon.Application.Tests.Services.CongregationAbsence
{
    /// <summary>
    /// Tests for <see cref="CongregationAbsenceService"/>: every outcome of the list, the get, the options, the add, the update, the record return and the delete with its
    /// exact status code and message, the refusal of a request without a user or a diocese, and the exception path.
    /// </summary>
    public class CongregationAbsenceServiceTests
    {
        private readonly FakeCongregationAbsenceRepository _repository = new();

        private readonly FakeCongregationPortalGuard _guard = new();

        private CongregationAbsenceService Service(UserContextData? user = null)
        {
            return new CongregationAbsenceService(_repository, user ?? TestUsers.SignedIn(), NullLogger<CongregationAbsenceService>.Instance, _guard);
        }

        /// <summary>Gets the users the service must refuse: no user, and a user without a diocese.</summary>
        public static TheoryData<int, int> RefusedUsers { get; } = new() { { 0, 1 }, { 7, 0 } };

        private static CongregationAbsenceDTO NewAbsence()
        {
            return new CongregationAbsenceDTO { MemberId = 4, AbsencePurposeId = 1, CountryId = 2, City = "Rome", StartDate = new DateTime(2020, 1, 1, 0, 0, 0, DateTimeKind.Utc) };
        }

        private static async Task<ResultArgs[]> CallEveryMethodAsync(CongregationAbsenceService service)
        {
            return
            [
                await service.GetListAsync(CongregationType.Men, new CongregationAbsenceQueryDTO { PresenceId = 3 }),
                await service.GetByIdAsync(CongregationType.Men, 5),
                await service.GetOptionsAsync(CongregationType.Men),
                await service.AddAsync(CongregationType.Men, NewAbsence()),
                await service.UpdateAsync(CongregationType.Men, new CongregationAbsenceUpdateDTO { Id = 5 }),
                await service.RecordReturnAsync(CongregationType.Men, new CongregationAbsenceReturnDTO { Id = 5, ReturnDate = DateTime.UtcNow.Date }),
                await service.DeleteAsync(CongregationType.Men, 5)
            ];
        }

        [Theory]
        [MemberData(nameof(RefusedUsers))]
        public async Task EveryMethod_NoUserOrNoDiocese_ReturnsUnAuthorizedWithoutReadingData(int userId, int dioceseId)
        {
            var results = await CallEveryMethodAsync(Service(new UserContextData { UserId = userId, DioceseId = dioceseId }));

            Assert.All(results, result => Assert.Equal(ErrorCodes.UnAuthorized, result.StatusCode));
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
            await Assert.ThrowsAsync<ArgumentNullException>(() => Service().AddAsync(CongregationType.Men, null!));
            await Assert.ThrowsAsync<ArgumentNullException>(() => Service().UpdateAsync(CongregationType.Men, null!));
            await Assert.ThrowsAsync<ArgumentNullException>(() => Service().RecordReturnAsync(CongregationType.Men, null!));
        }

        [Fact]
        public async Task GetListAsync_Page_ReturnsSuccessAndPassesTheTypeAndQuery()
        {
            _repository.Page = new PagedResult<CongregationAbsenceListResult> { Items = [new CongregationAbsenceListResult { Id = 5 }], TotalCount = 1 };
            var query = new CongregationAbsenceQueryDTO { PresenceId = 3, Status = 2 };

            var result = await Service().GetListAsync(CongregationType.Women, query);

            Assert.Equal(ErrorCodes.Success, result.StatusCode);
            Assert.Same(_repository.Page, result.ResultData);
            Assert.Same(query, _repository.ReceivedArgument);
            Assert.Equal(CongregationType.Women, _repository.ReceivedType);
        }

        [Fact]
        public async Task GetByIdAsync_FoundOrNot_ReturnsSuccessOrNotFound()
        {
            var missing = await Service().GetByIdAsync(CongregationType.Men, 5);
            _repository.Detail = new CongregationAbsenceDetailResult { Id = 5 };
            var found = await Service().GetByIdAsync(CongregationType.Men, 5);

            Assert.Equal(ErrorCodes.NotFound, missing.StatusCode);
            Assert.Equal(ErrorMessages.NoRecordFound, missing.StatusMessage);
            Assert.Equal(ErrorCodes.Success, found.StatusCode);
            Assert.Same(_repository.Detail, found.ResultData);
        }

        [Fact]
        public async Task GetOptionsAsync_ReturnsTheOptionsOfTheType()
        {
            _repository.Options = new CongregationAbsenceOptionsResult { DioceseCountryId = 1 };

            var result = await Service().GetOptionsAsync(CongregationType.Women);

            Assert.Equal(ErrorCodes.Success, result.StatusCode);
            Assert.Same(_repository.Options, result.ResultData);
            Assert.Equal(CongregationType.Women, _repository.ReceivedType);
        }

        [Fact]
        public async Task AddAsync_NewIdentifier_ReturnsCreated()
        {
            _repository.Outcome = 81;

            var result = await Service().AddAsync(CongregationType.Men, NewAbsence());

            Assert.Equal(ErrorCodes.Created, result.StatusCode);
            Assert.Equal(ErrorMessages.SavedSuccessfully, result.StatusMessage);
            Assert.Equal(81, result.ResultData);
        }

        [Theory]
        [InlineData(0, ErrorCodes.NotFound, ErrorMessages.NoRecordFound)]
        [InlineData(-5, ErrorCodes.UnprocessableEntity, DPCommonMessages.CountryInvalid)]
        [InlineData(-6, ErrorCodes.UnprocessableEntity, DPCommonMessages.PurposeInvalid)]
        [InlineData(-7, ErrorCodes.BadRequest, DPCommonMessages.ReturnBeforeStart)]
        [InlineData(-98, ErrorCodes.Conflict, DPCommonMessages.AbsenceOverlaps)]
        [InlineData(-50, ErrorCodes.InternalServerError, ErrorMessages.SaveFailed)]
        public async Task AddAsync_Refusal_MapsToItsCodeAndMessage(int outcome, int code, string message)
        {
            _repository.Outcome = outcome;

            var result = await Service().AddAsync(CongregationType.Men, NewAbsence());

            Assert.Equal(code, result.StatusCode);
            Assert.Equal(message, result.StatusMessage);
            Assert.Null(result.ResultData);
        }

        [Theory]
        [InlineData(1, ErrorCodes.Success, ErrorMessages.UpdatedSuccessfully)]
        [InlineData(0, ErrorCodes.NotFound, ErrorMessages.NoRecordFound)]
        [InlineData(-98, ErrorCodes.Conflict, DPCommonMessages.AbsenceOverlaps)]
        public async Task UpdateAsync_Outcome_MapsToItsCodeAndMessage(int outcome, int code, string message)
        {
            _repository.Outcome = outcome;
            var input = new CongregationAbsenceUpdateDTO { Id = 5 };

            var result = await Service().UpdateAsync(CongregationType.Men, input);

            Assert.Equal(code, result.StatusCode);
            Assert.Equal(message, result.StatusMessage);
            Assert.Same(input, _repository.ReceivedArgument);
        }

        [Theory]
        [InlineData(1, ErrorCodes.Success, DPCommonMessages.ReturnRecorded)]
        [InlineData(0, ErrorCodes.NotFound, ErrorMessages.NoRecordFound)]
        [InlineData(-7, ErrorCodes.BadRequest, DPCommonMessages.ReturnBeforeStart)]
        [InlineData(-97, ErrorCodes.Conflict, DPCommonMessages.AbsenceAlreadyReturned)]
        [InlineData(-98, ErrorCodes.Conflict, DPCommonMessages.AbsenceOverlaps)]
        public async Task RecordReturnAsync_Outcome_MapsToItsCodeAndMessage(int outcome, int code, string message)
        {
            _repository.Outcome = outcome;
            var input = new CongregationAbsenceReturnDTO { Id = 5, ReturnDate = DateTime.UtcNow.Date };

            var result = await Service().RecordReturnAsync(CongregationType.Women, input);

            Assert.Equal(code, result.StatusCode);
            Assert.Equal(message, result.StatusMessage);
            Assert.Same(input, _repository.ReceivedArgument);
        }

        [Theory]
        [InlineData(1, ErrorCodes.Success, ErrorMessages.DeleteSuccess)]
        [InlineData(0, ErrorCodes.NotFound, ErrorMessages.NoRecordFound)]
        public async Task DeleteAsync_Outcome_MapsToItsCodeAndMessage(int outcome, int code, string message)
        {
            _repository.Outcome = outcome;

            var result = await Service().DeleteAsync(CongregationType.Men, 5);

            Assert.Equal(code, result.StatusCode);
            Assert.Equal(message, result.StatusMessage);
            Assert.Equal(5, _repository.ReceivedArgument);
        }

        [Fact]
        public void MapRefusal_Done_IsAnUnexpectedOutcome()
        {
            Assert.Equal((ErrorCodes.InternalServerError, ErrorMessages.SaveFailed), CongregationAbsenceService.MapRefusal(CongregationAbsenceOutcome.Done));
        }

        /// <summary>The read-only switch (RC8, RC20): every write of a presence managed in the portal answers 409 with the catalog message and never reaches the repository.</summary>
        /// <param name="method">The write method.</param>
        /// <returns>A task.</returns>
        [Theory]
        [InlineData("AddAsync")]
        [InlineData("UpdateAsync")]
        [InlineData("RecordReturnAsync")]
        [InlineData("DeleteAsync")]
        public async Task Write_PortalManaged_ReturnsConflictWithoutRepositoryCall(string method)
        {
            _guard.Managed = true;
            var service = Service();
            var (result, kind, id) = method switch
            {
                "AddAsync" => (await service.AddAsync(CongregationType.Men, new CongregationAbsenceDTO { MemberId = 5 }), CongregationPortalItemKind.Member, 5),
                "UpdateAsync" => (await service.UpdateAsync(CongregationType.Men, new CongregationAbsenceUpdateDTO { Id = 4 }), CongregationPortalItemKind.Absence, 4),
                "RecordReturnAsync" => (await service.RecordReturnAsync(CongregationType.Men, new CongregationAbsenceReturnDTO { Id = 4 }), CongregationPortalItemKind.Absence, 4),
                "DeleteAsync" => (await service.DeleteAsync(CongregationType.Men, 4), CongregationPortalItemKind.Absence, 4),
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
