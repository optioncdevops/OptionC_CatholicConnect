namespace CatholicConnect.Diocese.API.Tests.Validators.Congregation
{
    /// <summary>
    /// Tests for <see cref="CongregationAssignmentQueryDTOValidator"/>, <see cref="CongregationAssignmentTargetQueryDTOValidator"/> and
    /// <see cref="CongregationAbsenceQueryDTOValidator"/> (phase RC4): exactly one of a presence and a member, the shared paging rules, and the kind and status filters.
    /// </summary>
    public class CongregationAssignmentQueryValidatorTests
    {
        [Theory]
        [InlineData(3, null, null, null)]
        [InlineData(null, 4, (byte)6, (byte)4)]
        [InlineData(3, null, (byte)1, (byte)1)]
        public void AssignmentQuery_PresenceOrMemberWithValidFilters_Passes(int? presenceId, int? memberId, byte? kind, byte? status)
        {
            Assert.True(new CongregationAssignmentQueryDTOValidator().Validate(new CongregationAssignmentQueryDTO { PresenceId = presenceId, MemberId = memberId, AssignmentKind = kind, Status = status }).IsValid);
        }

        [Theory]
        [InlineData(null, null)]
        [InlineData(3, 4)]
        [InlineData(0, null)]
        public void AssignmentQuery_NeitherOrBoth_FailsWithItsMessage(int? presenceId, int? memberId)
        {
            var errors = new CongregationAssignmentQueryDTOValidator().Validate(new CongregationAssignmentQueryDTO { PresenceId = presenceId, MemberId = memberId }).Errors;

            Assert.Equal(DPCommonMessages.PresenceOrMemberRequired, Assert.Single(errors).ErrorMessage);
        }

        [Fact]
        public void AssignmentQuery_BadFiltersAndPaging_Fail()
        {
            var validator = new CongregationAssignmentQueryDTOValidator();

            Assert.Equal(DPCommonMessages.AssignmentKindInvalid, Assert.Single(validator.Validate(new CongregationAssignmentQueryDTO { PresenceId = 3, AssignmentKind = 7 }).Errors).ErrorMessage);
            Assert.Equal(DPCommonMessages.AssignmentKindInvalid, Assert.Single(validator.Validate(new CongregationAssignmentQueryDTO { PresenceId = 3, AssignmentKind = (byte)CongregationAssignmentKind.RetiredParishInstitution }).Errors).ErrorMessage);
            Assert.Equal(DPCommonMessages.StatusFilterInvalid, Assert.Single(validator.Validate(new CongregationAssignmentQueryDTO { PresenceId = 3, Status = 5 }).Errors).ErrorMessage);
            Assert.False(validator.Validate(new CongregationAssignmentQueryDTO { PresenceId = 3, PageSize = 0 }).IsValid);
        }

        [Fact]
        public void TargetQuery_Rules()
        {
            var validator = new CongregationAssignmentTargetQueryDTOValidator();

            Assert.True(validator.Validate(new CongregationAssignmentTargetQueryDTO { PresenceId = 3, AssignmentKind = 4, Search = "St" }).IsValid);
            Assert.Equal(DPCommonMessages.CongregationRequired, Assert.Single(validator.Validate(new CongregationAssignmentTargetQueryDTO { AssignmentKind = 1 }).Errors).ErrorMessage);
            Assert.Equal(DPCommonMessages.AssignmentKindInvalid, Assert.Single(validator.Validate(new CongregationAssignmentTargetQueryDTO { PresenceId = 3 }).Errors).ErrorMessage);
            Assert.Equal(DPCommonMessages.AssignmentKindInvalid, Assert.Single(validator.Validate(new CongregationAssignmentTargetQueryDTO { PresenceId = 3, AssignmentKind = (byte)CongregationAssignmentKind.RetiredParishInstitution }).Errors).ErrorMessage);
            Assert.True(validator.Validate(new CongregationAssignmentTargetQueryDTO { PresenceId = 3, AssignmentKind = (byte)CongregationAssignmentKind.Institution, Search = "St" }).IsValid);
            Assert.False(validator.Validate(new CongregationAssignmentTargetQueryDTO { PresenceId = 3, AssignmentKind = 1, Search = new string('s', Constant.Paging.MaxSearchLength + 1) }).IsValid);
        }

        [Theory]
        [InlineData(3, null, null)]
        [InlineData(null, 4, (byte)2)]
        [InlineData(3, null, (byte)4)]
        public void AbsenceQuery_PresenceOrMemberWithValidStatus_Passes(int? presenceId, int? memberId, byte? status)
        {
            Assert.True(new CongregationAbsenceQueryDTOValidator().Validate(new CongregationAbsenceQueryDTO { PresenceId = presenceId, MemberId = memberId, Status = status }).IsValid);
        }

        [Fact]
        public void AbsenceQuery_BadValues_Fail()
        {
            var validator = new CongregationAbsenceQueryDTOValidator();

            Assert.Equal(DPCommonMessages.PresenceOrMemberRequired, Assert.Single(validator.Validate(new CongregationAbsenceQueryDTO()).Errors).ErrorMessage);
            Assert.Equal(DPCommonMessages.PresenceOrMemberRequired, Assert.Single(validator.Validate(new CongregationAbsenceQueryDTO { PresenceId = 3, MemberId = 4 }).Errors).ErrorMessage);
            Assert.Equal(DPCommonMessages.StatusFilterInvalid, Assert.Single(validator.Validate(new CongregationAbsenceQueryDTO { MemberId = 4, Status = 0 }).Errors).ErrorMessage);
            Assert.False(validator.Validate(new CongregationAbsenceQueryDTO { MemberId = 4, PageNumber = 0 }).IsValid);
        }
    }
}
