namespace CatholicConnect.DPCommon.Application.Tests.Validators.CongregationAssignment
{
    /// <summary>
    /// Tests for the assignment validators (<see cref="CongregationAssignmentDTOValidator"/>, <see cref="CongregationAssignmentUpdateDTOValidator"/>,
    /// <see cref="CongregationAssignmentEndDTOValidator"/>, <see cref="CongregationAssignmentJobRoleQueryDTOValidator"/>): each kind with its target passes, the retired kind 3
    /// is refused, kind 2 Institution needs a job role and no congregation role, and each failing rule gives its catalog message.
    /// </summary>
    public class CongregationAssignmentValidatorTests
    {
        private static readonly DateTime _start = new(2020, 1, 1, 0, 0, 0, DateTimeKind.Utc);

        private readonly CongregationAssignmentDTOValidator _add = new();
        private readonly CongregationAssignmentUpdateDTOValidator _update = new();
        private readonly CongregationAssignmentEndDTOValidator _end = new();

        private static CongregationAssignmentDTO Valid()
        {
            return new CongregationAssignmentDTO { MemberId = 4, AssignmentKind = (byte)CongregationAssignmentKind.Residence, HouseId = 9, RoleId = 1, StartDate = _start };
        }

        private string Single(CongregationAssignmentDTO input)
        {
            return Assert.Single(_add.Validate(input).Errors).ErrorMessage;
        }

        [Fact]
        public void Validate_EveryKindWithItsTarget_Passes()
        {
            var institution = new CongregationAssignmentDTO { MemberId = 4, AssignmentKind = 2, InstitutionId = 2, InstitutionJobRoleId = 11, StartDate = _start, IsTemporary = true, ExpectedEndDate = _start };
            var parish = new CongregationAssignmentDTO { MemberId = 4, AssignmentKind = 4, ParishId = 8, RoleId = 8, StartDate = _start };
            var office = new CongregationAssignmentDTO { MemberId = 4, AssignmentKind = 5, PlaceName = "Chancery", PlaceCity = "City", RoleId = 19, RoleNote = "Archivist", StartDate = _start };
            var external = new CongregationAssignmentDTO { MemberId = 4, AssignmentKind = 6, PlaceName = "Hospital", PlaceCountryId = 2, RoleId = 14, StartDate = _start, Notes = new string('n', CongregationLimits.NotesMaxLength) };

            Assert.True(_add.Validate(Valid()).IsValid);
            Assert.True(_add.Validate(institution).IsValid);
            Assert.True(_add.Validate(parish).IsValid);
            Assert.True(_add.Validate(office).IsValid);
            Assert.True(_add.Validate(external).IsValid);
            Assert.True(_update.Validate(new CongregationAssignmentUpdateDTO { Id = 5, AssignmentKind = 4, ParishId = 8, RoleId = 8, StartDate = _start }).IsValid);
            Assert.True(_end.Validate(new CongregationAssignmentEndDTO { Id = 5, EndDate = _start }).IsValid);
        }

        [Fact]
        public void Validate_MissingKeys_FailWithTheirMessages()
        {
            var member = Valid();
            member.MemberId = 0;
            var role = Valid();
            role.RoleId = 0;
            var start = Valid();
            start.StartDate = null;

            Assert.Equal(DPCommonMessages.MemberRequired, Single(member));
            Assert.Equal(DPCommonMessages.RoleRequired, Single(role));
            Assert.Equal(DPCommonMessages.StartDateRequired, Single(start));
            Assert.Equal(DPCommonMessages.SelectionInvalid, Assert.Single(_update.Validate(new CongregationAssignmentUpdateDTO { AssignmentKind = 4, ParishId = 8, RoleId = 8, StartDate = _start }).Errors).ErrorMessage);
        }

        [Theory]
        [InlineData(0)]
        [InlineData(7)]
        public void Validate_KindOutOfRange_Fails(byte kind)
        {
            var input = Valid();
            input.AssignmentKind = kind;
            input.HouseId = null;

            Assert.Contains(_add.Validate(input).Errors, error => error.ErrorMessage == DPCommonMessages.AssignmentKindInvalid);
        }

        [Fact]
        public void Validate_RetiredParishInstitutionKind_FailsWithKindInvalid()
        {
            var input = new CongregationAssignmentDTO { MemberId = 4, AssignmentKind = (byte)CongregationAssignmentKind.RetiredParishInstitution, RoleId = 11, StartDate = _start };

            Assert.Equal(DPCommonMessages.AssignmentKindInvalid, Single(input));
        }

        [Fact]
        public void Validate_InstitutionKindRules_FailWithTheirMessages()
        {
            var noInstitution = new CongregationAssignmentDTO { MemberId = 4, AssignmentKind = 2, InstitutionJobRoleId = 11, StartDate = _start };
            var noJobRole = new CongregationAssignmentDTO { MemberId = 4, AssignmentKind = 2, InstitutionId = 2, StartDate = _start };
            var zeroJobRole = new CongregationAssignmentDTO { MemberId = 4, AssignmentKind = 2, InstitutionId = 2, InstitutionJobRoleId = 0, StartDate = _start };
            var jobRoleOnParish = new CongregationAssignmentDTO { MemberId = 4, AssignmentKind = 4, ParishId = 8, InstitutionJobRoleId = 11, RoleId = 8, StartDate = _start };
            var institutionOnResidence = Valid();
            institutionOnResidence.InstitutionId = 2;
            var otherWithoutNote = new CongregationAssignmentDTO { MemberId = 4, AssignmentKind = 2, InstitutionId = 2, InstitutionJobRoleId = 11, RoleId = CongregationLimits.RoleOtherId, StartDate = _start };

            Assert.Equal(DPCommonMessages.AssignmentPlaceRequired, Single(noInstitution));
            Assert.Equal(DPCommonMessages.AssignmentJobRoleRequired, Single(noJobRole));
            Assert.Equal(DPCommonMessages.AssignmentJobRoleRequired, Single(zeroJobRole));
            Assert.Equal(DPCommonMessages.AssignmentPlaceMismatch, Single(jobRoleOnParish));
            Assert.Equal(DPCommonMessages.AssignmentPlaceMismatch, Single(institutionOnResidence));
            Assert.True(_add.Validate(otherWithoutNote).IsValid);
        }

