namespace CatholicConnect.Congregation.Application.Tests.Services
{
    /// <summary>
    /// Tests for the RC7 portal screen services (<see cref="HouseService"/>, <see cref="MemberService"/>, <see cref="FormationService"/>,
    /// <see cref="AssignmentService"/>, <see cref="AbsenceService"/>, <see cref="ParishService"/>): a request without a congregation
    /// account (anonymous or staff) is refused before any call, a failure answers 500, every outcome of the procedures has its status and catalog message, the gets answer 404
    /// outside the scope, and the approval messages of RC19.
    /// </summary>
    public class ScreenServicesTests
    {
        private readonly FakePortalScreenRepository _repository = new();

        private static UserContextData Provincial()
        {
            return new UserContextData { UserId = 40, CongregationId = 9, ProvinceId = 5, PortalRole = (int)CongregationPortalRole.Provincial };
        }

        private static UserContextData Staff()
        {
            return new UserContextData { UserId = 7, DioceseId = 3, RoleId = 1 };
        }

        private List<Func<Task<ResultArgs>>> EveryCall(UserContextData user)
        {
            var houses = new HouseService(_repository, user, NullLogger<HouseService>.Instance);
            var members = new MemberService(_repository, user, NullLogger<MemberService>.Instance);
            var formation = new FormationService(_repository, user, NullLogger<FormationService>.Instance);
            var assignments = new AssignmentService(_repository, user, NullLogger<AssignmentService>.Instance);
            var absences = new AbsenceService(_repository, user, NullLogger<AbsenceService>.Instance);
            var parishes = new ParishService(_repository, user, NullLogger<ParishService>.Instance);
            return
            [
                () => houses.GetHouseListAsync(new HouseQueryDTO()), () => houses.GetHouseByIdAsync(1), () => houses.AddHouseAsync(new CongregationHouseDTO()),
                () => houses.UpdateHouseAsync(new CongregationHouseUpdateDTO()), () => houses.DeleteHouseAsync(1),
                () => members.GetMemberListAsync(new MemberQueryDTO()), () => members.GetMemberByIdAsync(1), () => members.GetTransferHistoryAsync(1),
                () => members.AddMemberAsync(new MemberDTO()), () => members.UpdateMemberAsync(new MemberUpdateDTO()), () => members.TransferMemberAsync(new MemberTransferDTO()),
                () => members.DeleteMemberAsync(1),
                () => formation.GetFormationListAsync(new FormationQueryDTO()), () => formation.GetMemberFormationAsync(1), formation.GetStageOptionsAsync,
                () => formation.SaveMemberFormationAsync(new FormationRowDTO()), () => formation.DeleteMemberFormationAsync(1),
                () => assignments.GetAssignmentListAsync(new AssignmentQueryDTO()), () => assignments.GetAssignmentByIdAsync(1),
                () => assignments.GetTargetOptionsAsync(new CongregationAssignmentTargetQueryDTO()), () => assignments.GetJobRoleOptionsAsync(new CongregationAssignmentJobRoleQueryDTO()),
                () => assignments.AddAssignmentAsync(new CongregationAssignmentDTO()),
                () => assignments.UpdateAssignmentAsync(new CongregationAssignmentUpdateDTO()), () => assignments.EndAssignmentAsync(new CongregationAssignmentEndDTO()),
                () => assignments.DeleteAssignmentAsync(1),
                () => absences.GetAbsenceListAsync(new AbsenceQueryDTO()), () => absences.GetAbsenceByIdAsync(1), () => absences.GetAbsenceOptionsAsync(new AbsenceOptionQueryDTO()),
                () => absences.AddAbsenceAsync(new CongregationAbsenceDTO()), () => absences.UpdateAbsenceAsync(new CongregationAbsenceUpdateDTO()),
                () => absences.RecordReturnAsync(new CongregationAbsenceReturnDTO()), () => absences.DeleteAbsenceAsync(1),
                () => parishes.GetParishListAsync(new ParishQueryDTO()), () => parishes.ProposeParishAsync(new ParishProposeDTO())
            ];
        }

        [Fact]
        public async Task EveryAction_StaffOrAnonymous_Answers401WithoutACall()
        {
            foreach (var user in new[] { Staff(), new UserContextData() })
            {
                foreach (var call in EveryCall(user))
                {
                    var result = await call();
                    Assert.Equal(ErrorCodes.UnAuthorized, result.StatusCode);
                    Assert.Equal(ErrorMessages.UnAuthorized, result.StatusMessage);
                }
            }

            Assert.Empty(_repository.Calls);
        }

