namespace CatholicConnect.Diocese.Application.Tests.Services.CongregationPortal
{
    /// <summary>
    /// Tests for the RC7 portal screen services (<see cref="PortalHouseService"/>, <see cref="PortalMemberService"/>, <see cref="PortalFormationService"/>,
    /// <see cref="PortalAssignmentService"/>, <see cref="PortalAbsenceService"/>, <see cref="PortalWorkService"/>, <see cref="PortalParishService"/>): a request without a congregation
    /// account (anonymous or staff) is refused before any call, a failure answers 500, every outcome of the procedures has its status and catalog message, the gets answer 404
    /// outside the scope, and the approval messages of RC19.
    /// </summary>
    public class PortalScreenServicesTests
    {
        private readonly FakeCongregationPortalRepository _portal = new();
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
            var houses = new PortalHouseService(_portal, _repository, user, NullLogger<PortalHouseService>.Instance);
            var members = new PortalMemberService(_repository, user, NullLogger<PortalMemberService>.Instance);
            var formation = new PortalFormationService(_repository, user, NullLogger<PortalFormationService>.Instance);
            var assignments = new PortalAssignmentService(_repository, user, NullLogger<PortalAssignmentService>.Instance);
            var absences = new PortalAbsenceService(_repository, user, NullLogger<PortalAbsenceService>.Instance);
            var works = new PortalWorkService(_repository, user, NullLogger<PortalWorkService>.Instance);
            var parishes = new PortalParishService(_repository, user, NullLogger<PortalParishService>.Instance);
            return
            [
                () => houses.GetHouseListAsync(new PortalHouseQueryDTO()), () => houses.GetHouseByIdAsync(1), () => houses.AddHouseAsync(new CongregationHouseDTO()),
                () => houses.UpdateHouseAsync(new CongregationHouseUpdateDTO()), () => houses.DeleteHouseAsync(1),
                () => members.GetMemberListAsync(new PortalMemberQueryDTO()), () => members.GetMemberByIdAsync(1), () => members.GetTransferHistoryAsync(1),
                () => members.AddMemberAsync(new PortalMemberDTO()), () => members.UpdateMemberAsync(new PortalMemberUpdateDTO()), () => members.TransferMemberAsync(new PortalMemberTransferDTO()),
                () => members.DeleteMemberAsync(1),
                () => formation.GetFormationListAsync(new PortalFormationQueryDTO()), () => formation.GetMemberFormationAsync(1), formation.GetStageOptionsAsync,
                () => formation.SaveMemberFormationAsync(new PortalFormationRowDTO()), () => formation.DeleteMemberFormationAsync(1),
                () => assignments.GetAssignmentListAsync(new PortalAssignmentQueryDTO()), () => assignments.GetAssignmentByIdAsync(1),
                () => assignments.GetTargetOptionsAsync(new CongregationAssignmentTargetQueryDTO()), () => assignments.AddAssignmentAsync(new CongregationAssignmentDTO()),
                () => assignments.UpdateAssignmentAsync(new CongregationAssignmentUpdateDTO()), () => assignments.EndAssignmentAsync(new CongregationAssignmentEndDTO()),
                () => assignments.DeleteAssignmentAsync(1),
                () => absences.GetAbsenceListAsync(new PortalAbsenceQueryDTO()), () => absences.GetAbsenceByIdAsync(1), () => absences.GetAbsenceOptionsAsync(new PortalAbsenceOptionQueryDTO()),
                () => absences.AddAbsenceAsync(new CongregationAbsenceDTO()), () => absences.UpdateAbsenceAsync(new CongregationAbsenceUpdateDTO()),
                () => absences.RecordReturnAsync(new CongregationAbsenceReturnDTO()), () => absences.DeleteAbsenceAsync(1),
                () => works.GetWorkListAsync(new PortalWorkQueryDTO()), () => works.GetWorkByIdAsync(1), () => works.GetWorkOptionsAsync(new PortalWorkOptionQueryDTO()),
                () => works.AddWorkAsync(new CongregationWorkDTO()), () => works.UpdateWorkAsync(new CongregationWorkUpdateDTO()), () => works.DeleteWorkAsync(1),
                () => parishes.GetParishListAsync(new PortalParishQueryDTO()), () => parishes.ProposeParishAsync(new PortalParishProposeDTO())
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
                await new PortalHouseService(_portal, _repository, user, NullLogger<PortalHouseService>.Instance).GetHouseByIdAsync(1),
                await new PortalMemberService(_repository, user, NullLogger<PortalMemberService>.Instance).GetMemberByIdAsync(1),
                await new PortalFormationService(_repository, user, NullLogger<PortalFormationService>.Instance).GetMemberFormationAsync(1),
                await new PortalAssignmentService(_repository, user, NullLogger<PortalAssignmentService>.Instance).GetAssignmentByIdAsync(1),
                await new PortalAbsenceService(_repository, user, NullLogger<PortalAbsenceService>.Instance).GetAbsenceByIdAsync(1),
                await new PortalWorkService(_repository, user, NullLogger<PortalWorkService>.Instance).GetWorkByIdAsync(1)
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
            _repository.Found = new PortalMemberResult { Id = 3, DioceseName = "Diocese One" };

            var result = await new PortalMemberService(_repository, Provincial(), NullLogger<PortalMemberService>.Instance).GetMemberByIdAsync(3);

            Assert.Equal(ErrorCodes.Success, result.StatusCode);
            Assert.Equal(ErrorMessages.DataRetrievedSuccessfully, result.StatusMessage);
            Assert.Same(_repository.Found, result.ResultData);
        }

