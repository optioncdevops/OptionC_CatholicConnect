namespace CatholicConnect.Parish.API.Tests.Validators.FamilyHead
{
    /// <summary>
    /// Tests for <see cref="FamilyHeadChangeDTOValidator"/> and <see cref="FamilyHeadIssueQueryDTOValidator"/>: a valid dialog or query passes and each
    /// failing rule gives its catalog message.
    /// </summary>
    public class FamilyHeadValidatorTests
    {
        private static FamilyHeadChangeDTO Change()
        {
            return new FamilyHeadChangeDTO { FamilyId = 6, MemberId = 4, EffectiveOn = DateTime.UtcNow.Date, Reason = "The Father Moved Away." };
        }

        private static string[] Messages(FamilyHeadChangeDTO input)
        {
            return [.. new FamilyHeadChangeDTOValidator().Validate(input).Errors.Select(error => error.ErrorMessage)];
        }

        private static string[] Messages(FamilyHeadIssueQueryDTO input)
        {
            return [.. new FamilyHeadIssueQueryDTOValidator().Validate(input).Errors.Select(error => error.ErrorMessage)];
        }

        [Fact]
        public void Change_ValidDialog_IsValid()
        {
            Assert.Empty(Messages(Change()));
        }

        [Fact]
        public void Change_EmptyDialog_ReportsEachRequiredField()
        {
            Assert.Equal([ParishMessages.FamilyInvalid, ParishMessages.NewHeadRequired, ParishMessages.HeadEffectiveOnRequired, ParishMessages.HeadChangeReasonRequired], Messages(new FamilyHeadChangeDTO()));
        }

        [Fact]
        public void Change_EffectiveOnInTheFuture_FailsWithInFuture()
        {
            var input = Change();
            input.EffectiveOn = DateTime.UtcNow.Date.AddDays(3);

            Assert.Equal([ParishMessages.HeadEffectiveOnInFuture], Messages(input));
        }

        [Fact]
        public void Change_ReasonOnlySpaces_FailsWithRequired()
        {
            var input = Change();
            input.Reason = "   ";

            Assert.Equal([ParishMessages.HeadChangeReasonRequired], Messages(input));
        }

        [Fact]
        public void Change_ReasonTooLong_FailsWithTooLong()
        {
            var input = Change();
            input.Reason = new string('r', FamilyLimits.HeadChangeReasonMaxLength + 1);

            Assert.Equal([ParishMessages.HeadChangeReasonTooLong], Messages(input));
        }

        [Fact]
        public void Change_ReasonAtTheLimit_IsValid()
        {
            var input = Change();
            input.Reason = new string('r', FamilyLimits.HeadChangeReasonMaxLength);

            Assert.Empty(Messages(input));
        }

        [Fact]
        public void Issues_NoFilter_IsValid()
        {
            Assert.Empty(Messages(new FamilyHeadIssueQueryDTO()));
        }

        [Theory]
        [InlineData((byte)1)]
        [InlineData((byte)5)]
        public void Issues_KnownIssue_IsValid(byte issue)
        {
            Assert.Empty(Messages(new FamilyHeadIssueQueryDTO { IssueType = issue }));
        }

        [Theory]
        [InlineData((byte)0)]
        [InlineData((byte)6)]
        public void Issues_UnknownIssue_FailsWithIssueInvalid(byte issue)
        {
            Assert.Equal([ParishMessages.HeadIssueTypeInvalid], Messages(new FamilyHeadIssueQueryDTO { IssueType = issue }));
        }

        [Fact]
        public void Issues_PageZero_FailsWithThePagingRule()
        {
            Assert.NotEmpty(Messages(new FamilyHeadIssueQueryDTO { PageNumber = 0 }));
        }
    }
}