        [Fact]
        public async Task EveryAction_RepositoryThrows_Answers500()
        {
            _repository.Throws = true;
            var calls = EveryCall(Provincial());

            foreach (var call in calls)
            {
                var result = await call();
                Assert.Equal(ErrorCodes.InternalServerError, result.StatusCode);
                Assert.Equal(ErrorMessages.InternalServerError, result.StatusMessage);
            }

            Assert.Equal(calls.Count, _repository.Calls.Count);
        }

        [Fact]
        public async Task EveryAction_Provincial_CallsTheRepositoryOnce()
        {
            var calls = EveryCall(Provincial());

            foreach (var call in calls)
            {
                await call();
            }

            Assert.Equal(calls.Count, _repository.Calls.Count);
            Assert.Equal(calls.Count, _repository.Calls.Distinct().Count());
        }

        [Fact]
        public async Task Gets_OutsideTheScope_Answer404()
        {
            var user = Provincial();
            ResultArgs[] results =
            [
                await new HouseService(_repository, user, NullLogger<HouseService>.Instance).GetHouseByIdAsync(1),
                await new MemberService(_repository, user, NullLogger<MemberService>.Instance).GetMemberByIdAsync(1),
                await new FormationService(_repository, user, NullLogger<FormationService>.Instance).GetMemberFormationAsync(1),
                await new AssignmentService(_repository, user, NullLogger<AssignmentService>.Instance).GetAssignmentByIdAsync(1),
                await new AbsenceService(_repository, user, NullLogger<AbsenceService>.Instance).GetAbsenceByIdAsync(1)
            ];

            Assert.All(results, result =>
            {
                Assert.Equal(ErrorCodes.NotFound, result.StatusCode);
                Assert.Equal(ErrorMessages.NoRecordFound, result.StatusMessage);
            });
        }

        [Fact]
        public async Task GetMember_InScope_AnswersIt()
        {
            _repository.Found = new MemberResult { Id = 3, DioceseName = "Diocese One" };

            var result = await new MemberService(_repository, Provincial(), NullLogger<MemberService>.Instance).GetMemberByIdAsync(3);

            Assert.Equal(ErrorCodes.Success, result.StatusCode);
            Assert.Equal(ErrorMessages.DataRetrievedSuccessfully, result.StatusMessage);
            Assert.Same(_repository.Found, result.ResultData);
        }

        [Fact]
        public async Task Lists_Provincial_AnswerTheirPages()
        {
            var user = Provincial();
            var houses = await new HouseService(_repository, user, NullLogger<HouseService>.Instance).GetHouseListAsync(new HouseQueryDTO());
            var assignments = await new AssignmentService(_repository, user, NullLogger<AssignmentService>.Instance).GetAssignmentListAsync(new AssignmentQueryDTO { ApprovalStatus = 1 });

            Assert.Equal(ErrorCodes.Success, houses.StatusCode);
            Assert.IsType<PagedResult<HouseListResult>>(houses.ResultData);
            Assert.IsType<PagedResult<AssignmentResult>>(assignments.ResultData);
            Assert.Equal((byte)1, Assert.IsType<AssignmentQueryDTO>(_repository.LastArgument).ApprovalStatus);
        }

        [Fact]
        public async Task Saves_NewId_AnswerCreatedWithTheId()
        {
            _repository.Outcome = 77;
            var user = Provincial();
            ResultArgs[] results =
            [
                await new HouseService(_repository, user, NullLogger<HouseService>.Instance).AddHouseAsync(new CongregationHouseDTO()),
                await new MemberService(_repository, user, NullLogger<MemberService>.Instance).AddMemberAsync(new MemberDTO()),
                await new AbsenceService(_repository, user, NullLogger<AbsenceService>.Instance).AddAbsenceAsync(new CongregationAbsenceDTO()),
                await new FormationService(_repository, user, NullLogger<FormationService>.Instance).SaveMemberFormationAsync(new FormationRowDTO())
            ];

            Assert.All(results, result =>
            {
                Assert.Equal(ErrorCodes.Created, result.StatusCode);
                Assert.Equal(ErrorMessages.SavedSuccessfully, result.StatusMessage);
                Assert.Equal(77, result.ResultData);
            });
        }