        [Fact]
        public async Task Lists_Provincial_AnswerTheirPages()
        {
            var user = Provincial();
            var houses = await new PortalHouseService(_portal, _repository, user, NullLogger<PortalHouseService>.Instance).GetHouseListAsync(new PortalHouseQueryDTO());
            var assignments = await new PortalAssignmentService(_repository, user, NullLogger<PortalAssignmentService>.Instance).GetAssignmentListAsync(new PortalAssignmentQueryDTO { ApprovalStatus = 1 });

            Assert.Equal(ErrorCodes.Success, houses.StatusCode);
            Assert.IsType<PagedResult<PortalHouseListResult>>(houses.ResultData);
            Assert.IsType<PagedResult<PortalAssignmentResult>>(assignments.ResultData);
            Assert.Equal((byte)1, Assert.IsType<PortalAssignmentQueryDTO>(_repository.LastArgument).ApprovalStatus);
        }

        [Fact]
        public async Task Saves_NewId_AnswerCreatedWithTheId()
        {
            _repository.Outcome = 77;
            var user = Provincial();
            ResultArgs[] results =
            [
                await new PortalHouseService(_portal, _repository, user, NullLogger<PortalHouseService>.Instance).AddHouseAsync(new CongregationHouseDTO()),
                await new PortalMemberService(_repository, user, NullLogger<PortalMemberService>.Instance).AddMemberAsync(new PortalMemberDTO()),
                await new PortalAbsenceService(_repository, user, NullLogger<PortalAbsenceService>.Instance).AddAbsenceAsync(new CongregationAbsenceDTO()),
                await new PortalWorkService(_repository, user, NullLogger<PortalWorkService>.Instance).AddWorkAsync(new CongregationWorkDTO()),
                await new PortalFormationService(_repository, user, NullLogger<PortalFormationService>.Instance).SaveMemberFormationAsync(new PortalFormationRowDTO())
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
        [InlineData((byte)CongregationAssignmentKind.CongregationWork, ErrorMessages.SavedSuccessfully)]
        [InlineData((byte)CongregationAssignmentKind.ParishInstitution, CongregationPortalMessages.SavedPendingApproval)]
        [InlineData((byte)CongregationAssignmentKind.ParishMinistry, CongregationPortalMessages.SavedPendingApproval)]
        [InlineData((byte)CongregationAssignmentKind.DiocesanInstitutionOrOffice, CongregationPortalMessages.SavedPendingApproval)]
        [InlineData((byte)CongregationAssignmentKind.OtherExternal, ErrorMessages.SavedSuccessfully)]
        public async Task AddAssignment_KindsThreeToFive_SayTheDioceseReviewsIt(byte kind, string message)
        {
            _repository.Outcome = 12;

            var result = await new PortalAssignmentService(_repository, Provincial(), NullLogger<PortalAssignmentService>.Instance).AddAssignmentAsync(new CongregationAssignmentDTO { AssignmentKind = kind });

            Assert.Equal(ErrorCodes.Created, result.StatusCode);
            Assert.Equal(message, result.StatusMessage);
            Assert.Equal(12, result.ResultData);
        }

        [Theory]
        [InlineData((int)PortalMemberOutcome.NotFound, ErrorCodes.NotFound, ErrorMessages.NoRecordFound)]
        [InlineData((int)PortalMemberOutcome.KindInvalid, ErrorCodes.UnprocessableEntity, CongregationPortalMessages.MemberKindInvalid)]
        [InlineData((int)PortalMemberOutcome.DatesInvalid, ErrorCodes.BadRequest, DPCommonMessages.MemberDatesInvalid)]
        [InlineData((int)PortalMemberOutcome.DioceseIncomplete, ErrorCodes.UnprocessableEntity, CongregationPortalMessages.DioceseIncomplete)]
        [InlineData((int)PortalMemberOutcome.EmailInvalid, ErrorCodes.Conflict, CongregationPortalMessages.MemberEmailUsed)]
        [InlineData((int)PortalMemberOutcome.Done, ErrorCodes.Success, ErrorMessages.UpdatedSuccessfully)]
        public async Task UpdateMember_EveryOutcome_HasItsStatus(int outcome, int status, string message)
        {
            _repository.Outcome = outcome;

            var result = await new PortalMemberService(_repository, Provincial(), NullLogger<PortalMemberService>.Instance).UpdateMemberAsync(new PortalMemberUpdateDTO());

            Assert.Equal(status, result.StatusCode);
            Assert.Equal(message, result.StatusMessage);
        }

        [Theory]
        [InlineData((int)PortalMemberOutcome.KindInvalid, ErrorCodes.UnprocessableEntity, CongregationPortalMessages.MemberKindInvalid)]
        [InlineData((int)PortalMemberOutcome.EmailInvalid, ErrorCodes.Conflict, CongregationPortalMessages.MemberEmailUsed)]
        [InlineData((int)PortalMemberOutcome.NotFound, ErrorCodes.NotFound, ErrorMessages.NoRecordFound)]
        public async Task AddMember_Refusal_HasNoIdAndItsStatus(int outcome, int status, string message)
        {
            _repository.Outcome = outcome;

            var result = await new PortalMemberService(_repository, Provincial(), NullLogger<PortalMemberService>.Instance).AddMemberAsync(new PortalMemberDTO());

            Assert.Equal(status, result.StatusCode);
            Assert.Equal(message, result.StatusMessage);
            Assert.Null(result.ResultData);
        }

        [Theory]
        [InlineData((int)PortalTransferOutcome.Done, ErrorCodes.Success, CongregationPortalMessages.TransferredSuccessfully)]
        [InlineData((int)PortalTransferOutcome.NotFound, ErrorCodes.NotFound, ErrorMessages.NoRecordFound)]
        [InlineData((int)PortalTransferOutcome.TargetInvalid, ErrorCodes.UnprocessableEntity, CongregationPortalMessages.TransferDioceseInvalid)]
        [InlineData((int)PortalTransferOutcome.PastorNotMovable, ErrorCodes.UnprocessableEntity, CongregationPortalMessages.TransferPastorNotMovable)]
        [InlineData((int)PortalTransferOutcome.DateRequired, ErrorCodes.BadRequest, CongregationPortalMessages.TransferDateRequired)]
        [InlineData((int)PortalTransferOutcome.SamePresence, ErrorCodes.Conflict, CongregationPortalMessages.TransferSamePresence)]
        public async Task TransferMember_EveryOutcome_HasItsStatus(int outcome, int status, string message)
        {
            _repository.Outcome = outcome;

            var result = await new PortalMemberService(_repository, Provincial(), NullLogger<PortalMemberService>.Instance).TransferMemberAsync(new PortalMemberTransferDTO { Id = 3, PresenceId = 4 });

            Assert.Equal(status, result.StatusCode);
            Assert.Equal(message, result.StatusMessage);
        }

        [Theory]
        [InlineData((int)PortalFormationOutcome.NotFound, ErrorCodes.NotFound, ErrorMessages.NoRecordFound)]
        [InlineData((int)PortalFormationOutcome.PastorReadOnly, ErrorCodes.UnprocessableEntity, CongregationPortalMessages.FormationPastorReadOnly)]
        [InlineData((int)PortalFormationOutcome.StageInvalid, ErrorCodes.UnprocessableEntity, CongregationPortalMessages.FormationStageInvalid)]
        [InlineData((int)PortalFormationOutcome.DatesInvalid, ErrorCodes.BadRequest, DPCommonMessages.FormationDateOrder)]
        public async Task SaveMemberFormation_Refusal_HasItsStatus(int outcome, int status, string message)
        {
            _repository.Outcome = outcome;

            var result = await new PortalFormationService(_repository, Provincial(), NullLogger<PortalFormationService>.Instance).SaveMemberFormationAsync(new PortalFormationRowDTO());

            Assert.Equal(status, result.StatusCode);
            Assert.Equal(message, result.StatusMessage);
        }

        [Fact]
        public async Task SaveMemberFormation_ExistingRow_AnswersUpdated()
        {
            _repository.Outcome = 8;

            var result = await new PortalFormationService(_repository, Provincial(), NullLogger<PortalFormationService>.Instance).SaveMemberFormationAsync(new PortalFormationRowDTO { Id = 8 });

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

            var result = await new PortalAssignmentService(_repository, Provincial(), NullLogger<PortalAssignmentService>.Instance).EndAssignmentAsync(new CongregationAssignmentEndDTO { Id = 2 });

            Assert.Equal(status, result.StatusCode);
            Assert.Equal(message, result.StatusMessage);
        }

        [Fact]
        public async Task DioceseRefusals_AreMappedLikeTheDiocesePages()
        {
            var user = Provincial();
            _repository.Outcome = (int)CongregationHouseOutcome.InUse;
            var house = await new PortalHouseService(_portal, _repository, user, NullLogger<PortalHouseService>.Instance).DeleteHouseAsync(1);
            _repository.Outcome = (int)CongregationAbsenceOutcome.Overlaps;
            var absence = await new PortalAbsenceService(_repository, user, NullLogger<PortalAbsenceService>.Instance).UpdateAbsenceAsync(new CongregationAbsenceUpdateDTO());
            _repository.Outcome = (int)CongregationWorkOutcome.NameExists;
            var work = await new PortalWorkService(_repository, user, NullLogger<PortalWorkService>.Instance).UpdateWorkAsync(new CongregationWorkUpdateDTO());
            _repository.Outcome = (int)CongregationAssignmentOutcome.ResidenceExists;
            var assignment = await new PortalAssignmentService(_repository, user, NullLogger<PortalAssignmentService>.Instance).UpdateAssignmentAsync(new CongregationAssignmentUpdateDTO());
            _repository.Outcome = (int)CongregationMemberOutcome.NotFound;
            var member = await new PortalMemberService(_repository, user, NullLogger<PortalMemberService>.Instance).DeleteMemberAsync(1);

            Assert.Equal(CongregationHouseService.MapRefusal(CongregationHouseOutcome.InUse), (house.StatusCode, house.StatusMessage));
            Assert.Equal(CongregationAbsenceService.MapRefusal(CongregationAbsenceOutcome.Overlaps), (absence.StatusCode, absence.StatusMessage));
            Assert.Equal(CongregationWorkService.MapRefusal(CongregationWorkOutcome.NameExists), (work.StatusCode, work.StatusMessage));
            Assert.Equal(CongregationAssignmentService.MapRefusal(CongregationAssignmentOutcome.ResidenceExists), (assignment.StatusCode, assignment.StatusMessage));
            Assert.Equal((ErrorCodes.NotFound, ErrorMessages.NoRecordFound), (member.StatusCode, member.StatusMessage));
        }

        [Fact]
        public async Task Writes_Done_AnswerTheStandardTexts()
        {
            _repository.Outcome = 1;
            var user = Provincial();

            var update = await new PortalHouseService(_portal, _repository, user, NullLogger<PortalHouseService>.Instance).UpdateHouseAsync(new CongregationHouseUpdateDTO());
            var delete = await new PortalWorkService(_repository, user, NullLogger<PortalWorkService>.Instance).DeleteWorkAsync(1);
            var back = await new PortalAbsenceService(_repository, user, NullLogger<PortalAbsenceService>.Instance).RecordReturnAsync(new CongregationAbsenceReturnDTO());
            var row = await new PortalFormationService(_repository, user, NullLogger<PortalFormationService>.Instance).DeleteMemberFormationAsync(1);

            Assert.Equal((ErrorCodes.Success, ErrorMessages.UpdatedSuccessfully), (update.StatusCode, update.StatusMessage));
            Assert.Equal((ErrorCodes.Success, ErrorMessages.DeleteSuccess), (delete.StatusCode, delete.StatusMessage));
            Assert.Equal((ErrorCodes.Success, DPCommonMessages.ReturnRecorded), (back.StatusCode, back.StatusMessage));
            Assert.Equal((ErrorCodes.Success, ErrorMessages.DeleteSuccess), (row.StatusCode, row.StatusMessage));
        }

        [Theory]
        [InlineData(15, ErrorCodes.Created, CongregationPortalMessages.ProposedSuccessfully)]
        [InlineData((int)CongregationParishOutcome.EntrustedMenOnly, ErrorCodes.UnprocessableEntity, DPCommonMessages.EntrustedMenOnly)]
        [InlineData((int)CongregationParishOutcome.AlreadyLinked, ErrorCodes.Conflict, DPCommonMessages.ParishAlreadyLinked)]
        public async Task ProposeParish_Outcome_HasItsStatus(int outcome, int status, string message)
        {
            _repository.Outcome = outcome;

            var result = await new PortalParishService(_repository, Provincial(), NullLogger<PortalParishService>.Instance).ProposeParishAsync(new PortalParishProposeDTO());

            Assert.Equal(status, result.StatusCode);
            Assert.Equal(message, result.StatusMessage);
        }
    }
}