        [Fact]
        public void ValidateJobRoleQuery_RequiresPresenceAndInstitution()
        {
            var validator = new CongregationAssignmentJobRoleQueryDTOValidator();

            Assert.True(validator.Validate(new CongregationAssignmentJobRoleQueryDTO { PresenceId = 3, InstitutionId = 2 }).IsValid);
            Assert.Equal(DPCommonMessages.CongregationRequired, Assert.Single(validator.Validate(new CongregationAssignmentJobRoleQueryDTO { InstitutionId = 2 }).Errors).ErrorMessage);
            Assert.Equal(DPCommonMessages.AssignmentInstitutionRequired, Assert.Single(validator.Validate(new CongregationAssignmentJobRoleQueryDTO { PresenceId = 3 }).Errors).ErrorMessage);
        }

        [Theory]
        [InlineData(1)]
        [InlineData(4)]
        [InlineData(5)]
        [InlineData(6)]
        public void Validate_KindWithoutItsTarget_FailsWithPlaceRequired(byte kind)
        {
            var input = new CongregationAssignmentDTO { MemberId = 4, AssignmentKind = kind, RoleId = 8, StartDate = _start };

            Assert.Equal(DPCommonMessages.AssignmentPlaceRequired, Single(input));
        }

        [Fact]
        public void Validate_ColumnOfAnotherKind_FailsWithMismatch()
        {
            var parishOnResidence = Valid();
            parishOnResidence.ParishId = 8;
            var placeOnParish = new CongregationAssignmentDTO { MemberId = 4, AssignmentKind = 4, ParishId = 8, PlaceName = "X", RoleId = 8, StartDate = _start };
            var countryOnOffice = new CongregationAssignmentDTO { MemberId = 4, AssignmentKind = 5, PlaceName = "X", PlaceCountryId = 2, RoleId = 8, StartDate = _start };

            Assert.Equal(DPCommonMessages.AssignmentPlaceMismatch, Single(parishOnResidence));
            Assert.Equal(DPCommonMessages.AssignmentPlaceMismatch, Single(placeOnParish));
            Assert.Equal(DPCommonMessages.AssignmentPlaceMismatch, Single(countryOnOffice));
        }

        [Fact]
        public void Validate_RoleOtherWithoutNote_AndTooLongTexts_Fail()
        {
            var other = new CongregationAssignmentDTO { MemberId = 4, AssignmentKind = 4, ParishId = 8, RoleId = CongregationLimits.RoleOtherId, StartDate = _start };
            var note = Valid();
            note.RoleNote = new string('n', CongregationLimits.RoleNoteMaxLength + 1);
            var place = new CongregationAssignmentDTO { MemberId = 4, AssignmentKind = 6, PlaceName = new string('p', CongregationLimits.PlaceNameMaxLength + 1), RoleId = 8, StartDate = _start };
            var notes = Valid();
            notes.Notes = new string('n', CongregationLimits.NotesMaxLength + 1);

            Assert.Equal(DPCommonMessages.RoleNoteRequired, Single(other));
            Assert.Equal(DPCommonMessages.RoleNoteTooLong, Single(note));
            Assert.Equal(DPCommonMessages.PlaceNameTooLong, Single(place));
            Assert.Equal(DPCommonMessages.RequestNotesTooLong, Single(notes));
        }

        [Fact]
        public void Validate_TemporaryRules_Fail()
        {
            var noExpected = Valid();
            noExpected.IsTemporary = true;
            var before = Valid();
            before.IsTemporary = true;
            before.ExpectedEndDate = _start.AddDays(-1);
            var notTemporary = Valid();
            notTemporary.ExpectedEndDate = _start;

            Assert.Equal(DPCommonMessages.ExpectedEndDateRequired, Single(noExpected));
            Assert.Equal(DPCommonMessages.ExpectedEndDateBeforeStart, Single(before));
            Assert.Equal(DPCommonMessages.ExpectedEndDateOnlyTemporary, Single(notTemporary));
        }

        [Fact]
        public void Validate_EndRules_Fail()
        {
            Assert.Equal(DPCommonMessages.EndDateRequired, Assert.Single(_end.Validate(new CongregationAssignmentEndDTO { Id = 5 }).Errors).ErrorMessage);
            Assert.Equal(DPCommonMessages.EndDateInFuture, Assert.Single(_end.Validate(new CongregationAssignmentEndDTO { Id = 5, EndDate = DateTime.UtcNow.Date.AddDays(3) }).Errors).ErrorMessage);
            Assert.Equal(DPCommonMessages.SelectionInvalid, Assert.Single(_end.Validate(new CongregationAssignmentEndDTO { EndDate = _start }).Errors).ErrorMessage);
        }

        [Fact]
        public void Helpers_NullInput_Throw()
        {
            Assert.Throws<ArgumentNullException>(() => CongregationAssignmentFieldsDTOValidator.HasTarget(null!));
            Assert.Throws<ArgumentNullException>(() => CongregationAssignmentFieldsDTOValidator.HasOnlyKindColumns(null!));
        }
    }
}
