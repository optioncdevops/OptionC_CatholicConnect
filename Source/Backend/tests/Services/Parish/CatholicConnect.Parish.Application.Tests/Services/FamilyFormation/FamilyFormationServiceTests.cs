namespace CatholicConnect.Parish.Application.Tests.Services.FamilyFormation
{
    /// <summary>
    /// Tests for <see cref="FamilyFormationService"/>: every read and write outcome with its exact status code and message, the unauthenticated and Member
    /// refusals (staff only, F23), and the exception path.
    /// </summary>
    public class FamilyFormationServiceTests
    {
        private readonly FakeFamilyFormationRepository _repository = new();
        private readonly RecordingLogger<FamilyFormationService> _logger = new();

        private FamilyFormationService Service(UserContextData? user = null)
        {
            return new FamilyFormationService(_repository, user ?? TestUsers.SignedIn(), _logger);
        }

        private static UserContextData Member()
        {
            return new UserContextData { UserId = 9, DioceseId = 1, ParishId = 12, RoleId = ParishRoleIds.Member };
        }

        [Fact]
        public async Task GetRequestsAsync_Staff_ReturnsSuccessAndPassesTheQuery()
        {
            var query = new FamilyFormationQueryDTO { Box = FamilyFormationBox.All };

            var result = await Service().GetRequestsAsync(query);

            Assert.Equal(ErrorCodes.Success, result.StatusCode);
            Assert.Equal(ErrorMessages.DataRetrievedSuccessfully, result.StatusMessage);
            Assert.Same(_repository.Requests, result.ResultData);
            Assert.Same(query, _repository.ReceivedArgument);
        }

        [Fact]
        public async Task Pickers_Staff_ReturnTheirPages()
        {
            var query = new FamilyFormationPickerQueryDTO { PageNumber = 1, PageSize = 20 };

            var candidates = await Service().GetCandidatesAsync(query);
            var parishes = await Service().GetParishesAsync(query);
            var households = await Service().GetHouseholdsAsync(query);
            var options = await Service().GetOptionsAsync();
            var formations = await Service().GetFamilyFormationsAsync(3);

            Assert.Same(_repository.Candidates, candidates.ResultData);
            Assert.Same(_repository.Parishes, parishes.ResultData);
            Assert.Same(_repository.Households, households.ResultData);
            Assert.Same(_repository.Options, options.ResultData);
            Assert.Same(_repository.Formations, formations.ResultData);
            Assert.Equal(3, _repository.ReceivedArgument);
            Assert.All([candidates, parishes, households, options, formations], result => Assert.Equal(ErrorCodes.Success, result.StatusCode));
            Assert.All([candidates, parishes, households, options, formations], result => Assert.Equal(ErrorMessages.DataRetrievedSuccessfully, result.StatusMessage));
        }

        [Fact]
        public async Task GetRequestAsync_FoundOrMissing_ReturnsTheDetailsOrNotFound()
        {
            var missing = await Service().GetRequestAsync(7);
            _repository.Detail = new FamilyFormationDetailResult();
            var found = await Service().GetRequestAsync(7);

            Assert.Equal(ErrorCodes.NotFound, missing.StatusCode);
            Assert.Equal(ErrorMessages.NoRecordFound, missing.StatusMessage);
            Assert.Equal(ErrorCodes.Success, found.StatusCode);
            Assert.Same(_repository.Detail, found.ResultData);
        }

        [Fact]
        public async Task GetPartnerAsync_FoundOrMissing_ReturnsTheMemberOrTheCatalogMessage()
        {
            var query = new FamilyFormationPartnerQueryDTO { ParishId = 4, MemberCode = "M-9", DateOfBirth = new DateTime(1990, 1, 1) };

            var missing = await Service().GetPartnerAsync(query);
            _repository.Partner = new FamilyFormationPartnerResult { Id = 8 };
            var found = await Service().GetPartnerAsync(query);

            Assert.Equal(ErrorCodes.NotFound, missing.StatusCode);
            Assert.Equal(ParishMessages.FamilyFormationPartnerNotFound, missing.StatusMessage);
            Assert.Equal(ErrorCodes.Success, found.StatusCode);
            Assert.Same(_repository.Partner, found.ResultData);
            Assert.Same(query, _repository.ReceivedArgument);
        }

        [Fact]
        public async Task Everything_Member_ReturnsForbiddenWithoutCallingTheRepository()
        {
            var query = new FamilyFormationPickerQueryDTO();
            ResultArgs[] results =
            [
                await Service(Member()).GetRequestsAsync(new FamilyFormationQueryDTO()),
                await Service(Member()).GetRequestAsync(1),
                await Service(Member()).GetCandidatesAsync(query),
                await Service(Member()).GetPartnerAsync(new FamilyFormationPartnerQueryDTO()),
                await Service(Member()).GetParishesAsync(query),
                await Service(Member()).GetHouseholdsAsync(query),
                await Service(Member()).GetFamilyFormationsAsync(3),
                await Service(Member()).GetOptionsAsync(),
                await Service(Member()).AddRequestAsync(new FamilyFormationDTO()),
                await Service(Member()).CancelRequestAsync(new FamilyFormationItemDTO { Id = 1 }),
                await Service(Member()).ApproveRequestAsync(new FamilyFormationApprovalDTO { Id = 1 }),
                await Service(Member()).RejectRequestAsync(new FamilyFormationRejectDTO { Id = 1, Note = "x" })
            ];

            Assert.All(results, result => Assert.Equal(ErrorCodes.Forbidden, result.StatusCode));
            Assert.Equal(0, _repository.Calls);
        }

        [Fact]
        public async Task Everything_NoUser_ReturnsUnAuthorized()
        {
            var a = await Service(TestUsers.Anonymous()).GetRequestsAsync(new FamilyFormationQueryDTO());
            var b = await Service(TestUsers.Anonymous()).GetPartnerAsync(new FamilyFormationPartnerQueryDTO());
            var c = await Service(TestUsers.Anonymous()).AddRequestAsync(new FamilyFormationDTO());
            var d = await Service(TestUsers.Anonymous()).ApproveRequestAsync(new FamilyFormationApprovalDTO());

            Assert.All([a, b, c, d], result => Assert.Equal(ErrorCodes.UnAuthorized, result.StatusCode));
            Assert.Equal(0, _repository.Calls);
        }

        [Theory]
        [InlineData(FamilyFormationSaveStatus.Done, ErrorCodes.Created, ErrorMessages.SavedSuccessfully)]
        [InlineData(FamilyFormationSaveStatus.MemberInvalid, ErrorCodes.UnprocessableEntity, ParishMessages.FamilyFormationMemberInvalid)]
        [InlineData(FamilyFormationSaveStatus.SameMember, ErrorCodes.UnprocessableEntity, ParishMessages.FamilyFormationSameMember)]
        [InlineData(FamilyFormationSaveStatus.SameFamily, ErrorCodes.UnprocessableEntity, ParishMessages.FamilyFormationSameFamily)]
        [InlineData(FamilyFormationSaveStatus.RelationshipInvalid, ErrorCodes.UnprocessableEntity, ParishMessages.FamilyFormationRelationshipInvalid)]
        [InlineData(FamilyFormationSaveStatus.DestinationInvalid, ErrorCodes.UnprocessableEntity, ParishMessages.FamilyFormationDestinationInvalid)]
        [InlineData(FamilyFormationSaveStatus.AlreadyActive, ErrorCodes.Conflict, ParishMessages.FamilyFormationAlreadyActive)]
        [InlineData(FamilyFormationSaveStatus.NotAllowed, ErrorCodes.Forbidden, ErrorMessages.Forbidden)]
        [InlineData(FamilyFormationSaveStatus.HeadMustChange, ErrorCodes.InternalServerError, ErrorMessages.SaveFailed)]
        public async Task AddRequestAsync_Outcome_ReturnsTheStatusAndMessage(FamilyFormationSaveStatus status, int code, string message)
        {
            _repository.Outcome = new FamilyFormationSaveResult { Result = (int)status, Id = 5 };
            var input = new FamilyFormationDTO { FirstMemberId = 1, SecondMemberId = 2 };

            var result = await Service().AddRequestAsync(input);

            Assert.Equal(code, result.StatusCode);
            Assert.Equal(message, result.StatusMessage);
            Assert.Equal(status == FamilyFormationSaveStatus.Done ? 5 : null, result.ResultData);
            Assert.Same(input, _repository.ReceivedArgument);
        }

        [Theory]
        [InlineData(FamilyFormationSaveStatus.Done, ErrorCodes.Success, ErrorMessages.UpdatedSuccessfully)]
        [InlineData(FamilyFormationSaveStatus.NotFound, ErrorCodes.NotFound, ErrorMessages.NoRecordFound)]
        [InlineData(FamilyFormationSaveStatus.NotInState, ErrorCodes.Conflict, ParishMessages.FamilyFormationNotInState)]
        [InlineData(FamilyFormationSaveStatus.NotAllowed, ErrorCodes.Forbidden, ErrorMessages.Forbidden)]
        [InlineData(FamilyFormationSaveStatus.MemberInvalid, ErrorCodes.InternalServerError, ErrorMessages.SaveFailed)]
        public async Task CancelAndReject_Outcome_ReturnTheStatusAndMessage(FamilyFormationSaveStatus status, int code, string message)
        {
            _repository.Outcome = new FamilyFormationSaveResult { Result = (int)status, Id = 5 };

            var cancel = await Service().CancelRequestAsync(new FamilyFormationItemDTO { Id = 5 });
            Assert.Equal(5, _repository.ReceivedArgument);
            var reject = await Service().RejectRequestAsync(new FamilyFormationRejectDTO { Id = 5, Note = "No." });

            Assert.All([cancel, reject], result => Assert.Equal(code, result.StatusCode));
            Assert.All([cancel, reject], result => Assert.Equal(message, result.StatusMessage));
        }

        [Theory]
        [InlineData(FamilyFormationSaveStatus.Done, ErrorCodes.Success, ErrorMessages.UpdatedSuccessfully)]
        [InlineData(FamilyFormationSaveStatus.NotFound, ErrorCodes.NotFound, ErrorMessages.NoRecordFound)]
        [InlineData(FamilyFormationSaveStatus.NotInState, ErrorCodes.Conflict, ParishMessages.FamilyFormationNotInState)]
        [InlineData(FamilyFormationSaveStatus.MemberInvalid, ErrorCodes.UnprocessableEntity, ParishMessages.FamilyFormationMemberInvalid)]
        [InlineData(FamilyFormationSaveStatus.AlreadyActive, ErrorCodes.Conflict, ParishMessages.FamilyFormationAlreadyActive)]
        [InlineData(FamilyFormationSaveStatus.HeadMustChange, ErrorCodes.Conflict, ParishMessages.FamilyFormationHeadMustChange)]
        [InlineData(FamilyFormationSaveStatus.StaffAccountLinked, ErrorCodes.Conflict, ParishMessages.FamilyFormationStaffAccount)]
        [InlineData(FamilyFormationSaveStatus.MemberCodeExists, ErrorCodes.Conflict, ParishMessages.TransferMemberCodeExists)]
        [InlineData(FamilyFormationSaveStatus.FamilyCodeExists, ErrorCodes.Conflict, ParishMessages.TransferCodeExists)]
        [InlineData(FamilyFormationSaveStatus.FamilyCodeRequired, ErrorCodes.UnprocessableEntity, ParishMessages.FamilyFormationFamilyCodeRequired)]
        [InlineData(FamilyFormationSaveStatus.DestinationInvalid, ErrorCodes.UnprocessableEntity, ParishMessages.FamilyFormationDestinationInvalid)]
        [InlineData(FamilyFormationSaveStatus.SameFamily, ErrorCodes.InternalServerError, ErrorMessages.SaveFailed)]
        public async Task ApproveRequestAsync_Outcome_ReturnsTheStatusAndMessage(FamilyFormationSaveStatus status, int code, string message)
        {
            _repository.Outcome = new FamilyFormationSaveResult { Result = (int)status, Id = 5 };
            var input = new FamilyFormationApprovalDTO { Id = 5, Note = "Welcome.", HouseholdId = 2 };

            var result = await Service().ApproveRequestAsync(input);

            Assert.Equal(code, result.StatusCode);
            Assert.Equal(message, result.StatusMessage);
            Assert.Same(input, _repository.ReceivedArgument);
        }

        [Fact]
        public async Task Calls_RepositoryThrows_ReturnInternalServerErrorAndLog()
        {
            _repository.Throws = true;

            var a = await Service().GetRequestsAsync(new FamilyFormationQueryDTO());
            var b = await Service().AddRequestAsync(new FamilyFormationDTO());
            var c = await Service().CancelRequestAsync(new FamilyFormationItemDTO());
            var d = await Service().ApproveRequestAsync(new FamilyFormationApprovalDTO());
            var e = await Service().RejectRequestAsync(new FamilyFormationRejectDTO());

            Assert.All([a, b, c, d, e], result => Assert.Equal(ErrorCodes.InternalServerError, result.StatusCode));
            Assert.Single(_logger.Entries, entry => entry.Template == ParishLogMessages.GetFamilyFormationsFailed);
            Assert.Single(_logger.Entries, entry => entry.Template == ParishLogMessages.SaveFamilyFormationFailed);
            Assert.Single(_logger.Entries, entry => entry.Template == ParishLogMessages.CancelFamilyFormationFailed);
            Assert.Equal(2, _logger.Entries.Count(entry => entry.Template == ParishLogMessages.DecideFamilyFormationFailed));
        }

        [Fact]
        public async Task Reads_RepositoryThrows_ReturnInternalServerErrorAndLogTheirTemplates()
        {
            _repository.Throws = true;
            var query = new FamilyFormationPickerQueryDTO();

            ResultArgs[] results =
            [
                await Service().GetRequestAsync(1),
                await Service().GetCandidatesAsync(query),
                await Service().GetPartnerAsync(new FamilyFormationPartnerQueryDTO()),
                await Service().GetParishesAsync(query),
                await Service().GetHouseholdsAsync(query),
                await Service().GetFamilyFormationsAsync(3),
                await Service().GetOptionsAsync()
            ];

            Assert.All(results, result => Assert.Equal(ErrorCodes.InternalServerError, result.StatusCode));
            Assert.All(results, result => Assert.Equal(ErrorMessages.InternalServerError, result.StatusMessage));
            string[] templates = [ParishLogMessages.GetFamilyFormationFailed, ParishLogMessages.GetFamilyFormationCandidatesFailed, ParishLogMessages.GetFamilyFormationPartnerFailed,
                ParishLogMessages.GetFamilyFormationParishesFailed, ParishLogMessages.GetFamilyFormationHouseholdsFailed, ParishLogMessages.GetFamilyFormationHistoryFailed,
                ParishLogMessages.GetFamilyFormationOptionsFailed];
            Assert.All(templates, template => Assert.Single(_logger.Entries, entry => entry.Template == template));
        }
    }
}
