namespace CatholicConnect.Seminary.API.Tests.Validators.Formation
{
    /// <summary>
    /// Tests for the Formation validators: the grid filters, the checks query, a proposal, an out-of-order change, a rejection, a Formator assignment, a spiritual director, year levels and
    /// the leave decision, each with a valid form passing.
    /// </summary>
    public class FormationValidatorTests
    {
        private static readonly DateTime _day = new(2026, 9, 1, 0, 0, 0, DateTimeKind.Utc);

        private static IEnumerable<string> Messages<T>(AbstractValidator<T> validator, T input)
        {
            return validator.Validate(input).Errors.Select(error => error.ErrorMessage);
        }

        [Fact]
        public void Grid_StageOutOfRangeAndBadFilters_AreRefused()
        {
            var messages = Messages(new FormationQueryDTOValidator(), new FormationQueryDTO { StageId = 6, FormatorStaffId = 0, YearLevelId = -1 }).ToList();

            Assert.Contains(SeminaryMessages.StageInvalid, messages);
            Assert.Contains(SeminaryMessages.RecordRequired, messages);
        }

        [Fact]
        public void Grid_NoFilters_Passes()
        {
            Assert.Empty(Messages(new FormationQueryDTOValidator(), new FormationQueryDTO()));
        }

        [Fact]
        public void Checks_MinorPathwayIsNotAMove()
        {
            Assert.Contains(SeminaryMessages.StageInvalid, Messages(new ProposalChecksQueryDTOValidator(), new ProposalChecksQueryDTO { SeminarianId = 4, StageId = 5 }));
        }

        [Fact]
        public void Propose_ValidForm_Passes()
        {
            var input = new ProposeStageDTO { SeminarianId = 4, StageId = 2, YearLevelId = 7, EffectiveDate = _day, Note = "Ready." };

            Assert.Empty(Messages(new ProposeStageDTOValidator(), input));
        }

        [Fact]
        public void Propose_NoDateOrSeminarian_IsRefused()
        {
            var messages = Messages(new ProposeStageDTOValidator(), new ProposeStageDTO { StageId = 2 }).ToList();

            Assert.Contains(SeminaryMessages.EffectiveDateRequired, messages);
            Assert.Contains(SeminaryMessages.RecordRequired, messages);
        }

        [Fact]
        public void Propose_NoteTooLong_IsRefused()
        {
            var input = new ProposeStageDTO { SeminarianId = 4, StageId = 2, EffectiveDate = _day, Note = new string('a', FormationLimits.NoteMaxLength + 1) };

            Assert.Contains(SeminaryMessages.FieldTooLong, Messages(new ProposeStageDTOValidator(), input));
        }

        [Fact]
        public void Skip_NoReasonOrSponsor_IsRefused()
        {
            var messages = Messages(new SkipStageDTOValidator(), new SkipStageDTO { SeminarianId = 4, StageId = 3, EffectiveDate = _day }).ToList();

            Assert.Contains(SeminaryMessages.ReasonRequired, messages);
            Assert.Contains(SeminaryMessages.SponsorApprovedByRequired, messages);
            Assert.Contains(SeminaryMessages.SponsorApprovedOnInvalid, messages);
        }

        [Fact]
        public void Skip_SponsorApprovalInTheFuture_IsRefused()
        {
            var input = new SkipStageDTO { SeminarianId = 4, StageId = 3, EffectiveDate = _day, Reason = "Prior study.", SponsorApprovedBy = "Bishop", SponsorApprovedOn = DateTime.UtcNow.Date.AddDays(2) };

            Assert.Contains(SeminaryMessages.SponsorApprovedOnInvalid, Messages(new SkipStageDTOValidator(), input));
        }

        [Fact]
        public void Skip_ValidForm_Passes()
        {
            var input = new SkipStageDTO { SeminarianId = 4, StageId = 3, EffectiveDate = _day, Reason = "Prior study.", SponsorApprovedBy = "Most Rev. J. Doe, Bishop", SponsorApprovedOn = _day };

            Assert.Empty(Messages(new SkipStageDTOValidator(), input));
        }

        [Fact]
        public void Reject_NoReason_IsRefused()
        {
            Assert.Contains(SeminaryMessages.ReasonRequired, Messages(new RejectProposalDTOValidator(), new RejectProposalDTO { Id = 9, Reason = " " }));
        }

        [Fact]
        public void Assign_NoSeminariansOrFormator_IsRefused()
        {
            var messages = Messages(new AssignFormatorDTOValidator(), new AssignFormatorDTO { FromDate = _day }).ToList();

            Assert.Contains(SeminaryMessages.SeminariansRequired, messages);
            Assert.Contains(SeminaryMessages.FormatorStaffRequired, messages);
        }

        [Fact]
        public void Assign_TooMany_IsRefused()
        {
            var input = new AssignFormatorDTO { SeminarianIds = [.. Enumerable.Range(1, FormationLimits.BatchMaxCount + 1)], StaffId = 3, FromDate = _day };

            Assert.Contains(SeminaryMessages.TooManySeminarians, Messages(new AssignFormatorDTOValidator(), input));
        }

        [Fact]
        public void Assign_ValidForm_Passes()
        {
            Assert.Empty(Messages(new AssignFormatorDTOValidator(), new AssignFormatorDTO { SeminarianIds = [4, 5], StaffId = 3, FromDate = _day }));
        }