        [Theory]
        [InlineData((byte)CongregationAssignmentKind.Residence, ErrorMessages.SavedSuccessfully)]
        [InlineData((byte)CongregationAssignmentKind.Institution, ErrorMessages.SavedSuccessfully)]
        [InlineData((byte)CongregationAssignmentKind.ParishMinistry, CongregationMessages.SavedPendingApproval)]
        [InlineData((byte)CongregationAssignmentKind.DiocesanInstitutionOrOffice, CongregationMessages.SavedPendingApproval)]
        [InlineData((byte)CongregationAssignmentKind.OtherExternal, ErrorMessages.SavedSuccessfully)]
        public async Task AddAssignment_KindsNeedingApproval_SayTheDioceseReviewsIt(byte kind, string message)
        {
            _repository.Outcome = 12;

            var result = await new AssignmentService(_repository, Provincial(), NullLogger<AssignmentService>.Instance).AddAssignmentAsync(new CongregationAssignmentDTO { AssignmentKind = kind });

            Assert.Equal(ErrorCodes.Created, result.StatusCode);
            Assert.Equal(message, result.StatusMessage);
            Assert.Equal(12, result.ResultData);
        }

        [Fact]
        public async Task AddAssignment_InstitutionSavedPending_SaysTheDioceseReviewsIt()
        {
            _repository.Outcome = 12;
            _repository.Found = new AssignmentResult { Id = 12, AssignmentKind = (byte)CongregationAssignmentKind.Institution, ApprovalStatus = (byte)CongregationApprovalStatus.Pending };

            var result = await new AssignmentService(_repository, Provincial(), NullLogger<AssignmentService>.Instance).AddAssignmentAsync(new CongregationAssignmentDTO { AssignmentKind = (byte)CongregationAssignmentKind.Institution, InstitutionId = 2, InstitutionJobRoleId = 11 });

            Assert.Equal(ErrorCodes.Created, result.StatusCode);
            Assert.Equal(CongregationMessages.SavedPendingApproval, result.StatusMessage);
            Assert.Contains("IAssignmentRepository.GetByIdAsync", _repository.Calls);
        }

        [Fact]
        public async Task GetJobRoleOptions_Provincial_ReturnsTheList()
        {
            var query = new CongregationAssignmentJobRoleQueryDTO { PresenceId = 3, InstitutionId = 2 };

            var result = await new AssignmentService(_repository, Provincial(), NullLogger<AssignmentService>.Instance).GetJobRoleOptionsAsync(query);

            Assert.Equal(ErrorCodes.Success, result.StatusCode);
            Assert.Equal(ErrorMessages.DataRetrievedSuccessfully, result.StatusMessage);
            Assert.Same(query, _repository.LastArgument);
        }

        [Theory]
        [InlineData((int)MemberOutcome.NotFound, ErrorCodes.NotFound, ErrorMessages.NoRecordFound)]
        [InlineData((int)MemberOutcome.KindInvalid, ErrorCodes.UnprocessableEntity, CongregationMessages.MemberKindInvalid)]
        [InlineData((int)MemberOutcome.DatesInvalid, ErrorCodes.BadRequest, DPCommonMessages.MemberDatesInvalid)]
        [InlineData((int)MemberOutcome.DioceseIncomplete, ErrorCodes.UnprocessableEntity, CongregationMessages.DioceseIncomplete)]
        [InlineData((int)MemberOutcome.EmailInvalid, ErrorCodes.Conflict, CongregationMessages.MemberEmailUsed)]
        [InlineData((int)MemberOutcome.Done, ErrorCodes.Success, ErrorMessages.UpdatedSuccessfully)]
        public async Task UpdateMember_EveryOutcome_HasItsStatus(int outcome, int status, string message)
        {
            _repository.Outcome = outcome;

            var result = await new MemberService(_repository, Provincial(), NullLogger<MemberService>.Instance).UpdateMemberAsync(new MemberUpdateDTO());

            Assert.Equal(status, result.StatusCode);
            Assert.Equal(message, result.StatusMessage);
        }

