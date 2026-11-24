namespace CatholicConnect.DPCommon.Application.Tests.Validators.CongregationMember
{
    /// <summary>
    /// Tests for <see cref="CongregationMemberDTOValidator"/> and <see cref="CongregationMemberUpdateDTOValidator"/> over the shared
    /// <see cref="CongregationMemberFieldsDTOValidator"/>: valid forms pass and each failing rule gives its catalog message.
    /// </summary>
    public class CongregationMemberValidatorTests
    {
        private readonly CongregationMemberDTOValidator _add = new();
        private readonly CongregationMemberUpdateDTOValidator _update = new();

        private static readonly DateTime _entry = new(1990, 9, 1, 0, 0, 0, DateTimeKind.Utc);

        private static CongregationMemberDTO Valid()
        {
            return new CongregationMemberDTO { PresenceId = 3, ReligiousPersonId = 5 };
        }

        private string Single(CongregationMemberDTO input)
        {
            return Assert.Single(_add.Validate(input).Errors).ErrorMessage;
        }

        [Fact]
        public void Validate_Minimal_Passes()
        {
            Assert.True(_add.Validate(Valid()).IsValid);
            Assert.True(_add.Validate(new CongregationMemberDTO { PresenceId = 3, UserId = 8 }).IsValid);
            Assert.True(_update.Validate(new CongregationMemberUpdateDTO { Id = 4 }).IsValid);
        }

        [Fact]
        public void Validate_EveryField_Passes()
        {
            var input = Valid();
            input.EntryDate = _entry;
            input.FirstProfessionDate = _entry;
            input.PerpetualProfessionDate = _entry.AddYears(5);
            input.MemberStatus = (byte)CongregationMemberStatus.Deceased;
            input.StatusDate = _entry.AddYears(30);
            input.Notes = new string('n', CongregationLimits.MemberNotesMaxLength);

            Assert.True(_add.Validate(input).IsValid);
        }

        [Fact]
        public void Validate_NoPresence_FailsWithRequired()
        {
            var input = Valid();
            input.PresenceId = 0;

            Assert.Equal(DPCommonMessages.CongregationRequired, Single(input));
        }

        [Fact]
        public void Validate_NeitherOrBothPersons_FailsWithPersonRequired()
        {
            Assert.Equal(DPCommonMessages.MemberPersonRequired, Single(new CongregationMemberDTO { PresenceId = 3 }));
            Assert.Equal(DPCommonMessages.MemberPersonRequired, Single(new CongregationMemberDTO { PresenceId = 3, ReligiousPersonId = 5, UserId = 8 }));
        }

        [Fact]
        public void Validate_PersonNotPositive_FailsWithSelectionInvalid()
        {
            Assert.Equal(DPCommonMessages.SelectionInvalid, Single(new CongregationMemberDTO { PresenceId = 3, ReligiousPersonId = 0 }));
            Assert.Equal(DPCommonMessages.SelectionInvalid, Single(new CongregationMemberDTO { PresenceId = 3, UserId = -1 }));
        }

        [Fact]
        public void Validate_FirstProfessionBeforeEntry_Fails()
        {
            var input = Valid();
            input.EntryDate = _entry;
            input.FirstProfessionDate = _entry.AddDays(-1);

            Assert.Equal(DPCommonMessages.FirstProfessionBeforeEntry, Single(input));
        }

        [Fact]
        public void Validate_PerpetualBeforeFirstProfession_Fails()
        {
            var input = Valid();
            input.FirstProfessionDate = _entry;
            input.PerpetualProfessionDate = _entry.AddDays(-1);

            Assert.Equal(DPCommonMessages.PerpetualProfessionBeforeFirst, Single(input));
        }

        [Fact]
        public void Validate_PerpetualBeforeEntry_Fails()
        {
            var input = Valid();
            input.EntryDate = _entry;
            input.PerpetualProfessionDate = _entry.AddDays(-1);

            Assert.Equal(DPCommonMessages.PerpetualProfessionBeforeEntry, Single(input));
        }

        [Fact]
        public void Validate_DatesInTheFuture_FailWithTheirMessages()
        {
            var future = DateTime.UtcNow.AddDays(30);

            Assert.Equal(DPCommonMessages.EntryDateInFuture, Single(new CongregationMemberDTO { PresenceId = 3, ReligiousPersonId = 5, EntryDate = future }));
            Assert.Equal(DPCommonMessages.FirstProfessionInFuture, Single(new CongregationMemberDTO { PresenceId = 3, ReligiousPersonId = 5, FirstProfessionDate = future }));
            Assert.Equal(DPCommonMessages.PerpetualProfessionInFuture, Single(new CongregationMemberDTO { PresenceId = 3, ReligiousPersonId = 5, PerpetualProfessionDate = future }));
            Assert.Equal(DPCommonMessages.StatusDateInFuture, Single(new CongregationMemberDTO { PresenceId = 3, ReligiousPersonId = 5, StatusDate = future }));
        }

        [Theory]
        [InlineData((byte)0)]
        [InlineData((byte)8)]
        public void Validate_StatusOutOfRange_Fails(byte status)
        {
            var input = Valid();
            input.MemberStatus = status;

            Assert.Equal(DPCommonMessages.MemberStatusInvalid, Single(input));
        }

        [Fact]
        public void Validate_NotesTooLong_Fails()
        {
            var input = Valid();
            input.Notes = new string('n', CongregationLimits.MemberNotesMaxLength + 1);

            Assert.Equal(DPCommonMessages.MemberNotesTooLong, Single(input));
        }

        [Fact]
        public void Update_NoIdentifier_FailsWithSelectionInvalid()
        {
            Assert.Equal(DPCommonMessages.SelectionInvalid, Assert.Single(_update.Validate(new CongregationMemberUpdateDTO()).Errors).ErrorMessage);
        }

        [Fact]
        public void Update_DatesOutOfOrder_UseTheSharedRules()
        {
            var errors = _update.Validate(new CongregationMemberUpdateDTO { Id = 4, EntryDate = _entry, FirstProfessionDate = _entry.AddDays(-1) }).Errors;

            Assert.Equal(DPCommonMessages.FirstProfessionBeforeEntry, Assert.Single(errors).ErrorMessage);
        }
    }
}
