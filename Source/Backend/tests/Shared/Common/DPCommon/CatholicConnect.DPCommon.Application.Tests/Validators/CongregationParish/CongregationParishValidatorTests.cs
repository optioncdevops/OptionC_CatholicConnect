namespace CatholicConnect.DPCommon.Application.Tests.Validators.CongregationParish
{
    /// <summary>
    /// Tests for the parish link validators (<see cref="CongregationParishDTOValidator"/>, <see cref="CongregationParishUpdateDTOValidator"/>,
    /// <see cref="CongregationParishEndDTOValidator"/>): valid forms pass and each failing rule gives its catalog message.
    /// </summary>
    public class CongregationParishValidatorTests
    {
        private static readonly DateTime _start = new(2020, 1, 1, 0, 0, 0, DateTimeKind.Utc);

        private readonly CongregationParishDTOValidator _add = new();
        private readonly CongregationParishUpdateDTOValidator _update = new();
        private readonly CongregationParishEndDTOValidator _end = new();

        private static CongregationParishDTO Valid(CongregationLinkKind kind = CongregationLinkKind.ServesIn)
        {
            return new CongregationParishDTO { PresenceId = 3, ParishId = 8, LinkKind = (byte)kind, StartedOn = _start };
        }

        private string Single(CongregationParishDTO input)
        {
            return Assert.Single(_add.Validate(input).Errors).ErrorMessage;
        }

        [Fact]
        public void Validate_ServesInAndEntrustedWithAgreement_Pass()
        {
            var entrusted = Valid(CongregationLinkKind.Entrusted);
            entrusted.AgreementValidTo = _start;
            entrusted.Notes = new string('n', CongregationLimits.NotesMaxLength);

            Assert.True(_add.Validate(Valid()).IsValid);
            Assert.True(_add.Validate(entrusted).IsValid);
            Assert.True(_update.Validate(new CongregationParishUpdateDTO { Id = 5, LinkKind = 1, StartedOn = _start }).IsValid);
            Assert.True(_end.Validate(new CongregationParishEndDTO { Id = 5, EndedOn = _start }).IsValid);
        }

        [Fact]
        public void Validate_MissingKeys_FailWithTheirMessages()
        {
            var presence = Valid();
            presence.PresenceId = 0;
            var parish = Valid();
            parish.ParishId = 0;

            Assert.Equal(DPCommonMessages.CongregationRequired, Single(presence));
            Assert.Equal(DPCommonMessages.ParishRequired, Single(parish));
            Assert.Equal(DPCommonMessages.SelectionInvalid, Assert.Single(_update.Validate(new CongregationParishUpdateDTO { LinkKind = 1, StartedOn = _start }).Errors).ErrorMessage);
        }

        [Theory]
        [InlineData(0)]
        [InlineData(3)]
        public void Validate_UnknownLinkKind_Fails(byte kind)
        {
            var input = Valid();
            input.LinkKind = kind;

            Assert.Equal(DPCommonMessages.LinkKindInvalid, Single(input));
        }

        [Fact]
        public void Validate_NoStart_Fails()
        {
            var input = Valid();
            input.StartedOn = null;

            Assert.Equal(DPCommonMessages.StartedOnRequired, Single(input));
        }

        [Fact]
        public void Validate_AgreementOnServesIn_Fails()
        {
            var input = Valid();
            input.AgreementValidTo = _start.AddYears(1);

            Assert.Equal(DPCommonMessages.AgreementOnlyEntrusted, Single(input));
        }

        [Fact]
        public void Validate_AgreementBeforeStart_Fails()
        {
            var input = Valid(CongregationLinkKind.Entrusted);
            input.AgreementValidTo = _start.AddDays(-1);

            Assert.Equal(DPCommonMessages.AgreementBeforeStart, Single(input));
        }

        [Fact]
        public void Validate_NotesTooLong_Fails()
        {
            var input = Valid();
            input.Notes = new string('n', CongregationLimits.NotesMaxLength + 1);

            Assert.Equal(DPCommonMessages.RequestNotesTooLong, Single(input));
        }

        [Fact]
        public void Validate_EndWithoutLinkOrDate_FailsWithEachMessage()
        {
            Assert.Equal(DPCommonMessages.SelectionInvalid, Assert.Single(_end.Validate(new CongregationParishEndDTO { EndedOn = _start }).Errors).ErrorMessage);
            Assert.Equal(DPCommonMessages.EndedOnRequired, Assert.Single(_end.Validate(new CongregationParishEndDTO { Id = 5 }).Errors).ErrorMessage);
        }
    }
}