        [Theory]
        [InlineData((int)MemberOutcome.KindInvalid, ErrorCodes.UnprocessableEntity, CongregationMessages.MemberKindInvalid)]
        [InlineData((int)MemberOutcome.EmailInvalid, ErrorCodes.Conflict, CongregationMessages.MemberEmailUsed)]
        [InlineData((int)MemberOutcome.NotFound, ErrorCodes.NotFound, ErrorMessages.NoRecordFound)]
        public async Task AddMember_Refusal_HasNoIdAndItsStatus(int outcome, int status, string message)
        {
            _repository.Outcome = outcome;

            var result = await new MemberService(_repository, Provincial(), NullLogger<MemberService>.Instance).AddMemberAsync(new MemberDTO());

            Assert.Equal(status, result.StatusCode);
            Assert.Equal(message, result.StatusMessage);
            Assert.Null(result.ResultData);
        }

        [Theory]
        [InlineData((int)TransferOutcome.Done, ErrorCodes.Success, CongregationMessages.TransferredSuccessfully)]
        [InlineData((int)TransferOutcome.NotFound, ErrorCodes.NotFound, ErrorMessages.NoRecordFound)]
        [InlineData((int)TransferOutcome.TargetInvalid, ErrorCodes.UnprocessableEntity, CongregationMessages.TransferDioceseInvalid)]
        [InlineData((int)TransferOutcome.PastorNotMovable, ErrorCodes.UnprocessableEntity, CongregationMessages.TransferPastorNotMovable)]
        [InlineData((int)TransferOutcome.DateRequired, ErrorCodes.BadRequest, CongregationMessages.TransferDateRequired)]
        [InlineData((int)TransferOutcome.SamePresence, ErrorCodes.Conflict, CongregationMessages.TransferSamePresence)]
        public async Task TransferMember_EveryOutcome_HasItsStatus(int outcome, int status, string message)
        {
            _repository.Outcome = outcome;

            var result = await new MemberService(_repository, Provincial(), NullLogger<MemberService>.Instance).TransferMemberAsync(new MemberTransferDTO { Id = 3, PresenceId = 4 });

            Assert.Equal(status, result.StatusCode);
            Assert.Equal(message, result.StatusMessage);
        }

        [Theory]
        [InlineData((int)FormationOutcome.NotFound, ErrorCodes.NotFound, ErrorMessages.NoRecordFound)]
        [InlineData((int)FormationOutcome.PastorReadOnly, ErrorCodes.UnprocessableEntity, CongregationMessages.FormationPastorReadOnly)]
        [InlineData((int)FormationOutcome.StageInvalid, ErrorCodes.UnprocessableEntity, CongregationMessages.FormationStageInvalid)]
        [InlineData((int)FormationOutcome.DatesInvalid, ErrorCodes.BadRequest, DPCommonMessages.FormationDateOrder)]
        public async Task SaveMemberFormation_Refusal_HasItsStatus(int outcome, int status, string message)
        {
            _repository.Outcome = outcome;

            var result = await new FormationService(_repository, Provincial(), NullLogger<FormationService>.Instance).SaveMemberFormationAsync(new FormationRowDTO());

            Assert.Equal(status, result.StatusCode);
            Assert.Equal(message, result.StatusMessage);
        }

        [Fact]
        public async Task SaveMemberFormation_ExistingRow_AnswersUpdated()
        {
            _repository.Outcome = 8;

            var result = await new FormationService(_repository, Provincial(), NullLogger<FormationService>.Instance).SaveMemberFormationAsync(new FormationRowDTO { Id = 8 });

            Assert.Equal(ErrorCodes.Success, result.StatusCode);
            Assert.Equal(ErrorMessages.UpdatedSuccessfully, result.StatusMessage);
            Assert.Equal(8, result.ResultData);
        }

        [Theory]
        [InlineData((int)CongregationAssignmentOutcome.Done, ErrorCodes.Success, DPCommonMessages.AssignmentEnded)]
        [InlineData((int)CongregationAssignmentOutcome.DatesInvalid, ErrorCodes.BadRequest, DPCommonMessages.EndDateBeforeStart)]
        [InlineData((int)CongregationAssignmentOutcome.AlreadyEnded, ErrorCodes.Conflict, DPCommonMessages.AssignmentAlreadyEnded)]
        [InlineData((int)CongregationAssignmentOutcome.NotFound, ErrorCodes.NotFound, ErrorMessages.NoRecordFound)]
        public async Task EndAssignment_EveryOutcome_HasItsStatus(int outcome, int status, string message)
        {
            _repository.Outcome = outcome;

            var result = await new AssignmentService(_repository, Provincial(), NullLogger<AssignmentService>.Instance).EndAssignmentAsync(new CongregationAssignmentEndDTO { Id = 2 });

            Assert.Equal(status, result.StatusCode);
            Assert.Equal(message, result.StatusMessage);
        }

