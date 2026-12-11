namespace CatholicConnect.DPCommon.Application.Tests.Services.Institution
{
    /// <summary>
    /// Tests for <see cref="InstitutionService"/>: every outcome of the reads and writes with its exact status code and message, the refusal of a request without a user
    /// or without a diocese and a congregation, the acceptance of a congregation-only user (phase IN1), and the exception path.
    /// </summary>
    public class InstitutionServiceTests
    {
        private readonly FakeInstitutionRepository _repository = new();
        private readonly FakeInstitutionInvitationService _invitation = new();

        private InstitutionService Service(UserContextData? user = null)
        {
            return new InstitutionService(_repository, _invitation, user ?? TestUsers.SignedIn(), NullLogger<InstitutionService>.Instance);
        }

        /// <summary>Gets the users the service must refuse: no user, and a user with neither a diocese nor a congregation.</summary>
        public static TheoryData<int, int> RefusedUsers { get; } = new() { { 0, 1 }, { 7, 0 } };

        private static async Task<ResultArgs[]> CallEveryMethodAsync(InstitutionService service)
        {
            return
            [
                await service.GetListAsync(new InstitutionQueryDTO()),
                await service.GetByIdAsync(4),
                await service.GetOptionsAsync(),
                await service.GetSimilarAsync(new InstitutionSimilarQueryDTO { Name = "St Mary" }),
                await service.GetAdministratorsAsync(4),
                await service.AddAsync(new InstitutionDTO { Name = "St Mary School", InstitutionTypeId = 1, SponsorKind = 1 }),
                await service.UpdateAsync(new InstitutionUpdateDTO { Id = 4, Name = "St Mary School", InstitutionTypeId = 1, SponsorKind = 1 }),
                await service.CloseAsync(new InstitutionCloseDTO { Id = 4 }),
                await service.ReopenAsync(4),
                await service.DeleteAsync(4)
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
        public async Task EveryMethod_CongregationOnlyUser_IsAcceptedAndReadsData()
        {
            var results = await CallEveryMethodAsync(Service(new UserContextData { UserId = 7, DioceseId = 0, CongregationId = 3 }));

            Assert.All(results, result => Assert.NotEqual(ErrorCodes.UnAuthorized, result.StatusCode));
            Assert.Equal(results.Length, _repository.Calls);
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
            await Assert.ThrowsAsync<ArgumentNullException>(() => Service().GetListAsync(null!));
            await Assert.ThrowsAsync<ArgumentNullException>(() => Service().GetSimilarAsync(null!));
            await Assert.ThrowsAsync<ArgumentNullException>(() => Service().AddAsync(null!));
            await Assert.ThrowsAsync<ArgumentNullException>(() => Service().UpdateAsync(null!));
            await Assert.ThrowsAsync<ArgumentNullException>(() => Service().CloseAsync(null!));
        }

        [Fact]
        public async Task Reads_ReturnSuccessWithTheRepositoryData()
        {
            _repository.Page = new PagedResult<InstitutionListResult> { Items = [new InstitutionListResult { Id = 2 }], TotalCount = 1 };
            var query = new InstitutionQueryDTO { SponsorKind = 1 };

            var list = await Service().GetListAsync(query);
            Assert.Same(query, _repository.ReceivedArgument);
            var options = await Service().GetOptionsAsync();
            var similar = await Service().GetSimilarAsync(new InstitutionSimilarQueryDTO { Name = "St Mary" });
            var administrators = await Service().GetAdministratorsAsync(4);

            ResultArgs[] results = [list, options, similar, administrators];
            Assert.All(results, result => Assert.Equal(ErrorCodes.Success, result.StatusCode));
            Assert.All(results, result => Assert.Equal(ErrorMessages.DataRetrievedSuccessfully, result.StatusMessage));
            Assert.Same(_repository.Page, list.ResultData);
            Assert.Same(_repository.Options, options.ResultData);
            Assert.Same(_repository.Similar, similar.ResultData);
            Assert.Same(_repository.Administrators, administrators.ResultData);
        }

        [Fact]
        public async Task GetByIdAsync_Found_ReturnsSuccess_NotFound_Returns404()
        {
            var detail = new InstitutionDetailResult { Id = 4 };
            _repository.Detail = detail;
            var found = await Service().GetByIdAsync(4);
            _repository.Detail = null;
            var missing = await Service().GetByIdAsync(5);

            Assert.Equal(ErrorCodes.Success, found.StatusCode);
            Assert.Same(detail, found.ResultData);
            Assert.Equal(ErrorCodes.NotFound, missing.StatusCode);
            Assert.Equal(ErrorMessages.NoRecordFound, missing.StatusMessage);
        }

        [Fact]
        public async Task AddAsync_NewId_ReturnsCreatedWithTheId()
        {
            _repository.Outcome = 12;

            var result = await Service().AddAsync(new InstitutionDTO());

            Assert.Equal(ErrorCodes.Created, result.StatusCode);
            Assert.Equal(ErrorMessages.SavedSuccessfully, result.StatusMessage);
            Assert.Equal(12, result.ResultData);
            Assert.Empty(_invitation.InvitedInstitutions);
        }

        [Fact]
        public async Task AddAsync_NewIdWithAnAdmin_InvitesTheAdminOfTheNewInstitution()
        {
            _repository.Outcome = 12;

            var result = await Service().AddAsync(new InstitutionDTO { AdminFirstName = "Ada", AdminLastName = "Lee", AdminEmail = "ada@example.org" });

            Assert.Equal(ErrorCodes.Created, result.StatusCode);
            Assert.Equal(12, Assert.Single(_invitation.InvitedInstitutions));
        }

        [Fact]
        public async Task AddAsync_InvitationFails_StillAnswersSavedSuccessfully()
        {
            _repository.Outcome = 12;
            _invitation.Outcome = InstitutionInvitationOutcome.Failed;

            var result = await Service().AddAsync(new InstitutionDTO { AdminEmail = "ada@example.org" });

            Assert.Equal(ErrorCodes.Created, result.StatusCode);
            Assert.Equal(ErrorMessages.SavedSuccessfully, result.StatusMessage);
        }

        [Fact]
        public async Task AddAsync_Refused_DoesNotInvite()
        {
            _repository.Outcome = (int)InstitutionOutcome.NameExists;

            await Service().AddAsync(new InstitutionDTO { AdminEmail = "ada@example.org" });

            Assert.Empty(_invitation.InvitedInstitutions);
        }

        [Theory]
        [InlineData(InstitutionOutcome.NotOwned, ErrorCodes.UnprocessableEntity, DPCommonMessages.InstitutionOwnerInvalid)]
        [InlineData(InstitutionOutcome.NameExists, ErrorCodes.Conflict, DPCommonMessages.InstitutionNameExists)]
        [InlineData(InstitutionOutcome.TypeInvalid, ErrorCodes.UnprocessableEntity, DPCommonMessages.InstitutionTypeInvalid)]
        [InlineData(InstitutionOutcome.ParishInvalid, ErrorCodes.UnprocessableEntity, DPCommonMessages.InstitutionParishInvalid)]
        [InlineData(InstitutionOutcome.RecognitionMissing, ErrorCodes.BadRequest, DPCommonMessages.InstitutionRecognitionRequired)]
        [InlineData(InstitutionOutcome.AdminNameMissing, ErrorCodes.BadRequest, DPCommonMessages.InstitutionAdminNameRequired)]
        [InlineData(InstitutionOutcome.CongregationNotPresent, ErrorCodes.UnprocessableEntity, DPCommonMessages.InstitutionCongregationNotPresent)]
        public async Task AddAsync_Refusal_MapsToItsStatusAndMessage(InstitutionOutcome outcome, int statusCode, string message)
        {
            _repository.Outcome = (int)outcome;

            var result = await Service().AddAsync(new InstitutionDTO());

            Assert.Equal(statusCode, result.StatusCode);
            Assert.Equal(message, result.StatusMessage);
        }

        [Theory]
        [InlineData(InstitutionOutcome.Done, ErrorCodes.Success, ErrorMessages.UpdatedSuccessfully)]
        [InlineData(InstitutionOutcome.NotFound, ErrorCodes.NotFound, ErrorMessages.NoRecordFound)]
        [InlineData(InstitutionOutcome.NotOwned, ErrorCodes.Forbidden, DPCommonMessages.InstitutionNotOwned)]
        [InlineData(InstitutionOutcome.DatesInvalid, ErrorCodes.BadRequest, DPCommonMessages.InstitutionClosedBeforeEstablished)]
        [InlineData(InstitutionOutcome.NameExists, ErrorCodes.Conflict, DPCommonMessages.InstitutionNameExists)]
        [InlineData(InstitutionOutcome.CongregationNotPresent, ErrorCodes.UnprocessableEntity, DPCommonMessages.InstitutionCongregationNotPresent)]
        public async Task UpdateAsync_Outcome_MapsToItsStatusAndMessage(InstitutionOutcome outcome, int statusCode, string message)
        {
            _repository.Outcome = (int)outcome;

            var result = await Service().UpdateAsync(new InstitutionUpdateDTO { Id = 4 });

            Assert.Equal(statusCode, result.StatusCode);
            Assert.Equal(message, result.StatusMessage);
        }

        [Theory]
        [InlineData(InstitutionOutcome.Done, ErrorCodes.Success, DPCommonMessages.InstitutionClosed)]
        [InlineData(InstitutionOutcome.CloseStateInvalid, ErrorCodes.Conflict, DPCommonMessages.InstitutionAlreadyClosed)]
        [InlineData(InstitutionOutcome.DatesInvalid, ErrorCodes.BadRequest, DPCommonMessages.InstitutionClosedBeforeEstablished)]
        [InlineData(InstitutionOutcome.NotOwned, ErrorCodes.Forbidden, DPCommonMessages.InstitutionNotOwned)]
        public async Task CloseAsync_Outcome_MapsToItsStatusAndMessage(InstitutionOutcome outcome, int statusCode, string message)
        {
            _repository.Outcome = (int)outcome;

            var result = await Service().CloseAsync(new InstitutionCloseDTO { Id = 4 });

            Assert.Equal(statusCode, result.StatusCode);
            Assert.Equal(message, result.StatusMessage);
        }

        [Theory]
        [InlineData(InstitutionOutcome.Done, ErrorCodes.Success, DPCommonMessages.InstitutionReopened)]
        [InlineData(InstitutionOutcome.CloseStateInvalid, ErrorCodes.Conflict, DPCommonMessages.InstitutionNotClosed)]
        [InlineData(InstitutionOutcome.NotFound, ErrorCodes.NotFound, ErrorMessages.NoRecordFound)]
        public async Task ReopenAsync_Outcome_MapsToItsStatusAndMessage(InstitutionOutcome outcome, int statusCode, string message)
        {
            _repository.Outcome = (int)outcome;

            var result = await Service().ReopenAsync(4);

            Assert.Equal(statusCode, result.StatusCode);
            Assert.Equal(message, result.StatusMessage);
        }

        [Theory]
        [InlineData(InstitutionOutcome.Done, ErrorCodes.Success, ErrorMessages.DeleteSuccess)]
        [InlineData(InstitutionOutcome.HasStaff, ErrorCodes.Conflict, DPCommonMessages.InstitutionHasStaff)]
        [InlineData(InstitutionOutcome.NotOwned, ErrorCodes.Forbidden, DPCommonMessages.InstitutionNotOwned)]
        [InlineData(InstitutionOutcome.NotFound, ErrorCodes.NotFound, ErrorMessages.NoRecordFound)]
        public async Task DeleteAsync_Outcome_MapsToItsStatusAndMessage(InstitutionOutcome outcome, int statusCode, string message)
        {
            _repository.Outcome = (int)outcome;

            var result = await Service().DeleteAsync(4);

            Assert.Equal(statusCode, result.StatusCode);
            Assert.Equal(message, result.StatusMessage);
        }
    }
}