        [Fact]
        public void Director_NoStaffAndNoName_IsRefused()
        {
            Assert.Contains(SeminaryMessages.DirectorRequired, Messages(new SpiritualDirectorDTOValidator(), new SpiritualDirectorDTO { SeminarianId = 4, FromDate = _day }));
        }

        [Fact]
        public void Director_EndBeforeStart_IsRefused()
        {
            var input = new SpiritualDirectorDTO { SeminarianId = 4, DirectorName = "Fr. Paul", FromDate = _day, ToDate = _day.AddDays(-1) };

            Assert.Contains(SeminaryMessages.EndBeforeStart, Messages(new SpiritualDirectorDTOValidator(), input));
        }

        [Fact]
        public void Director_StaffMember_Passes()
        {
            Assert.Empty(Messages(new SpiritualDirectorDTOValidator(), new SpiritualDirectorDTO { SeminarianId = 4, StaffId = 8, FromDate = _day }));
        }

        [Fact]
        public void YearLevels_EmptyOrBadRow_IsRefused()
        {
            Assert.Contains(SeminaryMessages.YearLevelChangesRequired, Messages(new YearLevelChangesDTOValidator(), new YearLevelChangesDTO()));
            Assert.Contains(SeminaryMessages.YearLevelRequired, Messages(new YearLevelChangesDTOValidator(), new YearLevelChangesDTO { Changes = [new YearLevelChangeDTO { SeminarianId = 4 }] }));
        }

        [Fact]
        public void YearLevels_ValidRows_Pass()
        {
            Assert.Empty(Messages(new YearLevelChangesDTOValidator(), new YearLevelChangesDTO { Changes = [new YearLevelChangeDTO { SeminarianId = 4, YearLevelId = 7 }] }));
        }

        [Fact]
        public void Leave_NoSponsorName_IsRefused()
        {
            Assert.Contains(SeminaryMessages.SponsorApprovedByRequired, Messages(new LeaveDecisionDTOValidator(), new LeaveDecisionDTO { SeminarianId = 4, SponsorApprovedOn = _day }));
        }

        [Fact]
        public void Approve_NoProposal_IsRefused()
        {
            Assert.Contains(SeminaryMessages.RecordRequired, Messages(new ProposalDecisionDTOValidator(), new ProposalDecisionDTO()));
            Assert.Empty(Messages(new ProposalDecisionDTOValidator(), new ProposalDecisionDTO { Id = 9 }));
        }

        [Fact]
        public void Reject_ReasonTooLong_IsRefused()
        {
            var input = new RejectProposalDTO { Id = 9, Reason = new string('a', FormationLimits.ReasonMaxLength + 1) };

            Assert.Contains(SeminaryMessages.FieldTooLong, Messages(new RejectProposalDTOValidator(), input));
        }

        [Fact]
        public void Skip_ReasonOrSponsorNameTooLong_IsRefused()
        {
            var input = new SkipStageDTO { SeminarianId = 4, StageId = 3, EffectiveDate = _day, SponsorApprovedOn = _day };
            input.Reason = new string('a', FormationLimits.ReasonMaxLength + 1);
            input.SponsorApprovedBy = new string('b', FormationLimits.NameMaxLength + 1);

            Assert.Equal(2, Messages(new SkipStageDTOValidator(), input).Count(message => message == SeminaryMessages.FieldTooLong));
        }

        [Fact]
        public void Director_NameTooLong_IsRefused()
        {
            var input = new SpiritualDirectorDTO { SeminarianId = 4, DirectorName = new string('a', FormationLimits.NameMaxLength + 1), FromDate = _day };

            Assert.Contains(SeminaryMessages.FieldTooLong, Messages(new SpiritualDirectorDTOValidator(), input));
        }

        [Fact]
        public void YearLevelRow_NoSeminarian_IsRefused()
        {
            Assert.Contains(SeminaryMessages.RecordRequired, Messages(new YearLevelChangeDTOValidator(), new YearLevelChangeDTO { YearLevelId = 7 }));
        }

        [Fact]
        public void Leave_NameTooLong_IsRefused()
        {
            var input = new LeaveDecisionDTO { SeminarianId = 4, SponsorApprovedBy = new string('a', FormationLimits.NameMaxLength + 1), SponsorApprovedOn = _day };

            Assert.Contains(SeminaryMessages.FieldTooLong, Messages(new LeaveDecisionDTOValidator(), input));
        }

        [Fact]
        public void Leave_DecisionInTheFutureOrMissing_IsRefused()
        {
            Assert.Contains(SeminaryMessages.SponsorApprovedOnInvalid, Messages(new LeaveDecisionDTOValidator(), new LeaveDecisionDTO { SeminarianId = 4, SponsorApprovedBy = "Bishop" }));
            Assert.Contains(SeminaryMessages.SponsorApprovedOnInvalid, Messages(new LeaveDecisionDTOValidator(), new LeaveDecisionDTO { SeminarianId = 4, SponsorApprovedBy = "Bishop", SponsorApprovedOn = DateTime.UtcNow.Date.AddDays(2) }));
        }

        [Fact]
        public void Leave_ValidDecision_Passes()
        {
            Assert.Empty(Messages(new LeaveDecisionDTOValidator(), new LeaveDecisionDTO { SeminarianId = 4, IsApproved = true, SponsorApprovedBy = "Vocations Director", SponsorApprovedOn = _day }));
        }
    }
}