        [Fact]
        public async Task DioceseRefusals_AreMappedLikeTheDiocesePages()
        {
            var user = Provincial();
            _repository.Outcome = (int)CongregationHouseOutcome.InUse;
            var house = await new HouseService(_repository, user, NullLogger<HouseService>.Instance).DeleteHouseAsync(1);
            _repository.Outcome = (int)CongregationAbsenceOutcome.Overlaps;
            var absence = await new AbsenceService(_repository, user, NullLogger<AbsenceService>.Instance).UpdateAbsenceAsync(new CongregationAbsenceUpdateDTO());
            _repository.Outcome = (int)CongregationAssignmentOutcome.ResidenceExists;
            var assignment = await new AssignmentService(_repository, user, NullLogger<AssignmentService>.Instance).UpdateAssignmentAsync(new CongregationAssignmentUpdateDTO());
            _repository.Outcome = (int)CongregationMemberOutcome.NotFound;
            var member = await new MemberService(_repository, user, NullLogger<MemberService>.Instance).DeleteMemberAsync(1);

            Assert.Equal(CongregationHouseService.MapRefusal(CongregationHouseOutcome.InUse), (house.StatusCode, house.StatusMessage));
            Assert.Equal(CongregationAbsenceService.MapRefusal(CongregationAbsenceOutcome.Overlaps), (absence.StatusCode, absence.StatusMessage));
            Assert.Equal(CongregationAssignmentService.MapRefusal(CongregationAssignmentOutcome.ResidenceExists), (assignment.StatusCode, assignment.StatusMessage));
            Assert.Equal((ErrorCodes.NotFound, ErrorMessages.NoRecordFound), (member.StatusCode, member.StatusMessage));
        }

        [Fact]
        public async Task Writes_Done_AnswerTheStandardTexts()
        {
            _repository.Outcome = 1;
            var user = Provincial();

            var update = await new HouseService(_repository, user, NullLogger<HouseService>.Instance).UpdateHouseAsync(new CongregationHouseUpdateDTO());
            var delete = await new HouseService(_repository, user, NullLogger<HouseService>.Instance).DeleteHouseAsync(1);
            var back = await new AbsenceService(_repository, user, NullLogger<AbsenceService>.Instance).RecordReturnAsync(new CongregationAbsenceReturnDTO());
            var row = await new FormationService(_repository, user, NullLogger<FormationService>.Instance).DeleteMemberFormationAsync(1);

            Assert.Equal((ErrorCodes.Success, ErrorMessages.UpdatedSuccessfully), (update.StatusCode, update.StatusMessage));
            Assert.Equal((ErrorCodes.Success, ErrorMessages.DeleteSuccess), (delete.StatusCode, delete.StatusMessage));
            Assert.Equal((ErrorCodes.Success, DPCommonMessages.ReturnRecorded), (back.StatusCode, back.StatusMessage));
            Assert.Equal((ErrorCodes.Success, ErrorMessages.DeleteSuccess), (row.StatusCode, row.StatusMessage));
        }

        [Theory]
        [InlineData(15, ErrorCodes.Created, CongregationMessages.ProposedSuccessfully)]
        [InlineData((int)CongregationParishOutcome.EntrustedMenOnly, ErrorCodes.UnprocessableEntity, DPCommonMessages.EntrustedMenOnly)]
        [InlineData((int)CongregationParishOutcome.AlreadyLinked, ErrorCodes.Conflict, DPCommonMessages.ParishAlreadyLinked)]
        public async Task ProposeParish_Outcome_HasItsStatus(int outcome, int status, string message)
        {
            _repository.Outcome = outcome;

            var result = await new ParishService(_repository, Provincial(), NullLogger<ParishService>.Instance).ProposeParishAsync(new ParishProposeDTO());

            Assert.Equal(status, result.StatusCode);
            Assert.Equal(message, result.StatusMessage);
        }
    }
}
